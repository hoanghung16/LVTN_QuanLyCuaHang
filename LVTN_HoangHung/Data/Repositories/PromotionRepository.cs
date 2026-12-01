using System.Data;
using System.Globalization;
using System.Text.Json;
using LVTN_HoangHung.Items;
using LVTN_HoangHung.Models;
using LVTN_HoangHung.Validation;
using Microsoft.EntityFrameworkCore;

namespace LVTN_HoangHung.Data.Repositories;

public interface IPromotionRepository
{
    Task<List<PromotionItem>> LoadAsync();
    Task<List<PromotionProduct>> LoadProductsAsync();
    Task<int> SaveAsync(PromotionItem item);
    Task DeleteAsync(PromotionItem item);
}

public sealed class PromotionRepository : IPromotionRepository
{
    // Bao gồm danh sách liên kết để phát hiện cả thay đổi sản phẩm từ máy khác.
    public static string Capture(KHUYEN_MAI x) => JsonSerializer.Serialize(new {
        x.ten_km, x.loai_km, x.gia_tri_km, x.ngay_bat_dau, x.ngay_ket_thuc, x.mo_ta, x.ghi_chu,
        Products = x.CT_KHUYEN_MAIs.Select(l => l.ma_sp).OrderBy(id => id).ToArray()
    });
    public async Task<List<PromotionItem>> LoadAsync()
    {
        await using var db = DbConnection.CreateContext();
        var rows = await db.KHUYEN_MAIs.AsNoTracking().Include(x => x.CT_KHUYEN_MAIs).ThenInclude(x => x.ma_spNavigation).OrderByDescending(x => x.ma_km).ToListAsync();
        var allProducts = rows.Any(x => PromotionAudienceCodec.Decode(x.ghi_chu).AllProducts)
            ? await db.SAN_PHAMs.AsNoTracking().Where(x => x.trang_thai == "DANG_KINH_DOANH").OrderBy(x => x.ten_sp)
                .Select(x => new PromotionProduct(x.ma_sp, x.ten_sp, true)).ToListAsync()
            : new List<PromotionProduct>();
        return rows.Select(x => {
            var audience = PromotionAudienceCodec.Decode(x.ghi_chu);
            var item = new PromotionItem { Id = x.ma_km, Name = x.ten_km, DiscountType = x.loai_km,
                PromotionKind = audience.Audience.Length == 0 ? x.loai_km : "DAC_BIET", SpecialType = audience.Audience,
                ApplyToAllProducts = audience.AllProducts,
                ValueText = x.gia_tri_km.ToString("0.##", CultureInfo.GetCultureInfo("vi-VN")),
                StartDate = x.ngay_bat_dau.ToDateTime(TimeOnly.MinValue), EndDate = x.ngay_ket_thuc.ToDateTime(TimeOnly.MinValue),
                Description = x.mo_ta ?? "", Notes = audience.Notes, OriginalState = Capture(x) };
            if (item.ApplyToAllProducts)
                foreach (var product in allProducts) item.Products.Add(product);
            else
                foreach (var link in x.CT_KHUYEN_MAIs.OrderBy(l => l.ma_sp)) item.Products.Add(new(link.ma_sp, link.ma_spNavigation.ten_sp, link.ma_spNavigation.trang_thai == "DANG_KINH_DOANH"));
            return item;
        }).ToList();
    }
    public async Task<List<PromotionProduct>> LoadProductsAsync()
    {
        await using var db = DbConnection.CreateContext();
        return await db.SAN_PHAMs.AsNoTracking().OrderBy(x => x.ten_sp)
            .Select(x => new PromotionProduct(x.ma_sp, x.ten_sp, x.trang_thai == "DANG_KINH_DOANH")).ToListAsync();
    }
    public async Task<int> SaveAsync(PromotionItem item)
    {
        if (PromotionValidation.Validate(item) is { } error) throw new InvalidOperationException(error);
        await using var db = DbConnection.CreateContext();
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var entity = item.Id == 0 ? new KHUYEN_MAI() : await db.KHUYEN_MAIs.Include(x => x.CT_KHUYEN_MAIs).SingleOrDefaultAsync(x => x.ma_km == item.Id)
            ?? throw new InvalidOperationException("Chương trình không còn tồn tại. Hãy tải lại.");
        if (item.Id != 0 && Capture(entity) != item.OriginalState) throw new InvalidOperationException("Chương trình đã thay đổi trên máy khác. Hãy hủy chỉnh sửa và tải lại.");
        var ids = item.ApplyToAllProducts
            ? await db.SAN_PHAMs.Where(x => x.trang_thai == "DANG_KINH_DOANH").Select(x => x.ma_sp).ToArrayAsync()
            : item.Products.Select(x => x.Id).Distinct().ToArray();
        if (!item.ApplyToAllProducts && ids.Length != item.Products.Count) throw new InvalidOperationException("Danh sách sản phẩm bị trùng.");
        var products = await db.SAN_PHAMs.Where(x => ids.Contains(x.ma_sp)).ToListAsync();
        if (products.Count != ids.Length) throw new InvalidOperationException("Sản phẩm không còn tồn tại. Hãy tải lại.");
        var oldIds = entity.CT_KHUYEN_MAIs.Select(x => x.ma_sp).ToHashSet();
        if (products.Any(x => !oldIds.Contains(x.ma_sp) && x.trang_thai != "DANG_KINH_DOANH")) throw new InvalidOperationException("Chỉ thêm sản phẩm đang kinh doanh vào chương trình.");
        var start = DateOnly.FromDateTime(item.StartDate!.Value);
        var end = DateOnly.FromDateTime(item.EndDate!.Value);
        // Một sản phẩm được tham gia nhiều chương trình cùng thời gian; chọn khi bán.
        entity.ten_km = item.Name.Trim(); entity.loai_km = item.DiscountType; entity.gia_tri_km = item.Value;
        entity.ngay_bat_dau = start; entity.ngay_ket_thuc = end;
        entity.mo_ta = Optional(item.Description);
        var storedNotes = PromotionAudienceCodec.Encode(item.Audience, item.Notes.Trim(), item.ApplyToAllProducts);
        // Giữ dấu phân tách của metadata ngay cả khi người dùng không nhập ghi chú.
        entity.ghi_chu = storedNotes.Length == 0 ? null : storedNotes;
        foreach (var link in entity.CT_KHUYEN_MAIs.Where(x => !ids.Contains(x.ma_sp)).ToList()) db.CT_KHUYEN_MAIs.Remove(link);
        foreach (var id in ids.Where(id => !oldIds.Contains(id))) entity.CT_KHUYEN_MAIs.Add(new CT_KHUYEN_MAI { ma_sp = id });
        if (item.Id == 0) db.KHUYEN_MAIs.Add(entity);
        await db.SaveChangesAsync(); await transaction.CommitAsync();
        return entity.ma_km;
    }
    public async Task DeleteAsync(PromotionItem item)
    {
        await using var db = DbConnection.CreateContext();
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var entity = await db.KHUYEN_MAIs.Include(x => x.CT_KHUYEN_MAIs).SingleOrDefaultAsync(x => x.ma_km == item.Id)
            ?? throw new InvalidOperationException("Chương trình không còn tồn tại. Hãy tải lại.");
        if (PromotionAudienceCodec.Decode(entity.ghi_chu).AllProducts &&
            await db.SAN_PHAMs.AnyAsync(x => x.trang_thai == "DANG_KINH_DOANH"))
            throw new InvalidOperationException("Chương trình đang áp dụng cho tất cả sản phẩm. Hãy bỏ chọn phạm vi tất cả và bỏ danh sách sản phẩm, rồi lưu trước khi xóa.");
        if (entity.CT_KHUYEN_MAIs.Count > 0) throw new InvalidOperationException("Không thể xóa chương trình còn sản phẩm liên kết. Hãy bỏ sản phẩm và lưu trước khi xóa.");
        if (Capture(entity) != item.OriginalState) throw new InvalidOperationException("Chương trình đã thay đổi. Hãy tải lại trước khi xóa.");
        db.KHUYEN_MAIs.Remove(entity); await db.SaveChangesAsync(); await transaction.CommitAsync();
    }
    private static string? Optional(string value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
