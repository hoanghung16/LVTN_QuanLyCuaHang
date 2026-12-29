namespace LVTN_HoangHung.Items;

public static class SalePayment
{
    public const string Cash = "TIEN_MAT";
    public const string Transfer = "CHUYEN_KHOAN";
    public const string Qr = "QR"; // Mã cũ, các khoản chuyển khoản mới đều lưu CHUYEN_KHOAN.
    public const string Finance = "TRA_GOP";

    public static string LayTenPhuongThuc(string? method) => method switch
    {
        Cash => "Tiền mặt",
        Transfer or Qr => "Chuyển khoản (QR)",
        Finance => "Trả góp",
        "CHUA_RO" => "Chưa rõ cách trả trước",
        _ => "Chưa ghi nhận"
    };
}
