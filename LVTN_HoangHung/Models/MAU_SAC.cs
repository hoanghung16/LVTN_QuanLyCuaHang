using System;
using System.Collections.Generic;

namespace LVTN_HoangHung.Models;

public partial class MAU_SAC
{
    public int ma_mau
    {
        get; set;
    }

    public string ten_mau { get; set; } = null!;

    public virtual ICollection<BIEN_THE_SAN_PHAM> BIEN_THE_SAN_PHAMs { get; set; } = new List<BIEN_THE_SAN_PHAM>();
}
