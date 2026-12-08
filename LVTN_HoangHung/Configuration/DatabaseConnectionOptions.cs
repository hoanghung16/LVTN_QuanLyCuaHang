using System.Text.Json.Serialization;
using Microsoft.Data.SqlClient;

namespace LVTN_HoangHung.Configuration;

public sealed record DatabaseConnectionOptions
{
    public override string ToString() => $"{Server} / {Database} ({(UseWindowsAuthentication ? "Windows" : "SQL Server")})";
    public string Server { get; init; } = ".";
    public string Database { get; init; } = "QuanLyCuaHangDienThoai";
    public bool UseWindowsAuthentication { get; init; } = true;
    public string UserName { get; init; } = "";
    [JsonIgnore] public string Password { get; init; } = "";
    public bool Encrypt { get; init; } = true;
    public bool TrustServerCertificate { get; init; } = true;

    public DatabaseConnectionOptions Normalize()
    {
        var value = this with { Server = (Server ?? "").Trim(), Database = (Database ?? "").Trim(), UserName = (UserName ?? "").Trim(), Password = Password ?? "" };
        if (value.Server.Length is < 1 or > 256 || value.Database.Length is < 1 or > 128)
            throw new InvalidOperationException("Nhập máy chủ (tối đa 256 ký tự) và tên CSDL (tối đa 128 ký tự).");
        if (!value.UseWindowsAuthentication && (value.UserName.Length is < 1 or > 128 || value.Password.Length == 0))
            throw new InvalidOperationException("Nhập tài khoản và mật khẩu SQL Server.");
        return value.UseWindowsAuthentication ? value with { UserName = "", Password = "" } : value;
    }

    public string ToConnectionString()
    {
        var value = Normalize();
        var builder = new SqlConnectionStringBuilder
        {
            DataSource = value.Server, InitialCatalog = value.Database, IntegratedSecurity = value.UseWindowsAuthentication,
            Encrypt = value.Encrypt, TrustServerCertificate = value.TrustServerCertificate,
            ConnectTimeout = 5, PersistSecurityInfo = false, MultipleActiveResultSets = true, ApplicationName = "HungShop"
        };
        if (!value.UseWindowsAuthentication) { builder.UserID = value.UserName; builder.Password = value.Password; }
        return builder.ConnectionString;
    }

    public static DatabaseConnectionOptions FromConnectionString(string connectionString)
    {
        if (string.IsNullOrWhiteSpace(connectionString)) throw new InvalidOperationException("Chưa có cấu hình kết nối CSDL.");
        var builder = new SqlConnectionStringBuilder(connectionString);
        return new DatabaseConnectionOptions
        {
            Server = builder.DataSource, Database = builder.InitialCatalog,
            UseWindowsAuthentication = builder.IntegratedSecurity, UserName = builder.UserID, Password = builder.Password,
            Encrypt = builder.Encrypt.ToString() is not ("False" or "Optional"), TrustServerCertificate = builder.TrustServerCertificate
        };
    }
}
