using System.IO;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using LVTN_HoangHung.Data;
using LVTN_HoangHung.Data.Repositories;
using LVTN_HoangHung.Items;
using LVTN_HoangHung.Services;
using LVTN_HoangHung.ViewModels;
using LVTN_HoangHung.Views.Overview;
using Microsoft.EntityFrameworkCore;

static class Program
{
    static int checks;
    static readonly DateTime day = DateTime.Today;
    static readonly AppSettingsStore settings = new(Path.Combine(Path.GetTempPath(), "HungShopDashboardSmoke-" + Guid.NewGuid().ToString("N")));
    static void Check(bool ok, string label) { if (!ok) throw new Exception(label); checks++; Console.WriteLine("PASS: " + label); }
    [STAThread] static int Main(string[] args)
    {
        try
        {
            if (args.Contains("--database-read"))
            {
                try
                {
                    using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(8));
                    var snapshot = new DashboardRepository().LoadAsync(day, 5, timeout.Token).GetAwaiter().GetResult();
                    Console.WriteLine($"DATABASE_READ_OK: {snapshot.ProductCount} products; {snapshot.RecentInvoices.Count} recent invoices; no writes.");
                    return 0;
                }
                catch (Exception ex) { Console.WriteLine("DATABASE_READ_UNAVAILABLE: " + ex.GetType().Name); return 2; }
            }
            LogicAsync().GetAwaiter().GetResult();
            Sql(); Ui();
            Console.WriteLine($"PASS: {checks} dashboard checks; no SQL access or user settings writes.");
            return 0;
        }
        catch (Exception ex) { Console.Error.WriteLine(ex); return 1; }
    }
    static DashboardSnapshot Snapshot(DateTime date) => new()
    {
        Day = date, CompletedInvoices = 2, TotalStock = 2147483650L, ProductCount = 4, StockItemCount = 7,
        RevenueDays = new() { new(date, 2000000), new(date.AddDays(-1), 1000000), new(date.AddDays(-3), 500000) },
        LowStockCount = 2, OutOfStockCount = 1, PendingPurchases = 2, DraftSales = 3, OpenWarranties = 4, WarrantiesDueToday = 1, OverdueWarranties = 2,
        LowStock = new() { new() { ProductId = 1, Name = "Cáp sạc USB-C", Brand = "GENG", Stock = 0, IsActive = true }, new() { ProductId = 2, Name = "iPhone 15 128GB", Brand = "Apple", Stock = 3, IsActive = true } },
        RecentInvoices = new() { new(1, date.AddHours(12), "Nguyễn Văn An", 1000000, "DA_XAC_NHAN", true), new(2, date.AddHours(10), "Khách lẻ", 250000, "NHAP", false), new(3, date.AddHours(9), "Nguyễn Thị Bình", 500000, "DA_HUY", false) }
    };
    static async Task LogicAsync()
    {
        var repository = new FakeRepository();
        var vm = new DashboardViewModel(repository, settings);
        Check(!vm.HasData && vm.RevenueText == "—", "Before loading, placeholders are not fabricated zero revenue");
        await vm.LoadAsync();
        Check(vm.RevenueText.Contains("2.000.000") && vm.AverageText.Contains("1.000.000"), "Daily revenue and invoice average use selected-day net sales");
        Check(vm.ChartDays.Count == 7 && vm.ChartDays.First().Date == day.AddDays(-6) && vm.ChartDays.Last().Date == day,
            "Chart always includes exactly seven chronological dates");
        Check(vm.ChartDays.Count(x => x.Revenue == 0) == 4 && vm.ChartDays.Where(x => x.Revenue == 0).All(x => x.Height == 0), "Missing days are zero-filled without visible fake bars");
        Check(vm.ChartDays.Max(x => x.Height) == 165 && vm.ChangeText.Contains("100"), "Chart scale and previous-day change are calculated from real amounts");
        Check(vm.TotalStockText.Contains("2.147.483.650"), "Stock total supports quantities larger than Int32");
        Check(repository.Threshold == settings.Current.LowStockThreshold, "Low stock uses the configured threshold");
        DashboardNavigationRequest? navigation = null; vm.NavigationRequested += value => navigation = value;
        vm.ViewInvoiceCommand.Execute(vm.Data!.RecentInvoices[0]);
        Check(navigation is { Destination: DashboardDestination.SalesHistory, InvoiceId: 1 }, "Invoice shortcut carries the exact invoice ID");
        vm.OpenPurchasesCommand.Execute(null);
        Check(navigation?.Destination == DashboardDestination.Purchases, "Purchase shortcut targets the actual purchase module");
        repository.Throw = true; await vm.LoadAsync();
        Check(vm.HasError && vm.HasData && vm.LastUpdated != null, "Failed refresh retains prior data and explicitly flags it as stale");
        vm.SelectedDate = day.AddDays(-1);
        Check(vm.HasError && !vm.HasData && vm.RevenueText == "—", "A failed date change cannot show revenue from the previously selected day");
        vm.SelectedDate = null;
        Check(vm.HasError && !vm.IsBusy, "Clearing the date produces a recoverable validation message");
        vm.SelectedDate = DateTime.MaxValue.Date;
        Check(vm.HasError && !vm.IsBusy && !vm.HasData, "An extreme calendar date cannot overflow the reporting interval");
        repository.Throw = false; vm.SelectedDate = day;
        Check(vm.HasData && !vm.HasError, "A valid date recovers after an empty date selection");
        var empty = new DashboardViewModel(new EmptyRepository(), settings); await empty.LoadAsync();
        Check(empty.NoInvoices && empty.NoLowStock && empty.ChartDays.Count == 7 && empty.RevenueText.Contains("0"), "Empty database has true zero totals and explicit empty lists");
        var controlled = new ControlledRepository(); var changing = new DashboardViewModel(controlled, settings);
        var updated = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        changing.PropertyChanged += (_, e) => { if (e.PropertyName == nameof(DashboardViewModel.Data) && changing.Data?.Day == day.AddDays(-2)) updated.TrySetResult(true); };
        var old = changing.LoadAsync(); changing.SelectedDate = day.AddDays(-2);
        controlled.Requests[1].Completion.SetResult(Snapshot(day.AddDays(-2))); await updated.Task.WaitAsync(TimeSpan.FromSeconds(3));
        controlled.Requests[0].Completion.SetResult(Snapshot(day)); await old;
        Check(changing.Data?.Day == day.AddDays(-2), "Late responses cannot overwrite the newer date selection");
        var sales = new SaleManagementViewModel(new FakeSales(), new CustomerRepository());
        await sales.LoadAsync(); sales.SelectedVariant = sales.Variants[0]; sales.QuantityText = "1"; sales.AddLineCommand.Execute(null);
        var before = sales.Snapshot().Fingerprint;
        await sales.OpenDashboardHistoryAsync(42);
        Check(sales.IsDetailsOpen && sales.ViewedInvoice?.Id == 42 && sales.SelectedTab == 1,
            "Dashboard invoice navigation opens fresh invoice details in history");
        Check(sales.Snapshot().Fingerprint == before && sales.Lines.Single().VariantId == 1,
            "Viewing an invoice from dashboard preserves the unsaved sales cart");
    }
    static void Sql()
    {
        using var db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseSqlServer("Server=unused;Database=unused;Integrated Security=true;TrustServerCertificate=true").Options);
        var revenue = (IQueryable<DashboardRevenueDay>)typeof(DashboardRepository).GetMethod("RevenueQuery", BindingFlags.NonPublic | BindingFlags.Static)!
            .Invoke(null, new object[] { db, day.AddDays(-6), day.AddDays(1) })!;
        var sql = revenue.ToQueryString();
        Check(sql.Contains("DA_XAC_NHAN") && sql.Contains("da_thanh_toan") && sql.Contains("tong_thanh_toan") && sql.Contains("SUM("),
            "Actual revenue SQL filters confirmed payments and sums net totals");
        Check(sql.Contains(">=") && sql.Contains(" < "), "Revenue date range includes start and excludes the next day's boundary");
        var low = (IQueryable<DashboardStockItem>)typeof(DashboardRepository).GetMethod("LowStockQuery", BindingFlags.NonPublic | BindingFlags.Static)!
            .Invoke(null, new object[] { db, 5 })!;
        var lowSql = low.OrderBy(x => x.Stock).ThenBy(x => x.Name).Take(5).ToQueryString();
        Check(lowSql.Contains("bigint") && lowSql.Contains("DANG_KINH_DOANH") && lowSql.Contains("<="),
            "Actual stock SQL supports nullable/no variants, long totals and active-product warning threshold");
    }
    static void Pump()
    {
        var frame = new DispatcherFrame(); Dispatcher.CurrentDispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle, new Action(() => frame.Continue = false)); Dispatcher.PushFrame(frame);
    }
    static void Ui()
    {
        var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        app.Resources.MergedDictionaries.Add(new ResourceDictionary { Source = new Uri("/LVTN_HoangHung;component/Resources/Styles/Controls.xaml", UriKind.Relative) });
        var vm = new DashboardViewModel(new FakeRepository(), settings); vm.LoadAsync().GetAwaiter().GetResult();
        var view = new DashboardView(vm, false); var host = new Window { Width = 1500, Height = 1000, Left = -10000, ShowInTaskbar = false, Content = view };
        host.Show(); Pump();
        foreach (var width in new[] { 1500, 1200, 920, 760 })
        {
            host.Width = width; Pump();
            var stats = (System.Windows.Controls.Primitives.UniformGrid)view.FindName("StatsGrid");
            Check(stats.Columns == (view.ActualWidth < 1000 ? 2 : 4), $"KPI cards adapt at {width}px");
            var chart = (Border)view.FindName("RevenueCard"); var stock = (Border)view.FindName("LowStockCard");
            Check(Grid.GetRow(stock) == (view.ActualWidth < 1180 ? 1 : 0) && chart.ActualWidth <= view.ActualWidth,
                $"Content cards remain inside the viewport at {width}px");
        }
        host.Width = 1500; Pump();
        var folder = "D:/LuanVan/build-check/dashboard-smoke"; Directory.CreateDirectory(folder);
        var bitmap = new RenderTargetBitmap((int)view.ActualWidth, (int)view.ActualHeight, 96, 96, PixelFormats.Pbgra32); bitmap.Render(view);
        using (var file = File.Create(Path.Combine(folder, "dashboard.png"))) { var encoder = new PngBitmapEncoder(); encoder.Frames.Add(BitmapFrame.Create(bitmap)); encoder.Save(file); }
        Check(((DataGrid)view.FindName("RecentList")).Items.Count == 3, "Recent invoice grid renders actual loaded rows");
        host.Close(); app.Shutdown();
    }
    sealed class FakeRepository : IDashboardRepository
    {
        public bool Throw; public int Threshold;
        public Task<DashboardSnapshot> LoadAsync(DateTime date, int threshold, CancellationToken token = default)
        { Threshold = threshold; if (Throw) throw new IOException("Simulated database read failure"); return Task.FromResult(Snapshot(date)); }
    }
    sealed class EmptyRepository : IDashboardRepository
    { public Task<DashboardSnapshot> LoadAsync(DateTime date, int threshold, CancellationToken token = default) => Task.FromResult(new DashboardSnapshot { Day = date }); }
    sealed class ControlledRepository : IDashboardRepository
    {
        public sealed class Request
        {
            public TaskCompletionSource<DashboardSnapshot> Completion = new(TaskCreationOptions.RunContinuationsAsynchronously);
            public Task Completed = Task.CompletedTask;
        }
        public List<Request> Requests = new();
        public Task<DashboardSnapshot> LoadAsync(DateTime date, int threshold, CancellationToken token = default)
        {
            var request = new Request(); Requests.Add(request);
            request.Completed = request.Completion.Task;
            return request.Completion.Task;
        }
    }
    sealed class FakeSales : ISaleRepository
    {
        public Task<List<SaleVariantItem>> LoadVariantsAsync() => Task.FromResult(new List<SaleVariantItem>
            { new() { Id = 1, ProductId = 1, Name = "Cáp sạc", Category = "Phụ kiện", Stock = 10, Price = 100000 } });
        public Task<List<SaleCustomerOption>> LoadCustomersAsync() => Task.FromResult(new List<SaleCustomerOption>());
        public Task<List<SaleInvoiceItem>> LoadHistoryAsync() => Task.FromResult(new List<SaleInvoiceItem> { Invoice() });
        public Task<SaleInvoiceItem> LoadAsync(int id) => Task.FromResult(Invoice());
        public Task CheckSerialAsync(string serial, int variantId, int invoiceId) => throw new NotSupportedException();
        public Task<SaleInvoiceItem> SaveAsync(SaleInvoiceItem value, string? expected, string action) => throw new NotSupportedException();
        private static SaleInvoiceItem Invoice() => new() { Id = 42, Date = day, Paid = true, Status = "DA_XAC_NHAN", Lines = new() { new() { VariantId = 2, Name = "Hàng đã bán", Quantity = 2, Price = 200000 } } };
    }
}
