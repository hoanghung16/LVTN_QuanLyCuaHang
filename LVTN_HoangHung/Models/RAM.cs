using System;
using System.Collections.Generic;

namespace LVTN_HoangHung.Models;

public partial class RAM
{
    public int ma_ram
    {
        get; set;
    }

    public string dung_luong_ram { get; set; } = null!;

    public virtual ICollection<BIEN_THE_SAN_PHAM> BIEN_THE_SAN_PHAMs { get; set; } = new List<BIEN_THE_SAN_PHAM>();
}
