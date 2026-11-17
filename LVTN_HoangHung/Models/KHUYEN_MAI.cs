using System;
using System.Collections.Generic;

namespace LVTN_HoangHung.Models;

public partial class KHUYEN_MAI
{
    public int ma_km
    {
        get; set;
    }

    public string ten_km { get; set; } = null!;

    public string loai_km { get; set; } = null!;

    public decimal gia_tri_km
    {
        get; set;
    }

    public DateOnly ngay_bat_dau
    {
        get; set;
    }

    public DateOnly ngay_ket_thuc
    {
        get; set;
    }

    public string? mo_ta
    {
        get; set;
    }

    public string? ghi_chu
    {
        get; set;
    }

    public virtual ICollection<CT_KHUYEN_MAI> CT_KHUYEN_MAIs { get; set; } = new List<CT_KHUYEN_MAI>();
}
