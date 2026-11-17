using System;
using System.Collections.Generic;

namespace LVTN_HoangHung.Models;

public partial class NHA_CUNG_CAP
{
    public int ma_ncc
    {
        get; set;
    }

    public string ten_ncc { get; set; } = null!;

    public string? so_dien_thoai
    {
        get; set;
    }

    public string? email
    {
        get; set;
    }

    public string? dia_chi
    {
        get; set;
    }

    public string trang_thai { get; set; } = null!;

    public string? ghi_chu
    {
        get; set;
    }

    public virtual ICollection<PHIEU_NHAP> PHIEU_NHAPs { get; set; } = new List<PHIEU_NHAP>();
}
