using System.IO;

namespace LVTN_HoangHung.Services;

// Own image copies independently of files selected by the user.
public sealed class ImageStorage
{
    public static ImageStorage Instance { get; } = new();
    public string RootFolder { get; }

    public ImageStorage(string? rootFolder = null)
    {
        RootFolder = Path.GetFullPath(rootFolder ?? Path.Combine(AppContext.BaseDirectory, "Resources", "Images"));
    }

    public string NhapAnh(string source, string category, out bool copied)
    {
        if (category is not ("logo" or "products"))
            throw new ArgumentOutOfRangeException(nameof(category));
        source = Path.GetFullPath(source.Trim());
        if (!File.Exists(source))
            throw new FileNotFoundException("Không tìm thấy tệp hình ảnh đã chọn.", source);

        var folder = Path.Combine(RootFolder, category);
        if (string.Equals(Path.GetDirectoryName(source), folder, StringComparison.OrdinalIgnoreCase))
        {
            copied = false;
            return source;
        }

        Directory.CreateDirectory(folder);
        var target = Path.Combine(folder, $"{Guid.NewGuid():N}{Path.GetExtension(source).ToLowerInvariant()}");
        try { File.Copy(source, target); }
        catch { XoaAnhDaChep(target); throw; }
        copied = true;
        return target;
    }

    // Only call for a newly copied file whose database/settings save failed.
    public static void XoaAnhDaChep(string? path)
    {
        if (path == null) return;
        try { File.Delete(path); }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }
}
