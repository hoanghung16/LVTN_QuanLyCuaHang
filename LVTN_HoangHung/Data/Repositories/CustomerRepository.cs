using LVTN_HoangHung.Items;
using LVTN_HoangHung.Models;
using LVTN_HoangHung.Validation;
using Microsoft.EntityFrameworkCore;
using System.Data;

namespace LVTN_HoangHung.Data.Repositories;

public interface ICustomerRepository
{
    Task<List<CustomerItem>> LoadAsync();
    Task<int> SaveAsync(CustomerItem item);
    Task DeleteAsync(int id, string? originalState);
}

public sealed class CustomerRepository : ICustomerRepository
{
    public async Task<List<CustomerItem>> LoadAsync()
    {
        await using var db = DbConnection.CreateContext();
        var customers = await db.KHACH_HANGs.AsNoTracking().OrderBy(x => x.ma_kh).ToListAsync();
        var invoices = await db.HOA_DONs.AsNoTracking().Where(x => x.ma_kh != null)
            .OrderByDescending(x => x.ngay_lap).ThenByDescending(x => x.ma_hd)
            .Select(x => new
            {
                x.ma_kh, Invoice = new CustomerInvoiceItem
                {
                    Id = x.ma_hd, Date = x.ngay_lap, Paid = x.da_thanh_toan,
                    Status = x.trang_thai, Total = x.tong_thanh_toan,
                    Lines = x.CT_HOA_DONs.OrderBy(l => l.ma_ct_hd).Select(l => new CustomerInvoiceLine(
                        l.ma_bien_theNavigation.ma_spNavigation.ten_sp,
                        l.ma_bien_theNavigation.ma_ram == null && l.ma_bien_theNavigation.ma_dung_luong == null && l.ma_bien_theNavigation.ma_mau == null ? "Không có biến thể" : (l.ma_bien_theNavigation.ma_ramNavigation == null ? "" : l.ma_bien_theNavigation.ma_ramNavigation.dung_luong_ram) + " / " + (l.ma_bien_theNavigation.ma_dung_luongNavigation == null ? "" : l.ma_bien_theNavigation.ma_dung_luongNavigation.ten_dung_luong) + " / " + (l.ma_bien_theNavigation.ma_mauNavigation == null ? "" : l.ma_bien_theNavigation.ma_mauNavigation.ten_mau),
                        l.so_luong, l.don_gia_ban, l.giam_gia,
                        l.thanh_tien ?? l.so_luong * l.don_gia_ban - l.giam_gia)).ToList()
                }
            }).ToListAsync();
        var grouped = invoices.ToLookup(x => x.ma_kh);
        return customers.Select(x => new CustomerItem
        {
            Id = x.ma_kh, Name = x.ten_kh, Phone = x.so_dien_thoai ?? "", Email = x.email ?? "",
            Address = x.dia_chi ?? "", Notes = x.ghi_chu ?? "", OriginalState = CatalogConcurrency.Capture(x),
            Invoices = grouped[x.ma_kh].Select(i => i.Invoice).ToList()
        }).ToList();
    }

    public async Task<int> SaveAsync(CustomerItem item)
    {
        if (CustomerValidation.Validate(item) is { } error) throw new InvalidOperationException(error);
        await using var db = DbConnection.CreateContext();
        var entity = item.Id == 0 ? new KHACH_HANG() : await db.KHACH_HANGs.FindAsync(item.Id)
            ?? throw new InvalidOperationException("Khách hàng không còn tồn tại. Hãy tải lại danh sách.");
        if (item.Id != 0) CatalogConcurrency.EnsureUnchanged(entity, item.OriginalState);
        // Khách hàng có thể trùng tên; không coi tên là khóa duy nhất.
        entity.ten_kh = item.Name.Trim();
        entity.so_dien_thoai = Optional(item.Phone);
        entity.email = Optional(item.Email);
        entity.dia_chi = Optional(item.Address);
        entity.ghi_chu = Optional(item.Notes);
        if (item.Id == 0) db.KHACH_HANGs.Add(entity);
        await db.SaveChangesAsync();
        return entity.ma_kh;
    }

    public async Task DeleteAsync(int id, string? originalState)
    {
        await using var db = DbConnection.CreateContext();
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        if (await db.HOA_DONs.AnyAsync(x => x.ma_kh == id))
            throw new InvalidOperationException("Không thể xóa khách hàng còn hóa đơn liên kết, kể cả hóa đơn nháp hoặc đã hủy.");
        var entity = await db.KHACH_HANGs.FindAsync(id)
            ?? throw new InvalidOperationException("Khách hàng không còn tồn tại. Hãy tải lại danh sách.");
        CatalogConcurrency.EnsureUnchanged(entity, originalState);
        db.KHACH_HANGs.Remove(entity);
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
    }

    private static string? Optional(string value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
