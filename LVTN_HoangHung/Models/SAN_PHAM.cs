using System;
using System.Collections.Generic;

namespace LVTN_HoangHung.Models;

public partial class SAN_PHAM
{
    public int ma_sp
    {
        get; set;
    }

    public int ma_danh_muc
    {
        get; set;
    }

    public string ten_sp { get; set; } = null!;

    public bool quan_ly_seri { get; set; }

    public int thuong_hieu
    {
        get; set;
    }

    public string? mo_ta
    {
        get; set;
    }

    public string trang_thai { get; set; } = null!;

    public virtual ICollection<ANH_SAN_PHAM> ANH_SAN_PHAMs { get; set; } = new List<ANH_SAN_PHAM>();

    public virtual ICollection<BIEN_THE_SAN_PHAM> BIEN_THE_SAN_PHAMs { get; set; } = new List<BIEN_THE_SAN_PHAM>();

    public virtual ICollection<CT_KHUYEN_MAI> CT_KHUYEN_MAIs { get; set; } = new List<CT_KHUYEN_MAI>();

    public virtual DANH_MUC ma_danh_mucNavigation { get; set; } = null!;

    public virtual THUONG_HIEU thuong_hieuNavigation { get; set; } = null!;
}
