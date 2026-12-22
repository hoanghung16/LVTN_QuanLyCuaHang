using System.Data;
using LVTN_HoangHung.Items;
using LVTN_HoangHung.Models;
using LVTN_HoangHung.Validation;
using Microsoft.EntityFrameworkCore;

namespace LVTN_HoangHung.Data.Repositories;

public interface ISaleRepository
{
    Task<List<SaleVariantItem>> LoadVariantsAsync();
    Task<List<SaleCustomerOption>> LoadCustomersAsync();
    Task<List<SaleInvoiceItem>> LoadHistoryAsync();
    Task<SaleInvoiceItem> LoadAsync(int id);
    Task CheckSerialAsync(string serial, int variantId, int invoiceId);
    Task<SaleInvoiceItem> SaveAsync(SaleInvoiceItem draft, string? expected, string action);
}

public sealed class SaleRepository : ISaleRepository
{
    public async Task<List<SaleVariantItem>> LoadVariantsAsync()
    {
        await using var db = DbConnection.CreateContext();
        await AccessoryStockItems.EnsureAsync(db);
        return await VariantsAsync(db);
    }

    private static async Task<List<SaleVariantItem>> VariantsAsync(AppDbContext db)
    {
        var today = DateOnly.FromDateTime(DateTime.Now);
        var activePrograms = await db.KHUYEN_MAIs.AsNoTracking()
            .Where(x => x.ngay_bat_dau <= today && x.ngay_ket_thuc >= today && x.gia_tri_km > 0)
            .Select(x => new { x.ma_km, x.ten_km, x.loai_km, x.gia_tri_km, x.mo_ta, x.ghi_chu,
                ProductIds = x.CT_KHUYEN_MAIs.Select(p => p.ma_sp).ToList() }).ToListAsync();
        var promotions = activePrograms.Select(x => new
        {
            x.ma_km, x.ten_km, x.loai_km, x.gia_tri_km, x.mo_ta, x.ProductIds,
            Scope = PromotionAudienceCodec.Decode(x.ghi_chu)
        }).ToList();
        var rows = await db.BIEN_THE_SAN_PHAMs.AsNoTracking()
            .Where(x => x.trang_thai == "DANG_KINH_DOANH" && x.ma_spNavigation.trang_thai == "DANG_KINH_DOANH")
            .OrderBy(x => x.ma_bien_the).Select(x => new
            {
                x.ma_bien_the, x.ma_sp, x.gia_ban, x.so_luong_ton,
                Name = x.ma_spNavigation.ten_sp, Brand = x.ma_spNavigation.thuong_hieuNavigation.ten_thuong_hieu,
                Category = x.ma_spNavigation.ma_danh_mucNavigation.ten_danh_muc,
                Ram = x.ma_ramNavigation == null ? null : x.ma_ramNavigation.dung_luong_ram, Capacity = x.ma_dung_luongNavigation == null ? null : x.ma_dung_luongNavigation.ten_dung_luong,
                Color = x.ma_mauNavigation == null ? null : x.ma_mauNavigation.ten_mau
            }).ToListAsync();
        return rows.Select(x =>
        {
            var matches = promotions.Where(p => p.Scope.AllProducts || p.ProductIds.Contains(x.ma_sp)).ToList();
            return new SaleVariantItem
            {
                Id = x.ma_bien_the, ProductId = x.ma_sp, Name = x.Name, Brand = x.Brand, Category = x.Category,
                Description = $"BT{x.ma_bien_the:D3} · {ProductConfiguration.Label(x.Ram, x.Capacity, x.Color)}",
                Stock = x.so_luong_ton, Price = x.gia_ban, RequiresSerial = SaleValidation.RequiresSerial(x.Category),
                AvailablePromotions = matches.OrderBy(p => p.ma_km).Select(p => new SalePromotionOption
                {
                    Id = p.ma_km, Name = p.ten_km, DiscountType = p.loai_km, Value = p.gia_tri_km, Conditions = p.mo_ta ?? "",
                    SpecialType = p.Scope.Audience
                }).ToList()
            };
        }).ToList();
    }

    public async Task<List<SaleCustomerOption>> LoadCustomersAsync()
    {
        await using var db = DbConnection.CreateContext();
        return await db.KHACH_HANGs.AsNoTracking().OrderBy(x => x.ten_kh)
            .Select(x => new SaleCustomerOption(x.ma_kh, x.ten_kh, x.so_dien_thoai ?? "")).ToListAsync();
    }

    private static IQueryable<HOA_DON> Details(IQueryable<HOA_DON> query) => query
        .Include(x => x.ma_khNavigation)
        .Include(x => x.CT_HOA_DONs).ThenInclude(x => x.THIET_BIs)
        .Include(x => x.CT_HOA_DONs).ThenInclude(x => x.ma_bien_theNavigation).ThenInclude(x => x.ma_spNavigation).ThenInclude(x => x.ma_danh_mucNavigation)
        .Include(x => x.CT_HOA_DONs).ThenInclude(x => x.ma_bien_theNavigation).ThenInclude(x => x.ma_ramNavigation)
        .Include(x => x.CT_HOA_DONs).ThenInclude(x => x.ma_bien_theNavigation).ThenInclude(x => x.ma_dung_luongNavigation)
        .Include(x => x.CT_HOA_DONs).ThenInclude(x => x.ma_bien_theNavigation).ThenInclude(x => x.ma_mauNavigation);

    private static SaleInvoiceItem Map(HOA_DON entity) => new()
    {
        Id = entity.ma_hd, Date = entity.ngay_lap, CustomerId = entity.ma_kh,
        CustomerName = entity.ma_khNavigation?.ten_kh ?? "Khách lẻ", CustomerPhone = entity.ma_khNavigation?.so_dien_thoai ?? "",
        Status = entity.trang_thai, Paid = entity.da_thanh_toan,
        Lines = entity.CT_HOA_DONs.OrderBy(x => x.ma_ct_hd).Select(x => new SaleLineItem
        {
            VariantId = x.ma_bien_the, Name = x.ma_bien_theNavigation.ma_spNavigation.ten_sp,
            Description = $"BT{x.ma_bien_the:D3} · {ProductConfiguration.Label(x.ma_bien_theNavigation)}",
            WarrantyMonths = null, Quantity = x.so_luong, Price = x.don_gia_ban, Discount = x.giam_gia, SkipPromotions = x.giam_gia == 0,
            RequiresSerial = SaleValidation.RequiresSerial(x.ma_bien_theNavigation.ma_spNavigation.ma_danh_mucNavigation.ten_danh_muc),
            Serials = x.THIET_BIs.Select(d => d.ma_seri).OrderBy(s => s).ToList()
        }).ToList()
    };

    public async Task<List<SaleInvoiceItem>> LoadHistoryAsync()
    {
        await using var db = DbConnection.CreateContext();
        var result = (await Details(db.HOA_DONs.AsNoTracking()).AsSplitQuery().OrderByDescending(x => x.ngay_lap)
            .ThenByDescending(x => x.ma_hd).ToListAsync()).Select(Map).ToList();
        await SaleWarrantyStorage.ReadAsync(db, result);
        return result;
    }

    public async Task<SaleInvoiceItem> LoadAsync(int id)
    {
        await using var db = DbConnection.CreateContext();
        var result = Map(await Details(db.HOA_DONs.AsNoTracking()).AsSplitQuery().SingleOrDefaultAsync(x => x.ma_hd == id)
            ?? throw new InvalidOperationException("Hóa đơn không còn tồn tại."));
        await SaleWarrantyStorage.ReadAsync(db, new[] { result });
        return result;
    }

    private static void CheckDevice(THIET_BI? device, int variantId, int invoiceId)
    {
        if (device == null) return;
        if (device.ma_bien_the != variantId) throw new InvalidOperationException("Sê-ri thuộc biến thể khác.");
        if (device.trang_thai != "TON_KHO") throw new InvalidOperationException("Thiết bị đã bán hoặc không ở trạng thái có thể bán.");
        if (device.ma_ct_hd != null && device.ma_ct_hdNavigation?.ma_hd != invoiceId)
            throw new InvalidOperationException("Sê-ri đang liên kết với hóa đơn khác. Hãy mở hoặc hủy hóa đơn nháp đó trước.");
    }

    public async Task CheckSerialAsync(string serial, int variantId, int invoiceId)
    {
        serial = SaleValidation.NormalizeSerial(serial);
        if (SaleValidation.Serial(serial) is { } error) throw new InvalidOperationException(error);
        await using var db = DbConnection.CreateContext();
        CheckDevice(await db.THIET_BIs.AsNoTracking().Include(x => x.ma_ct_hdNavigation)
            .SingleOrDefaultAsync(x => x.ma_seri == serial), variantId, invoiceId);
    }

    public async Task<SaleInvoiceItem> SaveAsync(SaleInvoiceItem draft, string? expected, string action)
    {
        if (action is not ("NHAP" or "DA_XAC_NHAN" or "DA_HUY")) throw new InvalidOperationException("Thao tác không hợp lệ.");
        if (action != "DA_HUY" && SaleValidation.Invoice(draft) is { } error) throw new InvalidOperationException(error);
        if (draft.Id == 0 && action != "NHAP") throw new InvalidOperationException("Hãy lưu nháp trước khi xác nhận hóa đơn.");
        if (action == "DA_XAC_NHAN" && draft.Lines.Any(x => x.NeedsPromotionSelection))
            throw new InvalidOperationException("Hóa đơn nháp có tiền giảm đã lưu nhưng không lưu tên chương trình. Hãy sửa dòng hàng để chọn lại khuyến mãi hoặc bỏ giảm trước khi thanh toán.");
        await using var db = DbConnection.CreateContext();
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        await SaleWarrantyStorage.EnsureAsync(db);
        var sessionPromotions = new Dictionary<int, List<SaleAppliedPromotion>>();
        HOA_DON entity;
        if (draft.Id == 0)
        {
            var now = DateTime.Now;
            entity = new HOA_DON { ngay_lap = new DateTime(now.Ticks - now.Ticks % TimeSpan.TicksPerSecond), trang_thai = "NHAP" };
            db.HOA_DONs.Add(entity);
        }
        else
        {
            entity = await Details(db.HOA_DONs.FromSqlInterpolated($"SELECT * FROM dbo.HOA_DON WITH (UPDLOCK, HOLDLOCK) WHERE ma_hd = {draft.Id}"))
                .AsSplitQuery().SingleOrDefaultAsync() ?? throw new InvalidOperationException("Hóa đơn không còn tồn tại.");
            if (entity.trang_thai != "NHAP" || entity.da_thanh_toan) throw new InvalidOperationException("Chỉ được sửa, hủy hoặc xác nhận hóa đơn nháp. Hãy mở lại hóa đơn.");
            var original = Map(entity);
            await SaleWarrantyStorage.ReadAsync(db, new[] { original });
            if (original.Fingerprint != expected) throw new InvalidOperationException("Hóa đơn đã thay đổi trên máy khác. Hãy mở lại từ lịch sử.");
        }

        if (action == "DA_HUY")
        {
            foreach (var device in entity.CT_HOA_DONs.SelectMany(x => x.THIET_BIs).ToList())
            {
                device.ma_ct_hd = null;
                device.ma_ct_hdNavigation = null;
            }
            entity.trang_thai = "DA_HUY";
        }
        else
        {
            if (draft.CustomerId != null && !await db.KHACH_HANGs.AnyAsync(x => x.ma_kh == draft.CustomerId))
                throw new InvalidOperationException("Khách hàng không còn tồn tại.");
            var variants = await VariantsAsync(db);
            var replacements = new List<CT_HOA_DON>();
            var oldDevices = entity.CT_HOA_DONs.SelectMany(x => x.THIET_BIs).ToList();
            var selectedSerials = draft.Lines.SelectMany(x => x.Serials).Select(SaleValidation.NormalizeSerial).ToHashSet(StringComparer.OrdinalIgnoreCase);
            foreach (var device in oldDevices.Where(x => !selectedSerials.Contains(x.ma_seri)))
            {
                device.ma_ct_hd = null;
                device.ma_ct_hdNavigation = null;
            }
            foreach (var line in draft.Lines.OrderBy(x => x.VariantId))
            {
                var variant = variants.SingleOrDefault(x => x.Id == line.VariantId)
                    ?? throw new InvalidOperationException($"{line.Name} đã ngừng kinh doanh. Hãy xóa khỏi hóa đơn.");
                if (variant.RequiresSerial != line.RequiresSerial) throw new InvalidOperationException("Quy tắc quản lý sê-ri đã thay đổi. Hãy chọn lại sản phẩm.");
                if (line.Quantity > variant.Stock) throw new InvalidOperationException($"{line.Name} chỉ còn {variant.Stock} sản phẩm.");
                var applied = SalePromotionPricing.ForLine(variant, line);
                var discount = applied.Sum(p => p.UnitDiscount) * line.Quantity;
                var price = variant.Price;
                if (line.NeedsPromotionSelection)
                {
                    var stored = entity.CT_HOA_DONs.SingleOrDefault(x => x.ma_bien_the == line.VariantId);
                    if (stored == null || stored.so_luong != line.Quantity || stored.don_gia_ban != line.Price || stored.giam_gia != line.Discount)
                        throw new InvalidOperationException("Hãy chọn lại khuyến mãi trước khi thay đổi dòng hàng có tiền giảm đã lưu.");
                    // Lưu nháp chưa được rà soát phải giữ nguyên tiền cũ, không âm thầm xóa giảm giá.
                    price = line.Price;
                    discount = line.Discount;
                    applied.Clear();
                }
                var samePrograms = line.Promotions.OrderBy(p => p.Id).SequenceEqual(applied);
                if (action == "DA_XAC_NHAN" && (line.Price != variant.Price || line.Discount != discount || !samePrograms))
                    throw new InvalidOperationException("Giá hoặc khuyến mãi đã thay đổi. Hãy lưu nháp để cập nhật, kiểm tra tổng tiền rồi xác nhận lại.");
                if (action == "DA_XAC_NHAN")
                {
                    var affected = await db.BIEN_THE_SAN_PHAMs.Where(x => x.ma_bien_the == line.VariantId && x.so_luong_ton >= line.Quantity)
                        .ExecuteUpdateAsync(s => s.SetProperty(x => x.so_luong_ton, x => x.so_luong_ton - line.Quantity));
                    if (affected != 1) throw new InvalidOperationException("Tồn kho vừa thay đổi. Hãy tải lại trước khi bán.");
                }
                var detail = new CT_HOA_DON { ma_bien_the = line.VariantId, so_luong = line.Quantity, don_gia_ban = price, giam_gia = discount };
                sessionPromotions[line.VariantId] = applied;
                foreach (var raw in line.Serials.OrderBy(x => x, StringComparer.OrdinalIgnoreCase))
                {
                    var serial = SaleValidation.NormalizeSerial(raw);
                    var device = await db.THIET_BIs.FromSqlInterpolated($"SELECT * FROM dbo.THIET_BI WITH (UPDLOCK, HOLDLOCK) WHERE ma_seri = {serial}")
                        .Include(x => x.ma_ct_hdNavigation).SingleOrDefaultAsync();
                    CheckDevice(device, variant.Id, entity.ma_hd);
                    if (device == null)
                    {
                        device = new THIET_BI { ma_seri = serial, ma_bien_the = variant.Id, trang_thai = "TON_KHO" };
                        db.THIET_BIs.Add(device);
                    }
                    device.ma_ct_hdNavigation = detail;
                    device.trang_thai = action == "DA_XAC_NHAN" ? "DA_BAN" : "TON_KHO";
                    detail.THIET_BIs.Add(device);
                }
                replacements.Add(detail);
            }
            // Di chuyển liên kết thiết bị trước khi xóa các dòng cũ để không mất sê-ri.
            var oldLines = entity.CT_HOA_DONs.ToList();
            foreach (var replacement in replacements) entity.CT_HOA_DONs.Add(replacement);
            await db.SaveChangesAsync();
            db.CT_HOA_DONs.RemoveRange(oldLines);
            foreach (var oldLine in oldLines) entity.CT_HOA_DONs.Remove(oldLine);
            entity.ma_kh = draft.CustomerId;
            entity.tong_tien_hang = replacements.Sum(x => x.so_luong * x.don_gia_ban);
            entity.tong_tien_giam = replacements.Sum(x => x.giam_gia);
            entity.tong_thanh_toan = entity.tong_tien_hang - entity.tong_tien_giam;
            entity.trang_thai = action;
            entity.da_thanh_toan = action == "DA_XAC_NHAN";
        }
        await db.SaveChangesAsync();
        if (action != "DA_HUY")
            await SaleWarrantyStorage.WriteAsync(db, entity.ma_hd, draft.Lines, action == "DA_XAC_NHAN", DateTime.Today);
        // Nạp kết quả trước commit: lỗi đọc sẽ rollback thay vì báo lưu thất bại sau khi đã ghi.
        var result = Map(await Details(db.HOA_DONs).AsSplitQuery().SingleAsync(x => x.ma_hd == entity.ma_hd));
        await SaleWarrantyStorage.ReadAsync(db, new[] { result });
        await transaction.CommitAsync();
        // Chỉ giữ lựa chọn trong phiên đang bán; CSDL chỉ ghi tổng tiền giảm hiện có.
        foreach (var line in result.Lines)
            if (sessionPromotions.TryGetValue(line.VariantId, out var selected))
            {
                line.Promotions.AddRange(selected);
                line.SkipPromotions = draft.Lines.Single(x => x.VariantId == line.VariantId).SkipPromotions;
            }
        return result;
    }
}
