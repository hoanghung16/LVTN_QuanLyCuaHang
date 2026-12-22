using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LVTN_HoangHung.Data.Repositories;
using LVTN_HoangHung.Items;
using LVTN_HoangHung.Services;

namespace LVTN_HoangHung.ViewModels;

public partial class DashboardViewModel : ObservableObject
{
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
    public string RevenueText => HasData ? SaleInvoiceItem.Money(RevenueAt(Data!.Day)) : "—";
    public string InvoiceCountText => HasData ? $"{N(Data!.CompletedInvoices)} hóa đơn" : "—";
    public string AverageText => !HasData ? "Chưa có dữ liệu" : Data!.CompletedInvoices == 0
        ? $"Ngày {Data.Day:dd/MM/yyyy} chưa có hóa đơn hoàn tất"
        : $"Trung bình {SaleInvoiceItem.Money(RevenueAt(Data.Day) / Data.CompletedInvoices)}";
    public string TotalStockText => HasData ? $"{N(Data!.TotalStock)} sản phẩm" : "—";
    public string StockSummary => HasData ? $"{N(Data!.ProductCount)} sản phẩm · {N(Data.StockItemCount)} mã hàng" : "Tồn kho hiện tại";
    public string LowCountText => HasData ? $"{N(Data!.LowStockCount)} tồn thấp" : "—";
    public string WarrantySummary => HasData ? $"{N(Data!.OpenWarranties)} phiếu bảo hành chưa trả" : "Tình trạng hiện tại";
    public string ThresholdText => $"Đang kinh doanh · Tồn ≤ {N(settings.Current.LowStockThreshold)}";
    public string LowStockSummary => HasData
        ? $"{N(Data!.LowStockCount)} sản phẩm, gồm {N(Data.OutOfStockCount)} hết hàng · Hiển thị tối đa 5"
        : "Chưa có dữ liệu";
    private static bool ValidDay(DateTime day) => day.Date >= DateTime.MinValue.AddDays(6) && day.Date < DateTime.MaxValue.Date;
    public string WeekLabel => SelectedDate is { } day && ValidDay(day)
        ? $"7 ngày: {day.AddDays(-6):dd/MM/yyyy} – {day:dd/MM/yyyy}"
        : "Chọn ngày thống kê hợp lệ";
    public string WeekTotalText => HasData ? SaleInvoiceItem.Money(ChartDays.Sum(x => x.Revenue)) : "—";
    public string ChangeText
    {
        get
        {
            if (!HasData)
                return "So với ngày trước";
            var current = RevenueAt(Data!.Day);
            var previous = RevenueAt(Data.Day.AddDays(-1));
            if (previous == 0)
                return current == 0 ? "Hai ngày chưa có doanh thu" : "Ngày trước chưa có doanh thu";
            var percentage = (current - previous) / previous * 100;
            return percentage == 0 ? "Không đổi so với ngày trước" : $"{(percentage > 0 ? "Tăng" : "Giảm")} {N(Math.Abs(percentage), 1)}% so với ngày trước";
        }
    }

    public string UpdateText => IsBusy ? "Đang tải dữ liệu…" : LastUpdated is { } value ? $"Cập nhật lúc {value:HH:mm:ss dd/MM/yyyy}" : "Chưa tải dữ liệu";
    public string OperationalNotice => !HasData ? "Chưa có dữ liệu vận hành." :
        $"Hẹn trả hôm nay: {N(Data!.WarrantiesDueToday)} · Quá hẹn: {N(Data.OverdueWarranties)}.";

    private static string N(decimal value, int decimals = 0) => value.ToString($"N{decimals}", System.Globalization.CultureInfo.GetCultureInfo("vi-VN"));
    private decimal RevenueAt(DateTime day) => Data?.RevenueDays.Where(x => x.Date.Date == day.Date).Sum(x => x.Revenue) ?? 0;

    partial void OnSelectedDateChanged(DateTime? value) => _ = LoadAsync();
    partial void OnIsBusyChanged(bool value) => Notify();
    partial void OnErrorChanged(string value) => OnPropertyChanged(nameof(HasError));

    [RelayCommand]
    public async Task LoadAsync()
    {
        var request = ++version;
        pending?.Cancel();
        var source = pending = new CancellationTokenSource();
        if (SelectedDate is not { } day || !ValidDay(day))
        {
            Data = null;
            ChartDays = new();
            LastUpdated = null;
            IsBusy = false;
            Error = "Vui lòng chọn ngày thống kê hợp lệ.";
            Notify();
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
        Notify();
        try
        {
            var result = await repository.LoadAsync(day.Date, settings.Current.LowStockThreshold, source.Token);
            if (request != version || source.IsCancellationRequested)
                return;
            Data = result;
            var days = Enumerable.Range(0, 7).Select(i => day.Date.AddDays(i - 6)).ToList();
            var max = Math.Max(1m, result.RevenueDays.Where(x => x.Date >= days[0] && x.Date < day.Date.AddDays(1)).Select(x => x.Revenue).DefaultIfEmpty(0).Max());
            ChartDays = days.Select(date => { var amount = RevenueAt(date); return new DashboardChartDay(date, amount, (double)(amount / max * 165m), date == day.Date); }).ToList();
            LastUpdated = DateTime.Now;
        }
        catch (OperationCanceledException) { }
        catch (Exception)
        {
            if (request == version)
                Error = HasData ? "Không làm mới được dữ liệu. Các số liệu bên dưới thuộc lần cập nhật trước." : "Không tải được trang Tổng quan. Kiểm tra kết nối CSDL rồi bấm Tải lại.";
        }
        finally
        {
            if (request == version)
            {
                IsBusy = false;
                Notify();
                pending = null;
            }
            source.Dispose();
        }
    }

    public void CancelLoading()
    {
        ++version;
        pending?.Cancel();
        pending = null;
        IsBusy = false;
    }

    [RelayCommand]
    private void Today()
    {
        if (SelectedDate?.Date == DateTime.Today)
            _ = LoadAsync();
        else
            SelectedDate = DateTime.Today;
    }

    [RelayCommand]
    private void OpenSales() => NavigationRequested?.Invoke(new(DashboardDestination.Sales));

    [RelayCommand]
    private void OpenPurchases() => NavigationRequested?.Invoke(new(DashboardDestination.Purchases));

    [RelayCommand]
    private void OpenProducts() => NavigationRequested?.Invoke(new(DashboardDestination.Products));

    [RelayCommand]
    private void OpenHistory() => NavigationRequested?.Invoke(new(DashboardDestination.SalesHistory));

    [RelayCommand]
    private void ViewInvoice(DashboardInvoiceItem? invoice)
    {
        if (invoice != null)
            NavigationRequested?.Invoke(new(DashboardDestination.SalesHistory, invoice.Id));
    }

    private void Notify()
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
