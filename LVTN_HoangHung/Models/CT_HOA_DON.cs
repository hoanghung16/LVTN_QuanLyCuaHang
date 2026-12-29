using System;
using System.Collections.Generic;

namespace LVTN_HoangHung.Models;

public partial class CT_HOA_DON
{
    public int ma_ct_hd
    {
        get; set;
    }

    public int ma_hd
    {
        get; set;
    }

    public int ma_bien_the
    {
        get; set;
    }

    public int so_luong
    {
        get; set;
    }

    public decimal don_gia_ban
    {
        get; set;
    }

    public decimal giam_gia
    {
        get; set;
    }

    public decimal? thanh_tien
    {
        get; set;
    }

    public int? so_thang_bao_hanh { get; set; }

    public virtual ICollection<THIET_BI> THIET_BIs { get; set; } = new List<THIET_BI>();

    public virtual BIEN_THE_SAN_PHAM ma_bien_theNavigation { get; set; } = null!;

    public virtual HOA_DON ma_hdNavigation { get; set; } = null!;
}
