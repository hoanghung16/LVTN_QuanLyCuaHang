using System;
using System.Collections.Generic;

namespace LVTN_HoangHung.Models;

public partial class KHACH_HANG
{
    public int ma_kh
    {
        get; set;
    }

    public string ten_kh { get; set; } = null!;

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

    public string? ghi_chu
    {
        get; set;
    }

    public virtual ICollection<HOA_DON> HOA_DONs { get; set; } = new List<HOA_DON>();
}
