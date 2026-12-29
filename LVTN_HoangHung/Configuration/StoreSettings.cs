using System.Text.Json.Serialization;

namespace LVTN_HoangHung.Configuration;

public sealed record StoreSettings
{
    public string StoreName { get; init; } = "HƯNG SHOP";
    public string Phone { get; init; } = "";
    public string Address { get; init; } = "";
    public string Email { get; init; } = "";
    public string BankBin { get; init; } = "";
    public string BankAccount { get; init; } = "";
    public string BankAccountName { get; init; } = "";
    public Guid SePayAccountId { get; init; }
    public string ProtectedSePayToken { get; init; } = "";
    [JsonIgnore] public bool SePayEnabled => SePayAccountId != Guid.Empty && !string.IsNullOrEmpty(ProtectedSePayToken);
    [JsonIgnore] public string BankName => VietQrBank.LayTenNganHang(BankBin);
    public string LogoPath { get; init; } = "";
    public string ThankYou { get; init; } = "Cảm ơn quý khách đã mua hàng tại Hưng Shop!";
    public string InvoiceNote { get; init; } = "Vui lòng giữ hóa đơn để được hỗ trợ bảo hành.";
    public int LowStockThreshold { get; init; } = 5;
}
