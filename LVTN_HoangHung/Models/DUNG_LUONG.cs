using System;
using System.Collections.Generic;

namespace LVTN_HoangHung.Models;

public partial class DUNG_LUONG
{
    public int ma_dung_luong
    {
        get; set;
    }

    public string ten_dung_luong { get; set; } = null!;

    public virtual ICollection<BIEN_THE_SAN_PHAM> BIEN_THE_SAN_PHAMs { get; set; } = new List<BIEN_THE_SAN_PHAM>();
}
