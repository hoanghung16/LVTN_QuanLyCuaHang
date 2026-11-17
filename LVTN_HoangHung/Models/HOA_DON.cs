using System;
using System.Collections.Generic;

namespace LVTN_HoangHung.Models;

public partial class HOA_DON
{
    public int ma_hd
    {
        get; set;
    }

    public int? ma_kh
    {
        get; set;
    }

    public DateTime ngay_lap
    {
        get; set;
    }

    public decimal tong_tien_hang
    {
        get; set;
    }

    public decimal tong_tien_giam
    {
        get; set;
    }

    public decimal tong_thanh_toan
    {
        get; set;
    }

    public bool da_thanh_toan
    {
        get; set;
    }

    public string trang_thai { get; set; } = null!;

    public virtual ICollection<CT_HOA_DON> CT_HOA_DONs { get; set; } = new List<CT_HOA_DON>();

    public virtual KHACH_HANG? ma_khNavigation
    {
        get; set;
    }
}
