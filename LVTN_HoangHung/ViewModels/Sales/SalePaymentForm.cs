using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LVTN_HoangHung.Configuration;
using LVTN_HoangHung.Items;
using LVTN_HoangHung.Services;
using static LVTN_HoangHung.Items.SalePayment;
using static LVTN_HoangHung.Items.PaymentItem;
using static LVTN_HoangHung.Items.SaleInvoiceItem;

namespace LVTN_HoangHung.ViewModels;

public sealed partial class SalePaymentForm : ObservableObject
{
    private static readonly CultureInfo Vi = CultureInfo.GetCultureInfo("vi-VN");
    private readonly decimal total;
    private string pendingReference = TaoMaDoiChieu();
    private static string TaoMaDoiChieu() => "CHO-" + Guid.NewGuid().ToString("N")[..12].ToUpperInvariant();
    private string BankCode => !IsFinance && !Verified && Reference.Trim().Length == 0 ? pendingReference : Reference.Trim();
    public IReadOnlyList<FinanceCompanyItem> Companies { get; }
    public ObservableCollection<PaymentItem> Parts { get; } = [];
    public bool AllowFinance { get; }
    public string[] Methods { get; }
    public string[] DownMethods { get; } = [LayTenPhuongThuc(Cash), LayTenPhuongThuc(Transfer)];
    public StoreSettings Recipient { get; }
    private readonly string invoiceCode;
    private SePayReceipt? receipt;
    public string TransferDescription => Recipient.SePayEnabled ? pendingReference : invoiceCode;
    [ObservableProperty] private string sePayStatus = "";
    internal decimal? SePayAmount => Recipient.SePayEnabled && ShowVietQr && !Verified &&
        Reference.Trim().Length == 0 && QrImage != null ? qrAmount : null;

    internal void NhanKetQuaSePay(string code, decimal amount, SePayReceipt result)
    {
        if (TransferDescription != code || SePayAmount != amount) return;
        Reference = result.Reference;
        receipt = result;
        if (!IsFinance) Verified = true;
        SePayStatus = IsFinance ? "SePay đã báo có. Kiểm tra phê duyệt trả góp trước khi lưu."
            : "SePay đã báo có. Bấm lưu để ghi nhận khoản thu.";
    }
    private readonly bool hasRecipient;

    public SalePaymentForm(decimal total, IReadOnlyList<FinanceCompanyItem>? companies = null, bool allowFinance = true,
        string invoiceCode = "", StoreSettings? recipient = null)
    {
        this.total = total;
        Companies = companies ?? [];
        AllowFinance = allowFinance;
        Methods = allowFinance ? [.. DownMethods, LayTenPhuongThuc(Finance)] : DownMethods;
        Recipient = recipient ?? AppSettingsStore.Instance.Current;
        hasRecipient = Recipient.BankName != "" && !string.IsNullOrWhiteSpace(Recipient.BankAccountName)
            && VietQrPayload.KiemTraNguoiNhan(Recipient.BankBin, Recipient.BankAccount) == null;
        this.invoiceCode = invoiceCode;
        if (Recipient.SePayEnabled) pendingReference = SePayClient.TaoMa(invoiceCode);
        cashText = DinhDangSoTien(total);
        approvedText = DinhDangSoTien(total);
    }

    [ObservableProperty] private int methodIndex;
    [ObservableProperty] private int downMethod;
    [ObservableProperty] private string cashText;
    [ObservableProperty] private FinanceCompanyItem? partner;
    [ObservableProperty] private string downText = "0";
    [ObservableProperty] private string approvedText;
    [ObservableProperty] private string reference = "";
    [ObservableProperty] private bool verified;

    private decimal Balance => total - Parts.Sum(x => x.Amount);
    public string TotalText => DinhDangTien(total);
    public bool IsFinance => MethodIndex == 2;
    public bool IsDirect => !IsFinance && total > 0;
    private decimal? PaymentAmount => DocSoTien(IsFinance ? DownText : CashText);
    public bool IsBank => IsFinance ? DownMethod == 1 && PaymentAmount > 0 : MethodIndex == 1 && total > 0;
    public bool ShowVietQr => hasRecipient && IsBank;
    public string TransferTitle => IsFinance ? "VietQR · Trả trước" : "VietQR · Chuyển khoản";
    public string TransferAmountText => qrAmount is decimal amount ? DinhDangTien(amount) : "";
    public byte[]? QrImage { get; private set; }
    public string QrNotice { get; private set; } = "";
    private decimal? qrAmount;

    private void CapNhatVietQR()
    {
        // Không làm tròn, không dùng số tiền toàn hóa đơn thay cho một khoản chưa hợp lệ.
        if (!hasRecipient) return;
        var amount = ShowVietQr ? PaymentAmount : null;
        if (amount is not > 0 || amount > Balance || IsFinance && (!AllowFinance || Parts.Count > 0 || amount == Balance))
        {
            qrAmount = null;
            QrImage = null;
            QrNotice = "Nhập số tiền hợp lệ để tạo VietQR.";
        }
        else if (VietQrPayload.KiemTraHopLe(Recipient.BankBin, Recipient.BankAccount, amount.Value, TransferDescription) is { } error)
        {
            qrAmount = null;
            QrImage = null;
            QrNotice = error;
        }
        else
        {
            // Tài khoản và mã hóa đơn cố định trong suốt phiên thanh toán.
            if (qrAmount == amount) return;
            QrImage = VietQrPayload.TaoAnh(Recipient.BankBin, Recipient.BankAccount, amount.Value, TransferDescription);
            qrAmount = amount;
            QrNotice = "Kiểm tra tên người nhận và số tiền trên ứng dụng ngân hàng trước khi chuyển.";
        }
        OnPropertyChanged(nameof(QrImage));
        OnPropertyChanged(nameof(QrNotice));
        OnPropertyChanged(nameof(TransferAmountText));
    }

    public string InputLabel => MethodIndex == 0 ? "Tiền khách đưa (đ)" : "Số tiền giao dịch (đ)";
    public string RemainingText => Parts.Count == 0 ? "" : $"Cần phân bổ thêm {DinhDangTien(Balance)}";
    public string Verification => IsFinance ? "Đối tác đã duyệt đủ và cửa hàng đã thu tiền trả trước (nếu có)"
        : "Đã kiểm tra và nhận tiền trên tài khoản cửa hàng";
    private static string DinhDangSoTien(decimal amount) => amount.ToString("#,##0.##", Vi);
    private static decimal? DocSoTien(string input)
    {
        var value = input.Trim();
        if (value.Length > 24 || !System.Text.RegularExpressions.Regex.IsMatch(value,
            @"\A(?:[0-9]+|[0-9]{1,3}(?:\.[0-9]{3})+)(?:,[0-9]{1,2})?\z")) return null;
        return decimal.TryParse(value, NumberStyles.AllowThousands | NumberStyles.AllowDecimalPoint, Vi, out var amount)
            && amount <= 9999999999999999.99m ? amount : null;
    }

    public string ReferenceLabel => Recipient.SePayEnabled && !Verified
        ? "Mã ngân hàng (SePay tự điền)"
        : IsFinance || Verified ? "Mã giao dịch ngân hàng *" : "Mã đối chiếu (để trống để tạo mã chờ)";
    public string PartnerError => IsFinance && Partner?.Active != true ? "Chọn công ty đang hợp tác." : "";
    public string DownError => IsFinance && (DocSoTien(DownText) is not decimal d || d >= Balance)
        ? "Trả trước phải từ 0 đến dưới số tiền còn lại." : "";
    public string FinancePreview => IsFinance && DocSoTien(DownText) is decimal down && down < Balance
        ? $"Cần tài trợ {DinhDangTien(Balance - down)}" : "";
    private string InputError
    {
        get
        {
            if (total == 0) return "";
            if (IsFinance)
            {
                if (!AllowFinance || Parts.Count > 0) return "Để trả góp, xóa các khoản đã tách và nhập tiền trả trước.";
                if (PartnerError != "" || DownError != "") return "Hoàn tất các trường được đánh dấu.";
                if (PaymentAmount > 0 && DownMethod is not (0 or 1)) return "Chọn cách trả trước.";
                if (DocSoTien(ApprovedText) is not decimal approved || approved <= 0) return "Nhập số tiền được duyệt.";
                var gap = Balance - DocSoTien(DownText)!.Value - approved;
                if (gap > 0) return $"Còn thiếu {DinhDangTien(gap)} ngoài khoản đã duyệt. Điều chỉnh tiền trả trước.";
                if (gap < 0) return "Khoản được duyệt vượt số cần tài trợ.";
            }
            else if (MethodIndex is not (0 or 1) || PaymentAmount is not decimal amount || amount <= 0 || IsBank && amount > Balance)
                return "Nhập số tiền hợp lệ, ví dụ 1.000.000. Số tiền chuyển khoản không được vượt số còn lại.";
            if (IsBank && !MaHopLe(BankCode, 80)) return "Nhập mã giao dịch hoặc mã đối chiếu chờ (1–80 ký tự, không có khoảng trắng).";
            if (IsBank && Parts.Any(x => string.Equals(x.Reference, BankCode, StringComparison.OrdinalIgnoreCase)))
                return "Mã này đã được dùng cho một khoản khác.";
            return "";
        }
    }

    public List<PaymentItem> Rows
    {
        get
        {
            var rows = Parts.ToList();
            if (total == 0 || InputError != "") return rows;
            var amount = PaymentAmount!.Value;
            if (amount > 0)
            {
                var value = Math.Min(amount, Balance);
                var autoPending = IsBank && Recipient.SePayEnabled && !Verified && Reference.Trim().Length == 0;
                rows.Add(new(IsBank ? Transfer : Cash, value, IsBank && !Verified ? Waiting : Success,
                    IsBank ? BankCode : null, Note: autoPending ? SePayClient.GhiChu(Recipient) :
                    IsBank && !Verified && QrImage != null ? PendingTransferQr.GhiChu(Recipient, TransferDescription) :
                    receipt != null ? (IsFinance ? "Trả trước · " : "") + "SePay · " + TransferDescription :
                    IsFinance ? "Trả trước" :
                    amount > value ? $"Khách đưa {DinhDangTien(amount)} · Thừa {DinhDangTien(amount - value)}" : null,
                    Time: receipt?.ReceivedAt));
            }
            if (IsFinance) rows.Add(new(Finance, DocSoTien(ApprovedText)!.Value, Waiting, CompanyId: Partner!.Id, Company: Partner.Name));
            return rows;
        }
    }

    public bool CanSplit => IsDirect && InputError == "" && DocSoTien(CashText) < Balance;
    public string Error => InputError != "" ? InputError : CanSplit ? "Bấm Thêm khoản để nhập tiếp phần còn lại."
        : KiemTraHopLe(Rows, total) ?? "";
    public bool CanConfirm => Error == "" && (!IsFinance || Verified);
    public string ConfirmationHint => Error == "" && IsFinance && !Verified
        ? "Đánh dấu xác nhận sau khi đã đối chiếu thông tin trả góp." : Error;
    public string Preview => TomTatThanhToan(Rows, total) +
        (IsBank && !IsFinance && !Verified ? "\nChưa nhận tiền · Lưu chờ xác nhận, chưa giao hàng" : "") +
        (MethodIndex == 0 && DocSoTien(CashText) is decimal cash && cash > Balance ? $"\nTiền thừa {DinhDangTien(cash - Balance)}" : "");

    [RelayCommand]
    private void TachKhoanThanhToan()
    {
        if (!CanSplit) return;
        Parts.Add(Rows.Last());
        DatLaiSoTien();
    }

    [RelayCommand]
    private void BoKhoanThanhToan(PaymentItem item)
    {
        Parts.Remove(item);
        DatLaiSoTien();
    }

    private void DatLaiSoTien()
    {
        pendingReference = Recipient.SePayEnabled ? SePayClient.TaoMa(invoiceCode) : TaoMaDoiChieu();
        qrAmount = null;
        OnPropertyChanged(nameof(TransferDescription));
        CashText = DinhDangSoTien(Balance);
        Reference = "";
        Verified = false;
        LamMoi();
    }

    protected override void OnPropertyChanged(System.ComponentModel.PropertyChangedEventArgs e)
    {
        base.OnPropertyChanged(e);
        if (e.PropertyName is nameof(MethodIndex) or nameof(DownMethod) or nameof(CashText) or nameof(Partner)
            or nameof(DownText) or nameof(ApprovedText) or nameof(Reference) or nameof(Verified))
        {
            if (e.PropertyName is nameof(MethodIndex) or nameof(DownMethod) or nameof(CashText) or nameof(DownText) or nameof(Reference))
            {
                if (receipt != null)
                {
                    receipt = null;
                    if (e.PropertyName != nameof(Reference)) Reference = "";
                }
                SePayStatus = !Recipient.SePayEnabled || Reference.Trim().Length != 0 ? "" :
                    IsFinance ? "SePay đang chờ tiền trả trước. Vẫn cần xác nhận phê duyệt trả góp."
                    : "SePay đang chờ tiền về. Để trống mã để tự đối chiếu cả sau khi lưu.";
            }
            if (e.PropertyName != nameof(Verified)) Verified = false;
            LamMoi();
        }
    }

    private void LamMoi()
    {
        CapNhatVietQR();
        foreach (var name in new[] { nameof(IsFinance), nameof(IsBank), nameof(ShowVietQr), nameof(TransferTitle), nameof(IsDirect), nameof(InputLabel),
            nameof(ReferenceLabel), nameof(Verification), nameof(RemainingText), nameof(PartnerError), nameof(DownError), nameof(FinancePreview),
            nameof(Preview), nameof(Error), nameof(ConfirmationHint), nameof(CanConfirm), nameof(CanSplit) })
            OnPropertyChanged(name);
    }
}
