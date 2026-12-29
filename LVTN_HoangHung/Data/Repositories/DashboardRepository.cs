using LVTN_HoangHung.Items;
using LVTN_HoangHung.Models;
using Microsoft.EntityFrameworkCore;

namespace LVTN_HoangHung.Data.Repositories;

public interface IDashboardRepository
{
    Task<DashboardSnapshot> TaiDuLieuAsync(DateTime day, int lowStockThreshold, CancellationToken cancellationToken = default);
}

public sealed class DashboardRepository : IDashboardRepository
{
    internal static IQueryable<HOA_DON> LayHoaDonDaXacNhan(AppDbContext db, DateTime start, DateTime end) => db.HOA_DONs.AsNoTracking()
        .Where(x => x.trang_thai == "DA_XAC_NHAN" && (x.ngay_xac_nhan ?? x.ngay_lap) >= start && (x.ngay_xac_nhan ?? x.ngay_lap) < end);

    internal static IQueryable<DashboardStockItem> LaySanPhamHienTai(AppDbContext db) => db.SAN_PHAMs.AsNoTracking()
        .Select(p => new DashboardStockItem { ProductId = p.ma_sp, Name = p.ten_sp, Brand = p.thuong_hieuNavigation.ten_thuong_hieu, IsActive = p.trang_thai == "DANG_KINH_DOANH",
            Stock = p.BIEN_THE_SAN_PHAMs.Sum(v => (long?)v.so_luong_ton) ?? 0L });

    internal static IQueryable<DashboardRevenueDay> TruyVanDoanhThu(AppDbContext db, DateTime start, DateTime end) =>
        LayHoaDonDaXacNhan(db, start, end).GroupBy(x => (x.ngay_xac_nhan ?? x.ngay_lap).Date)
            .Select(g => new DashboardRevenueDay(g.Key, g.Sum(x => x.tong_tien - x.tien_giam)));
    internal static IQueryable<DashboardStockItem> TruyVanTonKhoThap(AppDbContext db, int threshold) =>
        LaySanPhamHienTai(db).Where(x => x.IsActive && x.Stock <= threshold);

    public async Task<DashboardSnapshot> TaiDuLieuAsync(DateTime day, int lowStockThreshold, CancellationToken cancellationToken = default)
    {
        day = day.Date;
        var end = day.AddDays(1); var start = day.AddDays(-6);
        var today = DateOnly.FromDateTime(DateTime.Today);
        await using var db = DbConnection.TaoNguCanhDuLieu();
        db.Database.SetCommandTimeout(15);
        var revenue = await TruyVanDoanhThu(db, start, end).ToListAsync(cancellationToken);
        var paidCount = await LayHoaDonDaXacNhan(db, day, end).CountAsync(cancellationToken);
        var products = LaySanPhamHienTai(db);
        var productCount = await products.CountAsync(cancellationToken);
        var totalStock = await db.BIEN_THE_SAN_PHAMs.AsNoTracking().SumAsync(x => (long?)x.so_luong_ton, cancellationToken) ?? 0;
        var low = TruyVanTonKhoThap(db, lowStockThreshold);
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
        var recent = await db.HOA_DONs.AsNoTracking().Where(x => (x.ngay_xac_nhan ?? x.ngay_lap) < end)
            .OrderByDescending(x => (x.ngay_xac_nhan ?? x.ngay_lap)).ThenByDescending(x => x.ma_hd).Take(8)
            .Select(x => new DashboardInvoiceItem(x.ma_hd, x.ngay_lap, x.ma_khNavigation == null ? "Chưa có thông tin khách hàng" : x.ma_khNavigation.ten_kh,
                x.tong_tien - x.tien_giam, x.trang_thai, x.trang_thai == "DA_XAC_NHAN" &&
                    x.Payments.Where(p => p.trang_thai == PaymentItem.Success).Sum(p => p.so_tien) == x.tong_tien - x.tien_giam)
                { PendingPartner = x.Payments.Any(p => p.phuong_thuc == SalePayment.Finance && p.trang_thai == PaymentItem.Waiting) }).ToListAsync(cancellationToken);
        return new DashboardSnapshot
        {
            Day = day, RevenueDays = revenue, CompletedInvoices = paidCount, ProductCount = productCount, TotalStock = totalStock,
            StockItemCount = stockItemCount, LowStockCount = lowCount, OutOfStockCount = outCount, LowStock = lowRows,
            PendingPurchases = pendingPurchases, DraftSales = draftSales, OpenWarranties = open,
            WarrantiesDueToday = due, OverdueWarranties = overdue, RecentInvoices = recent
        };
    }
}
