using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LVTN_HoangHung.Data.Repositories;
using LVTN_HoangHung.Items;
using LVTN_HoangHung.Services;
using System.Data;
using System.Globalization;

namespace LVTN_HoangHung.ViewModels;

public enum ReportTone { Normal, Positive, Attention }
public sealed record ReportMetric(string Label, string Value, string Caption, ReportTone Tone = ReportTone.Normal);

public partial class ReportViewModel : ObservableObject, IPageFeedback
{
    public PageFeedback Notices { get; } = new("báo cáo");

    private readonly IReportRepository repository;
    private ReportCatalog? catalog;
    private CancellationTokenSource? pending;
    private int version;
    [ObservableProperty] private DateTime? from = DateTime.Today.AddDays(-6);
    [ObservableProperty] private DateTime? to = DateTime.Today;
    [ObservableProperty] private string period = "7 ngày gần nhất";
    [ObservableProperty] private ReportOption? brand;
    [ObservableProperty] private ReportOption? category;
    [ObservableProperty] private ReportOption? product;
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowTradingSummary), nameof(IsStock))]
    private string kind = "Doanh thu";
    [ObservableProperty] private bool isBusy;
    [ObservableProperty] private string error = "";
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasSales), nameof(StockCaption), nameof(StockTotal), nameof(ChartTitle))]
    private ReportSnapshot? data;
    [ObservableProperty] private List<ReportOption> brands = new();
    [ObservableProperty] private List<ReportOption> categories = new();
    [ObservableProperty] private List<ReportOption> products = new();
    public static string[] Kinds { get; } = { "Doanh thu", "Bán hàng", "Nhập hàng", "Tồn kho", "Bảo hành", "Thanh toán" };
    public static string[] Periods { get; } = { "Hôm nay", "7 ngày gần nhất", "30 ngày gần nhất", "Tháng này", "Tháng trước", "Tùy chọn" };

    public ReportViewModel() : this(new ReportRepository()) { }
    public ReportViewModel(IReportRepository repository)
    {
        this.repository = repository;
        brands = new() { new(0, "Tất cả thương hiệu") };
        categories = new() { new(0, "Tất cả danh mục") };
        products = new() { new(0, "Tất cả sản phẩm") };
        brand = brands[0];
        category = categories[0];
        product = products[0];
    }

    public bool IsIdle => !IsBusy;
    public bool CanOutput => Data != null && !IsBusy && Error.Length == 0 && MatchesApplied;
    private ReportFilter? CurrentFilter => From is { } f && To is { } t ? new(f.Date, t.Date, Brand?.Id ?? 0, Category?.Id ?? 0, Product?.Id ?? 0,
        string.Join(" • ", new[] { Brand?.Name ?? "Tất cả thương hiệu", Category?.Name ?? "Tất cả danh mục", Product?.Name ?? "Tất cả sản phẩm" })) : null;
    public bool MatchesApplied => CurrentFilter == Data?.Filter;
    public string UpdateText => IsBusy ? "Đang tải báo cáo…" : Data == null ? "Chưa tải dữ liệu" : $"Dữ liệu: {Data.Filter.Period} • Cập nhật {Data.Updated:HH:mm:ss dd/MM/yyyy}";
    public bool PendingFilters => Data != null && !MatchesApplied;
    public string FilterNotice => PendingFilters ? "Dữ liệu đang hiển thị thuộc bộ lọc trước." : Kind switch
    {
        "Nhập hàng" => "Tính theo ngày nhập của phiếu đã xác nhận, kể cả phiếu chưa thanh toán.",
        "Tồn kho" => "Tồn kho tính tại thời điểm tải. Cảnh báo chỉ tính sản phẩm đang kinh doanh có trong bảng.",
        "Bảo hành" => "Lọc theo ngày tiếp nhận. Trạng thái phiếu tính tại thời điểm tải.",
        "Thanh toán" => "Theo ngày nhận tiền. Tính toàn bộ giao dịch thành công của hóa đơn có hàng phù hợp bộ lọc.",
        _ => "Theo ngày xác nhận bán, kể cả khoản tài trợ đã duyệt đang chờ tiền."
    };
    public bool ShowTradingSummary => Kind is "Doanh thu" or "Bán hàng" or "Nhập hàng";
    public bool IsStock => Kind == "Tồn kho";
    public bool HasSales => Data?.Sales.Count > 0;
    public string StockMovement => !IsStock || Data == null ? "" : $"Nhập {DinhDangSo(Data.Imported)} sản phẩm   •   Bán {DinhDangSo(Data.Sold)} sản phẩm";
    public DataView? Detail => Data?.TaoBangBaoCao(Kind).DefaultView;
    public DataView? StockDetail => ShowTradingSummary ? Data?.TaoBangBaoCao("Tồn kho").DefaultView : null;
    public List<ReportBar> Chart => ShowTradingSummary && Data is { Sales.Count: > 0 } report ? report.Bars : [];
    public List<ReportBrand> BrandRevenue => ShowTradingSummary && Data is { Sales.Count: > 0 } report ? report.Brands : [];
    public string ChartTitle => Data != null && (Data.Filter.To - Data.Filter.From).Days > 30 ? "Doanh thu theo tháng" : "Doanh thu theo ngày";
    public string DetailTitle => $"Chi tiết {Kind.ToLower()}";
    public string EmptyText => Data == null ? "Chưa có dữ liệu báo cáo." : Kind switch
    {
        "Tồn kho" => Data.Stock.Count == 0 ? "Không có biến thể phù hợp với bộ lọc." : "",
        "Bảo hành" => Data.Warranties.Count == 0 ? "Không có phiếu bảo hành trong kỳ." : "",
        "Nhập hàng" => Data.Purchases.Count == 0 ? "Không có phiếu nhập đã xác nhận trong kỳ." : "",
        "Thanh toán" => Data.Payments.Count == 0 ? "Chưa có giao dịch thành công trong kỳ." : "",
        _ => HasSales ? "" : "Không có hóa đơn đã xác nhận trong kỳ."
    };
    public string StockCaption => Data == null
        ? "Tồn hiện tại"
        : $"{Data.Stock.Count:N0} biến thể • Tồn hiện tại lúc {Data.Updated:HH:mm dd/MM/yyyy} • Không phải tồn cuối kỳ";
    public string StockTotal => Data == null ? "—" : $"Tổng theo bộ lọc: {Data.CurrentStock:N0} sản phẩm";
    public string TotalText => Data == null ? "" : Kind switch
    {
        "Nhập hàng" => $"Tổng: {Data.ReceiptCount:N0} phiếu • {Data.Imported:N0} sản phẩm • {ReportSnapshot.DinhDangTien(Data.PurchaseTotal)}",
        "Thanh toán" => $"Đã nhận {ReportSnapshot.DinhDangTien(Data.Collected)}   ·   {Data.PaymentSummary}",
        "Tồn kho" => StockTotal,
        "Bảo hành" => $"Tổng {Data.Warranties.Count:N0} phiếu • {Data.WarrantySummary}",
        _ => $"Tổng: {Data.InvoiceCount:N0} hóa đơn • {Data.Sold:N0} sản phẩm • Tiền hàng {ReportSnapshot.DinhDangTien(Data.Gross)} • Giảm {ReportSnapshot.DinhDangTien(Data.Discount)} • Thuần {ReportSnapshot.DinhDangTien(Data.Net)}"
    };

    private static string DinhDangSo(long value) => value.ToString("N0", CultureInfo.GetCultureInfo("vi-VN"));

    public IReadOnlyList<ReportMetric> Metrics
    {
        get
        {
            if (Data is not { } report) return [];
            switch (Kind)
            {
                case "Thanh toán":
                    return [
                        new("Đã nhận", ReportSnapshot.DinhDangTien(report.Collected), "Ngày thực nhận", ReportTone.Positive),
                        new("Số giao dịch", DinhDangSo(report.Payments.Sum(x => x.Count)), "Thành công"),
                        new("Từ khách hàng", ReportSnapshot.DinhDangTien(report.Payments.Where(x => x.Company == null).Sum(x => x.Amount)), "Tiền mặt, chuyển khoản (QR)"),
                        new("Từ đối tác", ReportSnapshot.DinhDangTien(report.Payments.Where(x => x.Company != null).Sum(x => x.Amount)), "Đã chuyển tiền")
                    ];
                case "Nhập hàng":
                    return [
                        new("Giá trị hàng nhập", ReportSnapshot.DinhDangTien(report.PurchaseTotal), "Tổng tiền trên các dòng nhập", ReportTone.Positive),
                        new("Số phiếu nhập", DinhDangSo(report.ReceiptCount), "Phiếu đã xác nhận"),
                        new("Số lượng nhập", DinhDangSo(report.Imported), "Sản phẩm trong kỳ"),
                        new("Biến thể đã nhập", DinhDangSo(report.Purchases.Select(x => x.VariantId).Distinct().Count()), "Mỗi mã tính một lần")
                    ];
                case "Tồn kho":
                    var threshold = AppSettingsStore.Instance.Current.LowStockThreshold;
                    var alerts = report.DemCanhBaoTonKho(threshold);
                    return [
                        new("Tổng tồn hiện tại", DinhDangSo(report.CurrentStock), "Đơn vị sản phẩm"),
                        new("Số biến thể", DinhDangSo(report.Stock.Count), "Theo bộ lọc hàng hóa"),
                        new("Sản phẩm sắp hết", DinhDangSo(alerts.Low), threshold > 0 ? $"Còn từ 1 đến {DinhDangSo(threshold)} đơn vị" : "Ngưỡng cảnh báo bằng 0", ReportTone.Attention),
                        new("Sản phẩm hết hàng", DinhDangSo(alerts.Empty), "Tổng tồn bằng 0", ReportTone.Attention)
                    ];
                case "Bảo hành":
                    string DemTheoTrangThai(string status) => DinhDangSo(report.Warranties.Count(w => w.Status == status));
                    return [
                        new("Tổng số phiếu", DinhDangSo(report.Warranties.Count), "Tiếp nhận trong kỳ"),
                        new("Đang xử lý", DemTheoTrangThai("DANG_XU_LY"), "Phiếu đang sửa chữa"),
                        new("Đã xử lý", DemTheoTrangThai("DA_XU_LY"), "Chờ trả khách"),
                        new("Đã trả", DemTheoTrangThai("DA_TRA"), "Đã giao lại cho khách", ReportTone.Positive)
                    ];
                case "Bán hàng":
                    return [
                        new("Số hóa đơn", DinhDangSo(report.InvoiceCount), "Đã xác nhận bán"),
                        new("Số lượng bán", DinhDangSo(report.Sold), "Sản phẩm trong kỳ", ReportTone.Positive),
                        new("Tiền hàng", ReportSnapshot.DinhDangTien(report.Gross), "Trước khi giảm giá"),
                        new("Giảm giá", ReportSnapshot.DinhDangTien(report.Discount), "Tổng giảm trên các dòng hàng", ReportTone.Attention)
                    ];
                default:
                    return [
                        new("Doanh thu thuần", ReportSnapshot.DinhDangTien(report.Net), "Sau khi trừ giảm giá", ReportTone.Positive),
                        new("Tổng tiền hàng", ReportSnapshot.DinhDangTien(report.Gross), "Trước khi giảm giá"),
                        new("Tổng giảm giá", ReportSnapshot.DinhDangTien(report.Discount), "Tổng giảm trên các dòng hàng", ReportTone.Attention),
                        new("Số hóa đơn", DinhDangSo(report.InvoiceCount), $"Đã bán {DinhDangSo(report.Sold)} sản phẩm")
                    ];
            }
        }
    }

    partial void OnPeriodChanged(string value)
    {
        var today = DateTime.Today;
        switch (value)
        {
            case "Hôm nay":
                From = To = today;
                break;
            case "7 ngày gần nhất":
                From = today.AddDays(-6);
                To = today;
                break;
            case "30 ngày gần nhất":
                From = today.AddDays(-29);
                To = today;
                break;
            case "Tháng này":
                From = new DateTime(today.Year, today.Month, 1);
                To = today;
                break;
            case "Tháng trước":
                To = new DateTime(today.Year, today.Month, 1).AddDays(-1);
                From = new DateTime(To.Value.Year, To.Value.Month, 1);
                break;
        }
        // Date change handlers mark custom input; restore the selected preset afterwards.
        period = value;
        OnPropertyChanged(nameof(Period));
        ThongBaoThayDoi();
    }

    partial void OnFromChanged(DateTime? value)
    {
        period = "Tùy chọn";
        OnPropertyChanged(nameof(Period));
        ThongBaoThayDoi();
    }

    partial void OnToChanged(DateTime? value)
    {
        period = "Tùy chọn";
        OnPropertyChanged(nameof(Period));
        ThongBaoThayDoi();
    }

    partial void OnBrandChanged(ReportOption? value)
    {
        LocSanPham();
        ThongBaoThayDoi();
    }

    partial void OnCategoryChanged(ReportOption? value)
    {
        LocSanPham();
        ThongBaoThayDoi();
    }

    partial void OnProductChanged(ReportOption? value) => ThongBaoThayDoi();
    partial void OnKindChanged(string value) => ThongBaoThayDoiBaoCao();
    partial void OnDataChanged(ReportSnapshot? value) => ThongBaoThayDoiBaoCao();
    partial void OnIsBusyChanged(bool value) => ThongBaoThayDoi();
    partial void OnErrorChanged(string value) => ThongBaoThayDoi();

    private void LocSanPham()
    {
        var previous = Product?.Id;
        Products = new[] { new ReportOption(0, "Tất cả sản phẩm") }.Concat(catalog?.Products.Where(p => (Brand?.Id is null or 0 || p.BrandId == Brand.Id) && (Category?.Id is null or 0 || p.CategoryId == Category.Id)) ?? Enumerable.Empty<ReportOption>()).ToList();
        Product = Products.FirstOrDefault(x => x.Id == previous) ?? Products[0];
    }

    [RelayCommand]
    public void DatLai()
    {
        Brand = Brands.FirstOrDefault();
        Category = Categories.FirstOrDefault();
        LocSanPham();
        Product = Products[0];
        Period = "Tùy chọn";
        Period = "7 ngày gần nhất";
        if (Notices.LoadError == null) Error = "";
        Notices.PhatThongBao(NoticeKind.Info, "Đã đặt lại bộ lọc về 7 ngày gần nhất.");
        ThongBaoThayDoi();
    }

    [RelayCommand]
    public async Task TaiDuLieuAsync()
    {
        HuyTaiDuLieu();
        var request = version;
        using var source = new CancellationTokenSource();
        pending = source;
        IsBusy = true;
        Error = "";
        try
        {
            if (CurrentFilter is not { } filter)
                throw new ArgumentException("Chọn đủ ngày bắt đầu và kết thúc.");
            filter.KiemTraHopLe();
            if (catalog == null)
            {
                var loadedCatalog = await repository.TaiDanhMucAsync(source.Token);
                if (request != version)
                    return;
                catalog = loadedCatalog;
                Brands = new[] { new ReportOption(0, "Tất cả thương hiệu") }.Concat(catalog.Brands).ToList();
                Categories = new[] { new ReportOption(0, "Tất cả danh mục") }.Concat(catalog.Categories).ToList();
                Brand = Brands[0];
                Category = Categories[0];
                LocSanPham();
                filter = CurrentFilter!;
            }
            var result = await repository.TaiDuLieuAsync(filter, source.Token);
            if (request == version && !source.IsCancellationRequested)
            {
                Data = result;
                Notices.BaoTaiThanhCong();
            }
        }
        catch (OperationCanceledException) { }
        catch (ArgumentException ex)
        {
            if (request == version)
                Error = ex.Message;
        }
        catch (Exception ex)
        {
            if (request == version)
            {
                Notices.BaoLoiTaiDuLieu(ex, TaiDuLieuAsync);
                Error = Data == null ? "Chưa có dữ liệu báo cáo." : "Dữ liệu cũ chưa được cập nhật.";
            }
        }
        finally { if (request == version) { pending = null; IsBusy = false; } }
    }

    public void HuyTaiDuLieu()
    {
        ++version;
        pending?.Cancel();
        pending = null;
        IsBusy = false;
    }

    private void ThongBaoThayDoi()
    {
        foreach (var name in new[]
        {
            nameof(IsIdle), nameof(CanOutput), nameof(UpdateText), nameof(FilterNotice), nameof(PendingFilters)
        })
            OnPropertyChanged(name);
    }

    // Giữ nguyên bảng đang xem khi người dùng mới chỉnh bộ lọc và chưa tải lại dữ liệu.
    private void ThongBaoThayDoiBaoCao()
    {
        ThongBaoThayDoi();
        foreach (var name in new[]
        {
            nameof(Metrics), nameof(Detail), nameof(DetailTitle), nameof(EmptyText), nameof(TotalText),
            nameof(StockDetail), nameof(StockMovement), nameof(Chart), nameof(BrandRevenue)
        })
            OnPropertyChanged(name);
    }
}
