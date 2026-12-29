using System.Data;
using System.Globalization;

namespace LVTN_HoangHung.Items;

public sealed record ReportOption(int Id, string Name, int BrandId = 0, int CategoryId = 0);
public sealed record ReportFilter(DateTime From, DateTime To, int BrandId = 0, int CategoryId = 0, int ProductId = 0, string Label = "Tất cả hàng hóa")
{
    public string Period => $"{From:dd/MM/yyyy} – {To:dd/MM/yyyy}";
    public void KiemTraHopLe()
    {
        if (From.Date > To.Date || To.Date >= DateTime.MaxValue.Date || (To.Date - From.Date).TotalDays > 366)
            throw new ArgumentException("Chọn khoảng ngày hợp lệ, tối đa 367 ngày.");
    }
}
public sealed class ReportCatalog
{
    public List<ReportOption> Brands { get; init; } = new();
    public List<ReportOption> Categories { get; init; } = new();
    public List<ReportOption> Products { get; init; } = new();
}
public sealed record ReportSaleLine(int InvoiceId, DateTime Date, int VariantId, string Brand, long Quantity, decimal Gross, decimal Discount)
{
    public decimal Net => Gross - Discount;
}
public sealed record ReportPayment(string Method, string? Company, int Count, decimal Amount);
public sealed record ReportPurchaseLine(int ReceiptId, DateTime Date, int VariantId, long Quantity, decimal Amount);
public sealed record ReportStock(int VariantId, string Name, string Configuration, long Stock, int ProductId, bool ProductActive);
public sealed record ReportWarranty(int Id, DateTime Date, string Serial, string Name, string Status);
public sealed record ReportBar(string Label, decimal Amount, double Height)
{
    public string Tooltip => $"{Label}: {ReportSnapshot.DinhDangTien(Amount)}";
}
public sealed record ReportBrand(string Name, decimal Amount, double Percent)
{
    public string AmountText => ReportSnapshot.DinhDangTien(Amount);
}
public sealed class ReportSnapshot
{
    public required ReportFilter Filter { get; init; }
    public DateTime Updated { get; init; } = DateTime.Now;
    public required List<ReportSaleLine> Sales { get; init; }
    public required List<ReportPurchaseLine> Purchases { get; init; }
    public required List<ReportStock> Stock { get; init; }
    public required List<ReportWarranty> Warranties { get; init; }
    public decimal Gross => Sales.Sum(x => x.Gross);
    public decimal Discount => Sales.Sum(x => x.Discount);
    public decimal Net => Sales.Sum(x => x.Net);
    public List<ReportPayment> Payments { get; init; } = [];
    public decimal Collected => Payments.Sum(x => x.Amount);
    public string PaymentSummary => string.Join("   ·   ", Payments.GroupBy(x => x.Method)
        .Select(g => $"{SalePayment.LayTenPhuongThuc(g.Key)} {DinhDangTien(g.Sum(x => x.Amount))}"));
    public decimal PurchaseTotal => Purchases.Sum(x => x.Amount);
    public decimal SalesPurchaseDifference => Net - PurchaseTotal;
    public int DifferenceSign => Math.Sign(SalesPurchaseDifference);
    public string DifferenceText => DinhDangTien(SalesPurchaseDifference);
    public string DifferenceTitle => DifferenceSign switch
    {
        < 0 when Sales.Count == 0 => "Đã nhập hàng, chưa có doanh thu trong kỳ",
        < 0 => "Doanh thu chưa đủ bù giá trị hàng nhập",
        > 0 => "Doanh thu cao hơn giá trị hàng nhập",
        _ when Sales.Count == 0 && Purchases.Count == 0 => "Chưa phát sinh bán hoặc nhập hàng",
        _ => "Doanh thu bằng giá trị hàng nhập"
    };
    public string DifferenceCalculation => $"Doanh thu thuần {DinhDangTien(Net)} − Giá trị hàng nhập {DinhDangTien(PurchaseTotal)}";
    public const string DifferenceNote = "Tính cả phiếu nhập chưa thanh toán. Chênh lệch này chưa phản ánh lãi lỗ thực tế.";
    public long Sold => Sales.Sum(x => x.Quantity);
    public long Imported => Purchases.Sum(x => x.Quantity);
    public int ReceiptCount => Purchases.Select(x => x.ReceiptId).Distinct().Count();
    public long CurrentStock => Stock.Sum(x => x.Stock);
    public (int Low, int Empty) DemCanhBaoTonKho(int threshold)
    {
        var quantities = Stock.Where(x => x.ProductActive).GroupBy(x => x.ProductId)
            .Select(group => group.Sum(x => x.Stock)).ToList();
        return (quantities.Count(q => q > 0 && q <= threshold), quantities.Count(q => q == 0));
    }
    public int InvoiceCount => Sales.Select(x => x.InvoiceId).Distinct().Count();
    public List<ReportBrand> Brands => Sales.GroupBy(x => x.Brand).Select(g => new ReportBrand(g.Key, g.Sum(x => x.Net), Net == 0 ? 0 : (double)(g.Sum(x => x.Net) / Net * 100))).OrderByDescending(x => x.Amount).ToList();
    // Group long periods by month to keep chart labels readable; daily detail remains complete.
    public List<ReportBar> Bars
    {
        get
        {
            var daily = Enumerable.Range(0, (Filter.To.Date - Filter.From.Date).Days + 1)
                .Select(i => Filter.From.Date.AddDays(i)).Select(d => new { Date = d, Value = Sales.Where(x => x.Date.Date == d).Sum(x => x.Net) }).ToList();
            var points = daily.Count <= 31 ? daily.Select(x => (Label: x.Date.ToString("dd/MM"), Value: x.Value)).ToList()
                : daily.GroupBy(x => new { x.Date.Year, x.Date.Month }).Select(g => (Label: $"{g.Key.Month:00}/{g.Key.Year}", Value: g.Sum(x => x.Value))).ToList();
            var max = Math.Max(1, points.Max(x => x.Value));
            return points.Select(x => new ReportBar(x.Label, x.Value, (double)(x.Value / max * 170))).ToList();
        }
    }
    public static string DinhDangTien(decimal value) => value.ToString("#,##0.##", CultureInfo.GetCultureInfo("vi-VN")) + " ₫";
    public DataTable TaoBangBaoCao(string kind)
    {
        var table = new DataTable(kind) { Locale = CultureInfo.GetCultureInfo("vi-VN") };
        void ThemCot(params (string Name, Type Type)[] cols) { foreach (var c in cols) table.Columns.Add(c.Name, c.Type); }
        switch (kind)
        {
            case "Thanh toán":
                ThemCot(("Phương thức", typeof(string)), ("Công ty tài chính", typeof(string)), ("Số giao dịch", typeof(long)), ("Đã nhận", typeof(decimal)));
                foreach (var group in Payments)
                    table.Rows.Add(SalePayment.LayTenPhuongThuc(group.Method), group.Company ?? "—", group.Count, group.Amount);
                break;
            case "Doanh thu":
                ThemCot(("Ngày", typeof(DateTime)), ("Số hóa đơn", typeof(int)), ("SL bán", typeof(long)), ("Tiền hàng", typeof(decimal)), ("Giảm giá", typeof(decimal)), ("Doanh thu thuần", typeof(decimal)));
                for (var d = Filter.From.Date; d <= Filter.To.Date; d = d.AddDays(1))
                {
                    var lines = Sales.Where(x => x.Date.Date == d).ToList();
                    table.Rows.Add(d, lines.Select(x => x.InvoiceId).Distinct().Count(), lines.Sum(x => x.Quantity), lines.Sum(x => x.Gross), lines.Sum(x => x.Discount), lines.Sum(x => x.Net));
                }
                break;
            case "Bán hàng":
                ThemCot(("Mã biến thể", typeof(string)), ("Tên sản phẩm", typeof(string)), ("Cấu hình", typeof(string)), ("Số hóa đơn", typeof(int)), ("SL bán", typeof(long)), ("Tiền hàng", typeof(decimal)), ("Giảm giá", typeof(decimal)), ("Doanh thu thuần", typeof(decimal)));
                foreach (var g in Sales.GroupBy(x => x.VariantId).OrderByDescending(g => g.Sum(x => x.Net)))
                { var v = Stock.FirstOrDefault(x => x.VariantId == g.Key); table.Rows.Add($"BT{g.Key:000}", v?.Name ?? "", v?.Configuration ?? "", g.Select(x => x.InvoiceId).Distinct().Count(), g.Sum(x => x.Quantity), g.Sum(x => x.Gross), g.Sum(x => x.Discount), g.Sum(x => x.Net)); }
                break;
            case "Nhập hàng":
                ThemCot(("Ngày", typeof(DateTime)), ("Số phiếu nhập", typeof(int)), ("SL nhập", typeof(long)), ("Tiền nhập", typeof(decimal)));
                foreach (var g in Purchases.GroupBy(x => x.Date.Date).OrderBy(x => x.Key)) table.Rows.Add(g.Key, g.Select(x => x.ReceiptId).Distinct().Count(), g.Sum(x => x.Quantity), g.Sum(x => x.Amount));
                break;
            case "Tồn kho":
                ThemCot(("Mã biến thể", typeof(string)), ("Tên sản phẩm", typeof(string)), ("Cấu hình", typeof(string)), ("SL nhập trong kỳ", typeof(long)), ("SL bán trong kỳ", typeof(long)), ("Tồn hiện tại", typeof(long)));
                foreach (var v in Stock) table.Rows.Add($"BT{v.VariantId:000}", v.Name, v.Configuration, Purchases.Where(x => x.VariantId == v.VariantId).Sum(x => x.Quantity), Sales.Where(x => x.VariantId == v.VariantId).Sum(x => x.Quantity), v.Stock);
                break;
            case "Bảo hành":
                ThemCot(("Mã phiếu", typeof(string)), ("Ngày tiếp nhận", typeof(DateTime)), ("Sê-ri", typeof(string)), ("Tên sản phẩm", typeof(string)), ("Trạng thái hiện tại", typeof(string)));
                foreach (var w in Warranties.OrderBy(x => x.Date).ThenBy(x => x.Id)) table.Rows.Add($"BH{w.Id:000}", w.Date, w.Serial, w.Name, LayTenTrangThai(w.Status));
                break;
            default: throw new ArgumentException("Loại báo cáo không hợp lệ.");
        }
        return table;
    }
    public static string LayTenTrangThai(string code) => code switch { "TIEP_NHAN" => "Tiếp nhận", "DANG_XU_LY" => "Đang xử lý", "DA_XU_LY" => "Đã xử lý", "DA_TRA" => "Đã trả", "HUY" or "DA_HUY" => "Hủy", _ => code };
    public string WarrantySummary => string.Join("     •     ", new[] { "TIEP_NHAN", "DANG_XU_LY", "DA_XU_LY", "DA_TRA", "HUY" }.Select(s => $"{LayTenTrangThai(s)}: {Warranties.Count(w => w.Status == s || s == "HUY" && w.Status == "DA_HUY")}"));
}
