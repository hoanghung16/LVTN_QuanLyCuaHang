using System.Data;
using LVTN_HoangHung.Items;
using LVTN_HoangHung.Models;
using LVTN_HoangHung.Services;
using LVTN_HoangHung.Validation;
using Microsoft.EntityFrameworkCore;

namespace LVTN_HoangHung.Data.Repositories;

public interface ISaleRepository
{
    Task<List<SaleVariantItem>> TaiBienTheAsync();
    Task<List<SaleCustomerOption>> TaiKhachHangAsync();
    Task<List<SaleInvoiceItem>> TaiLichSuAsync();
    Task<SaleInvoiceItem> TaiDuLieuAsync(int id);
    Task KiemTraSeriAsync(string serial, int variantId, int invoiceId);
    Task<SaleInvoiceItem> LuuAsync(SaleInvoiceItem draft, string? expected, string action);
    Task<SaleInvoiceItem> CapNhatThanhToanAsync(int id, string expected, int paymentId, string state, string? bankCode,
        DateTime? receivedAt = null);
    Task<SaleInvoiceItem> ThuBuAsync(int id, string expected, IReadOnlyList<PaymentItem> rows);
}

public sealed partial class SaleRepository(UserSession? session = null) : ISaleRepository
{
    private async Task<string> LayNguoiBanAsync(AppDbContext db)
    {
        if (session == null) throw new InvalidOperationException("Hãy đăng nhập trước khi ghi hóa đơn.");
        return await db.Accounts.Where(x => x.ma_tk == session.Id && x.trang_thai)
            .Select(x => x.ho_ten).SingleOrDefaultAsync()
            ?? throw new InvalidOperationException("Tài khoản không còn hoạt động. Hãy đăng xuất và liên hệ quản lý.");
    }

    public async Task<List<SaleVariantItem>> TaiBienTheAsync()
    {
        await using var db = DbConnection.TaoNguCanhDuLieu();
        return await TruyVanBienTheAsync(db);
    }

    private static async Task<List<SaleVariantItem>> TruyVanBienTheAsync(AppDbContext db, int[]? ids = null)
    {
        var today = DateOnly.FromDateTime(DateTime.Now);
        var activePrograms = await db.KHUYEN_MAIs.AsNoTracking()
            .Where(x => x.ngay_bat_dau <= today && x.ngay_ket_thuc >= today && x.gia_tri_km > 0)
            .Select(x => new { x.ma_km, x.ten_km, x.loai_km, x.gia_tri_km, x.mo_ta, x.ghi_chu,
                ProductIds = x.CT_KHUYEN_MAIs.Select(p => p.ma_sp).ToList() }).ToListAsync();
        var promotions = activePrograms.Select(x => new
        {
            x.ma_km, x.ten_km, x.loai_km, x.gia_tri_km, x.mo_ta, x.ProductIds,
            Scope = PromotionAudienceCodec.GiaiMa(x.ghi_chu)
        }).ToList();
        var variants = db.BIEN_THE_SAN_PHAMs.AsNoTracking();
        if (ids != null) variants = variants.Where(x => ids.Contains(x.ma_bien_the));
        var rows = await variants
            .Where(x => x.trang_thai == "DANG_KINH_DOANH" && x.ma_spNavigation.trang_thai == "DANG_KINH_DOANH")
            .OrderBy(x => x.ma_bien_the).Select(x => new
            {
                x.ma_bien_the, x.ma_sp, x.gia_ban, x.so_luong_ton,
                x.ma_spNavigation.quan_ly_seri,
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
                Description = $"BT{x.ma_bien_the:D3} · {ProductConfiguration.LayTenCauHinh(x.Ram, x.Capacity, x.Color)}",
                Stock = x.so_luong_ton, Price = x.gia_ban, RequiresSerial = x.quan_ly_seri,
                AvailablePromotions = matches.OrderBy(p => p.ma_km).Select(p => new SalePromotionOption
                {
                    Id = p.ma_km, Name = p.ten_km, DiscountType = p.loai_km, Value = p.gia_tri_km, Conditions = p.mo_ta ?? "",
                    SpecialType = p.Scope.Audience
                }).ToList()
            };
        }).ToList();
    }

    public async Task<List<SaleCustomerOption>> TaiKhachHangAsync()
    {
        await using var db = DbConnection.TaoNguCanhDuLieu();
        return await db.KHACH_HANGs.AsNoTracking().OrderBy(x => x.ten_kh)
            .Select(x => new SaleCustomerOption(x.ma_kh, x.ten_kh, x.so_dien_thoai ?? "")).ToListAsync();
    }

    private static IQueryable<HOA_DON> KemChiTiet(IQueryable<HOA_DON> query) => query
        .Include(x => x.Payments).ThenInclude(x => x.Company)
        .Include(x => x.ma_khNavigation)
        .Include(x => x.CT_HOA_DONs).ThenInclude(x => x.THIET_BIs)
        .Include(x => x.CT_HOA_DONs).ThenInclude(x => x.ma_bien_theNavigation).ThenInclude(x => x.ma_spNavigation)
        .Include(x => x.CT_HOA_DONs).ThenInclude(x => x.ma_bien_theNavigation).ThenInclude(x => x.ma_ramNavigation)
        .Include(x => x.CT_HOA_DONs).ThenInclude(x => x.ma_bien_theNavigation).ThenInclude(x => x.ma_dung_luongNavigation)
        .Include(x => x.CT_HOA_DONs).ThenInclude(x => x.ma_bien_theNavigation).ThenInclude(x => x.ma_mauNavigation);

    private static SaleInvoiceItem ChuyenThanhHoaDon(HOA_DON entity) => new()
    {
        Id = entity.ma_hd, Date = entity.ngay_lap, ConfirmedAt = entity.ngay_xac_nhan, CustomerId = entity.ma_kh,
        SellerId = entity.ma_tk_ban, SellerName = entity.ten_nguoi_ban,
        CustomerName = entity.ma_khNavigation?.ten_kh ?? "Chưa có thông tin khách hàng", CustomerPhone = entity.ma_khNavigation?.so_dien_thoai ?? "",
        Status = entity.trang_thai,
        Payments = entity.Payments.OrderBy(x => x.ma_thanh_toan).Select(ChuyenThanhKhoanThanhToan).ToList(),
        Lines = entity.CT_HOA_DONs.OrderBy(x => x.ma_ct_hd).Select(x => new SaleLineItem
        {
            VariantId = x.ma_bien_the, Name = x.ma_bien_theNavigation.ma_spNavigation.ten_sp,
            Description = $"BT{x.ma_bien_the:D3} · {ProductConfiguration.LayTenCauHinh(x.ma_bien_theNavigation)}",
            WarrantyMonths = x.so_thang_bao_hanh, Quantity = x.so_luong, Price = x.don_gia_ban, Discount = x.giam_gia, SkipPromotions = x.giam_gia == 0,
            RequiresSerial = entity.trang_thai == "DA_XAC_NHAN" ? x.THIET_BIs.Count > 0
                : x.ma_bien_theNavigation.ma_spNavigation.quan_ly_seri,
            Serials = x.THIET_BIs.Select(d => d.ma_seri).OrderBy(s => s).ToList()
        }).ToList()
    };

    public async Task<List<SaleInvoiceItem>> TaiLichSuAsync()
    {
        await using var db = DbConnection.TaoNguCanhDuLieu();
        var result = (await KemChiTiet(db.HOA_DONs.AsNoTracking()).AsSplitQuery().OrderByDescending(x => x.ngay_lap)
            .ThenByDescending(x => x.ma_hd).ToListAsync()).Select(ChuyenThanhHoaDon).ToList();
        return result;
    }

    public async Task<SaleInvoiceItem> TaiDuLieuAsync(int id)
    {
        await using var db = DbConnection.TaoNguCanhDuLieu();
        var result = ChuyenThanhHoaDon(await KemChiTiet(db.HOA_DONs.AsNoTracking()).AsSplitQuery().SingleOrDefaultAsync(x => x.ma_hd == id)
            ?? throw new InvalidOperationException("Hóa đơn không còn tồn tại."));
        return result;
    }

    private static void KiemTraThietBi(THIET_BI? device, string code, int variantId, int invoiceId)
    {
        if (device == null || !string.Equals(device.ma_seri, code, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Mã chưa được ghi nhận trong kho.");
        if (device.ma_bien_the != variantId) throw new InvalidOperationException("Sê-ri thuộc biến thể khác.");
        if (device.trang_thai != "TON_KHO")
            throw new InvalidOperationException(device.trang_thai switch
            {
                "DA_BAN" => "Thiết bị đã bán.",
                "DANG_BAO_HANH" => "Thiết bị đang bảo hành.",
                "THAT_LAC" => "Thiết bị đã báo thất lạc.",
                _ => "Thiết bị không ở trạng thái có thể bán."
            });
        if (device.ma_ct_hd != null && device.ma_ct_hdNavigation?.ma_hd != invoiceId)
            throw new InvalidOperationException("Sê-ri đang liên kết với hóa đơn khác. Hãy mở hoặc hủy hóa đơn nháp đó trước.");
    }

    public async Task KiemTraSeriAsync(string serial, int variantId, int invoiceId)
    {
        if (SaleValidation.KiemTraSeri(serial) is { } error) throw new InvalidOperationException(error);
        var code = DeviceCodes.ChuanHoa(serial);
        await using var db = DbConnection.TaoNguCanhDuLieu();
        var device = await db.THIET_BIs.AsNoTracking().Include(x => x.ma_ct_hdNavigation)
            .Include(x => x.ma_bien_theNavigation).ThenInclude(x => x.ma_spNavigation)
            .SingleOrDefaultAsync(x => x.ma_seri == code);
        KiemTraThietBi(device, code, variantId, invoiceId);
        if (!device!.ma_bien_theNavigation.ma_spNavigation.quan_ly_seri)
            throw new InvalidOperationException("Sản phẩm này quản lý theo số lượng. Hãy tải lại sản phẩm.");
    }

    public async Task<SaleInvoiceItem> LuuAsync(SaleInvoiceItem draft, string? expected, string action)
    {
        if (action is not ("NHAP" or "DA_XAC_NHAN" or "DA_HUY")) throw new InvalidOperationException("Thao tác không hợp lệ.");
        if (action != "DA_HUY" && SaleValidation.KiemTraHoaDon(draft) is { } error) throw new InvalidOperationException(error);
        if (draft.Id == 0 && action != "NHAP") throw new InvalidOperationException("Hãy lưu nháp trước khi xác nhận hóa đơn.");
        if (action == "DA_XAC_NHAN" && draft.Lines.Any(x => x.NeedsPromotionSelection))
            throw new InvalidOperationException("Hóa đơn nháp có tiền giảm đã lưu nhưng không lưu tên chương trình. Hãy sửa dòng hàng để chọn lại khuyến mãi hoặc bỏ giảm trước khi thanh toán.");
        var rows = action == "DA_XAC_NHAN" ? draft.Payments.ToArray() : [];
        if (action == "DA_XAC_NHAN" && PaymentItem.KiemTraHopLe(rows, draft.Total) is { } invalidPayment)
            throw new InvalidOperationException(invalidPayment);
        var deliver = action == "DA_XAC_NHAN" && !rows.Any(x => x.Pending && x.IsBank);
        await using var db = DbConnection.TaoNguCanhDuLieu();
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var seller = await LayNguoiBanAsync(db);
        var ids = draft.Lines.Select(line => line.VariantId).ToArray();
        if (action != "DA_HUY") await DbConnection.KhoaBienTheAsync(db, ids);
        var now = await DbConnection.LayGioMayChuAsync(db);
        var sessionPromotions = new Dictionary<int, List<SaleAppliedPromotion>>();
        HOA_DON entity;
        if (draft.Id == 0)
        {
            entity = new HOA_DON { ngay_lap = now, trang_thai = "NHAP" };
            db.HOA_DONs.Add(entity);
        }
        else
        {
            entity = await KemChiTiet(db.HOA_DONs.FromSqlInterpolated($"SELECT * FROM dbo.HOA_DON WITH (UPDLOCK, HOLDLOCK) WHERE ma_hd = {draft.Id}"))
                .AsSplitQuery().SingleOrDefaultAsync() ?? throw new InvalidOperationException("Hóa đơn không còn tồn tại.");
            var original = ChuyenThanhHoaDon(entity);
            if ((entity.trang_thai != "NHAP" && !(action == "DA_HUY" && original.CanVoid)) || original.Received != 0m)
                throw new InvalidOperationException("Hóa đơn không còn cho phép thao tác này. Hãy mở lại hóa đơn.");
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
            if (draft.CustomerId is null or <= 0 || !await db.KHACH_HANGs.AnyAsync(x => x.ma_kh == draft.CustomerId))
                throw new InvalidOperationException("Hồ sơ không còn tồn tại. Hãy chọn lại khách hàng.");
            entity.ma_kh = draft.CustomerId;
            // Giữ người lập nháp, chốt người bán khi gửi thanh toán, kể cả giao dịch chờ đối soát.
            if (entity.ma_tk_ban == null || action == "DA_XAC_NHAN")
            {
                entity.ma_tk_ban = session!.Id;
                entity.ten_nguoi_ban = seller;
            }
            entity.ngay_xac_nhan = deliver ? now : null;
            var variants = await TruyVanBienTheAsync(db, ids);
            DateOnly? saleDate = entity.ngay_xac_nhan.HasValue ? DateOnly.FromDateTime(now) : null;
            var replacements = new List<CT_HOA_DON>();
            var oldDevices = entity.CT_HOA_DONs.SelectMany(x => x.THIET_BIs).ToList();
            var selectedSerials = draft.Lines.SelectMany(x => x.Serials).Select(SaleValidation.ChuanHoaSeri).ToHashSet(StringComparer.OrdinalIgnoreCase);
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
                var applied = SalePromotionPricing.LayKhuyenMaiChoDong(variant, line);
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
                if (deliver) await TruTonKhoAsync(db, line.VariantId, line.Quantity);
                var detail = new CT_HOA_DON { so_thang_bao_hanh = line.WarrantyMonths, ma_bien_the = line.VariantId, so_luong = line.Quantity, don_gia_ban = price, giam_gia = discount };
                sessionPromotions[line.VariantId] = applied;
                await GanThietBiAsync(db, line, detail, entity.ma_hd, saleDate);
                replacements.Add(detail);
            }
            // Di chuyển liên kết thiết bị trước khi xóa các dòng cũ để không mất sê-ri.
            var oldLines = entity.CT_HOA_DONs.ToList();
            foreach (var replacement in replacements) entity.CT_HOA_DONs.Add(replacement);
            await db.SaveChangesAsync();
            db.CT_HOA_DONs.RemoveRange(oldLines);
            foreach (var oldLine in oldLines) entity.CT_HOA_DONs.Remove(oldLine);
            entity.tong_tien = replacements.Sum(x => x.so_luong * x.don_gia_ban);
            entity.tien_giam = replacements.Sum(x => x.giam_gia);
            entity.trang_thai = action == "DA_XAC_NHAN" && !deliver ? "CHO_THANH_TOAN" : action;
            if (action == "DA_XAC_NHAN")
            {
                // Ghi số phải trả trước khi trigger kiểm tra tổng các khoản thu.
                await db.SaveChangesAsync();
                await ThemKhoanThanhToanAsync(db, entity, rows, now);
            }
        }
        await db.SaveChangesAsync();
        // Nạp kết quả trước commit: lỗi đọc sẽ rollback thay vì báo lưu thất bại sau khi đã ghi.
        var result = ChuyenThanhHoaDon(await KemChiTiet(db.HOA_DONs).AsSplitQuery().SingleAsync(x => x.ma_hd == entity.ma_hd));
        await CommitUnknownException.XacNhanGiaoDichAsync(transaction, entity.ma_hd);
        // Chỉ giữ lựa chọn trong phiên đang bán; CSDL chỉ ghi tổng tiền giảm hiện có.
        foreach (var line in result.Lines)
            if (sessionPromotions.TryGetValue(line.VariantId, out var selected))
            {
                line.Promotions.AddRange(selected);
                line.SkipPromotions = draft.Lines.Single(x => x.VariantId == line.VariantId).SkipPromotions;
            }
        return result;
    }

    private static async Task GanThietBiAsync(AppDbContext db, SaleLineItem line, CT_HOA_DON detail,
        int invoiceId, DateOnly? saleDate)
    {
        foreach (var raw in line.Serials.OrderBy(x => x, StringComparer.OrdinalIgnoreCase))
        {
            if (SaleValidation.KiemTraSeri(raw) is { } invalid) throw new InvalidOperationException(invalid);
            var serial = SaleValidation.ChuanHoaSeri(raw);
            var device = await db.THIET_BIs.FromSqlInterpolated($"SELECT * FROM dbo.THIET_BI WITH (UPDLOCK, HOLDLOCK) WHERE ma_seri = {serial}")
                .Include(x => x.ma_ct_hdNavigation).SingleOrDefaultAsync();
            KiemTraThietBi(device, serial, line.VariantId, invoiceId);
            var start = line.WarrantyMonths > 0 ? saleDate : null;
            device!.ngay_bat_dau_bao_hanh = start;
            device.ngay_ket_thuc_bao_hanh = start?.AddMonths(line.WarrantyMonths.GetValueOrDefault());
            device.ma_ct_hdNavigation = detail;
            device.trang_thai = saleDate.HasValue ? "DA_BAN" : "TON_KHO";
            detail.THIET_BIs.Add(device);
        }
    }
}
