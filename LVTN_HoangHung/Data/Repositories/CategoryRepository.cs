using LVTN_HoangHung.Items;
using Microsoft.EntityFrameworkCore;
using LVTN_HoangHung.Models;

namespace LVTN_HoangHung.Data.Repositories;
// Đọc/ghi danh mục, đếm sản phẩm và tổng hợp tồn kho.
public class CategoryRepository
{
    public async Task<List<CategoryItem>> LoadAsync()
    {
        await using var db = DbConnection.CreateContext();
        var rows = await db.DANH_MUCs.AsNoTracking()
            .OrderBy(b => b.ma_danh_muc)
            .Select(b => new
        {
            Entity = b,
            b.ma_danh_muc,
            b.ten_danh_muc,
            b.mo_ta,
            b.trang_thai,
            Count = b.SAN_PHAMs.Count,
            Stock = b.SAN_PHAMs.SelectMany(p => p.BIEN_THE_SAN_PHAMs).Sum(v => (long?)v.so_luong_ton) ?? 0
        })
            .ToListAsync();
        return rows.Select(b => new CategoryItem($"DM{b.ma_danh_muc:D3}", b.ten_danh_muc, b.mo_ta ?? "", b.Count, b.Stock, b.trang_thai == "DANG_SU_DUNG" ? "Đang sử dụng" : "Ngừng sử dụng") { OriginalState = CatalogConcurrency.Capture(b.Entity) })
            .ToList();
    }

    public async Task<int> SaveAsync(int? id, string name, string description, string status, string? originalState = null)
    {
        await using var db = DbConnection.CreateContext();
        if (await db.DANH_MUCs.AnyAsync(b => b.ten_danh_muc == name && (!id.HasValue || b.ma_danh_muc != id.Value)))
            throw new InvalidOperationException("Tên danh mục đã tồn tại.");
        var entity = id.HasValue ? await db.DANH_MUCs.FindAsync(id.Value) ?? throw new InvalidOperationException("Danh mục đã bị xóa. Hãy tải lại danh sách.") : new DANH_MUC();
        if (id.HasValue) CatalogConcurrency.EnsureUnchanged(entity, originalState);
        entity.ten_danh_muc = name;
        entity.mo_ta = description;
        entity.trang_thai = status == "Đang sử dụng" ? "DANG_SU_DUNG" : "NGUNG_SU_DUNG";
        if (!id.HasValue)
            db.DANH_MUCs.Add(entity);
        await db.SaveChangesAsync();
        return entity.ma_danh_muc;
    }

    public async Task SetStatusAsync(int id, string status, string? originalState)
    {
        await using var db = DbConnection.CreateContext();
        var entity = await db.DANH_MUCs.FindAsync(id) ?? throw new InvalidOperationException("Danh mục không còn tồn tại.");
        CatalogConcurrency.EnsureUnchanged(entity, originalState);
        entity.trang_thai = status == "Đang sử dụng" ? "DANG_SU_DUNG" : "NGUNG_SU_DUNG";
        await db.SaveChangesAsync();
    }

    public async Task DeleteAsync(int id, string? originalState)
    {
        await using var db = DbConnection.CreateContext();
        if (await db.SAN_PHAMs.AnyAsync(p => p.ma_danh_muc == id))
            throw new InvalidOperationException("Không thể xóa danh mục còn sản phẩm liên kết. Hãy ngừng sử dụng.");
        var entity = await db.DANH_MUCs.FindAsync(id) ?? throw new InvalidOperationException("Danh mục không còn tồn tại.");
        CatalogConcurrency.EnsureUnchanged(entity, originalState);
        db.DANH_MUCs.Remove(entity);
        await db.SaveChangesAsync();
    }
}
