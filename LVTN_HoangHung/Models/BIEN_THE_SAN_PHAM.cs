using System;
using System.Collections.Generic;

namespace LVTN_HoangHung.Models;

public partial class BIEN_THE_SAN_PHAM
{
    public int ma_bien_the
    {
        get; set;
    }

    public int ma_sp
    {
        get; set;
    }

    public int? ma_mau
    {
        get; set;
    }

    public int? ma_dung_luong
    {
        get; set;
    }

    public int? ma_ram
    {
        get; set;
    }

    public decimal gia_ban
    {
        get; set;
    }

    public int so_luong_ton
    {
        get; set;
    }

    public string trang_thai { get; set; } = null!;

    public virtual ICollection<CT_HOA_DON> CT_HOA_DONs { get; set; } = new List<CT_HOA_DON>();

    public virtual ICollection<CT_PHIEU_NHAP> CT_PHIEU_NHAPs { get; set; } = new List<CT_PHIEU_NHAP>();

    public virtual ICollection<THIET_BI> THIET_BIs { get; set; } = new List<THIET_BI>();

    public virtual DUNG_LUONG? ma_dung_luongNavigation { get; set; } = null!;

    public virtual MAU_SAC? ma_mauNavigation { get; set; } = null!;

    public virtual RAM? ma_ramNavigation { get; set; } = null!;

    public virtual SAN_PHAM ma_spNavigation { get; set; } = null!;
}
