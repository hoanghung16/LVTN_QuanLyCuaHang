using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using LVTN_HoangHung.Data;
using LVTN_HoangHung.Data.Repositories;
using LVTN_HoangHung.Items;
using LVTN_HoangHung.Models;
using LVTN_HoangHung.Validation;
using LVTN_HoangHung.ViewModels;
using LVTN_HoangHung.Views.Warranties;
using Microsoft.EntityFrameworkCore;

static class Program
{
    private static int checks;
    private static void Check(bool result, string label)
    { if (!result) throw new Exception(label); checks++; Console.WriteLine("PASS: " + label); }

    [STAThread] static int Main(string[] args)
    {
        try
        {
            if (args.Contains("--database-read"))
            {
                var rows = new WarrantyRepository().LoadAsync().GetAwaiter().GetResult();
                Console.WriteLine($"Read {rows.Count} warranties; no writes."); return 0;
            }
            LogicAsync().GetAwaiter().GetResult();
            Ui();
            Console.WriteLine($"PASS: {checks} checks; no database writes."); return 0;
        }
        catch (Exception ex) { Console.Error.WriteLine(ex); return 1; }
    }

    static WarrantyItem Receipt(int id = 1) => new()
    {
        Id = id, Serial = "A55-A001", Problem = "Màn hình nhấp nháy", ReceivedDate = DateTime.Today,
        Device = new WarrantyDeviceItem { Serial = "A55-A001", Product = "Samsung Galaxy A55 · 128 GB · Xanh đậm", Customer = "Trần Thị Hương", Phone = "0987654321", Status = "DA_BAN", Invoice = "HD261201-005" }
    };

    static async Task LogicAsync()
    {
        var item = Receipt();
        Check(WarrantyValidation.Validate(item) == null, "valid receipt with optional dates empty");
        item.DueDate = DateTime.Today.AddDays(-1);
        Check(WarrantyValidation.Validate(item) != null, "due date before receipt rejected");
        item.DueDate = null; item.Status = "DA_TRA";
        Check(WarrantyValidation.Validate(item) != null, "returned receipt requires actual date");
        item.ReturnedDate = DateTime.Today.AddDays(-1);
        Check(WarrantyValidation.Validate(item) != null, "return before receipt rejected");
        item.ReturnedDate = DateTime.Today;
        Check(WarrantyValidation.Validate(item) == null, "same day handover allowed");
        item.Status = "HUY";
        Check(WarrantyValidation.Validate(item) != null, "canceled receipt cannot carry return date");
        item.ReturnedDate = null; item.Notes = new string('a', 501);
        Check(WarrantyValidation.Validate(item) != null, "notes length enforced");
        item.Notes = ""; item.Resolution = new string('a', 1001);
        Check(WarrantyValidation.Validate(item) != null, "resolution length enforced");
        item.Resolution = ""; item.Problem = "  ";
        Check(WarrantyValidation.Validate(item) != null, "blank problem rejected");

        var fake = new FakeRepository();
        var vm = new WarrantyManagementViewModel(fake);
        await vm.LoadAsync();
        Check(vm.Receipts.Count == 8 && vm.CanNext, "pagination eight per page");
        vm.NextCommand.Execute(null);
        Check(vm.Receipts.Count == 2 && vm.CanPrevious, "next page");
        vm.SearchText = "0987654321";
        Check(vm.Receipts.Count == 8, "phone search resets page");
        vm.StatusFilter = "HUY";
        Check(vm.Receipts.Count == 0, "status filter");
        vm.StatusFilter = ""; vm.SearchText = "";
        vm.SelectedReceipt = vm.Receipts[0];
        vm.EditCommand.Execute(null); vm.Draft!.Problem = "Changed";
        Check(vm.SelectedReceipt.Problem != vm.Draft.Problem && !vm.CanBrowse, "independent edit draft and browsing lock");
        vm.CancelEditCommand.Execute(null);
        Check(vm.Draft!.Problem == vm.SelectedReceipt.Problem, "discard restores saved details");
        vm.AddCommand.Execute(null); vm.Draft!.Serial = "missing"; vm.Draft.Problem = "Lỗi";
        await vm.LookupCommand.ExecuteAsync(null); await vm.SaveCommand.ExecuteAsync(null);
        Check(fake.Saves == 0 && vm.IsAddOpen, "unknown serial cannot save");
        vm.Draft.Serial = "A55-A001"; await vm.LookupCommand.ExecuteAsync(null);
        vm.Draft.Serial = "changed"; await vm.SaveCommand.ExecuteAsync(null);
        Check(fake.Saves == 0, "changed serial requires lookup again");
        vm.Draft.Serial = "A55-A001"; await vm.SaveCommand.ExecuteAsync(null);
        Check(fake.Saves == 1 && !vm.IsAddOpen && !vm.IsEditing, "accept saves and closes form");
        vm.SelectedReceipt = vm.Receipts[0]; vm.HandoverCommand.Execute(null);
        Check(vm.IsDialogOpen && vm.Draft!.ReturnedDate == DateTime.Today, "handover confirmation has default date");
        vm.Draft!.ReturnedDate = DateTime.Today.AddDays(-1); await vm.ConfirmCommand.ExecuteAsync(null);
        Check(fake.Saves == 1 && vm.IsDialogOpen, "invalid handover stays open without write");
        vm.Draft.ReturnedDate = DateTime.Today; await vm.ConfirmCommand.ExecuteAsync(null);
        Check(fake.Saves == 2 && fake.LastSaved!.Status == "DA_TRA", "handover persists returned status");
        vm.SelectedReceipt = vm.Receipts[1]; vm.CancelReceiptCommand.Execute(null); vm.Draft!.Notes = "Khách không sửa";
        await vm.ConfirmCommand.ExecuteAsync(null);
        Check(fake.Saves == 3 && fake.LastSaved!.Status == "HUY" && fake.LastSaved.Notes == "Khách không sửa", "cancel keeps notes and history");
        vm.SelectedReceipt = new WarrantyItem { Status = "HUY" };
        Check(!vm.CanChange, "closed receipt read only");

        var entity = new PHIEU_BAO_HANH { ma_seri = "A", mo_ta_loi = "Lỗi", trang_thai = "TIEP_NHAN" };
        var fingerprint = CatalogConcurrency.Capture(entity); entity.ghi_chu = "Changed elsewhere";
        Check(fingerprint != CatalogConcurrency.Capture(entity), "concurrency fingerprint includes notes");
        using var db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseSqlServer("Server=unused;Database=unused;Integrated Security=true;TrustServerCertificate=true").Options);
        Check(db.Model.FindEntityType(typeof(PHIEU_BAO_HANH))!.FindProperty("trang_thai")!.IsConcurrencyToken, "EF checks original receipt status on update");
    }

    static void Pump() => Dispatcher.CurrentDispatcher.Invoke(() => { }, DispatcherPriority.ContextIdle);
    static void Ui()
    {
        var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        app.Resources.MergedDictionaries.Add(new ResourceDictionary { Source = new Uri("/LVTN_HoangHung;component/Resources/Styles/Controls.xaml", UriKind.Relative) });
        var listener = new BindingErrors(); PresentationTraceSources.DataBindingSource.Listeners.Add(listener);
        var vm = new WarrantyManagementViewModel(new FakeRepository()); vm.LoadAsync().GetAwaiter().GetResult();
        vm.SelectedReceipt = vm.Receipts[0];
        var view = new WarrantyManagementView(vm, false);
        var window = new Window { Content = view, Width = 1450, Height = 950, ShowInTaskbar = false, WindowStyle = WindowStyle.None };
        window.Show(); Pump();
        Check(view.ActualWidth > 1000, "WPF main view renders");
        vm.AddCommand.Execute(null); Pump();
        Check(vm.IsAddOpen, "receive overlay renders");
        SaveImage(view, "receive-empty.png");
        vm.Draft!.Serial = "A55-A001"; vm.Draft.Problem = "Màn hình nhấp nháy";
        vm.LookupCommand.ExecuteAsync(null).GetAwaiter().GetResult(); Pump();
        SaveImage(view, "receive.png");
        vm.CancelEditCommand.Execute(null); vm.HandoverCommand.Execute(null); Pump();
        Check(!WarrantyEditor.HasInputError(view), "handover date has no false validation error");
        SaveImage(view, "handover.png");
        vm.CloseDialogCommand.Execute(null); vm.CancelReceiptCommand.Execute(null); Pump(); SaveImage(view, "cancel.png");
        vm.CloseDialogCommand.Execute(null); window.Width = 1100; window.Height = 760; Pump(); SaveImage(view, "main-1100.png");
        Check(listener.Errors.Count == 0, "no WPF binding errors: " + string.Join(" | ", listener.Errors));
        var document = WarrantyManagementView.CreateDocument(Receipt());
        Check(new TextRange(document.ContentStart, document.ContentEnd).Text.Contains("A55-A001"), "print document includes serial");
        window.Close();
    }

    static void SaveImage(FrameworkElement element, string name)
    {
        Directory.CreateDirectory("artifacts");
        var bitmap = new RenderTargetBitmap((int)element.ActualWidth, (int)element.ActualHeight, 96, 96, PixelFormats.Pbgra32);
        bitmap.Render(element); var encoder = new PngBitmapEncoder(); encoder.Frames.Add(BitmapFrame.Create(bitmap));
        using var stream = File.Create(Path.Combine("artifacts", name)); encoder.Save(stream);
    }

    sealed class BindingErrors : TraceListener
    {
        public List<string> Errors { get; } = new();
        public override void Write(string? message) { }
        public override void WriteLine(string? message) { if (!string.IsNullOrEmpty(message)) Errors.Add(message); }
    }

    sealed class FakeRepository : IWarrantyRepository
    {
        public int Saves;
        public WarrantyItem? LastSaved;
        private readonly List<WarrantyItem> rows = Enumerable.Range(1, 10).Select(Receipt).ToList();
        public Task<List<WarrantyItem>> LoadAsync() => Task.FromResult(rows.Select(x => x.Copy()).ToList());
        public Task<WarrantyDeviceItem?> FindDeviceAsync(string serial) => Task.FromResult(serial == "A55-A001" ? Receipt().Device : null);
        public Task<List<WarrantyItem>> HistoryAsync(string serial) => Task.FromResult(new List<WarrantyItem>());
        public Task<int> SaveAsync(WarrantyItem item)
        { Saves++; LastSaved = item.Copy(); return Task.FromResult(item.Id == 0 ? 1 : item.Id); }
    }
}
