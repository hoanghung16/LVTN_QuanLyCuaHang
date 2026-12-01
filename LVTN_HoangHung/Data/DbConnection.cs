using Microsoft.EntityFrameworkCore;
using LVTN_HoangHung.Services;

namespace LVTN_HoangHung.Data;
// Tạo DbContext theo cấu hình kết nối của ứng dụng.
public static class DbConnection
{
    private static string? activeConnectionString;

    // Pin the verified database for this session: cached drafts must never switch databases.
    public static void UseForSession(string connectionString)
    {
        _ = new Microsoft.Data.SqlClient.SqlConnectionStringBuilder(connectionString);
        activeConnectionString = connectionString;
    }

    public static AppDbContext CreateContext()
    {
        var connectionString = activeConnectionString ?? DatabaseSettingsStore.Instance.GetConfiguredOptions().ToConnectionString();
        var options = new DbContextOptionsBuilder<AppDbContext>().UseSqlServer(connectionString).Options;
        return new AppDbContext(options);
    }
}
