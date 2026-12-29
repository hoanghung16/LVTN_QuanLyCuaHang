using Microsoft.EntityFrameworkCore;
using LVTN_HoangHung.Services;

namespace LVTN_HoangHung.Data;
// Tạo DbContext theo cấu hình kết nối của ứng dụng.
public static class DbConnection
{
    private static string? activeConnectionString;

    // Pin the verified database for this session: cached drafts must never switch databases.
    public static void DatKetNoiChoPhien(string connectionString)
    {
        _ = new Microsoft.Data.SqlClient.SqlConnectionStringBuilder(connectionString);
        activeConnectionString = connectionString;
    }

    public static Task<DateTime> LayGioMayChuAsync(AppDbContext db) =>
        db.Database.SqlQueryRaw<DateTime>("SELECT CONVERT(datetime2(0), SYSDATETIME()) AS [Value]").SingleAsync();

    // Khóa theo cùng thứ tự trước khi đọc chi tiết phiếu, tránh hai quầy cùng
    // giữ khóa đọc rồi cùng chờ nâng lên khóa ghi trên một biến thể.
    internal static async Task KhoaBienTheAsync(AppDbContext db, IEnumerable<int> ids)
    {
        foreach (var id in ids.Distinct().Order())
            await db.Database.ExecuteSqlInterpolatedAsync(
                $"SELECT ma_bien_the FROM dbo.BIEN_THE_SAN_PHAM WITH (UPDLOCK, HOLDLOCK) WHERE ma_bien_the={id}");
    }

    public static AppDbContext TaoNguCanhDuLieu()
    {
        var connectionString = activeConnectionString ?? DatabaseSettingsStore.Instance.LayCauHinhKetNoi().TaoChuoiKetNoi();
        var options = new DbContextOptionsBuilder<AppDbContext>().UseSqlServer(connectionString).Options;
        return new AppDbContext(options);
    }
}
