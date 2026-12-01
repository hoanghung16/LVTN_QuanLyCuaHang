using LVTN_HoangHung.Items;
using LVTN_HoangHung.Models;
using Microsoft.EntityFrameworkCore;

namespace LVTN_HoangHung.Data.Repositories;

public interface IDashboardRepository
{
    Task<DashboardSnapshot> LoadAsync(DateTime day, int lowStockThreshold, CancellationToken cancellationToken = default);
}

public sealed class DashboardRepository : IDashboardRepository
{
    internal static IQueryable<HOA_DON> PaidInvoices(AppDbContext db, DateTime start, DateTime end) => db.HOA_DONs.AsNoTracking()
        .Where(x => x.da_thanh_toan && x.trang_thai == "DA_XAC_NHAN" && x.ngay_lap >= start && x.ngay_lap < end);

    internal static IQueryable<DashboardStockItem> CurrentProducts(AppDbContext db) => db.SAN_PHAMs.AsNoTracking()
        .Select(p => new DashboardStockItem { ProductId = p.ma_sp, Name = p.ten_sp, Brand = p.thuong_hieuNavigation.ten_thuong_hieu, IsActive = p.trang_thai == "DANG_KINH_DOANH",
            Stock = p.BIEN_THE_SAN_PHAMs.Sum(v => (long?)v.so_luong_ton) ?? 0L });

    internal static IQueryable<DashboardRevenueDay> RevenueQuery(AppDbContext db, DateTime start, DateTime end) =>
        PaidInvoices(db, start, end).GroupBy(x => x.ngay_lap.Date)
            .Select(g => new DashboardRevenueDay(g.Key, g.Sum(x => x.tong_thanh_toan)));
    internal static IQueryable<DashboardStockItem> LowStockQuery(AppDbContext db, int threshold) =>
        CurrentProducts(db).Where(x => x.IsActive && x.Stock <= threshold);

    public async Task<DashboardSnapshot> LoadAsync(DateTime day, int lowStockThreshold, CancellationToken cancellationToken = default)
    {
        day = day.Date;
        var end = day.AddDays(1); var start = day.AddDays(-6);
        var today = DateOnly.FromDateTime(DateTime.Today);
        await using var db = DbConnection.CreateContext();
        db.Database.SetCommandTimeout(15);
        var revenue = await RevenueQuery(db, start, end).ToListAsync(cancellationToken);
        var paidCount = await PaidInvoices(db, day, end).CountAsync(cancellationToken);
        var products = CurrentProducts(db);
        var productCount = await products.CountAsync(cancellationToken);
        var totalStock = await db.BIEN_THE_SAN_PHAMs.AsNoTracking().SumAsync(x => (long?)x.so_luong_ton, cancellationToken) ?? 0;
        var low = LowStockQuery(db, lowStockThreshold);
        var lowCount = await low.CountAsync(cancellationToken);
        var outCount = await products.CountAsync(x => x.IsActive && x.Stock == 0, cancellationToken);
        var lowRows = await low.OrderBy(x => x.Stock).ThenBy(x => x.Name).Take(5).ToListAsync(cancellationToken);
        var stockItemCount = await db.BIEN_THE_SAN_PHAMs.AsNoTracking().CountAsync(cancellationToken);
        var pendingPurchases = await db.PHIEU_NHAPs.AsNoTracking().CountAsync(x => x.trang_thai == "NHAP", cancellationToken);
        var draftSales = await db.HOA_DONs.AsNoTracking().CountAsync(x => x.trang_thai == "NHAP", cancellationToken);
        var warranties = db.PHIEU_BAO_HANHs.AsNoTracking().Where(x => x.ngay_tra == null &&
            x.trang_thai != "DA_TRA" && x.trang_thai != "DA_HUY" && x.trang_thai != "HUY");
        var open = await warranties.CountAsync(cancellationToken);
        var due = await warranties.CountAsync(x => x.ngay_hen_tra == today, cancellationToken);
        var overdue = await warranties.CountAsync(x => x.ngay_hen_tra < today, cancellationToken);
        var recent = await db.HOA_DONs.AsNoTracking().Where(x => x.ngay_lap < end)
            .OrderByDescending(x => x.ngay_lap).ThenByDescending(x => x.ma_hd).Take(8)
            .Select(x => new DashboardInvoiceItem(x.ma_hd, x.ngay_lap, x.ma_khNavigation == null ? "Khách lẻ" : x.ma_khNavigation.ten_kh,
                x.tong_thanh_toan, x.trang_thai, x.da_thanh_toan)).ToListAsync(cancellationToken);
        return new DashboardSnapshot
        {
            Day = day, RevenueDays = revenue, CompletedInvoices = paidCount, ProductCount = productCount, TotalStock = totalStock,
            StockItemCount = stockItemCount, LowStockCount = lowCount, OutOfStockCount = outCount, LowStock = lowRows,
            PendingPurchases = pendingPurchases, DraftSales = draftSales, OpenWarranties = open,
            WarrantiesDueToday = due, OverdueWarranties = overdue, RecentInvoices = recent
        };
    }
}
