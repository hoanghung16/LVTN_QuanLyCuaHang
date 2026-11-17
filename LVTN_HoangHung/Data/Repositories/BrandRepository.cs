using LVTN_HoangHung.Items;
using Microsoft.EntityFrameworkCore;
using LVTN_HoangHung.Models;

namespace LVTN_HoangHung.Data.Repositories;
// Đọc/ghi thương hiệu và kiểm tra dữ liệu liên kết trước khi xóa.
public class BrandRepository
{
    public async Task<List<BrandItem>> LoadAsync()
    {
        await using var db = DbConnection.CreateContext();
        var rows = await db.THUONG_HIEUs.AsNoTracking()
            .OrderBy(b => b.ma_thuong_hieu)
            .Select(b => new
        {
            Entity = b,
            b.ma_thuong_hieu,
            b.ten_thuong_hieu,
            b.mo_ta,
            b.trang_thai,
            Count = b.SAN_PHAMs.Count,
            Stock = b.SAN_PHAMs.SelectMany(p => p.BIEN_THE_SAN_PHAMs).Sum(v => (long?)v.so_luong_ton) ?? 0
        })
            .ToListAsync();
        return rows.Select(b => new BrandItem($"TH{b.ma_thuong_hieu:D3}", b.ten_thuong_hieu, b.mo_ta ?? "", b.Count, b.Stock, b.trang_thai == "DANG_SU_DUNG" ? "Đang sử dụng" : "Ngừng sử dụng") { OriginalState = CatalogConcurrency.Capture(b.Entity) })
            .ToList();
    }

    // ID trống: thêm mới; có ID: cập nhật.
    public async Task<int> SaveAsync(int? id, string name, string description, string status, string? originalState = null)
    {
        await using var db = DbConnection.CreateContext();
        if (await db.THUONG_HIEUs.AnyAsync(b => b.ten_thuong_hieu == name && (!id.HasValue || b.ma_thuong_hieu != id.Value)))
            throw new InvalidOperationException("Tên thương hiệu đã tồn tại.");
        var entity = id.HasValue ? await db.THUONG_HIEUs.FindAsync(id.Value) ?? throw new InvalidOperationException("Thương hiệu đã bị xóa. Hãy tải lại danh sách.") : new THUONG_HIEU();
        if (id.HasValue) CatalogConcurrency.EnsureUnchanged(entity, originalState);
        entity.ten_thuong_hieu = name;
        entity.mo_ta = description;
        entity.trang_thai = status == "Đang sử dụng" ? "DANG_SU_DUNG" : "NGUNG_SU_DUNG";
        if (!id.HasValue)
            db.THUONG_HIEUs.Add(entity);
        await db.SaveChangesAsync();
        return entity.ma_thuong_hieu;
    }

    public async Task SetStatusAsync(int id, string status, string? originalState)
    {
        await using var db = DbConnection.CreateContext();
        var entity = await db.THUONG_HIEUs.FindAsync(id) ?? throw new InvalidOperationException("Thương hiệu không còn tồn tại.");
        CatalogConcurrency.EnsureUnchanged(entity, originalState);
        entity.trang_thai = status == "Đang sử dụng" ? "DANG_SU_DUNG" : "NGUNG_SU_DUNG";
        await db.SaveChangesAsync();
    }

    // Kiểm tra liên kết lần cuối trước khi xóa.
    public async Task DeleteAsync(int id, string? originalState)
    {
        await using var db = DbConnection.CreateContext();
        if (await db.SAN_PHAMs.AnyAsync(p => p.thuong_hieu == id))
            throw new InvalidOperationException("Không thể xóa thương hiệu còn sản phẩm liên kết. Hãy ngừng sử dụng.");
        var entity = await db.THUONG_HIEUs.FindAsync(id) ?? throw new InvalidOperationException("Thương hiệu không còn tồn tại.");
        CatalogConcurrency.EnsureUnchanged(entity, originalState);
        db.THUONG_HIEUs.Remove(entity);
        await db.SaveChangesAsync();
    }
}
