using System;
using System.Collections.Generic;

namespace LVTN_HoangHung.Models;

public partial class CT_KHUYEN_MAI
{
    public int ma_ct_km
    {
        get; set;
    }

    public int ma_km
    {
        get; set;
    }

    public int ma_sp
    {
        get; set;
    }

    public virtual KHUYEN_MAI ma_kmNavigation { get; set; } = null!;

    public virtual SAN_PHAM ma_spNavigation { get; set; } = null!;
}
