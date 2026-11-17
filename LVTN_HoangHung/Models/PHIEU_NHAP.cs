using System;
using System.Collections.Generic;

namespace LVTN_HoangHung.Models;

public partial class PHIEU_NHAP
{
    public int ma_phieu_nhap
    {
        get; set;
    }

    public int ma_ncc
    {
        get; set;
    }

    public DateOnly ngay_nhap
    {
        get; set;
    }

    public decimal tong_tien
    {
        get; set;
    }

    public bool da_thanh_toan
    {
        get; set;
    }

    public string trang_thai { get; set; } = null!;

    public string? ghi_chu
    {
        get; set;
    }

    public virtual ICollection<CT_PHIEU_NHAP> CT_PHIEU_NHAPs { get; set; } = new List<CT_PHIEU_NHAP>();

    public virtual NHA_CUNG_CAP ma_nccNavigation { get; set; } = null!;
}
