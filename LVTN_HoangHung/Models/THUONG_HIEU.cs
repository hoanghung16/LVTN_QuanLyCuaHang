using System;
using System.Collections.Generic;

namespace LVTN_HoangHung.Models;

public partial class THUONG_HIEU
{
    public int ma_thuong_hieu
    {
        get; set;
    }

    public string ten_thuong_hieu { get; set; } = null!;

    public string? mo_ta
    {
        get; set;
    }

    public string trang_thai { get; set; } = null!;

    public virtual ICollection<SAN_PHAM> SAN_PHAMs { get; set; } = new List<SAN_PHAM>();
}
