using System;
using System.Collections.Generic;

namespace LVTN_HoangHung.Models;

public partial class CT_PHIEU_NHAP
{
    public int ma_ct_pn
    {
        get; set;
    }

    public int ma_phieu_nhap
    {
        get; set;
    }

    public int ma_bt
    {
        get; set;
    }

    public int so_luong
    {
        get; set;
    }

    public decimal don_gia_nhap
    {
        get; set;
    }

    public decimal? thanh_tien
    {
        get; set;
    }

    public virtual ICollection<THIET_BI> THIET_BIs { get; set; } = new List<THIET_BI>();

    public virtual BIEN_THE_SAN_PHAM ma_btNavigation { get; set; } = null!;

    public virtual PHIEU_NHAP ma_phieu_nhapNavigation { get; set; } = null!;
}
