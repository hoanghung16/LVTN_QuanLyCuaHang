using System.Data;
using LVTN_HoangHung.Items;
using LVTN_HoangHung.Models;
using LVTN_HoangHung.Validation;
using Microsoft.EntityFrameworkCore;

namespace LVTN_HoangHung.Data.Repositories;

public interface IWarrantyRepository
{
    Task<List<WarrantyItem>> LoadAsync();
    Task<WarrantyDeviceItem?> FindDeviceAsync(string serial);
    Task<List<WarrantyItem>> HistoryAsync(string serial);
    Task<int> SaveAsync(WarrantyItem item);
}

public sealed class WarrantyRepository : IWarrantyRepository
{
    private static IQueryable<THIET_BI> Devices(AppDbContext db) => db.THIET_BIs
        .Include(x => x.ma_bien_theNavigation).ThenInclude(x => x.ma_spNavigation)
        .Include(x => x.ma_bien_theNavigation).ThenInclude(x => x.ma_ramNavigation)
        .Include(x => x.ma_bien_theNavigation).ThenInclude(x => x.ma_dung_luongNavigation)
        .Include(x => x.ma_bien_theNavigation).ThenInclude(x => x.ma_mauNavigation)
        .Include(x => x.ma_ct_hdNavigation).ThenInclude(x => x!.ma_hdNavigation).ThenInclude(x => x.ma_khNavigation);

    private static WarrantyDeviceItem MapDevice(THIET_BI device)
    {
        var variant = device.ma_bien_theNavigation;
        var invoice = device.ma_ct_hdNavigation?.ma_hdNavigation;
        var customer = invoice?.ma_khNavigation;
        return new WarrantyDeviceItem
        {
            Serial = device.ma_seri, Status = device.trang_thai,
            Product = string.Join(" · ", new[] { variant.ma_spNavigation.ten_sp,
                variant.ma_ramNavigation?.dung_luong_ram, variant.ma_dung_luongNavigation?.ten_dung_luong,
                variant.ma_mauNavigation?.ten_mau }.Where(x => !string.IsNullOrWhiteSpace(x))),
            Customer = customer?.ten_kh ?? "Khách lẻ / chưa có thông tin", Phone = customer?.so_dien_thoai ?? "",
            Invoice = invoice == null ? "Không có hóa đơn" : $"HD{invoice.ngay_lap:yyMMdd}-{invoice.ma_hd:D3}"
        };
    }

    private static WarrantyItem Map(PHIEU_BAO_HANH entity, WarrantyDeviceItem? device = null) => new()
    {
        Id = entity.ma_phieu_bh, Serial = entity.ma_seri, Device = device,
        ReceivedDate = entity.ngay_tiep_nhan.ToDateTime(TimeOnly.MinValue),
        DueDate = entity.ngay_hen_tra?.ToDateTime(TimeOnly.MinValue),
        ReturnedDate = entity.ngay_tra?.ToDateTime(TimeOnly.MinValue),
        Problem = entity.mo_ta_loi, Resolution = entity.noi_dung_xu_ly ?? "",
        Status = entity.trang_thai, Notes = entity.ghi_chu ?? "", OriginalState = CatalogConcurrency.Capture(entity)
    };

    public async Task<List<WarrantyItem>> LoadAsync()
    {
        await using var db = DbConnection.CreateContext();
        var receipts = await db.PHIEU_BAO_HANHs.AsNoTracking()
            .OrderByDescending(x => x.ngay_tiep_nhan).ThenByDescending(x => x.ma_phieu_bh).ToListAsync();
        var serials = receipts.Select(x => x.ma_seri).Distinct().ToList();
        var devices = await Devices(db).AsNoTracking().Where(x => serials.Contains(x.ma_seri)).ToListAsync();
        var lookup = devices.ToDictionary(x => x.ma_seri, MapDevice, StringComparer.OrdinalIgnoreCase);
        await ReadWarrantyDatesAsync(db, lookup);
        return receipts.Select(x => Map(x, lookup.GetValueOrDefault(x.ma_seri))).ToList();
    }

    public async Task<WarrantyDeviceItem?> FindDeviceAsync(string serial)
    {
        await using var db = DbConnection.CreateContext();
        var device = await Devices(db).AsNoTracking().SingleOrDefaultAsync(x => x.ma_seri == serial.Trim());
        if (device == null) return null;
        var result = MapDevice(device);
        await ReadWarrantyDatesAsync(db, new Dictionary<string, WarrantyDeviceItem>(StringComparer.OrdinalIgnoreCase) { [result.Serial] = result });
        return result;
    }

    // Hai cột tùy chọn có trong script mới, nhưng một số CSDL cũ chưa có.
    // Không thêm vào model EF để các module đang chạy vẫn đọc được CSDL cũ.
    private static async Task ReadWarrantyDatesAsync(AppDbContext db, Dictionary<string, WarrantyDeviceItem> devices)
    {
        if (devices.Count == 0) return;
        await db.Database.OpenConnectionAsync();
        await using var command = db.Database.GetDbConnection().CreateCommand();
        command.CommandText = "SELECT CASE WHEN COL_LENGTH('dbo.THIET_BI', 'ngay_bat_dau_bao_hanh') IS NOT NULL AND COL_LENGTH('dbo.THIET_BI', 'ngay_ket_thuc_bao_hanh') IS NOT NULL THEN 1 ELSE 0 END";
        if (Convert.ToInt32(await command.ExecuteScalarAsync()) != 1) return;
        command.CommandText = "SELECT CASE WHEN COL_LENGTH('dbo.CT_HOA_DON', 'so_thang_bao_hanh') IS NULL THEN 0 ELSE 1 END";
        var hasMonths = Convert.ToInt32(await command.ExecuteScalarAsync()) == 1;
        command.CommandText = "SELECT t.ma_seri, t.ngay_bat_dau_bao_hanh, t.ngay_ket_thuc_bao_hanh, " +
            (hasMonths ? "c.so_thang_bao_hanh" : "CAST(NULL AS int)") +
            " FROM dbo.THIET_BI t LEFT JOIN dbo.CT_HOA_DON c ON c.ma_ct_hd=t.ma_ct_hd";
        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            if (!devices.TryGetValue(reader.GetString(0), out var device)) continue;
            device.WarrantyMonths = reader.IsDBNull(3) ? null : reader.GetInt32(3);
            device.WarrantyStart = reader.IsDBNull(1) ? null : reader.GetDateTime(1);
            device.WarrantyEnd = reader.IsDBNull(2) ? null : reader.GetDateTime(2);
        }
    }

    public async Task<List<WarrantyItem>> HistoryAsync(string serial)
    {
        await using var db = DbConnection.CreateContext();
        var rows = await db.PHIEU_BAO_HANHs.AsNoTracking().Where(x => x.ma_seri == serial.Trim())
            .OrderByDescending(x => x.ngay_tiep_nhan).ThenByDescending(x => x.ma_phieu_bh).ToListAsync();
        return rows.Select(x => Map(x)).ToList();
    }

    public async Task<int> SaveAsync(WarrantyItem item)
    {
        if (WarrantyValidation.Validate(item) is { } error) throw new InvalidOperationException(error);
        await using var db = DbConnection.CreateContext();
        // Giữ việc kiểm tra phiếu trùng và cập nhật thiết bị trong cùng giao dịch.
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var device = await db.THIET_BIs.Include(x => x.ma_ct_hdNavigation).ThenInclude(x => x!.ma_hdNavigation)
            .SingleOrDefaultAsync(x => x.ma_seri == item.Serial.Trim())
            ?? throw new InvalidOperationException("Không tìm thấy mã sê-ri. Hãy tra cứu lại thiết bị.");
        PHIEU_BAO_HANH entity;
        if (item.Id == 0)
        {
            if (device.trang_thai is "HUY" or "HONG") throw new InvalidOperationException("Thiết bị đã hủy hoặc hỏng, không thể tiếp nhận bảo hành.");
            entity = new PHIEU_BAO_HANH { ma_seri = device.ma_seri };
            db.PHIEU_BAO_HANHs.Add(entity);
        }
        else
        {
            entity = await db.PHIEU_BAO_HANHs.SingleOrDefaultAsync(x => x.ma_phieu_bh == item.Id)
                ?? throw new InvalidOperationException("Phiếu không còn tồn tại. Hãy tải lại.");
            CatalogConcurrency.EnsureUnchanged(entity, item.OriginalState);
            if (!WarrantyValidation.IsActive(entity.trang_thai)) throw new InvalidOperationException("Phiếu đã trả hoặc hủy không được chỉnh sửa.");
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
        if (WarrantyValidation.IsActive(item.Status)) device.trang_thai = "DANG_BAO_HANH";
        else if (device.trang_thai == "DANG_BAO_HANH")
            device.trang_thai = device.ma_ct_hdNavigation?.ma_hdNavigation.trang_thai == "DA_XAC_NHAN" ? "DA_BAN" : "TON_KHO";
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        return entity.ma_phieu_bh;
    }
}
