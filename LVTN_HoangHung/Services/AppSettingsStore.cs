using LVTN_HoangHung.Configuration;
using System.IO;
using System.Text.Json;
using System.Windows.Media.Imaging;
using CommunityToolkit.Mvvm.ComponentModel;
using LVTN_HoangHung.Items;

namespace LVTN_HoangHung.Services;

public sealed class AppSettingsStore : ObservableObject
{
    public static AppSettingsStore Instance { get; } = new();
    private readonly string folder;
    private readonly ImageStorage images;
    private readonly SemaphoreSlim saveLock = new(1, 1);
    private StoreSettings current = new();
    public StoreSettings Current => current;
    public string LoadWarning { get; private set; } = "";
    public string WindowTitle => $"{Current.StoreName} · Quản lý cửa hàng điện thoại";
    public string HeaderTitle => $"{Current.StoreName} / Cửa hàng bán điện thoại";

    public AppSettingsStore(string? storageFolder = null)
    {
        folder = storageFolder ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "HungShop");
        images = storageFolder == null ? ImageStorage.Instance : new ImageStorage(Path.Combine(storageFolder, "Resources", "Images"));
        var file = Path.Combine(folder, "settings.json");
        try
        {
            if (File.Exists(file))
            {
                var saved = JsonSerializer.Deserialize<StoreSettings>(File.ReadAllText(file))
                    ?? throw new InvalidDataException();
                var draft = new SettingsDraft(saved);
                if (draft.BankError != null)
                {
                    LoadWarning = "Tài khoản nhận VietQR không hợp lệ. Đã tắt VietQR. Hãy kiểm tra lại cài đặt ngân hàng.";
                    draft = new SettingsDraft(saved with { BankBin = "", BankAccount = "", BankAccountName = "" });
                }
                current = draft.TaoCaiDat();
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException or InvalidOperationException or ArgumentException)
        {
            LoadWarning = "Không đọc được cài đặt đã lưu. Đang dùng giá trị mặc định; lưu lại để cập nhật cài đặt.";
        }
    }

    public static void KiemTraLogo(string path)
    {
        if (string.IsNullOrWhiteSpace(path)) return;
        var file = new FileInfo(path);
        if (!file.Exists || file.Length > 2 * 1024 * 1024)
            throw new InvalidOperationException("Ảnh logo phải tồn tại và có dung lượng tối đa 2 MB.");
        using var stream = File.OpenRead(path);
        var decoder = BitmapDecoder.Create(stream, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad);
        if (decoder is not (PngBitmapDecoder or JpegBitmapDecoder))
            throw new InvalidOperationException("Logo chỉ hỗ trợ ảnh PNG hoặc JPG.");
    }

    public async Task LuuAsync(StoreSettings value)
    {
        value = new SettingsDraft(value).TaoCaiDat();
        KiemTraLogo(value.LogoPath);
        await saveLock.WaitAsync();
        var temporary = Path.Combine(folder, $"settings-{Guid.NewGuid():N}.tmp");
        string? copiedLogo = null;
        var committed = false;
        try
        {
            Directory.CreateDirectory(folder);
            // Keep an owned immutable copy so moving the selected source image cannot break the logo.
            if (!string.IsNullOrEmpty(value.LogoPath))
            {
                var logo = images.NhapAnh(value.LogoPath, "logo", out var copied);
                if (copied) copiedLogo = logo;
                value = value with { LogoPath = logo };
            }
            await File.WriteAllTextAsync(temporary, JsonSerializer.Serialize(value, new JsonSerializerOptions { WriteIndented = true }));
            File.Move(temporary, Path.Combine(folder, "settings.json"), overwrite: true);
            committed = true;
            current = value;
            LoadWarning = "";
            OnPropertyChanged(nameof(Current));
            OnPropertyChanged(nameof(WindowTitle));
            OnPropertyChanged(nameof(HeaderTitle));
        }
        catch
        {
            if (!committed && copiedLogo != null) ThuXoaTep(copiedLogo);
            throw;
        }
        finally
        {
            ThuXoaTep(temporary);
            saveLock.Release();
        }
    }

    private static void ThuXoaTep(string path)
    {
        try { if (File.Exists(path)) File.Delete(path); }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }
}
