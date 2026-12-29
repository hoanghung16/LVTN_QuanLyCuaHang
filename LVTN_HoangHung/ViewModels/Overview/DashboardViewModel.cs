using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LVTN_HoangHung.Data.Repositories;
using LVTN_HoangHung.Items;
using LVTN_HoangHung.Services;

namespace LVTN_HoangHung.ViewModels;

public partial class DashboardViewModel : ObservableObject, IPageFeedback
{
    public PageFeedback Notices { get; } = new("trang tổng quan");

    private readonly IDashboardRepository repository;
    private readonly AppSettingsStore settings;
    private CancellationTokenSource? pending;
    private int version;
    [ObservableProperty] private DateTime? selectedDate = DateTime.Today;
    [ObservableProperty] private DashboardSnapshot? data;
    [ObservableProperty] private bool isBusy;
    [ObservableProperty] private string error = "";
    [ObservableProperty] private DateTime? lastUpdated;
    [ObservableProperty] private List<DashboardChartDay> chartDays = new();
    public event Action<DashboardNavigationRequest>? NavigationRequested;

    public DashboardViewModel() : this(new DashboardRepository(), AppSettingsStore.Instance) { }
    public DashboardViewModel(IDashboardRepository repository, AppSettingsStore settings)
    {
        this.repository = repository;
        this.settings = settings;
    }

    public bool IsIdle => !IsBusy;
    public bool HasData => Data != null;
    public bool HasError => Error.Length > 0;
    public bool NoInvoices => HasData && Data!.RecentInvoices.Count == 0;
    public bool NoLowStock => HasData && Data!.LowStockCount == 0;
    public string Subtitle => $"Theo dõi hoạt động cửa hàng {settings.Current.StoreName}.";
    public string RevenueText => HasData ? SaleInvoiceItem.DinhDangTien(TinhDoanhThuTheoNgay(Data!.Day)) : "—";
    public string InvoiceCountText => HasData ? $"{DinhDangSo(Data!.CompletedInvoices)} hóa đơn" : "—";
    public string AverageText => !HasData ? "Chưa có dữ liệu" : Data!.CompletedInvoices == 0
        ? $"Ngày {Data.Day:dd/MM/yyyy} chưa có hóa đơn hoàn tất"
        : $"Trung bình {SaleInvoiceItem.DinhDangTien(TinhDoanhThuTheoNgay(Data.Day) / Data.CompletedInvoices)}";
    public string TotalStockText => HasData ? $"{DinhDangSo(Data!.TotalStock)} sản phẩm" : "—";
    public string StockSummary => HasData ? $"{DinhDangSo(Data!.ProductCount)} sản phẩm · {DinhDangSo(Data.StockItemCount)} mã hàng" : "Tồn kho hiện tại";
    public string LowCountText => HasData ? $"{DinhDangSo(Data!.LowStockCount)} tồn thấp" : "—";
    public string WarrantySummary => HasData ? $"{DinhDangSo(Data!.OpenWarranties)} phiếu bảo hành chưa trả" : "Tình trạng hiện tại";
    public string ThresholdText => $"Đang kinh doanh · Tồn ≤ {DinhDangSo(settings.Current.LowStockThreshold)}";
    public string LowStockSummary => HasData
        ? $"{DinhDangSo(Data!.LowStockCount)} sản phẩm, gồm {DinhDangSo(Data.OutOfStockCount)} hết hàng · Hiển thị tối đa 5"
        : "Chưa có dữ liệu";
    private static bool NgayHopLe(DateTime day) => day.Date >= DateTime.MinValue.AddDays(6) && day.Date < DateTime.MaxValue.Date;
    public string WeekLabel => SelectedDate is { } day && NgayHopLe(day)
        ? $"7 ngày: {day.AddDays(-6):dd/MM/yyyy} – {day:dd/MM/yyyy}"
        : "Chọn ngày thống kê hợp lệ";
    public string WeekTotalText => HasData ? SaleInvoiceItem.DinhDangTien(ChartDays.Sum(x => x.Revenue)) : "—";
    public string ChangeText
    {
        get
        {
            if (!HasData)
                return "So với ngày trước";
            var current = TinhDoanhThuTheoNgay(Data!.Day);
            var previous = TinhDoanhThuTheoNgay(Data.Day.AddDays(-1));
            if (previous == 0)
                return current == 0 ? "Hai ngày chưa có doanh thu" : "Ngày trước chưa có doanh thu";
            var percentage = (current - previous) / previous * 100;
            return percentage == 0 ? "Không đổi so với ngày trước" : $"{(percentage > 0 ? "Tăng" : "Giảm")} {DinhDangSo(Math.Abs(percentage), 1)}% so với ngày trước";
        }
    }

    public string UpdateText => IsBusy ? "Đang tải dữ liệu…" : LastUpdated is { } value ? $"Cập nhật lúc {value:HH:mm:ss dd/MM/yyyy}" : "Chưa tải dữ liệu";
    public string OperationalNotice => !HasData ? "Chưa có dữ liệu vận hành." :
        $"Hẹn trả hôm nay: {DinhDangSo(Data!.WarrantiesDueToday)} · Quá hẹn: {DinhDangSo(Data.OverdueWarranties)}.";

    private static string DinhDangSo(decimal value, int decimals = 0) => value.ToString($"N{decimals}", System.Globalization.CultureInfo.GetCultureInfo("vi-VN"));
    private decimal TinhDoanhThuTheoNgay(DateTime day) => Data?.RevenueDays.Where(x => x.Date.Date == day.Date).Sum(x => x.Revenue) ?? 0;

    partial void OnSelectedDateChanged(DateTime? value) => _ = TaiDuLieuAsync();
    partial void OnIsBusyChanged(bool value) => ThongBaoThayDoi();
    partial void OnErrorChanged(string value) => OnPropertyChanged(nameof(HasError));

    [RelayCommand]
    public async Task TaiDuLieuAsync()
    {
        var request = ++version;
        pending?.Cancel();
        var source = pending = new CancellationTokenSource();
        if (SelectedDate is not { } day || !NgayHopLe(day))
        {
            Data = null;
            ChartDays = new();
            LastUpdated = null;
            IsBusy = false;
            Error = "Vui lòng chọn ngày thống kê hợp lệ.";
            ThongBaoThayDoi();
            pending = null;
            source.Dispose();
            return;
        }
        if (Data?.Day.Date != day.Date)
        {
            Data = null;
            ChartDays = new();
            LastUpdated = null;
        }
        IsBusy = true;
        Error = "";
        ThongBaoThayDoi();
        try
        {
            var result = await repository.TaiDuLieuAsync(day.Date, settings.Current.LowStockThreshold, source.Token);
            if (request != version || source.IsCancellationRequested)
                return;
            Data = result;
            var days = Enumerable.Range(0, 7).Select(i => day.Date.AddDays(i - 6)).ToList();
            var max = Math.Max(1m, result.RevenueDays.Where(x => x.Date >= days[0] && x.Date < day.Date.AddDays(1)).Select(x => x.Revenue).DefaultIfEmpty(0).Max());
            ChartDays = days.Select(date => { var amount = TinhDoanhThuTheoNgay(date); return new DashboardChartDay(date, amount, (double)(amount / max * 165m), date == day.Date); }).ToList();
            LastUpdated = DateTime.Now;
            Notices.BaoTaiThanhCong();
        }
        catch (OperationCanceledException) { }
        catch (Exception ex)
        {
            if (request == version)
            {
                Notices.BaoLoiTaiDuLieu(ex, TaiDuLieuAsync);
                Error = HasData ? "Số liệu bên dưới thuộc lần cập nhật trước." : "Chưa có số liệu. Bấm Thử lại sau khi kiểm tra kết nối.";
            }
        }
        finally
        {
            if (request == version)
            {
                IsBusy = false;
                ThongBaoThayDoi();
                pending = null;
            }
            source.Dispose();
        }
    }

    public void HuyTaiDuLieu()
    {
        ++version;
        pending?.Cancel();
        pending = null;
        IsBusy = false;
    }

    [RelayCommand]
    private void ChonHomNay()
    {
        if (SelectedDate?.Date == DateTime.Today)
            _ = TaiDuLieuAsync();
        else
            SelectedDate = DateTime.Today;
    }

    [RelayCommand]
    private void MoBanHang() => NavigationRequested?.Invoke(new(DashboardDestination.Sales));

    [RelayCommand]
    private void MoNhapHang() => NavigationRequested?.Invoke(new(DashboardDestination.Purchases));

    [RelayCommand]
    private void MoSanPham() => NavigationRequested?.Invoke(new(DashboardDestination.Products));

    [RelayCommand]
    private void MoLichSu() => NavigationRequested?.Invoke(new(DashboardDestination.SalesHistory));

    [RelayCommand]
    private void XemHoaDon(DashboardInvoiceItem? invoice)
    {
        if (invoice != null)
            NavigationRequested?.Invoke(new(DashboardDestination.SalesHistory, invoice.Id));
    }

    private void ThongBaoThayDoi()
    {
        foreach (var name in new[]
        {
            nameof(IsIdle), nameof(HasData), nameof(NoInvoices), nameof(NoLowStock), nameof(Subtitle),
            nameof(RevenueText), nameof(InvoiceCountText), nameof(AverageText), nameof(TotalStockText),
            nameof(StockSummary), nameof(LowCountText), nameof(WarrantySummary), nameof(ThresholdText),
            nameof(LowStockSummary), nameof(WeekLabel), nameof(WeekTotalText), nameof(ChangeText),
            nameof(UpdateText), nameof(OperationalNotice)
        })
            OnPropertyChanged(name);
    }
}
