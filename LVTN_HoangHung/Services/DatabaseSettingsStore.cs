using LVTN_HoangHung.Configuration;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Configuration;

namespace LVTN_HoangHung.Services;

public sealed class DatabaseSettingsStore
{
    public static DatabaseSettingsStore Instance { get; } = new();
    private readonly string folder;
    private readonly SemaphoreSlim saveLock = new(1, 1);
    private sealed record SavedConnection(DatabaseConnectionOptions Options, string ProtectedPassword);
    public DatabaseConnectionOptions Current { get; private set; } = new();
    public string LoadError { get; private set; } = "";

    public DatabaseSettingsStore(string? storageFolder = null, string? fallbackConnectionString = null)
    {
        folder = storageFolder ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "HungShop");
        try
        {
            fallbackConnectionString ??= new ConfigurationBuilder().SetBasePath(AppContext.BaseDirectory)
                .AddJsonFile("appsettings.json", optional: true).Build().GetConnectionString("DefaultConnection");
            Current = DatabaseConnectionOptions.FromConnectionString(fallbackConnectionString ?? "");
        }
        catch (Exception) { LoadError = "Không đọc được cấu hình kết nối ban đầu. Hãy mở Cấu hình CSDL và lưu lại."; }

        var file = Path.Combine(folder, "database.json");
        if (!File.Exists(file)) return;
        try
        {
            var saved = JsonSerializer.Deserialize<SavedConnection>(File.ReadAllText(file)) ?? throw new InvalidDataException();
            var password = saved.Options.UseWindowsAuthentication ? "" : Encoding.UTF8.GetString(ProtectedData.Unprotect(
                Convert.FromBase64String(saved.ProtectedPassword), null, DataProtectionScope.CurrentUser));
            Current = (saved.Options with { Password = password }).Normalize();
            LoadError = "";
        }
        catch (Exception)
        {
            // Never silently fall back to another database when a saved override is damaged.
            LoadError = "Không đọc hoặc giải mã được kết nối đã lưu trên máy này. Hãy nhập lại cấu hình CSDL.";
        }
    }

    public DatabaseConnectionOptions GetConfiguredOptions()
    {
        if (LoadError.Length > 0) throw new InvalidOperationException(LoadError);
        return Current.Normalize();
    }

    public async Task SaveAsync(DatabaseConnectionOptions options)
    {
        options = options.Normalize();
        var password = options.UseWindowsAuthentication ? "" : Convert.ToBase64String(ProtectedData.Protect(
            Encoding.UTF8.GetBytes(options.Password), null, DataProtectionScope.CurrentUser));
        var saved = new SavedConnection(options, password);
        await saveLock.WaitAsync();
        var temporary = Path.Combine(folder, $"database-{Guid.NewGuid():N}.tmp");
        try
        {
            Directory.CreateDirectory(folder);
            await File.WriteAllTextAsync(temporary, JsonSerializer.Serialize(saved, new JsonSerializerOptions { WriteIndented = true }));
            File.Move(temporary, Path.Combine(folder, "database.json"), overwrite: true);
            Current = options;
            LoadError = "";
        }
        finally
        {
            try { if (File.Exists(temporary)) File.Delete(temporary); }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
            saveLock.Release();
        }
    }
}
