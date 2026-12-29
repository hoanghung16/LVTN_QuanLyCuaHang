namespace LVTN_HoangHung.Models;

public class TAI_KHOAN
{
    public int ma_tk { get; set; }
    public string ten_dang_nhap { get; set; } = "";
    public string ho_ten { get; set; } = "";
    public string ma_chuc_vu { get; set; } = "";
    public CHUC_VU ChucVu { get; set; } = null!;
    public byte[] mat_khau_hash { get; set; } = [];
    public byte[] mat_khau_salt { get; set; } = [];
    public bool trang_thai { get; set; } = true;
}
