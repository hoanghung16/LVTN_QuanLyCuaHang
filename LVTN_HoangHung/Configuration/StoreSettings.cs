namespace LVTN_HoangHung.Configuration;

public sealed record StoreSettings
{
    public string StoreName { get; init; } = "HƯNG SHOP";
    public string Phone { get; init; } = "";
    public string Address { get; init; } = "";
    public string Email { get; init; } = "";
    public string LogoPath { get; init; } = "";
    public string ThankYou { get; init; } = "Cảm ơn quý khách đã mua hàng tại Hưng Shop!";
    public string InvoiceNote { get; init; } = "Vui lòng giữ hóa đơn để được hỗ trợ bảo hành.";
    public int LowStockThreshold { get; init; } = 5;
}
