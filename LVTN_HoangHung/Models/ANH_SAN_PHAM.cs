using System;
using System.Collections.Generic;

namespace LVTN_HoangHung.Models;

public partial class ANH_SAN_PHAM
{
    public int ma_anh
    {
        get; set;
    }

    public int ma_sp
    {
        get; set;
    }

    public string duong_dan_anh { get; set; } = null!;

    public string? mo_ta
    {
        get; set;
    }

    public bool la_anh_dai_dien
    {
        get; set;
    }

    public virtual SAN_PHAM ma_spNavigation { get; set; } = null!;
}
