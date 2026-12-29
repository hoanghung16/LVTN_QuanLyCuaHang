namespace LVTN_HoangHung.Models;

public sealed class CONG_TY_TAI_CHINH
{
    public int ma_cttc { get; set; }
    public string ten_cttc { get; set; } = "";
    public string? so_dien_thoai { get; set; }
    public string? email { get; set; }
    public string? dia_chi { get; set; }
    public string? mo_ta { get; set; }
    public bool trang_thai { get; set; }
}
