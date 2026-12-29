using System;
using System.Collections.Generic;

namespace LVTN_HoangHung.Models;

public partial class THIET_BI
{
    public string ma_seri { get; set; } = null!;

    public int ma_bien_the
    {
        get; set;
    }

    public int? ma_ct_hd
    {
        get; set;
    }

    public string trang_thai { get; set; } = null!;

    public int? ma_ct_pn { get; set; }
    public virtual CT_PHIEU_NHAP? ma_ct_pnNavigation { get; set; }
    public DateOnly? ngay_bat_dau_bao_hanh { get; set; }
    public DateOnly? ngay_ket_thuc_bao_hanh { get; set; }

    public virtual ICollection<PHIEU_BAO_HANH> PHIEU_BAO_HANHs { get; set; } = new List<PHIEU_BAO_HANH>();

    public virtual BIEN_THE_SAN_PHAM ma_bien_theNavigation { get; set; } = null!;

    public virtual CT_HOA_DON? ma_ct_hdNavigation
    {
        get; set;
    }
}
