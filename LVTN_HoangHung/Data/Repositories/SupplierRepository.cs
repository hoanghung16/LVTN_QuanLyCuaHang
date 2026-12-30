using LVTN_HoangHung.Items;
using LVTN_HoangHung.Models;
using LVTN_HoangHung.Validation;
using Microsoft.EntityFrameworkCore;
using Microsoft.Data.SqlClient;
using System.Data;

namespace LVTN_HoangHung.Data.Repositories;

public class SupplierRepository
{
    public async Task<List<SupplierItem>> TaiDuLieuAsync()
    {
        await using var db = DbConnection.TaoNguCanhDuLieu();
        var suppliers = await db.NHA_CUNG_CAPs.AsNoTracking().OrderBy(x => x.ma_ncc).ToListAsync();
        var receipts = await db.PHIEU_NHAPs.AsNoTracking()
            .OrderByDescending(x => x.ngay_nhap)
            .ThenByDescending(x => x.ma_phieu_nhap)
            .Select(x => new
            {
                x.ma_ncc,
                x.ma_phieu_nhap,
                x.ngay_nhap,
                x.tong_tien,
                x.trang_thai,
                x.da_thanh_toan,
                x.ghi_chu,
                Quantity = x.CT_PHIEU_NHAPs.Sum(l => (long?)l.so_luong) ?? 0
            })
            .ToListAsync();
        var grouped = receipts.ToLookup(x => x.ma_ncc);
        return suppliers.Select(x => new SupplierItem
        {
            OriginalState = CatalogConcurrency.GhiNhanTrangThai(x),
            Id = x.ma_ncc,
            Name = x.ten_ncc,
            Phone = x.so_dien_thoai ?? "",
            Email = x.email ?? "",
            Address = x.dia_chi ?? "",
            Notes = x.ghi_chu ?? "",
            Status = x.trang_thai == "DANG_SU_DUNG" ? SupplierItem.Active : SupplierItem.Inactive,
            Receipts = grouped[x.ma_ncc].Select(p => new SupplierReceiptItem
            {
                Id = p.ma_phieu_nhap,
                Date = p.ngay_nhap,
                Total = p.tong_tien,
                Status = LayTrangThaiPhieuNhap(p.trang_thai),
                Paid = p.da_thanh_toan,
                CanConfirmPayment = !p.da_thanh_toan && PurchaseValidation.CoTheDoiTrangThaiThanhToan(p.ma_phieu_nhap, p.trang_thai),
                Quantity = p.Quantity,
                Notes = p.ghi_chu ?? ""
            })
                .ToList()
        })
            .ToList();
    }

    public static string LayTrangThaiPhieuNhap(string status) => status switch
    {
        "NHAP" => "Nháp",
        "DA_XAC_NHAN" or "XAC_NHAN" => "Đã xác nhận",
        "DA_HUY" or "HUY" => "Đã hủy",
        _ => status
    };

    public async Task<int> LuuAsync(SupplierItem item)
    {
        if (SupplierValidation.KiemTraHopLe(item) is { } error)
            throw new InvalidOperationException(error);
        await using var db = DbConnection.TaoNguCanhDuLieu();
        // Giữ phép kiểm tra tên và ghi trong cùng giao dịch, kể cả khi chưa nâng cấp index.
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var name = item.Name.Trim();
        if (await db.NHA_CUNG_CAPs.AnyAsync(x => x.ten_ncc.Trim() == name && x.ma_ncc != item.Id))
            throw new InvalidOperationException("Tên nhà cung cấp đã tồn tại.");
        var entity = item.Id == 0 ? new NHA_CUNG_CAP() : await db.NHA_CUNG_CAPs.FindAsync(item.Id)
            ?? throw new InvalidOperationException("Nhà cung cấp không còn tồn tại. Hãy tải lại trang.");
        if (item.Id != 0) CatalogConcurrency.KiemTraTrangThaiGoc(entity, item.OriginalState);
        entity.ten_ncc = name;
        entity.so_dien_thoai = item.Phone.Trim();
        entity.email = item.Email.Trim();
        entity.dia_chi = item.Address.Trim();
        entity.ghi_chu = item.Notes.Trim();
        entity.trang_thai = item.Status == SupplierItem.Active ? "DANG_SU_DUNG" : "NGUNG_SU_DUNG";
        if (item.Id == 0)
            db.NHA_CUNG_CAPs.Add(entity);
        try
        {
            await db.SaveChangesAsync();
            await transaction.CommitAsync();
        }
        catch (DbUpdateException ex) when (ex.GetBaseException() is SqlException { Number: 2601 or 2627 })
        {
            throw new InvalidOperationException("Tên nhà cung cấp đã tồn tại. Hãy tải lại danh sách.", ex);
        }
        item.OriginalState = CatalogConcurrency.GhiNhanTrangThai(entity);
        return entity.ma_ncc;
    }

    // Chỉ cập nhật trạng thái/ghi chú, không ghi đè thông tin liên hệ từ bản sao cũ.
    public async Task CapNhatTrangThaiAsync(int id, bool active, string reason, string? originalState)
    {
        if (reason.Length > 500)
            throw new InvalidOperationException("Lý do tối đa 500 ký tự.");
        await using var db = DbConnection.TaoNguCanhDuLieu();
        var entity = await db.NHA_CUNG_CAPs.FindAsync(id) ?? throw new InvalidOperationException("Nhà cung cấp không còn tồn tại.");
        CatalogConcurrency.KiemTraTrangThaiGoc(entity, originalState);
        if (!active && !string.IsNullOrWhiteSpace(reason))
        {
            var notes = string.IsNullOrWhiteSpace(entity.ghi_chu) ? reason.Trim() : entity.ghi_chu + Environment.NewLine + reason.Trim();
            if (notes.Length > 500)
                throw new InvalidOperationException("Ghi chú hiện tại cộng lý do vượt 500 ký tự. Hãy rút gọn ghi chú trước.");
            entity.ghi_chu = notes;
        }
        entity.trang_thai = active ? "DANG_SU_DUNG" : "NGUNG_SU_DUNG";
        await db.SaveChangesAsync();
    }

    public async Task XoaAsync(int id, string? originalState)
    {
        await using var db = DbConnection.TaoNguCanhDuLieu();
        // FK tiếp tục bảo vệ nếu một máy khác tạo phiếu sau lần kiểm tra này.
        if (await db.PHIEU_NHAPs.AnyAsync(x => x.ma_ncc == id))
            throw new InvalidOperationException("Không thể xóa nhà cung cấp đã có phiếu nhập.");
        var entity = await db.NHA_CUNG_CAPs.FindAsync(id) ?? throw new InvalidOperationException("Nhà cung cấp không còn tồn tại.");
        CatalogConcurrency.KiemTraTrangThaiGoc(entity, originalState);
        db.NHA_CUNG_CAPs.Remove(entity);
        await db.SaveChangesAsync();
    }

    public async Task<List<SupplierReceiptLine>> TaiChiTietPhieuNhapAsync(int id)
    {
        await using var db = DbConnection.TaoNguCanhDuLieu();
        return await db.CT_PHIEU_NHAPs.AsNoTracking()
            .Where(x => x.ma_phieu_nhap == id)
            .OrderBy(x => x.ma_ct_pn)
            .Select(x => new SupplierReceiptLine(x.ma_btNavigation.ma_spNavigation.ten_sp,
                x.ma_btNavigation.ma_ram == null && x.ma_btNavigation.ma_dung_luong == null && x.ma_btNavigation.ma_mau == null ? "Không có biến thể" : (x.ma_btNavigation.ma_ramNavigation == null ? "" : x.ma_btNavigation.ma_ramNavigation.dung_luong_ram) + " / " + (x.ma_btNavigation.ma_dung_luongNavigation == null ? "" : x.ma_btNavigation.ma_dung_luongNavigation.ten_dung_luong) + " / " + (x.ma_btNavigation.ma_mauNavigation == null ? "" : x.ma_btNavigation.ma_mauNavigation.ten_mau),
                x.so_luong, x.don_gia_nhap, x.thanh_tien ?? x.so_luong * x.don_gia_nhap))
            .ToListAsync();
    }
}
