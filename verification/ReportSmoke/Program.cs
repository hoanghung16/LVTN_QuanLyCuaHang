using System.Data;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using ClosedXML.Excel;
using LVTN_HoangHung.Items;
using LVTN_HoangHung.Data.Repositories;
using LVTN_HoangHung.ViewModels;
using LVTN_HoangHung.Views.Reports;
using LVTN_HoangHung.Services;

static class Program
{
    static int count;
    static void Check(bool ok, string name) { if (!ok) throw new Exception(name); count++; Console.WriteLine("PASS " + name); }
    [STAThread] static int Main(string[] args)
    {
        try
        {
            if (args.Contains("--database-read"))
            {
                using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(12));
                var data = new ReportRepository().LoadAsync(new(DateTime.Today.AddDays(-6), DateTime.Today), timeout.Token).GetAwaiter().GetResult();
                Console.WriteLine($"SQL READ OK: {data.InvoiceCount} invoices, {data.Stock.Count} variants, {data.Warranties.Count} warranties"); return 0;
            }
            var day = DateTime.Today;
            var filter = new ReportFilter(day.AddDays(-6), day);
            var snapshot = new ReportSnapshot { Filter = filter,
                Sales = new() { new(1, day, 1, "Apple", 2, 2000m, 100m), new(1, day, 2, "Apple", 1, 500m, 50m), new(2, day.AddDays(-1), 1, "Apple", 1, 1000m, 0m) },
                Purchases = new() { new(1, day, 1, 5, 3000m), new(1, day, 2, 2, 400m) },
                Stock = new() { new(1, "Điện thoại", "8 GB / Đen", 2147483647), new(2, "Cáp", "Trắng", 5) },
                Warranties = new() { new(1, day, "=001234", "Điện thoại", "HUY"), new(2, day, "000567", "Điện thoại", "DA_TRA") } };
            Check(snapshot.InvoiceCount == 2 && snapshot.Sold == 4 && snapshot.Net == 3350 && snapshot.Discount == 150, "totals and invoice distinct across variants");
            Check(snapshot.CurrentStock == 2147483652L, "stock uses long");
            var daily = snapshot.Table("Doanh thu");
            Check(daily.Rows.Count == 7 && (decimal)daily.Rows[0][5] == 0 && (int)daily.Rows[6][1] == 1, "zero dates and daily distinct invoices");
            Check(snapshot.Bars.Count == 7 && snapshot.Bars.Sum(x => x.Amount) == snapshot.Net && snapshot.Brands.Single().Percent == 100, "chart reconciles with totals");
            Check((long)snapshot.Table("Tồn kho").Rows[0][3] == 5 && snapshot.Table("Bảo hành").Rows.Count == 2, "stock movement and warranty details");
            try { new ReportFilter(day, day.AddDays(-1)).Validate(); throw new Exception("invalid dates accepted"); } catch (ArgumentException) { Check(true, "reject reversed date range"); }
            var folder = Path.GetFullPath(Path.Combine(Environment.CurrentDirectory, "..", "build-check", "report-artifacts")); Directory.CreateDirectory(folder);
            var file = Path.Combine(folder, "report.xlsx"); ReportDocumentBuilder.Export(snapshot, file);
            using (var book = new XLWorkbook(file))
            {
                Check(book.Worksheets.Count == 6 && book.Worksheet("Doanh thu").Cell(12, 6).GetValue<decimal>() == 2350m, "xlsx numeric data and six sheets");
                Check(book.Worksheet("Bảo hành").Cell(6, 3).GetString() == "=001234" && !book.Worksheet("Bảo hành").Cell(6, 3).HasFormula, "serial exported literally");
                Check(book.Worksheet("Doanh thu").Cell(14, 6).GetValue<decimal>() == snapshot.Net, "xlsx total reconciles");
            }
            Logic(snapshot).GetAwaiter().GetResult();
            var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown }; app.Resources.MergedDictionaries.Add(new ResourceDictionary { Source = new Uri("/LVTN_HoangHung;component/Resources/Styles/Controls.xaml", UriKind.Relative) });
            var vm = new ReportViewModel(new Fake(snapshot)) { Data = snapshot };
            foreach (var width in new[] { 800d, 1250d })
            {
                var view = new ReportView(vm, false); var window = new Window { Content = view, Width = width, Height = 900, ShowInTaskbar = false, WindowStartupLocation = WindowStartupLocation.Manual, Left = -3000 };
                window.Show(); window.UpdateLayout();
                Check(view.ActualWidth > 0, "WPF layout " + width);
                foreach (var kind in ReportViewModel.Kinds) { vm.Kind = kind; window.UpdateLayout(); Check(vm.Detail != null, "table " + kind + " at " + width); }
                var bitmap = new RenderTargetBitmap((int)view.ActualWidth, (int)view.ActualHeight, 96, 96, PixelFormats.Pbgra32); bitmap.Render(view);
                var encoder = new PngBitmapEncoder(); encoder.Frames.Add(BitmapFrame.Create(bitmap)); using(var output = File.Create(Path.Combine(folder, $"report-{width}.png"))) encoder.Save(output);
                window.Close();
            }
            var doc = ReportDocumentBuilder.Create(snapshot, "Bán hàng"); var paginator = ((IDocumentPaginatorSource)doc).DocumentPaginator; paginator.ComputePageCount();
            Check(paginator.PageCount > 0, "print document pagination");
            Console.WriteLine($"PASS {count} checks. Artifacts: {folder}"); return 0;
        }
        catch (Exception ex) { Console.Error.WriteLine(ex); return 1; }
    }
    static async Task Logic(ReportSnapshot snapshot)
    {
        var repo = new Fake(snapshot); var vm = new ReportViewModel(repo);
        await vm.LoadAsync(); Check(vm.CanOutput, "loaded filter permits output");
        vm.From = vm.From!.Value.AddDays(-1); Check(!vm.CanOutput, "changed filter blocks stale output");
        await vm.LoadAsync(); Check(vm.CanOutput, "apply updated filter");
        vm.From = vm.To!.Value.AddDays(1); await vm.LoadAsync(); Check(!vm.CanOutput && vm.Error.Length > 0, "invalid filter blocks output");
        vm.Period = "Tháng trước"; Check(vm.From!.Value.Day == 1 && vm.To!.Value.Month == DateTime.Today.AddMonths(-1).Month && vm.Period == "Tháng trước", "date preset");
        vm.Reset(); Check(vm.Period == "7 ngày gần nhất" && vm.Product!.Id == 0, "reset filters");
        vm.Brand = new ReportOption(2, "Samsung"); Check(vm.Products.Count == 1 && vm.Product!.Id == 0, "dependent product filter resets incompatible selection");
        vm.Reset();
        var slow = new Delayed(snapshot); var concurrent = new ReportViewModel(slow);
        var first = concurrent.LoadAsync(); concurrent.From = concurrent.From!.Value.AddDays(-1); var second = concurrent.LoadAsync();
        slow.Requests[1].Completion.SetResult(slow.Result(slow.Requests[1].Filter)); await second;
        slow.Requests[0].Completion.SetResult(slow.Result(slow.Requests[0].Filter)); await first;
        Check(concurrent.Data!.Filter.From == concurrent.From && !concurrent.IsBusy, "late response cannot replace newer filters");
        repo.Fail = true; await vm.LoadAsync(); Check(!vm.CanOutput && vm.Data != null && vm.Error.Length > 0, "failed reload retains labeled data and blocks export");
    }
    sealed class Delayed(ReportSnapshot data) : IReportRepository
    {
        public List<(ReportFilter Filter, TaskCompletionSource<ReportSnapshot> Completion)> Requests = new();
        public Task<ReportCatalog> LoadCatalogAsync(CancellationToken token = default) => Task.FromResult(new ReportCatalog());
        public Task<ReportSnapshot> LoadAsync(ReportFilter filter, CancellationToken token = default)
        { var completion = new TaskCompletionSource<ReportSnapshot>(); Requests.Add((filter, completion)); return completion.Task; }
        public ReportSnapshot Result(ReportFilter filter) => new() { Filter = filter, Sales = data.Sales, Purchases = data.Purchases, Stock = data.Stock, Warranties = data.Warranties };
    }
    sealed class Fake(ReportSnapshot data) : IReportRepository
    {
        public bool Fail;
        public Task<ReportCatalog> LoadCatalogAsync(CancellationToken token = default) => Task.FromResult(new ReportCatalog { Products = new() { new(1, "Điện thoại", 1, 1) } });
        public Task<ReportSnapshot> LoadAsync(ReportFilter filter, CancellationToken token = default) => Fail ? Task.FromException<ReportSnapshot>(new Exception()) : Task.FromResult(new ReportSnapshot { Filter = filter, Sales = data.Sales, Purchases = data.Purchases, Stock = data.Stock, Warranties = data.Warranties });
    }
}
