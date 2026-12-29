using System.Data;
using LVTN_HoangHung.Items;
using LVTN_HoangHung.Models;
using LVTN_HoangHung.Validation;
using Microsoft.EntityFrameworkCore;

namespace LVTN_HoangHung.Data.Repositories;

public interface IWarrantyRepository
{
    Task<List<WarrantyItem>> TaiDuLieuAsync();
    Task<WarrantyDeviceItem?> TimThietBiAsync(string serial);
    Task<List<WarrantyItem>> TaiLichSuAsync(string serial);
    Task<int> LuuAsync(WarrantyItem item);
}

public sealed class WarrantyRepository : IWarrantyRepository
{
    private static IQueryable<THIET_BI> TruyVanThietBi(AppDbContext db) => db.THIET_BIs
        .Include(x => x.ma_bien_theNavigation).ThenInclude(x => x.ma_spNavigation)
        .Include(x => x.ma_bien_theNavigation).ThenInclude(x => x.ma_ramNavigation)
        .Include(x => x.ma_bien_theNavigation).ThenInclude(x => x.ma_dung_luongNavigation)
        .Include(x => x.ma_bien_theNavigation).ThenInclude(x => x.ma_mauNavigation)
        .Include(x => x.ma_ct_hdNavigation).ThenInclude(x => x!.ma_hdNavigation).ThenInclude(x => x.ma_khNavigation)
        .Include(x => x.ma_ct_hdNavigation).ThenInclude(x => x!.ma_hdNavigation).ThenInclude(x => x.Payments);

    private static WarrantyDeviceItem ChuyenThanhThietBiBaoHanh(THIET_BI device, DateTime today)
    {
        var variant = device.ma_bien_theNavigation;
        var invoice = device.ma_ct_hdNavigation?.ma_hdNavigation;
        var customer = invoice?.ma_khNavigation;
        return new WarrantyDeviceItem
        {
            Serial = device.ma_seri, Status = device.trang_thai, ServerDate = today.Date,
            Confirmed = invoice is { trang_thai: "DA_XAC_NHAN" } &&
                (invoice.Payments.Where(p => p.trang_thai == PaymentItem.Success).Sum(p => p.so_tien) == invoice.tong_tien - invoice.tien_giam
                 || invoice.Payments.Any(p => p.phuong_thuc == SalePayment.Finance && p.trang_thai == PaymentItem.Waiting))
                && device.ma_ct_hdNavigation?.ma_bien_the == device.ma_bien_the,
            SaleDate = invoice?.ngay_xac_nhan ?? invoice?.ngay_lap,
            WarrantyMonths = device.ma_ct_hdNavigation?.so_thang_bao_hanh,
            WarrantyStart = device.ngay_bat_dau_bao_hanh?.ToDateTime(TimeOnly.MinValue),
            WarrantyEnd = device.ngay_ket_thuc_bao_hanh?.ToDateTime(TimeOnly.MinValue),
            Product = string.Join(" · ", new[] { variant.ma_spNavigation.ten_sp,
                variant.ma_ramNavigation?.dung_luong_ram, variant.ma_dung_luongNavigation?.ten_dung_luong,
                variant.ma_mauNavigation?.ten_mau }.Where(x => !string.IsNullOrWhiteSpace(x))),
            Customer = customer?.ten_kh ?? "Chưa có thông tin khách hàng", Phone = customer?.so_dien_thoai ?? "",
            Invoice = invoice == null ? "Không có hóa đơn" : $"HD{invoice.ngay_lap:yyMMdd}-{invoice.ma_hd:D3}"
        };
    }

    private static WarrantyItem ChuyenThanhPhieuBaoHanh(PHIEU_BAO_HANH entity, WarrantyDeviceItem? device = null) => new()
    {
        Id = entity.ma_phieu_bh, Serial = entity.ma_seri, Device = device,
        ReceivedDate = entity.ngay_tiep_nhan.ToDateTime(TimeOnly.MinValue),
        DueDate = entity.ngay_hen_tra?.ToDateTime(TimeOnly.MinValue),
        ReturnedDate = entity.ngay_tra?.ToDateTime(TimeOnly.MinValue),
        Problem = entity.mo_ta_loi, Resolution = entity.noi_dung_xu_ly ?? "",
        Status = entity.trang_thai, Notes = entity.ghi_chu ?? "", OriginalState = CatalogConcurrency.GhiNhanTrangThai(entity)
    };

    public async Task<List<WarrantyItem>> TaiDuLieuAsync()
    {
        await using var db = DbConnection.TaoNguCanhDuLieu();
        var receipts = await db.PHIEU_BAO_HANHs.AsNoTracking()
            .OrderByDescending(x => x.ngay_tiep_nhan).ThenByDescending(x => x.ma_phieu_bh).ToListAsync();
        var serials = receipts.Select(x => x.ma_seri).Distinct().ToList();
        var devices = await TruyVanThietBi(db).AsNoTracking().Where(x => serials.Contains(x.ma_seri)).ToListAsync();
        var today = await DbConnection.LayGioMayChuAsync(db);
        var lookup = devices.ToDictionary(x => x.ma_seri, x => ChuyenThanhThietBiBaoHanh(x, today), StringComparer.OrdinalIgnoreCase);
        return receipts.Select(x => ChuyenThanhPhieuBaoHanh(x, lookup.GetValueOrDefault(x.ma_seri))).ToList();
    }

    public async Task<WarrantyDeviceItem?> TimThietBiAsync(string serial)
    {
        await using var db = DbConnection.TaoNguCanhDuLieu();
        var device = await TruyVanThietBi(db).AsNoTracking().SingleOrDefaultAsync(x => x.ma_seri == serial.Trim());
        if (device == null) return null;
        return ChuyenThanhThietBiBaoHanh(device, await DbConnection.LayGioMayChuAsync(db));
    }

    public async Task<List<WarrantyItem>> TaiLichSuAsync(string serial)
    {
        await using var db = DbConnection.TaoNguCanhDuLieu();
        var rows = await db.PHIEU_BAO_HANHs.AsNoTracking().Where(x => x.ma_seri == serial.Trim())
            .OrderByDescending(x => x.ngay_tiep_nhan).ThenByDescending(x => x.ma_phieu_bh).ToListAsync();
        return rows.Select(x => ChuyenThanhPhieuBaoHanh(x)).ToList();
    }

    public async Task<int> LuuAsync(WarrantyItem item)
    {
        if (WarrantyValidation.KiemTraHopLe(item) is { } error) throw new InvalidOperationException(error);
        await using var db = DbConnection.TaoNguCanhDuLieu();
        // Giữ việc kiểm tra phiếu trùng và cập nhật thiết bị trong cùng giao dịch.
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var serial = item.Serial.Trim();
        var device = await db.THIET_BIs
            .FromSqlInterpolated($"SELECT * FROM dbo.THIET_BI WITH (UPDLOCK,HOLDLOCK) WHERE ma_seri={serial}")
            .Include(x => x.ma_bien_theNavigation).ThenInclude(x => x.ma_spNavigation)
            .Include(x => x.ma_ct_hdNavigation).ThenInclude(x => x!.ma_hdNavigation).ThenInclude(x => x.Payments)
            .SingleOrDefaultAsync() ?? throw new InvalidOperationException("Không tìm thấy mã sê-ri. Hãy tra cứu lại thiết bị.");
        var today = (await DbConnection.LayGioMayChuAsync(db)).Date;
        if (item.ReturnedDate?.Date > today) throw new InvalidOperationException("Ngày trả không được ở tương lai.");
        PHIEU_BAO_HANH entity;
        if (item.Id == 0)
        {
            if (item.Status != "TIEP_NHAN") throw new InvalidOperationException("Phiếu mới phải ở trạng thái Tiếp nhận.");
            if (WarrantyValidation.LayLoiTiepNhan(ChuyenThanhThietBiBaoHanh(device, today), item.ReceivedDate!.Value) is { } invalid)
                throw new InvalidOperationException(invalid);
            entity = new PHIEU_BAO_HANH { ma_seri = device.ma_seri };
            db.PHIEU_BAO_HANHs.Add(entity);
        }
        else
        {
            entity = await db.PHIEU_BAO_HANHs.SingleOrDefaultAsync(x => x.ma_phieu_bh == item.Id)
                ?? throw new InvalidOperationException("Phiếu không còn tồn tại. Hãy tải lại.");
            CatalogConcurrency.KiemTraTrangThaiGoc(entity, item.OriginalState);
            if (entity.ngay_tiep_nhan != DateOnly.FromDateTime(item.ReceivedDate!.Value))
                throw new InvalidOperationException("Không được đổi ngày tiếp nhận của phiếu đã lưu.");
            if (!WarrantyValidation.DangXuLy(entity.trang_thai)) throw new InvalidOperationException("Phiếu đã trả hoặc hủy không được chỉnh sửa.");
            if (entity.ma_seri != device.ma_seri) throw new InvalidOperationException("Không được đổi sê-ri của phiếu đã lưu.");
        }
        if (await db.PHIEU_BAO_HANHs.AnyAsync(x => x.ma_seri == device.ma_seri && x.ma_phieu_bh != item.Id
            && (x.trang_thai == "TIEP_NHAN" || x.trang_thai == "DANG_XU_LY" || x.trang_thai == "DA_XU_LY")))
            throw new InvalidOperationException("Thiết bị đang có phiếu bảo hành chưa kết thúc. Hãy xử lý phiếu hiện tại trước.");
        entity.ngay_tiep_nhan = DateOnly.FromDateTime(item.ReceivedDate!.Value);
        entity.ngay_hen_tra = item.DueDate is { } due ? DateOnly.FromDateTime(due) : null;
        entity.ngay_tra = item.ReturnedDate is { } returned ? DateOnly.FromDateTime(returned) : null;
        entity.mo_ta_loi = item.Problem.Trim();
        entity.noi_dung_xu_ly = item.Resolution.Trim();
        entity.ghi_chu = item.Notes.Trim();
        entity.trang_thai = item.Status;
        if (WarrantyValidation.DangXuLy(item.Status)) device.trang_thai = "DANG_BAO_HANH";
        else if (device.trang_thai == "DANG_BAO_HANH")
            device.trang_thai = device.ma_ct_hdNavigation?.ma_hdNavigation.trang_thai == "DA_XAC_NHAN" ? "DA_BAN" : "TON_KHO";
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        return entity.ma_phieu_bh;
    }
}
