namespace LVTN_HoangHung.Models;

public partial class HOA_DON
{
    public int ma_hd { get; set; }
    public int? ma_kh { get; set; }
    public int? ma_tk_ban { get; set; }
    public string? ten_nguoi_ban { get; set; }
    public DateTime ngay_lap { get; set; }
    public decimal tong_tien { get; set; }
    public decimal tien_giam { get; set; }
    public string trang_thai { get; set; } = null!;
    public DateTime? ngay_xac_nhan { get; set; }

    public ICollection<THANH_TOAN> Payments { get; } = new List<THANH_TOAN>();
    public virtual ICollection<CT_HOA_DON> CT_HOA_DONs { get; set; } = new List<CT_HOA_DON>();
    public virtual KHACH_HANG? ma_khNavigation { get; set; }
}
