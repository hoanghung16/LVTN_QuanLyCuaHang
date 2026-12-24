using LVTN_HoangHung.Items;
using Microsoft.EntityFrameworkCore;

namespace LVTN_HoangHung.Data.Repositories;

public interface IReportRepository
{
    Task<ReportCatalog> LoadCatalogAsync(CancellationToken token = default);
    Task<ReportSnapshot> LoadAsync(ReportFilter filter, CancellationToken token = default);
}
public sealed class ReportRepository : IReportRepository
{
    public async Task<ReportCatalog> LoadCatalogAsync(CancellationToken token = default)
    {
        await using var db = DbConnection.CreateContext();
        db.Database.SetCommandTimeout(20);
        return new ReportCatalog
        {
            Brands = await db.THUONG_HIEUs.AsNoTracking().OrderBy(x => x.ten_thuong_hieu).Select(x => new ReportOption(x.ma_thuong_hieu, x.ten_thuong_hieu, 0, 0)).ToListAsync(token),
            Categories = await db.DANH_MUCs.AsNoTracking().OrderBy(x => x.ten_danh_muc).Select(x => new ReportOption(x.ma_danh_muc, x.ten_danh_muc, 0, 0)).ToListAsync(token),
            Products = await db.SAN_PHAMs.AsNoTracking().OrderBy(x => x.ten_sp).Select(x => new ReportOption(x.ma_sp, x.ten_sp, x.thuong_hieu, x.ma_danh_muc)).ToListAsync(token)
        };
    }
    public async Task<ReportSnapshot> LoadAsync(ReportFilter filter, CancellationToken token = default)
    {
        filter.Validate();
        var start = filter.From.Date; var end = filter.To.Date.AddDays(1);
        var fromDate = DateOnly.FromDateTime(start); var toDate = DateOnly.FromDateTime(filter.To);
        await using var db = DbConnection.CreateContext();
        db.Database.SetCommandTimeout(20);
        var variants = db.BIEN_THE_SAN_PHAMs.AsNoTracking().Where(v =>
            (filter.BrandId == 0 || v.ma_spNavigation.thuong_hieu == filter.BrandId) &&
            (filter.CategoryId == 0 || v.ma_spNavigation.ma_danh_muc == filter.CategoryId) &&
            (filter.ProductId == 0 || v.ma_sp == filter.ProductId));
        var ids = variants.Select(v => v.ma_bien_the);
        var sales = await db.CT_HOA_DONs.AsNoTracking().Where(x => ids.Contains(x.ma_bien_the) &&
            x.ma_hdNavigation.da_thanh_toan && x.ma_hdNavigation.trang_thai == "DA_XAC_NHAN" &&
            x.ma_hdNavigation.ngay_lap >= start && x.ma_hdNavigation.ngay_lap < end)
            .Select(x => new ReportSaleLine(x.ma_hd, x.ma_hdNavigation.ngay_lap, x.ma_bien_the,
                x.ma_bien_theNavigation.ma_spNavigation.thuong_hieuNavigation.ten_thuong_hieu,
                (long)x.so_luong, x.don_gia_ban * x.so_luong, x.giam_gia)).ToListAsync(token);
        var purchases = await db.CT_PHIEU_NHAPs.AsNoTracking().Where(x => ids.Contains(x.ma_bt) &&
            x.ma_phieu_nhapNavigation.trang_thai == "DA_XAC_NHAN" && x.ma_phieu_nhapNavigation.ngay_nhap >= fromDate && x.ma_phieu_nhapNavigation.ngay_nhap <= toDate)
            .Select(x => new { x.ma_phieu_nhap, x.ma_phieu_nhapNavigation.ngay_nhap, x.ma_bt, x.so_luong, Amount = x.don_gia_nhap * x.so_luong }).ToListAsync(token);
        var stock = await variants.OrderBy(x => x.ma_spNavigation.ten_sp).ThenBy(x => x.ma_bien_the).Select(x => new
        {
            x.ma_bien_the, x.ma_sp, x.ma_spNavigation.ten_sp, x.so_luong_ton,
            ProductActive = x.ma_spNavigation.trang_thai == "DANG_KINH_DOANH",
            Ram = x.ma_ramNavigation == null ? "" : x.ma_ramNavigation.dung_luong_ram,
            Storage = x.ma_dung_luongNavigation == null ? "" : x.ma_dung_luongNavigation.ten_dung_luong,
            Color = x.ma_mauNavigation == null ? "" : x.ma_mauNavigation.ten_mau
        }).ToListAsync(token);
        var warranties = await db.PHIEU_BAO_HANHs.AsNoTracking().Where(x => ids.Contains(x.ma_seriNavigation.ma_bien_the) && x.ngay_tiep_nhan >= fromDate && x.ngay_tiep_nhan <= toDate)
            .Select(x => new { x.ma_phieu_bh, x.ngay_tiep_nhan, x.ma_seri, x.ma_seriNavigation.ma_bien_theNavigation.ma_spNavigation.ten_sp, x.trang_thai }).ToListAsync(token);
        return new ReportSnapshot
        {
            Filter = filter, Sales = sales,
            Purchases = purchases.Select(x => new ReportPurchaseLine(x.ma_phieu_nhap, x.ngay_nhap.ToDateTime(TimeOnly.MinValue), x.ma_bt, x.so_luong, x.Amount)).ToList(),
            Stock = stock.Select(x => new ReportStock(x.ma_bien_the, x.ten_sp,
                string.Join(" / ", new[] { x.Ram, x.Storage, x.Color }.Where(s => !string.IsNullOrWhiteSpace(s))),
                x.so_luong_ton, x.ma_sp, x.ProductActive)).ToList(),
            Warranties = warranties.Select(x => new ReportWarranty(x.ma_phieu_bh, x.ngay_tiep_nhan.ToDateTime(TimeOnly.MinValue), x.ma_seri, x.ten_sp, x.trang_thai)).ToList()
        };
    }
}
