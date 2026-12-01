using System.Data;
using LVTN_HoangHung.Models;
using LVTN_HoangHung.Validation;
using Microsoft.EntityFrameworkCore;

namespace LVTN_HoangHung.Data;

// Older accessories may have been saved without any inventory identity.
// Repair only those products; never replace an existing configuration or stock.
internal static class AccessoryStockItems
{
    internal static IQueryable<SAN_PHAM> MissingItems(AppDbContext db) => db.SAN_PHAMs
        .Include(p => p.ma_danh_mucNavigation)
        .Where(p => !p.BIEN_THE_SAN_PHAMs.Any());

    internal static BIEN_THE_SAN_PHAM Create(int productId, string status) => new()
    {
        ma_sp = productId,
        ma_ram = null,
        ma_dung_luong = null,
        ma_mau = null,
        gia_ban = 0,
        so_luong_ton = 0,
        trang_thai = status
    };

    internal static async Task EnsureAsync(AppDbContext db)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var products = await MissingItems(db).ToListAsync();
        var accessories = products.Where(p => ProductConfiguration.IsAccessory(p.ma_danh_mucNavigation.ten_danh_muc)).ToList();
        if (accessories.Count > 0)
        {
            var optionalColumns = await db.Database.SqlQueryRaw<int>("""
                SELECT COUNT(*) AS [Value] FROM sys.columns
                WHERE object_id = OBJECT_ID(N'dbo.BIEN_THE_SAN_PHAM')
                  AND name IN (N'ma_ram', N'ma_dung_luong', N'ma_mau') AND is_nullable = 1
                """).SingleAsync();
            if (optionalColumns != 3)
            {
                var connection = db.Database.GetDbConnection();
                throw new InvalidOperationException(
                    $"CSDL '{connection.Database}' trên máy chủ '{connection.DataSource}' hiện chỉ có {optionalColumns}/3 cột cấu hình cho phép để trống. " +
                    "Hãy chạy toàn bộ file 04_Optional_Accessory_Configuration.sql trên đúng máy chủ này; kết quả phải có 3 dòng AllowsNull = 1, sau đó bấm Tải lại.");
            }
        }
        foreach (var product in accessories)
            product.BIEN_THE_SAN_PHAMs.Add(Create(product.ma_sp, product.trang_thai));
        if (db.ChangeTracker.HasChanges())
            await db.SaveChangesAsync();
        await transaction.CommitAsync();
    }
}
