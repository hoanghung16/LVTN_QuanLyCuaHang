using System.Globalization;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using LVTN_HoangHung.Configuration;
using LVTN_HoangHung.Items;

namespace LVTN_HoangHung.Services;

internal sealed record SePayReceipt(string Reference, DateTime ReceivedAt);

internal sealed class SePayClient(HttpClient http)
{
    internal static SePayClient Live { get; } = new(new HttpClient(new HttpClientHandler
        { AllowAutoRedirect = false, UseCookies = false }) { Timeout = TimeSpan.FromSeconds(10) });
    private const string Api = "https://userapi.sepay.vn/v2/";
    private static readonly JsonSerializerOptions Json = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        NumberHandling = JsonNumberHandling.AllowReadingFromString
    };
    private static readonly Regex CodePattern = new(@"(?<![\p{L}\p{N}])HS[0-9]{1,10}X[0-9A-F]{12}(?![\p{L}\p{N}])",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
    private DateTimeOffset retryAfter;

    internal static string BaoVe(string token) => Convert.ToBase64String(ProtectedData.Protect(
        Encoding.UTF8.GetBytes(token), null, DataProtectionScope.CurrentUser));

    internal static string TaoMa(string invoiceCode)
    {
        var id = invoiceCode.Split('-').Last();
        return "HS" + id + "X" + Guid.NewGuid().ToString("N")[..12].ToUpperInvariant();
    }

    internal static string GhiChu(StoreSettings settings) => $"SePay · {settings.BankBin}/{settings.BankAccount}";

    internal static bool DungMaHoaDon(int invoiceId, string? code) =>
        code != null && code.StartsWith($"HS{invoiceId:D3}X", StringComparison.Ordinal) &&
        CodePattern.Match(code) is { Success: true } match && match.Length == code.Length;

    internal static bool LaKhoanCho(StoreSettings settings, int invoiceId, PaymentItem row) =>
        settings.SePayEnabled && row.Pending && row.IsBank && row.Note == GhiChu(settings) &&
        DungMaHoaDon(invoiceId, row.Reference);

    private sealed record Page<T>(string Status, List<T> Data, Metadata Meta);
    private sealed record Metadata(Pagination Pagination);
    private sealed record Pagination(JsonElement HasMore, int? Total, int? CurrentPage, int? LastPage)
    {
        public bool Complete => CurrentPage is null or 1 && LastPage is null or 0 or 1 &&
            (DocCo(HasMore) == false || HasMore.ValueKind == JsonValueKind.Undefined && CurrentPage == 1 && LastPage == 1);
    }
    private sealed record Account(Guid Id, string AccountNumber, JsonElement BankBin, JsonElement Active);
    private static bool? DocCo(JsonElement value) => value.ValueKind switch
    {
        JsonValueKind.True => true,
        JsonValueKind.False => false,
        JsonValueKind.Number or JsonValueKind.String => value.ToString() switch
        {
            "1" or "true" => true,
            "0" or "false" => false,
            _ => null
        },
        _ => null
    };
    private sealed record Transfer(Guid Id, Guid BankAccountId, string AccountNumber, string TransferType,
        decimal AmountIn, decimal? AmountOut, string? TransactionContent, string? ReferenceNumber, string TransactionDate);

    private async Task<List<T>> DocAsync<T>(string path, string encrypted, CancellationToken ct)
    {
        if (DateTimeOffset.UtcNow < retryAfter) throw new InvalidOperationException("SePay giới hạn truy vấn. Vui lòng chờ.");
        try
        {
            var token = Encoding.UTF8.GetString(ProtectedData.Unprotect(Convert.FromBase64String(encrypted),
                null, DataProtectionScope.CurrentUser));
            if (token.Length == 0 || token.Any(c => c <= ' ' || c > '~')) throw new FormatException();
            using var request = new HttpRequestMessage(HttpMethod.Get, Api + path);
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
            using var response = await http.SendAsync(request, ct);
            if (response.StatusCode == HttpStatusCode.Unauthorized)
                throw new InvalidOperationException("SePay HTTP 401 · Hãy sao chép lại toàn bộ API Token ở chế độ Live.");
            if (response.StatusCode == HttpStatusCode.Forbidden)
                throw new InvalidOperationException("SePay HTTP 403 · Kiểm tra quyền truy cập API và IP được phép trên SePay.");
            if (response.StatusCode == HttpStatusCode.TooManyRequests)
            {
                var retry = response.Headers.RetryAfter;
                retryAfter = retry?.Date ?? DateTimeOffset.UtcNow.Add(retry?.Delta ?? TimeSpan.FromMinutes(1));
                throw new InvalidOperationException("SePay giới hạn truy vấn. Vui lòng chờ.");
            }
            if (!response.IsSuccessStatusCode)
                throw new InvalidOperationException($"SePay HTTP {(int)response.StatusCode} · " +
                    ((int)response.StatusCode >= 500 ? "Dịch vụ đang gặp lỗi. Vui lòng thử lại sau."
                        : "SePay không chấp nhận yêu cầu. Kiểm tra cấu hình API."));
            var body = await response.Content.ReadAsStringAsync(ct);
            if (string.IsNullOrWhiteSpace(body) || body.TrimStart().StartsWith('<'))
                throw new InvalidOperationException("SePay không trả về JSON. Kiểm tra mạng, proxy hoặc trang đăng nhập Wi-Fi.");
            var page = JsonSerializer.Deserialize<Page<T>>(body, Json);
            // Tra theo đúng một mã. Không kết luận khi dữ liệu thiếu hoặc còn trang tiếp theo.
            if (page is not { Status: "success", Data: not null, Meta.Pagination.Complete: true }
                || page.Meta.Pagination.Total != page.Data.Count || page.Data.Any(x => x is null))
                throw new InvalidOperationException("SePay trả về dữ liệu chưa đầy đủ. Hãy kiểm tra thủ công.");
            return page.Data;
        }
        catch (Exception ex) when (ex is FormatException or CryptographicException)
        {
            throw new InvalidOperationException("Không đọc được API Token SePay. Hãy nhập lại trong Cài đặt.");
        }
        catch (JsonException ex)
        {
            // Chỉ hiện tên trường đã biết. Không ghi nội dung phản hồi hay header vào thông báo.
            var field = ex.Path?.Split('.').LastOrDefault();
            var label = field is "active" or "id" or "bank_bin" or "account_number" or "status" or "meta" or
                "data" or "total" or "has_more" or "bank_account_id" or "amount_in" or "amount_out" or "transaction_date"
                ? $" ở trường {field}" : "";
            throw new InvalidOperationException($"Đã kết nối SePay nhưng dữ liệu JSON sai định dạng{label}. Chưa thể xác nhận.");
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        {
            throw new InvalidOperationException("SePay phản hồi quá chậm. Hãy thử lại khi kết nối ổn định.");
        }
        catch (HttpRequestException ex)
        {
            throw new InvalidOperationException(ex.HttpRequestError switch
            {
                HttpRequestError.NameResolutionError => "Không tìm thấy userapi.sepay.vn. Kiểm tra mạng và DNS.",
                HttpRequestError.SecureConnectionError => "Lỗi kết nối bảo mật với SePay. Kiểm tra ngày giờ Windows và chứng chỉ mạng.",
                _ => "Không kết nối được userapi.sepay.vn. Kiểm tra mạng hoặc proxy rồi thử lại."
            });
        }
    }

    internal async Task<Guid> KiemTraTaiKhoanAsync(StoreSettings settings, string encrypted)
    {
        var accounts = await DocAsync<Account>("bank-accounts?per_page=100", encrypted, CancellationToken.None);
        if (accounts.Count == 0)
            throw new InvalidOperationException("Token hợp lệ. Hãy liên kết tài khoản nhận tiền trên SePay ở chế độ Live.");
        var matches = accounts.Where(x => x.AccountNumber == settings.BankAccount).ToList();
        if (matches.Count == 0)
            throw new InvalidOperationException("Token hợp lệ. Số tài khoản VietQR chưa có trong danh sách tài khoản SePay. Kiểm tra cả số 0 ở đầu.");
        var bank = matches.Where(x => x.BankBin.ToString() == settings.BankBin).ToList();
        if (bank.Count == 0)
            throw new InvalidOperationException("Đã tìm thấy số tài khoản nhưng mã BIN trên SePay không khớp ngân hàng VietQR đã chọn.");
        var active = bank.Where(x => DocCo(x.Active) == true).ToList();
        if (active.Count == 0 && bank.All(x => DocCo(x.Active) == false))
            throw new InvalidOperationException("Token hợp lệ nhưng tài khoản nhận đang ngừng kết nối. Kiểm tra liên kết ngân hàng trên SePay.");
        if (active.Count != 1 || active[0].Id == Guid.Empty || bank.Any(x => DocCo(x.Active) == null))
            throw new InvalidOperationException("SePay chưa xác định được một tài khoản duy nhất có ID và trạng thái hoạt động hợp lệ.");
        return active[0].Id;
    }

    internal async Task<SePayReceipt?> TimGiaoDichAsync(StoreSettings settings, string code, decimal amount, CancellationToken ct)
    {
        if (!settings.SePayEnabled || amount <= 0 || !decimal.IsInteger(amount) || CodePattern.Match(code) is not { Success: true } match
            || match.Length != code.Length) return null;
        var rows = await DocAsync<Transfer>($"transactions?bank_account_id={settings.SePayAccountId:D}" +
            $"&transfer_type=in&per_page=100&transaction_content={Uri.EscapeDataString(code)}", settings.ProtectedSePayToken, ct);
        if (rows.Count == 0) return null;
        if (rows.Count != 1) throw new InvalidOperationException("Nhiều giao dịch có cùng mã SePay. Hãy đối chiếu thủ công.");
        var row = rows[0];
        var codes = CodePattern.Matches(row.TransactionContent ?? "");
        if (row.Id == Guid.Empty || row.TransferType != "in" || row.AmountIn != amount || row.AmountOut != 0 ||
            row.AccountNumber != settings.BankAccount || row.BankAccountId != settings.SePayAccountId ||
            codes.Count != 1 || !codes[0].Value.Equals(code, StringComparison.OrdinalIgnoreCase) ||
            !PaymentItem.MaHopLe(row.ReferenceNumber, 80) ||
            !DateTime.TryParseExact(row.TransactionDate, "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture,
                DateTimeStyles.None, out var time))
            throw new InvalidOperationException("Giao dịch SePay không khớp. Hãy kiểm tra số tiền, nội dung và tài khoản.");
        return new(row.ReferenceNumber!, time);
    }
}
