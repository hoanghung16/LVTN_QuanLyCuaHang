using LVTN_HoangHung.Items;
using LVTN_HoangHung.Models;
using LVTN_HoangHung.Validation;
using Microsoft.EntityFrameworkCore;

namespace LVTN_HoangHung.Data.Repositories;

public sealed class FinanceCompanyRepository
{
    public async Task<List<FinanceCompanyItem>> TaiDuLieuAsync(bool activeOnly = false)
    {
        await using var db = DbConnection.TaoNguCanhDuLieu();
        return await db.FinanceCompanies.AsNoTracking().Where(x => !activeOnly || x.trang_thai)
            .OrderBy(x => x.ten_cttc).Select(x => new FinanceCompanyItem
            {
                Id = x.ma_cttc, Name = x.ten_cttc, Phone = x.so_dien_thoai ?? "", Email = x.email ?? "",
                Address = x.dia_chi ?? "", Notes = x.mo_ta ?? "", Active = x.trang_thai,
                PaymentCount = db.Payments.Count(p => p.ma_cttc == x.ma_cttc)
            }).ToListAsync();
    }

    private static CONG_TY_TAI_CHINH ChuyenThanhThucThe(FinanceCompanyItem row) => new()
    {
        ma_cttc = row.Id, ten_cttc = row.Name.Trim(), so_dien_thoai = ChuanHoaGiaTriTuyChon(row.Phone),
        email = ChuanHoaGiaTriTuyChon(row.Email), dia_chi = ChuanHoaGiaTriTuyChon(row.Address), mo_ta = ChuanHoaGiaTriTuyChon(row.Notes), trang_thai = row.Active
    };
    private static string? ChuanHoaGiaTriTuyChon(string value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    public async Task<int> LuuAsync(FinanceCompanyItem row, FinanceCompanyItem? original = null)
    {
        if (SupplierValidation.KiemTraHopLe(row) is { } error)
            throw new InvalidOperationException(error);
        await using var db = DbConnection.TaoNguCanhDuLieu();
        var entity = ChuyenThanhThucThe(row);
        if (row.Id == 0) db.Add(entity);
        else
        {
            if (original?.Id != row.Id) throw new InvalidOperationException("Chọn lại công ty cần sửa.");
            db.Update(entity).OriginalValues.SetValues(ChuyenThanhThucThe(original));
        }
        try { await db.SaveChangesAsync(); }
        catch (DbUpdateException ex) when (ex.InnerException is Microsoft.Data.SqlClient.SqlException { Number: 2627 or 2601 })
        { throw new InvalidOperationException("Tên công ty tài chính đã tồn tại.", ex); }
        return entity.ma_cttc;
    }

    public async Task XoaAsync(FinanceCompanyItem row)
    {
        await using var db = DbConnection.TaoNguCanhDuLieu();
        db.Remove(ChuyenThanhThucThe(row));
        try { await db.SaveChangesAsync(); }
        catch (DbUpdateException ex) when (ex.InnerException is Microsoft.Data.SqlClient.SqlException { Number: 547 })
        { throw new InvalidOperationException("Không thể xóa công ty đã có giao dịch.", ex); }
    }
}
