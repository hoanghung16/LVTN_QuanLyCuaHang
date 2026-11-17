using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace LVTN_HoangHung.Data;
// Tạo DbContext theo cấu hình kết nối của ứng dụng.
public static class DbConnection
{
    public static AppDbContext CreateContext()
    {
        var configuration = new ConfigurationBuilder().SetBasePath(AppContext.BaseDirectory)
            .AddJsonFile("appsettings.json", optional: false, reloadOnChange: false)
            .Build();
        var connectionString = configuration.GetConnectionString("DefaultConnection");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException("Không tìm thấy ConnectionStrings:DefaultConnection trong appsettings.json.");
        }

        var options = new DbContextOptionsBuilder<AppDbContext>().UseSqlServer(connectionString).Options;
        return new AppDbContext(options);
    }
}
