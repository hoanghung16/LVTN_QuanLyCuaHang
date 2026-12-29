namespace LVTN_HoangHung.Models;

public sealed class THANH_TOAN
{
    public int ma_thanh_toan { get; set; }
    public int ma_hd { get; set; }
    public int? ma_cttc { get; set; }
    public string phuong_thuc { get; set; } = "";
    public decimal so_tien { get; set; }
    public string? ma_giao_dich { get; set; }
    public DateTime ngay_thanh_toan { get; set; }
    public string trang_thai { get; set; } = "";
    public string? ghi_chu { get; set; }
    public CONG_TY_TAI_CHINH? Company { get; set; }
}
