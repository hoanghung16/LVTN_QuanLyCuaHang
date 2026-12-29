using LVTN_HoangHung.Items;
using LVTN_HoangHung.Models;
using LVTN_HoangHung.Validation;
using Microsoft.EntityFrameworkCore;
using System.Data;

namespace LVTN_HoangHung.Data.Repositories;

internal sealed class DuplicatePhoneException(SaleCustomerOption customer)
    : InvalidOperationException($"Số điện thoại đã thuộc về {customer.Display}.")
{
    public SaleCustomerOption Customer => customer;
}

public interface ICustomerRepository
{
    Task<List<CustomerItem>> TaiDuLieuAsync();
    Task<int> LuuAsync(CustomerItem item);
    async Task<SaleCustomerOption?> TimTheoSoDienThoaiAsync(string phone, int exceptId)
    {
        if (!CustomerValidation.CoTheTraCuu(phone)) return null;
        var match = (await TaiDuLieuAsync()).FirstOrDefault(c => c.Id != exceptId &&
            CustomerValidation.LayChuSo(c.Phone) == CustomerValidation.LayChuSo(phone));
        return match == null ? null : new(match.Id, match.Name, match.Phone);
    }
    Task XoaAsync(int id, string? originalState);
}

public sealed class CustomerRepository : ICustomerRepository
{
    public async Task<List<CustomerItem>> TaiDuLieuAsync()
    {
        await using var db = DbConnection.TaoNguCanhDuLieu();
        var customers = await db.KHACH_HANGs.AsNoTracking().OrderBy(x => x.ma_kh).ToListAsync();
        var invoices = await db.HOA_DONs.AsNoTracking().AsSplitQuery().Where(x => x.ma_kh != null)
            .OrderByDescending(x => x.ngay_lap).ThenByDescending(x => x.ma_hd)
            .Select(x => new
            {
                x.ma_kh, Invoice = new CustomerInvoiceItem
                {
                    Id = x.ma_hd, Date = x.ngay_lap,
                    SellerDisplay = x.ten_nguoi_ban ?? "Chưa ghi nhận",
                    Payments = x.Payments.OrderBy(p => p.ma_thanh_toan).Select(p => new PaymentItem(
                        p.phuong_thuc, p.so_tien, p.trang_thai, p.ma_giao_dich, p.ma_cttc, p.ghi_chu,
                        p.ma_thanh_toan, p.Company == null ? null : p.Company.ten_cttc, p.ngay_thanh_toan)).ToList(),
                    Status = x.trang_thai, Total = x.tong_tien - x.tien_giam,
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
            Address = x.dia_chi ?? "", Notes = x.ghi_chu ?? "", OriginalState = CatalogConcurrency.GhiNhanTrangThai(x),
            Invoices = grouped[x.ma_kh].Select(i => i.Invoice).ToList()
        }).ToList();
    }

    public async Task<SaleCustomerOption?> TimTheoSoDienThoaiAsync(string phone, int exceptId)
    {
        if (!CustomerValidation.CoTheTraCuu(phone)) return null;
        var digits = CustomerValidation.LayChuSo(phone);
        await using var db = DbConnection.TaoNguCanhDuLieu();
        return await db.KHACH_HANGs.AsNoTracking()
            .Where(c => c.ma_kh != exceptId && c.so_dien_thoai == digits)
            .Select(c => new SaleCustomerOption(c.ma_kh, c.ten_kh, c.so_dien_thoai!)).FirstOrDefaultAsync();
    }

    private async Task KiemTraSoDienThoaiAsync(CustomerItem item)
    {
        if (await TimTheoSoDienThoaiAsync(item.Phone, item.Id) is { } existing)
            throw new DuplicatePhoneException(existing);
    }

    public async Task<int> LuuAsync(CustomerItem item)
    {
        if (CustomerValidation.KiemTraHopLe(item) is { } error) throw new InvalidOperationException(error);
        await KiemTraSoDienThoaiAsync(item);
        await using var db = DbConnection.TaoNguCanhDuLieu();
        var entity = item.Id == 0 ? new KHACH_HANG() : await db.KHACH_HANGs.FindAsync(item.Id)
            ?? throw new InvalidOperationException("Khách hàng không còn tồn tại. Hãy tải lại danh sách.");
        if (item.Id != 0) CatalogConcurrency.KiemTraTrangThaiGoc(entity, item.OriginalState);
        // Khách hàng có thể trùng tên; không coi tên là khóa duy nhất.
        entity.ten_kh = item.Name.Trim();
        entity.so_dien_thoai = ChuanHoaGiaTriTuyChon(CustomerValidation.LayChuSo(item.Phone));
        entity.email = ChuanHoaGiaTriTuyChon(item.Email);
        entity.dia_chi = ChuanHoaGiaTriTuyChon(item.Address);
        entity.ghi_chu = ChuanHoaGiaTriTuyChon(item.Notes);
        if (item.Id == 0) db.KHACH_HANGs.Add(entity);
        try { await db.SaveChangesAsync(); }
        catch (DbUpdateException ex) when (ex.GetBaseException() is Microsoft.Data.SqlClient.SqlException { Number: 2601 or 2627 })
        {
            await KiemTraSoDienThoaiAsync(item);
            throw new InvalidOperationException("Số điện thoại vừa được dùng. Hãy tra cứu lại.", ex);
        }
        return entity.ma_kh;
    }

    public async Task XoaAsync(int id, string? originalState)
    {
        await using var db = DbConnection.TaoNguCanhDuLieu();
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        if (await db.HOA_DONs.AnyAsync(x => x.ma_kh == id))
            throw new InvalidOperationException("Không thể xóa khách hàng còn hóa đơn liên kết, kể cả hóa đơn nháp hoặc đã hủy.");
        var entity = await db.KHACH_HANGs.FindAsync(id)
            ?? throw new InvalidOperationException("Khách hàng không còn tồn tại. Hãy tải lại danh sách.");
        CatalogConcurrency.KiemTraTrangThaiGoc(entity, originalState);
        db.KHACH_HANGs.Remove(entity);
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
    }

    private static string? ChuanHoaGiaTriTuyChon(string value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
