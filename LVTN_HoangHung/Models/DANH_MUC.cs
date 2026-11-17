using System;
using System.Collections.Generic;

namespace LVTN_HoangHung.Models;

public partial class DANH_MUC
{
    public int ma_danh_muc
    {
        get; set;
    }

    public string ten_danh_muc { get; set; } = null!;

    public string? mo_ta
    {
        get; set;
    }

    public string trang_thai { get; set; } = null!;

    public virtual ICollection<SAN_PHAM> SAN_PHAMs { get; set; } = new List<SAN_PHAM>();
}
