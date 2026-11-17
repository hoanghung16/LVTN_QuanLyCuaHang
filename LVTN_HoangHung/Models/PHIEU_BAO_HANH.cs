using System;
using System.Collections.Generic;

namespace LVTN_HoangHung.Models;

public partial class PHIEU_BAO_HANH
{
    public int ma_phieu_bh
    {
        get; set;
    }

    public string ma_seri { get; set; } = null!;

    public DateOnly ngay_tiep_nhan
    {
        get; set;
    }

    public DateOnly? ngay_hen_tra
    {
        get; set;
    }

    public DateOnly? ngay_tra
    {
        get; set;
    }

    public string mo_ta_loi { get; set; } = null!;

    public string? noi_dung_xu_ly
    {
        get; set;
    }

    public string trang_thai { get; set; } = null!;

    public string? ghi_chu
    {
        get; set;
    }

    public virtual THIET_BI ma_seriNavigation { get; set; } = null!;
}
