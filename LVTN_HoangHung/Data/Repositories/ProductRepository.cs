using System.Globalization;
using LVTN_HoangHung.Validation;
using LVTN_HoangHung.Models;
using Microsoft.EntityFrameworkCore;
using LVTN_HoangHung.Items;
using LVTN_HoangHung.Services;

namespace LVTN_HoangHung.Data.Repositories;
// Đọc/ghi sản phẩm, biến thể, ảnh và thuộc tính; ánh xạ entity sang Item.
public class ProductRepository
{
    // Đọc dữ liệu và các danh sách lựa chọn.
    public virtual async Task<List<ProductItem>> LoadAsync()
    {
        using var db = DbConnection.CreateContext();
        await AccessoryStockItems.EnsureAsync(db);
        var rows = await ProductsQuery(db).ToListAsync();
        return rows.Select(ToItem).ToList();
    }

    internal static IQueryable<SAN_PHAM> ProductsQuery(AppDbContext db) => db.SAN_PHAMs.AsNoTracking()
            .Include(p => p.thuong_hieuNavigation)
            .Include(p => p.ma_danh_mucNavigation)
            .Include(p => p.ANH_SAN_PHAMs)
            .Include(p => p.BIEN_THE_SAN_PHAMs)
            .ThenInclude(v => v.ma_ramNavigation)
            .Include(p => p.BIEN_THE_SAN_PHAMs)
            .ThenInclude(v => v.ma_dung_luongNavigation)
            .Include(p => p.BIEN_THE_SAN_PHAMs)
            .ThenInclude(v => v.ma_mauNavigation);

    public virtual async Task<(List<THUONG_HIEU> Brands, List<DANH_MUC> Categories)> GetLookupsAsync()
    {
        using var db = DbConnection.CreateContext();
        return (await db.THUONG_HIEUs.AsNoTracking().ToListAsync(), await db.DANH_MUCs.AsNoTracking().ToListAsync());
    }

    public virtual async Task<(List<RAM> Rams, List<DUNG_LUONG> Capacities, List<MAU_SAC> Colors)> GetSpecificationsAsync()
    {
        using var db = DbConnection.CreateContext();
        return (await db.RAMs.AsNoTracking().OrderBy(x => x.ma_ram).ToListAsync(), await db.DUNG_LUONGs.AsNoTracking().OrderBy(x => x.ma_dung_luong).ToListAsync(), await db.MAU_SACs.AsNoTracking().OrderBy(x => x.ma_mau).ToListAsync());
    }

    // Thêm, sửa và đổi trạng thái sản phẩm.
    private async Task<(int Id, string State)> SaveEntityAsync(SAN_PHAM draft, bool create, string? originalState, BIEN_THE_SAN_PHAM? initialVariant = null, ANH_SAN_PHAM? initialImage = null)
    {
        using var db = DbConnection.CreateContext();
        if (!await db.THUONG_HIEUs.AnyAsync(x => x.ma_thuong_hieu == draft.thuong_hieu && (x.trang_thai == "DANG_SU_DUNG" || (!create && db.SAN_PHAMs.Any(p => p.ma_sp == draft.ma_sp && p.thuong_hieu == x.ma_thuong_hieu)))))
            throw new InvalidOperationException("Thương hiệu không còn sử dụng.");
        if (!await db.DANH_MUCs.AnyAsync(x => x.ma_danh_muc == draft.ma_danh_muc && (x.trang_thai == "DANG_SU_DUNG" || (!create && db.SAN_PHAMs.Any(p => p.ma_sp == draft.ma_sp && p.ma_danh_muc == x.ma_danh_muc)))))
            throw new InvalidOperationException("Danh mục không còn sử dụng.");
        var p = create ? new SAN_PHAM() : await db.SAN_PHAMs.FindAsync(draft.ma_sp) ?? throw new InvalidOperationException("Sản phẩm không còn tồn tại.");
        if (!create) CatalogConcurrency.EnsureUnchanged(p, originalState);
        var categoryName = await db.DANH_MUCs.Where(x => x.ma_danh_muc == draft.ma_danh_muc).Select(x => x.ten_danh_muc).SingleAsync();
        if (initialVariant != null) EnsureConfiguration(initialVariant, categoryName);
        if (!create && !ProductConfiguration.IsAccessory(categoryName) &&
            await db.BIEN_THE_SAN_PHAMs.AnyAsync(x => x.ma_sp == p.ma_sp && x.ma_ram == null && x.ma_dung_luong == null && x.ma_mau == null))
            throw new InvalidOperationException("Sản phẩm không có biến thể chỉ được thuộc danh mục phụ kiện.");
        p.ten_sp = draft.ten_sp.Trim();
        p.mo_ta = draft.mo_ta?.Trim();
        p.thuong_hieu = draft.thuong_hieu;
        p.ma_danh_muc = draft.ma_danh_muc;
        p.trang_thai = draft.trang_thai;
        if (create && initialVariant == null && ProductConfiguration.IsAccessory(categoryName))
            initialVariant = AccessoryStockItems.Create(0, draft.trang_thai);
        if (create)
        {
            if (initialVariant != null)
            {
                initialVariant.ma_bien_the = 0;
                initialVariant.so_luong_ton = 0;
                p.BIEN_THE_SAN_PHAMs.Add(initialVariant);
            }

            if (initialImage != null)
                p.ANH_SAN_PHAMs.Add(initialImage);
            db.SAN_PHAMs.Add(p);
        }

        await db.SaveChangesAsync();
        return (p.ma_sp, CatalogConcurrency.Capture(p));
    }

    public async Task DisableAsync(int id, string? originalState)
    {
        using var db = DbConnection.CreateContext();
        var p = await db.SAN_PHAMs.FindAsync(id) ?? throw new InvalidOperationException("Sản phẩm không còn tồn tại.");
        CatalogConcurrency.EnsureUnchanged(p, originalState);
        p.trang_thai = "NGUNG_KINH_DOANH";
        await db.SaveChangesAsync();
    }

    public virtual async Task<int> SaveAsync(ProductItem draft, bool create, ProductVariantItem? initialVariant = null, ProductImageItem? initialImage = null)
    {
        string? copiedImage = null;
        var image = initialImage == null ? null : ToEntity(initialImage);
        try
        {
            if (image != null)
            {
                image.duong_dan_anh = ImageStorage.Instance.Import(image.duong_dan_anh, "products", out var copied);
                if (copied) copiedImage = image.duong_dan_anh;
            }
            var result = await SaveEntityAsync(new SAN_PHAM { ma_sp = draft.Id, ten_sp = draft.Name, mo_ta = draft.Description, thuong_hieu = draft.BrandId, ma_danh_muc = draft.CategoryId, trang_thai = draft.Status }, create, draft.OriginalState,
                initialVariant == null ? null : ToEntity(initialVariant), image);
            copiedImage = null;
            if (image != null) initialImage!.Path = image.duong_dan_anh;
            draft.Id = result.Id;
            draft.OriginalState = result.State;
            return result.Id;
        }
        finally { ImageStorage.Discard(copiedImage); }
    }

    public async Task DeleteProductAsync(int id, string? originalState)
    {
        using var db = DbConnection.CreateContext();
        if (await db.BIEN_THE_SAN_PHAMs.AnyAsync(x => x.ma_sp == id) || await db.CT_KHUYEN_MAIs.AnyAsync(x => x.ma_sp == id))
            throw new InvalidOperationException("Không thể xóa sản phẩm còn biến thể hoặc dữ liệu liên kết.");
        var p = await db.SAN_PHAMs.FindAsync(id) ?? throw new InvalidOperationException("Sản phẩm không còn tồn tại.");
        CatalogConcurrency.EnsureUnchanged(p, originalState);
        db.ANH_SAN_PHAMs.RemoveRange(await db.ANH_SAN_PHAMs.Where(x => x.ma_sp == id).ToListAsync());
        db.SAN_PHAMs.Remove(p);
        await db.SaveChangesAsync();
    }

    public async Task EnableAsync(int id, string? originalState)
    {
        using var db = DbConnection.CreateContext();
        var product = await db.SAN_PHAMs.FindAsync(id) ?? throw new InvalidOperationException("Sản phẩm không còn tồn tại.");
        CatalogConcurrency.EnsureUnchanged(product, originalState);
        product.trang_thai = "DANG_KINH_DOANH";
        await db.SaveChangesAsync();
    }

    // Biến thể và kiểm tra dữ liệu liên kết.
    public virtual async Task<int> SaveVariantAsync(ProductVariantItem v)
    {
        var result = await SaveVariantEntityAsync(ToEntity(v), v.OriginalState);
        v.Id = result.Id;
        v.OriginalState = result.State;
        return result.Id;
    }
    private async Task<(int Id, string State)> SaveVariantEntityAsync(BIEN_THE_SAN_PHAM draft, string? originalState)
    {
        using var db = DbConnection.CreateContext();
        using var transaction = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
        if (!await db.SAN_PHAMs.AnyAsync(p => p.ma_sp == draft.ma_sp))
            throw new InvalidOperationException("Sản phẩm không còn tồn tại.");
        var categoryName = await db.SAN_PHAMs.Where(p => p.ma_sp == draft.ma_sp)
            .Select(p => p.ma_danh_mucNavigation.ten_danh_muc).SingleAsync();
        EnsureConfiguration(draft, categoryName);
        if (await db.BIEN_THE_SAN_PHAMs.AnyAsync(v => v.ma_sp == draft.ma_sp && v.ma_bien_the != draft.ma_bien_the &&
            (draft.ma_ram == null && draft.ma_dung_luong == null && draft.ma_mau == null ||
             v.ma_ram == null && v.ma_dung_luong == null && v.ma_mau == null)))
            throw new InvalidOperationException("Sản phẩm không có biến thể chỉ sử dụng một mã hàng. Hãy sửa mã hàng hiện tại.");
        if (await db.BIEN_THE_SAN_PHAMs.AnyAsync(v => v.ma_sp == draft.ma_sp && v.ma_bien_the != draft.ma_bien_the && v.ma_ram == draft.ma_ram && v.ma_dung_luong == draft.ma_dung_luong && v.ma_mau == draft.ma_mau))
            throw new InvalidOperationException("Sản phẩm đã có biến thể cùng RAM, dung lượng và màu sắc.");
        var v = draft.ma_bien_the == 0 ? new BIEN_THE_SAN_PHAM
        {
            ma_sp = draft.ma_sp,
            so_luong_ton = 0
        }

        : await db.BIEN_THE_SAN_PHAMs.SingleOrDefaultAsync(v => v.ma_bien_the == draft.ma_bien_the && v.ma_sp == draft.ma_sp)
            ?? throw new InvalidOperationException("Biến thể không còn tồn tại. Hãy tải lại danh sách.");
        if (draft.ma_bien_the != 0)
        {
            CatalogConcurrency.EnsureUnchanged(v, originalState);
            if (ProductEditValidation.ConfigurationChanged(v, draft))
            {
                var hasTransactions = await db.CT_PHIEU_NHAPs.AnyAsync(x => x.ma_bt == v.ma_bien_the)
                    || await db.CT_HOA_DONs.AnyAsync(x => x.ma_bien_the == v.ma_bien_the)
                    || await db.THIET_BIs.AnyAsync(x => x.ma_bien_the == v.ma_bien_the);
                ProductEditValidation.EnsureConfigurationEditable(v, draft, hasTransactions);
            }
        }
        v.ma_ram = draft.ma_ram;
        v.ma_dung_luong = draft.ma_dung_luong;
        v.ma_mau = draft.ma_mau;
        v.gia_ban = draft.gia_ban;
        v.trang_thai = draft.trang_thai;
        if (draft.ma_bien_the == 0)
            db.BIEN_THE_SAN_PHAMs.Add(v);
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        return (v.ma_bien_the, CatalogConcurrency.Capture(v));
    }

    public async Task DisableVariantAsync(int id, string? originalState)
    {
        using var db = DbConnection.CreateContext();
        var v = await db.BIEN_THE_SAN_PHAMs.FindAsync(id) ?? throw new InvalidOperationException("Biến thể không còn tồn tại.");
        CatalogConcurrency.EnsureUnchanged(v, originalState);
        v.trang_thai = "NGUNG_KINH_DOANH";
        await db.SaveChangesAsync();
    }

    public async Task DeleteVariantAsync(int id, string? originalState)
    {
        using var db = DbConnection.CreateContext();
        if (await db.CT_HOA_DONs.AnyAsync(x => x.ma_bien_the == id) || await db.CT_PHIEU_NHAPs.AnyAsync(x => x.ma_bt == id) || await db.THIET_BIs.AnyAsync(x => x.ma_bien_the == id))
            throw new InvalidOperationException("Không thể xóa biến thể có giao dịch hoặc thiết bị liên kết. Hãy chuyển sang Ngừng kinh doanh.");
        var v = await db.BIEN_THE_SAN_PHAMs.FindAsync(id) ?? throw new InvalidOperationException("Biến thể không còn tồn tại.");
        CatalogConcurrency.EnsureUnchanged(v, originalState);
        if (v.so_luong_ton != 0)
            throw new InvalidOperationException("Không thể xóa biến thể còn tồn kho.");
        db.BIEN_THE_SAN_PHAMs.Remove(v);
        await db.SaveChangesAsync();
    }

    public async Task EnableVariantAsync(int id, string? originalState)
    {
        using var db = DbConnection.CreateContext();
        var variant = await db.BIEN_THE_SAN_PHAMs.FindAsync(id) ?? throw new InvalidOperationException("Biến thể không còn tồn tại.");
        CatalogConcurrency.EnsureUnchanged(variant, originalState);
        variant.trang_thai = "DANG_KINH_DOANH";
        await db.SaveChangesAsync();
    }

    // Thư viện ảnh và ảnh đại diện.
    public virtual async Task<int> SaveImageAsync(ProductImageItem i)
    {
        var image = ToEntity(i);
        image.duong_dan_anh = ImageStorage.Instance.Import(image.duong_dan_anh, "products", out var copied);
        string? copiedImage = copied ? image.duong_dan_anh : null;
        try
        {
            var result = await SaveImageEntityAsync(image, i.OriginalState);
            copiedImage = null;
            i.Path = image.duong_dan_anh;
            i.Id = result.Id;
            i.OriginalState = result.State;
            return result.Id;
        }
        finally { ImageStorage.Discard(copiedImage); }
    }
    private async Task<(int Id, string State)> SaveImageEntityAsync(ANH_SAN_PHAM draft, string? originalState)
    {
        using var db = DbConnection.CreateContext();
        using var tx = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
        var image = draft.ma_anh == 0 ? new ANH_SAN_PHAM
        {
            ma_sp = draft.ma_sp
        }

        : await db.ANH_SAN_PHAMs.SingleOrDefaultAsync(x => x.ma_anh == draft.ma_anh && x.ma_sp == draft.ma_sp)
            ?? throw new InvalidOperationException("Ảnh không còn tồn tại. Hãy tải lại danh sách.");
        if (draft.ma_anh != 0) CatalogConcurrency.EnsureUnchanged(image, originalState);
        if (draft.la_anh_dai_dien)
            foreach (var old in await db.ANH_SAN_PHAMs.Where(x => x.ma_sp == draft.ma_sp && x.la_anh_dai_dien).ToListAsync())
                old.la_anh_dai_dien = false;
        image.duong_dan_anh = draft.duong_dan_anh.Trim();
        image.mo_ta = draft.mo_ta?.Trim();
        image.la_anh_dai_dien = draft.la_anh_dai_dien;
        if (draft.ma_anh == 0)
            db.ANH_SAN_PHAMs.Add(image);
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return (image.ma_anh, CatalogConcurrency.Capture(image));
    }

    public async Task DeleteImageAsync(int id, string? originalState)
    {
        using var db = DbConnection.CreateContext();
        var image = await db.ANH_SAN_PHAMs.FindAsync(id) ?? throw new InvalidOperationException("Ảnh không còn tồn tại.");
        CatalogConcurrency.EnsureUnchanged(image, originalState);
        db.ANH_SAN_PHAMs.Remove(image);
        await db.SaveChangesAsync();
    }

    // RAM, dung lượng và màu sắc.
    public virtual async Task SaveSpecificationAsync(string kind, int id, string value, bool delete = false, string? originalState = null)
    {
        using var db = DbConnection.CreateContext();
        using var transaction = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
        value = delete ? value.Trim() : SpecificationValidation.Normalize(kind, value);
        if (kind == "RAM")
        {
            if (delete && await db.BIEN_THE_SAN_PHAMs.AnyAsync(v => v.ma_ram == id))
                throw new InvalidOperationException("RAM đang được biến thể sử dụng, không thể xóa.");
            if (!delete && (await db.RAMs.AsNoTracking().Where(x => x.ma_ram != id).Select(x => x.dung_luong_ram).ToListAsync()).Any(existing => SpecificationValidation.Equivalent(kind, existing, value)))
                throw new InvalidOperationException("RAM đã tồn tại.");
            var x = id == 0 ? new RAM() : await db.RAMs.FindAsync(id) ?? throw new InvalidOperationException("RAM không còn tồn tại.");
            if (id != 0)
            {
                CatalogConcurrency.EnsureUnchanged(x, originalState);
                if (!delete) ProductEditValidation.EnsureSpecificationEditable(kind, x.dung_luong_ram, value,
                    await db.BIEN_THE_SAN_PHAMs.AnyAsync(v => v.ma_ram == id));
            }
            x.dung_luong_ram = value;
            if (delete)
                db.RAMs.Remove(x);
            else if (id == 0)
                db.RAMs.Add(x);
        }
        else if (kind == "Dung lượng")
        {
            if (delete && await db.BIEN_THE_SAN_PHAMs.AnyAsync(v => v.ma_dung_luong == id))
                throw new InvalidOperationException("Dung lượng đang được biến thể sử dụng, không thể xóa.");
            if (!delete && (await db.DUNG_LUONGs.AsNoTracking().Where(x => x.ma_dung_luong != id).Select(x => x.ten_dung_luong).ToListAsync()).Any(existing => SpecificationValidation.Equivalent(kind, existing, value)))
                throw new InvalidOperationException("Dung lượng đã tồn tại.");
            var x = id == 0 ? new DUNG_LUONG() : await db.DUNG_LUONGs.FindAsync(id) ?? throw new InvalidOperationException("Dung lượng không còn tồn tại.");
            if (id != 0)
            {
                CatalogConcurrency.EnsureUnchanged(x, originalState);
                if (!delete) ProductEditValidation.EnsureSpecificationEditable(kind, x.ten_dung_luong, value,
                    await db.BIEN_THE_SAN_PHAMs.AnyAsync(v => v.ma_dung_luong == id));
            }
            x.ten_dung_luong = value;
            if (delete)
                db.DUNG_LUONGs.Remove(x);
            else if (id == 0)
                db.DUNG_LUONGs.Add(x);
        }
        else if (kind == "Màu sắc")
        {
            if (delete && await db.BIEN_THE_SAN_PHAMs.AnyAsync(v => v.ma_mau == id))
                throw new InvalidOperationException("Màu sắc đang được biến thể sử dụng, không thể xóa.");
            if (!delete && await db.MAU_SACs.AnyAsync(x => x.ma_mau != id && x.ten_mau == value))
                throw new InvalidOperationException("Màu sắc đã tồn tại.");
            var x = id == 0 ? new MAU_SAC() : await db.MAU_SACs.FindAsync(id) ?? throw new InvalidOperationException("Màu sắc không còn tồn tại.");
            if (id != 0)
            {
                CatalogConcurrency.EnsureUnchanged(x, originalState);
                if (!delete) ProductEditValidation.EnsureSpecificationEditable(kind, x.ten_mau, value,
                    await db.BIEN_THE_SAN_PHAMs.AnyAsync(v => v.ma_mau == id));
            }
            x.ten_mau = value;
            if (delete)
                db.MAU_SACs.Remove(x);
            else if (id == 0)
                db.MAU_SACs.Add(x);
        }
        else
            throw new InvalidOperationException("Loại cấu hình không hợp lệ.");
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
    }

    // Ánh xạ entity CSDL và Item giao diện.
    static void EnsureConfiguration(BIEN_THE_SAN_PHAM value, string category)
    {
        if (ProductConfiguration.IsSimple(value))
        {
            if (!ProductConfiguration.IsAccessory(category))
                throw new InvalidOperationException("Chỉ phụ kiện được chọn không có biến thể.");
        }
        else if (value.ma_ram is not > 0 || value.ma_dung_luong is not > 0 || value.ma_mau is not > 0)
            throw new InvalidOperationException("Vui lòng chọn đầy đủ RAM, dung lượng và màu sắc.");
        if (value.gia_ban < 0 || decimal.Round(value.gia_ban, 2) != value.gia_ban)
            throw new InvalidOperationException("Giá bán không hợp lệ.");
    }

    static BIEN_THE_SAN_PHAM ToEntity(ProductVariantItem v) => new()
    {
        ma_bien_the = v.Id,
        ma_sp = v.ProductId,
        ma_ram = v.IsSimple ? null : v.RamId,
        ma_dung_luong = v.IsSimple ? null : v.CapacityId,
        ma_mau = v.IsSimple ? null : v.ColorId,
        gia_ban = v.Price,
        so_luong_ton = v.Stock,
        trang_thai = v.Status
    };
    static ANH_SAN_PHAM ToEntity(ProductImageItem i) => new()
    {
        ma_anh = i.Id,
        ma_sp = i.ProductId,
        duong_dan_anh = i.Path,
        mo_ta = i.Description,
        la_anh_dai_dien = i.IsCover
    };
    static ProductItem ToItem(SAN_PHAM p) => new()
    {
        OriginalState = CatalogConcurrency.Capture(p),
        Id = p.ma_sp,
        Name = p.ten_sp,
        Description = p.mo_ta ?? "",
        BrandId = p.thuong_hieu,
        CategoryId = p.ma_danh_muc,
        Status = p.trang_thai,
        BrandName = p.thuong_hieuNavigation.ten_thuong_hieu,
        CategoryName = p.ma_danh_mucNavigation.ten_danh_muc,
        Variants = p.BIEN_THE_SAN_PHAMs.OrderBy(v => v.ma_bien_the)
            .Select(v => new ProductVariantItem
            {
                OriginalState = CatalogConcurrency.Capture(v),
                Id = v.ma_bien_the,
                ProductId = v.ma_sp,
                Price = v.gia_ban,
                // IsSimple kích hoạt kiểm tra cả giá bán khi nạp phụ kiện.
                PriceInput = v.gia_ban.ToString(CultureInfo.InvariantCulture),
                IsSimple = ProductConfiguration.IsSimple(v),
                RamId = v.ma_ram ?? 0,
                CapacityId = v.ma_dung_luong ?? 0,
                ColorId = v.ma_mau ?? 0,
                Stock = v.so_luong_ton,
                Status = v.trang_thai,
                RamName = v.ma_ramNavigation?.dung_luong_ram ?? "",
                CapacityName = v.ma_dung_luongNavigation?.ten_dung_luong ?? "",
                ColorName = v.ma_mauNavigation?.ten_mau ?? ""
            })
            .ToList(),
        Images = p.ANH_SAN_PHAMs.OrderBy(i => i.ma_anh)
            .Select(i => new ProductImageItem { OriginalState = CatalogConcurrency.Capture(i), Id = i.ma_anh, ProductId = i.ma_sp, Path = i.duong_dan_anh, Description = i.mo_ta ?? "", IsCover = i.la_anh_dai_dien })
            .ToList()
    };
}
