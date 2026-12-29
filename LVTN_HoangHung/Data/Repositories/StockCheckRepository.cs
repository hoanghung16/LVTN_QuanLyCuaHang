using System.Data;
using LVTN_HoangHung.Items;
using LVTN_HoangHung.Models;
using LVTN_HoangHung.Validation;
using Microsoft.EntityFrameworkCore;

namespace LVTN_HoangHung.Data.Repositories;

public sealed class StockCheckRepository
{
    public async Task<List<StockCheckItem>> TaiDuLieuAsync()
    {
        await using var db = DbConnection.TaoNguCanhDuLieu();
        var variants = await db.BIEN_THE_SAN_PHAMs.AsNoTracking()
            .Where(v => v.ma_spNavigation.quan_ly_seri).OrderBy(v => v.ma_bien_the)
            .Select(v => new
            {
                v.ma_bien_the, v.so_luong_ton, v.ma_spNavigation.ten_sp,
                Ram = v.ma_ramNavigation == null ? null : v.ma_ramNavigation.dung_luong_ram,
                Capacity = v.ma_dung_luongNavigation == null ? null : v.ma_dung_luongNavigation.ten_dung_luong,
                Color = v.ma_mauNavigation == null ? null : v.ma_mauNavigation.ten_mau,
                Devices = v.THIET_BIs.Where(t => t.trang_thai == "TON_KHO" || t.trang_thai == "THAT_LAC")
                    .OrderBy(t => t.ma_seri).Select(t => new StockDevice(t.ma_seri, t.trang_thai, t.ma_ct_hd != null, t.ma_ct_pn != null)).ToList()
            }).ToListAsync();
        return variants.Select(v => new StockCheckItem(v.ma_bien_the, v.ten_sp, DeviceKind.Serial,
                v.so_luong_ton, v.Devices) { Configuration = ProductConfiguration.LayTenCauHinh(v.Ram, v.Capacity, v.Color) }).ToList();
    }

    public async Task DieuChinhTonKhoAsync(StockCheckItem selected, string input, StockAction action)
    {
        var codes = DeviceCodes.TachMa(input, selected.Kind, allowLegacy: action is StockAction.Missing or StockAction.Found);
        await using var db = DbConnection.TaoNguCanhDuLieu();
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var variant = await db.BIEN_THE_SAN_PHAMs
            .FromSqlInterpolated($"SELECT * FROM dbo.BIEN_THE_SAN_PHAM WITH (UPDLOCK,HOLDLOCK) WHERE ma_bien_the={selected.Id}")
            .Include(v => v.ma_spNavigation)
            .SingleOrDefaultAsync() ?? throw new InvalidOperationException("Biến thể không còn tồn tại.");
        var count = await db.THIET_BIs.CountAsync(t => t.ma_bien_the == selected.Id && t.trang_thai == "TON_KHO");
        if (!variant.ma_spNavigation.quan_ly_seri || selected.Kind != DeviceKind.Serial ||
            variant.so_luong_ton != selected.Stock || count != selected.InStock.Count())
            throw new InvalidOperationException("Tồn kho hoặc cách quản lý sê-ri đã thay đổi. Tải lại để đối chiếu.");

        if (action == StockAction.Register)
        {
            if (codes.Count > selected.Stock - count)
                throw new InvalidOperationException("Số mã vượt phần tồn cũ chưa có mã.");
        }
        else if (count != selected.Stock || action is not (StockAction.Missing or StockAction.Found))
            throw new InvalidOperationException("Đối chiếu đủ mã với tồn kho trước khi điều chỉnh.");

        foreach (var code in codes.Order(StringComparer.Ordinal))
        {
            var device = await db.THIET_BIs
                .FromSqlInterpolated($"SELECT * FROM dbo.THIET_BI WITH (UPDLOCK,HOLDLOCK) WHERE ma_seri={code}")
                .SingleOrDefaultAsync();
            if (action == StockAction.Register)
            {
                if (device != null) throw new InvalidOperationException($"Mã {code} đã tồn tại.");
                db.THIET_BIs.Add(new THIET_BI { ma_seri = code, ma_bien_the = selected.Id, trang_thai = "TON_KHO" });
                continue;
            }

            var before = action == StockAction.Missing ? "TON_KHO" : "THAT_LAC";
            if (device == null || device.ma_bien_the != selected.Id || device.trang_thai != before ||
                !string.Equals(device.ma_seri, code, StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException($"{code}: sai mã, biến thể hoặc trạng thái. Tải lại kho.");
            if (device.ma_ct_hd != null)
                throw new InvalidOperationException($"{code} đang gắn hóa đơn. Hãy xử lý nháp trước.");
            if (await db.PHIEU_BAO_HANHs.AnyAsync(p => p.ma_seri == code &&
                (p.trang_thai == "TIEP_NHAN" || p.trang_thai == "DANG_XU_LY" || p.trang_thai == "DA_XU_LY")))
                throw new InvalidOperationException($"{code} còn phiếu bảo hành mở.");
            device.trang_thai = action == StockAction.Missing ? "THAT_LAC" : "TON_KHO";
        }

        if (action == StockAction.Missing) variant.so_luong_ton -= codes.Count;
        if (action == StockAction.Found) variant.so_luong_ton = checked(variant.so_luong_ton + codes.Count);
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
    }
}
