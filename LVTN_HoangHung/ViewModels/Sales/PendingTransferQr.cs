using LVTN_HoangHung.Configuration;
using LVTN_HoangHung.Items;
using LVTN_HoangHung.Services;

namespace LVTN_HoangHung.ViewModels;

public sealed record PendingTransferQr(string AmountText, string Description, byte[] Image,
    string BankName, string Account, string AccountName)
{
    // Mã đối chiếu nhập tay có thể khác nội dung khách đã quét.
    private static string TienTo(StoreSettings settings) => $"VietQR · {settings.BankBin}/{settings.BankAccount} · ";
    internal static string GhiChu(StoreSettings settings, string description) => TienTo(settings) + description;

    internal static PendingTransferQr Tao(SaleInvoiceItem invoice, PaymentItem payment, StoreSettings settings)
    {
        if (invoice.Status != "CHO_THANH_TOAN" || !payment.IsBank || !payment.Pending ||
            !invoice.Payments.Contains(payment) || payment.Amount > invoice.Total - invoice.Received)
            throw new InvalidOperationException("Khoản chuyển này không còn chờ thanh toán.");
        if (settings.BankName == "" || string.IsNullOrWhiteSpace(settings.BankAccountName))
            throw new InvalidOperationException("Hãy kiểm tra tài khoản nhận VietQR trong Cài đặt.");

        var prefix = TienTo(settings);
        string description;
        if (payment.Note == SePayClient.GhiChu(settings) && SePayClient.DungMaHoaDon(invoice.Id, payment.Reference))
            description = payment.Reference!;
        else if (payment.Note?.StartsWith(prefix, StringComparison.Ordinal) == true)
        {
            description = payment.Note[prefix.Length..];
            if (description != invoice.Code && !SePayClient.DungMaHoaDon(invoice.Id, description))
                throw new InvalidOperationException("Nội dung chuyển khoản không khớp với hóa đơn.");
        }
        else
            throw new InvalidOperationException("Thiếu thông tin QR gốc hoặc tài khoản nhận đã thay đổi. Hãy đối chiếu khoản chuyển trước khi thu tiền.");

        if (VietQrPayload.KiemTraHopLe(settings.BankBin, settings.BankAccount, payment.Amount, description) is { } error)
            throw new InvalidOperationException(error);
        return new(SaleInvoiceItem.DinhDangTien(payment.Amount), description,
            VietQrPayload.TaoAnh(settings.BankBin, settings.BankAccount, payment.Amount, description),
            settings.BankName, settings.BankAccount, settings.BankAccountName);
    }
}
