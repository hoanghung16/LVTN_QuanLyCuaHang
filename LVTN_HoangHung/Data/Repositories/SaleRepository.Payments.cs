using System.Data;
using LVTN_HoangHung.Items;
using LVTN_HoangHung.Models;
using Microsoft.EntityFrameworkCore;
using static LVTN_HoangHung.Items.PaymentItem;

namespace LVTN_HoangHung.Data.Repositories;

public sealed partial class SaleRepository
{
    internal static PaymentItem ChuyenThanhKhoanThanhToan(THANH_TOAN x) => new(x.phuong_thuc, x.so_tien, x.trang_thai,
        x.ma_giao_dich, x.ma_cttc, x.ghi_chu, x.ma_thanh_toan, x.Company?.ten_cttc, x.ngay_thanh_toan);

    private static async Task TruTonKhoAsync(AppDbContext db, int variantId, int quantity)
    {
        var affected = await db.BIEN_THE_SAN_PHAMs.Where(x => x.ma_bien_the == variantId && x.so_luong_ton >= quantity)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.so_luong_ton, x => x.so_luong_ton - quantity));
        if (affected != 1) throw new InvalidOperationException("Tồn kho không đủ. Kiểm tra lại trước khi giao hàng.");
    }

    private static async Task KiemTraMaGiaoDichAsync(AppDbContext db, string? code, int exceptId = 0)
    {
        if (!MaHopLe(code, 80)) throw new InvalidOperationException("Mã giao dịch phải có 1–80 ký tự, không có khoảng trắng.");
        if (await db.Payments.AnyAsync(x => x.ma_giao_dich == code && x.ma_thanh_toan != exceptId))
            throw new InvalidOperationException("Mã giao dịch ngân hàng đã được ghi nhận. Hãy kiểm tra lại.");
    }

    private static async Task ThemKhoanThanhToanAsync(AppDbContext db, HOA_DON invoice, IEnumerable<PaymentItem> rows, DateTime now)
    {
        foreach (var row in rows)
        {
            CONG_TY_TAI_CHINH? company = null;
            if (row.CompanyId is int companyId)
            {
                company = await db.FinanceCompanies.SingleOrDefaultAsync(x => x.ma_cttc == companyId && x.trang_thai)
                    ?? throw new InvalidOperationException("Công ty tài chính không còn hợp tác. Hãy chọn lại.");
            }
            if (row.IsBank) await KiemTraMaGiaoDichAsync(db, row.Reference);
            invoice.Payments.Add(new THANH_TOAN
            {
                Company = company, ma_cttc = row.CompanyId, ma_giao_dich = row.Reference,
                phuong_thuc = row.IsBank ? SalePayment.Transfer : row.Method,
                so_tien = row.Amount, trang_thai = row.State,
                ngay_thanh_toan = row.IsBank && row.State == Success ? row.Time ?? now : now, ghi_chu = row.Note
            });
        }
    }

    public Task<SaleInvoiceItem> ThuBuAsync(int id, string expected, IReadOnlyList<PaymentItem> rows) =>
        CapNhatGiaoDichAsync(id, expected, async (db, invoice, now) =>
        {
            var before = ChuyenThanhHoaDon(invoice);
            if (!before.CanCollect || rows.Any(r => r.Method == SalePayment.Finance))
                throw new InvalidOperationException("Chỉ thu bù phần thiếu của giao dịch đã hủy hoặc thất bại.");
            if (KiemTraHopLe(rows, before.Unallocated) is { } error) throw new InvalidOperationException(error);
            await ThemKhoanThanhToanAsync(db, invoice, rows, now);
        });

    public Task<SaleInvoiceItem> CapNhatThanhToanAsync(int id, string expected, int paymentId, string state, string? bankCode,
        DateTime? receivedAt = null) =>
        CapNhatGiaoDichAsync(id, expected, async (db, invoice, now) =>
        {
            var row = invoice.Payments.SingleOrDefault(x => x.ma_thanh_toan == paymentId && x.trang_thai == Waiting)
                ?? throw new InvalidOperationException("Giao dịch không còn chờ xác nhận.");
            if (state is not (Success or Failed or Cancelled) || row.phuong_thuc == SalePayment.Finance && state != Success)
                throw new InvalidOperationException("Trạng thái đối soát không phù hợp.");
            if (row.phuong_thuc != SalePayment.Finance && state == Success)
            {
                await KiemTraMaGiaoDichAsync(db, bankCode, paymentId);
                if (receivedAt != null) row.ghi_chu = $"SePay · {row.ma_giao_dich}";
                row.ma_giao_dich = bankCode;
            }
            row.trang_thai = state;
            row.ngay_thanh_toan = receivedAt ?? now;
        });

    private async Task<SaleInvoiceItem> CapNhatGiaoDichAsync(int id, string expected,
        Func<AppDbContext, HOA_DON, DateTime, Task> change)
    {
        await using var db = DbConnection.TaoNguCanhDuLieu();
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        await LayNguoiBanAsync(db);
        var invoice = await KemChiTiet(db.HOA_DONs.FromSqlInterpolated(
            $"SELECT * FROM dbo.HOA_DON WITH (UPDLOCK,HOLDLOCK) WHERE ma_hd={id}")).AsSplitQuery().SingleOrDefaultAsync()
            ?? throw new InvalidOperationException("Hóa đơn không tồn tại.");
        var original = ChuyenThanhHoaDon(invoice);
        if (invoice.trang_thai is not ("CHO_THANH_TOAN" or "DA_XAC_NHAN") || original.Received >= invoice.tong_tien - invoice.tien_giam ||
            original.Fingerprint != expected)
            throw new InvalidOperationException("Hóa đơn đã thay đổi hoặc đã thu đủ. Hãy mở lại lịch sử.");
        var now = await DbConnection.LayGioMayChuAsync(db);
        await change(db, invoice, now);
        var received = invoice.Payments.Where(x => x.trang_thai == Success).Sum(x => x.so_tien);
        var financed = invoice.Payments.Where(x => x.phuong_thuc == SalePayment.Finance && x.trang_thai == Waiting).Sum(x => x.so_tien);
        // Khoản tài trợ được duyệt cho phép giao máy. Tiền về sau đó không xuất kho lần hai.
        if (invoice.trang_thai == "CHO_THANH_TOAN" && received + financed == invoice.tong_tien - invoice.tien_giam)
        {
            await DbConnection.KhoaBienTheAsync(db, invoice.CT_HOA_DONs.Select(x => x.ma_bien_the));
            foreach (var line in invoice.CT_HOA_DONs)
            {
                await TruTonKhoAsync(db, line.ma_bien_the, line.so_luong);
                foreach (var device in line.THIET_BIs)
                {
                    if (device.trang_thai != "TON_KHO") throw new InvalidOperationException("Thiết bị không còn trong kho.");
                    device.trang_thai = "DA_BAN";
                    if (line.so_thang_bao_hanh is > 0)
                    {
                        device.ngay_bat_dau_bao_hanh = DateOnly.FromDateTime(now);
                        device.ngay_ket_thuc_bao_hanh = device.ngay_bat_dau_bao_hanh.Value.AddMonths(line.so_thang_bao_hanh.Value);
                    }
                }
            }
            invoice.ngay_xac_nhan = now;
            invoice.trang_thai = "DA_XAC_NHAN";
        }
        await db.SaveChangesAsync();
        var result = ChuyenThanhHoaDon(invoice);
        await CommitUnknownException.XacNhanGiaoDichAsync(tx, id);
        return result;
    }
}
