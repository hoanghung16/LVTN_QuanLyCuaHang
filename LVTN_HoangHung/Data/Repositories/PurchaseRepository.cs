using System.Data;
using LVTN_HoangHung.Items;
using LVTN_HoangHung.Models;
using LVTN_HoangHung.Validation;
using Microsoft.EntityFrameworkCore;

namespace LVTN_HoangHung.Data.Repositories;

public sealed class PurchaseRepository
{
    public async Task<List<PurchaseVariantItem>> LoadVariantsAsync()
    {
        await using var db = DbConnection.CreateContext();
        await AccessoryStockItems.EnsureAsync(db);
        var rows = await db.BIEN_THE_SAN_PHAMs.AsNoTracking()
            .OrderBy(x => x.ma_bien_the)
            .Select(x => new
            {
                x.ma_bien_the,
                x.ma_sp,
                Name = x.ma_spNavigation.ten_sp,
                Color = x.ma_mauNavigation == null ? null : x.ma_mauNavigation.ten_mau,
                Ram = x.ma_ramNavigation == null ? null : x.ma_ramNavigation.dung_luong_ram,
                Capacity = x.ma_dung_luongNavigation == null ? null : x.ma_dung_luongNavigation.ten_dung_luong,
                x.so_luong_ton,
                x.trang_thai,
                ProductStatus = x.ma_spNavigation.trang_thai
            })
            .ToListAsync();
        return rows.Select(x => new PurchaseVariantItem
        {
            Id = x.ma_bien_the,
            Name = x.Name,
            Description = $"BT{x.ma_bien_the:D3} · SP{x.ma_sp:D3} · {ProductConfiguration.Label(x.Ram, x.Capacity, x.Color)}",
            Stock = x.so_luong_ton,
            IsActive = x.trang_thai == "DANG_KINH_DOANH" && x.ProductStatus == "DANG_KINH_DOANH"
        })
            .ToList();
    }

    private static IQueryable<PHIEU_NHAP> WithDetails(IQueryable<PHIEU_NHAP> query) => query
        .Include(x => x.ma_nccNavigation)
        .Include(x => x.CT_PHIEU_NHAPs)
        .ThenInclude(x => x.ma_btNavigation)
        .ThenInclude(x => x.ma_spNavigation)
        .Include(x => x.CT_PHIEU_NHAPs)
        .ThenInclude(x => x.ma_btNavigation)
        .ThenInclude(x => x.ma_mauNavigation)
        .Include(x => x.CT_PHIEU_NHAPs)
        .ThenInclude(x => x.ma_btNavigation)
        .ThenInclude(x => x.ma_ramNavigation)
        .Include(x => x.CT_PHIEU_NHAPs)
        .ThenInclude(x => x.ma_btNavigation)
        .ThenInclude(x => x.ma_dung_luongNavigation);

    private static PurchaseReceiptItem Map(PHIEU_NHAP x) => new()
    {
        Id = x.ma_phieu_nhap,
        SupplierId = x.ma_ncc,
        SupplierName = x.ma_nccNavigation.ten_ncc,
        SupplierPhone = x.ma_nccNavigation.so_dien_thoai ?? "",
        SupplierEmail = x.ma_nccNavigation.email ?? "",
        SupplierAddress = x.ma_nccNavigation.dia_chi ?? "",
        Date = x.ngay_nhap.ToDateTime(TimeOnly.MinValue),
        Paid = x.da_thanh_toan,
        Status = x.trang_thai,
        Notes = x.ghi_chu ?? "",
        Lines = x.CT_PHIEU_NHAPs.OrderBy(l => l.ma_ct_pn)
            .Select(l => new PurchaseLineItem
        {
            VariantId = l.ma_bt,
            Name = l.ma_btNavigation.ma_spNavigation.ten_sp,
            Description = $"BT{l.ma_bt:D3} · SP{l.ma_btNavigation.ma_sp:D3} · {ProductConfiguration.Label(l.ma_btNavigation)}",
            Quantity = l.so_luong,
            Price = l.don_gia_nhap
        })
            .ToList()
    };

    public async Task<List<PurchaseReceiptItem>> LoadHistoryAsync()
    {
        await using var db = DbConnection.CreateContext();
        return (await WithDetails(db.PHIEU_NHAPs.AsNoTracking())
            .OrderByDescending(x => x.ngay_nhap)
            .ThenByDescending(x => x.ma_phieu_nhap)
            .ToListAsync()).Select(Map)
            .ToList();
    }

    public async Task<PurchaseReceiptItem> LoadAsync(int id)
    {
        await using var db = DbConnection.CreateContext();
        return Map(await WithDetails(db.PHIEU_NHAPs.AsNoTracking()).SingleOrDefaultAsync(x => x.ma_phieu_nhap == id)
            ?? throw new InvalidOperationException("Phiếu nhập không còn tồn tại."));
    }

    public async Task<PurchaseReceiptItem> SaveAsync(PurchaseReceiptItem draft, string? expected, string action)
    {
        if (action is not ("NHAP" or "DA_XAC_NHAN" or "DA_HUY"))
            throw new InvalidOperationException("Thao tác không hợp lệ.");
        if (action != "DA_HUY" && PurchaseValidation.Receipt(draft, action == "DA_XAC_NHAN") is { } error)
            throw new InvalidOperationException(error);
        if (draft.Notes.Length > 500)
            throw new InvalidOperationException("Ghi chú tối đa 500 ký tự, bao gồm lý do hủy.");
        await using var db = DbConnection.CreateContext();
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        PHIEU_NHAP entity;
        if (draft.Id == 0)
        {
            if (action == "DA_HUY")
                throw new InvalidOperationException("Phiếu chưa lưu không cần hủy. Hãy tạo phiếu mới để bỏ bản đang nhập.");
            entity = new PHIEU_NHAP();
            db.PHIEU_NHAPs.Add(entity);
        }
        else
        {
            // Update lock serializes confirm/cancel/edit across LAN clients.
            entity = await WithDetails(db.PHIEU_NHAPs.FromSqlInterpolated($"SELECT * FROM dbo.PHIEU_NHAP WITH (UPDLOCK, HOLDLOCK) WHERE ma_phieu_nhap = {draft.Id}"))
                .SingleOrDefaultAsync() ?? throw new InvalidOperationException("Phiếu không còn tồn tại.");
            if (entity.trang_thai != "NHAP")
                throw new InvalidOperationException("Chỉ được sửa, xác nhận hoặc hủy phiếu Nháp. Hãy mở lại phiếu để xem trạng thái mới nhất.");
            if (Map(entity).Fingerprint != expected)
                throw new InvalidOperationException("Phiếu đã được thay đổi trên máy khác. Hãy mở lại phiếu trước khi tiếp tục.");
        }

        if (action == "DA_HUY")
        {
            // Keep persisted details and header when cancelling; only append the supplied reason.
            entity.ghi_chu = draft.Notes;
        }
        else
        {
            if (!await db.NHA_CUNG_CAPs.AnyAsync(x => x.ma_ncc == draft.SupplierId && x.trang_thai == "DANG_SU_DUNG"))
                throw new InvalidOperationException("Nhà cung cấp đã ngừng sử dụng hoặc không tồn tại.");
            foreach (var line in draft.Lines.OrderBy(x => x.VariantId))
            {
                var variant = await db.BIEN_THE_SAN_PHAMs.Include(x => x.ma_spNavigation)
                    .SingleOrDefaultAsync(x => x.ma_bien_the == line.VariantId);
                if (variant is null || variant.trang_thai != "DANG_KINH_DOANH" || variant.ma_spNavigation.trang_thai != "DANG_KINH_DOANH")
                    throw new InvalidOperationException($"Biến thể BT{line.VariantId:D3} hoặc sản phẩm đã ngừng kinh doanh.");
                if (action == "DA_XAC_NHAN")
                {
                    if ((long)variant.so_luong_ton + line.Quantity > int.MaxValue)
                        throw new InvalidOperationException("Số lượng tồn vượt giới hạn lưu trữ.");
                    await db.BIEN_THE_SAN_PHAMs.Where(x => x.ma_bien_the == line.VariantId)
                        .ExecuteUpdateAsync(s => s.SetProperty(x => x.so_luong_ton, x => x.so_luong_ton + line.Quantity));
                }
            }
            entity.ma_ncc = draft.SupplierId;
            entity.ngay_nhap = DateOnly.FromDateTime(draft.Date);
            entity.da_thanh_toan = draft.Paid;
            entity.ghi_chu = draft.Notes.Trim();
            entity.tong_tien = draft.Total;
            db.CT_PHIEU_NHAPs.RemoveRange(entity.CT_PHIEU_NHAPs);
            entity.CT_PHIEU_NHAPs = draft.Lines.Select(x => new CT_PHIEU_NHAP { ma_bt = x.VariantId, so_luong = x.Quantity, don_gia_nhap = x.Price })
                .ToList();
        }
        entity.trang_thai = action;
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        // Return committed state without a second network request that could fail after commit.
        return new PurchaseReceiptItem
        {
            Id = entity.ma_phieu_nhap,
            SupplierId = entity.ma_ncc,
            Date = entity.ngay_nhap.ToDateTime(TimeOnly.MinValue),
            Paid = entity.da_thanh_toan,
            Status = action,
            Notes = entity.ghi_chu ?? "",
            SupplierName = action == "DA_HUY" ? entity.ma_nccNavigation.ten_ncc : draft.SupplierName,
            Lines = action == "DA_HUY" ? Map(entity).Lines : draft.Lines.ToList()
        };
    }

    // Thanh toán độc lập với nhập kho: chỉ ghi cột da_thanh_toan.
    public async Task<PurchaseReceiptItem> SetPaymentAsync(int id, bool paid, string expected)
    {
        await using var db = DbConnection.CreateContext();
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var entity = await WithDetails(db.PHIEU_NHAPs.FromSqlInterpolated(
            $"SELECT * FROM dbo.PHIEU_NHAP WITH (UPDLOCK, HOLDLOCK) WHERE ma_phieu_nhap = {id}"))
            .SingleOrDefaultAsync() ?? throw new InvalidOperationException("Phiếu không còn tồn tại.");
        var current = Map(entity);
        if (PurchaseValidation.Payment(current, expected) is { } error)
            throw new InvalidOperationException(error);
        entity.da_thanh_toan = paid;
        await db.SaveChangesAsync();
        var result = Map(entity);
        await transaction.CommitAsync();
        return result;
    }
}
