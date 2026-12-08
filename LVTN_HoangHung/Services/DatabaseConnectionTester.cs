using LVTN_HoangHung.Configuration;
using LVTN_HoangHung.Models;
using Microsoft.Data.SqlClient;

namespace LVTN_HoangHung.Services;

public sealed record DatabaseConnectionResult(bool Success, string Message);

public interface IDatabaseConnectionTester
{
    Task<DatabaseConnectionResult> TestAsync(DatabaseConnectionOptions options, CancellationToken cancellationToken = default);
}

public sealed class DatabaseConnectionTester : IDatabaseConnectionTester
{
    public async Task<DatabaseConnectionResult> TestAsync(DatabaseConnectionOptions options, CancellationToken cancellationToken = default)
    {
        try
        {
            await using var connection = new SqlConnection(options.ToConnectionString());
            await connection.OpenAsync(cancellationToken);
            using var command = connection.CreateCommand();
            command.CommandTimeout = 5;
            command.CommandText = """
                SELECT COUNT(*) FROM sys.tables
                WHERE schema_id = SCHEMA_ID(N'dbo') AND name IN
                (N'DANH_MUC',N'THUONG_HIEU',N'SAN_PHAM',N'BIEN_THE_SAN_PHAM',N'MAU_SAC',N'DUNG_LUONG',N'RAM',
                 N'ANH_SAN_PHAM',N'NHA_CUNG_CAP',N'PHIEU_NHAP',N'CT_PHIEU_NHAP',N'KHACH_HANG',N'HOA_DON',
                 N'CT_HOA_DON',N'KHUYEN_MAI',N'CT_KHUYEN_MAI',N'THIET_BI',N'PHIEU_BAO_HANH')
                """;
            var count = Convert.ToInt32(await command.ExecuteScalarAsync(cancellationToken));
            return count == 18
                ? new(true, "Kết nối thành công.")
                : new(false, $"Đã kết nối nhưng CSDL chỉ có {count}/18 bảng cần thiết. Kiểm tra lại tên CSDL và quyền truy cập.");
        }
        catch (OperationCanceledException) { throw; }
        catch (SqlException ex)
        {
            var message = ex.Number switch
            {
                18456 => "Đăng nhập SQL Server thất bại. Kiểm tra tài khoản, mật khẩu hoặc quyền Windows.",
                4060 => "Không mở được CSDL đã chọn. Kiểm tra tên CSDL và quyền truy cập.",
                _ => "Không kết nối được SQL Server. Kiểm tra máy chủ, mạng, dịch vụ SQL Server và chứng chỉ kết nối."
            };
            return new(false, message);
        }
        catch (InvalidOperationException ex) { return new(false, ex.Message); }
        catch (Exception) { return new(false, "Không kiểm tra được kết nối. Hãy kiểm tra lại cấu hình CSDL."); }
    }
}
