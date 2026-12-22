using System.Data.Common;
using LVTN_HoangHung.Items;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace LVTN_HoangHung.Data;

internal static class SaleWarrantyStorage
{
    internal static async Task EnsureAsync(AppDbContext db)
    {
        // Serialize schema upgrades across store terminals inside the sale transaction.
        await db.Database.ExecuteSqlRawAsync("""
            IF COL_LENGTH(N'dbo.CT_HOA_DON', N'so_thang_bao_hanh') IS NOT NULL
                AND COL_LENGTH(N'dbo.THIET_BI', N'ngay_bat_dau_bao_hanh') IS NOT NULL
                AND COL_LENGTH(N'dbo.THIET_BI', N'ngay_ket_thuc_bao_hanh') IS NOT NULL RETURN;
            DECLARE @lockResult int;
            EXEC @lockResult = sys.sp_getapplock @Resource=N'HungShop.WarrantySchema',
                @LockMode=N'Exclusive', @LockOwner=N'Transaction', @LockTimeout=10000;
            IF @lockResult < 0 THROW 51000, N'Không thể cập nhật cấu trúc bảo hành. Hãy thử lại.', 1;
            IF COL_LENGTH(N'dbo.CT_HOA_DON', N'so_thang_bao_hanh') IS NULL
                ALTER TABLE dbo.CT_HOA_DON ADD so_thang_bao_hanh int NULL
                    CONSTRAINT CK_CT_HOA_DON_BaoHanh CHECK (so_thang_bao_hanh IN (0,3,6,12,24));
            IF COL_LENGTH(N'dbo.THIET_BI', N'ngay_bat_dau_bao_hanh') IS NULL
                ALTER TABLE dbo.THIET_BI ADD ngay_bat_dau_bao_hanh date NULL;
            IF COL_LENGTH(N'dbo.THIET_BI', N'ngay_ket_thuc_bao_hanh') IS NULL
                ALTER TABLE dbo.THIET_BI ADD ngay_ket_thuc_bao_hanh date NULL;
            """);
    }

    private static DbCommand Command(AppDbContext db, string sql)
    {
        var command = db.Database.GetDbConnection().CreateCommand();
        command.Transaction = db.Database.CurrentTransaction?.GetDbTransaction();
        command.CommandText = sql;
        return command;
    }

    internal static async Task ReadAsync(AppDbContext db, IEnumerable<SaleInvoiceItem> invoices)
    {
        var lookup = invoices.ToDictionary(x => x.Id);
        if (lookup.Count == 0) return;
        await db.Database.OpenConnectionAsync();
        try
        {
            await using var command = Command(db, "SELECT CASE WHEN COL_LENGTH(N'dbo.CT_HOA_DON', N'so_thang_bao_hanh') IS NULL THEN 0 ELSE 1 END");
            if (Convert.ToInt32(await command.ExecuteScalarAsync()) == 0) return;
            command.CommandText = "SELECT ma_hd, ma_bien_the, so_thang_bao_hanh FROM dbo.CT_HOA_DON";
            if (lookup.Count == 1)
            {
                command.CommandText += " WHERE ma_hd=@invoiceId";
                var parameter = command.CreateParameter();
                parameter.ParameterName = "@invoiceId";
                parameter.Value = lookup.Keys.Single();
                command.Parameters.Add(parameter);
            }
            await using var reader = await command.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                if (!lookup.TryGetValue(reader.GetInt32(0), out var invoice)) continue;
                var line = invoice.Lines.SingleOrDefault(x => x.VariantId == reader.GetInt32(1));
                if (line != null) line.WarrantyMonths = reader.IsDBNull(2) ? null : reader.GetInt32(2);
            }
        }
        finally { await db.Database.CloseConnectionAsync(); }
    }

    internal static async Task WriteAsync(AppDbContext db, int invoiceId, IEnumerable<SaleLineItem> lines, bool confirmed, DateTime saleDate)
    {
        foreach (var line in lines)
        {
            await db.Database.ExecuteSqlInterpolatedAsync($"UPDATE dbo.CT_HOA_DON SET so_thang_bao_hanh={line.WarrantyMonths} WHERE ma_hd={invoiceId} AND ma_bien_the={line.VariantId}");
            DateTime? start = confirmed && line.WarrantyMonths > 0 ? saleDate.Date : null;
            DateTime? end = start?.AddMonths(line.WarrantyMonths!.Value);
            await db.Database.ExecuteSqlInterpolatedAsync($"""
                UPDATE t SET ngay_bat_dau_bao_hanh={start}, ngay_ket_thuc_bao_hanh={end}
                FROM dbo.THIET_BI t JOIN dbo.CT_HOA_DON c ON c.ma_ct_hd=t.ma_ct_hd
                WHERE c.ma_hd={invoiceId} AND c.ma_bien_the={line.VariantId}
                """);
        }
    }
}
