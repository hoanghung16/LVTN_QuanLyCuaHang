using LVTN_HoangHung.Data;
using LVTN_HoangHung.Data.Repositories;
using LVTN_HoangHung.Items;
using LVTN_HoangHung.Models;
using LVTN_HoangHung.Validation;
using LVTN_HoangHung.ViewModels;
using LVTN_HoangHung.Views.Customers;
using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

internal static class Program
{
    private static int checks;
    [STAThread]
    private static int Main(string[] args)
    {
        Window? window = null;
        try
        {
            var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
            app.Resources.MergedDictionaries.Add(new ResourceDictionary { Source = new Uri("/LVTN_HoangHung;component/Resources/Styles/Controls.xaml", UriKind.Relative) });
            var errors = new StringWriter();
            PresentationTraceSources.DataBindingSource.Switch.Level = SourceLevels.Error;
            PresentationTraceSources.DataBindingSource.Listeners.Add(new TextWriterTraceListener(errors));
            var repo = new FakeCustomers();
            var vm = new CustomerManagementViewModel(repo);
            var view = new CustomerManagementView(vm, false);
            window = new Window { Content = view, Width = 1440, Height = 1000, Left = -10000, ShowInTaskbar = false };
            window.Show(); Pump();
            vm.LoadAsync().GetAwaiter().GetResult(); Pump();
            Check(vm.Customers.Count == 5 && !vm.HasDraft && vm.SelectedCustomer == null, "Five rows, no automatic details");
            var grid = (DataGrid)view.FindName("CustomerList");
            grid.SelectedItem = vm.Customers[0]; Pump();
            Check(vm.HasDraft && vm.Draft?.Name == "Nguyễn Minh Tuấn", "Selecting row opens corresponding details");
            Check(((ColumnDefinition)view.FindName("DetailsColumn")).ActualWidth >= 300, "Details column expands on selection");
            Check(vm.Invoices.Count == 4 && vm.SelectedCustomer!.OrderCount == 1 && vm.SelectedCustomer.TotalSpent == 1000000, "Statistics exclude unpaid, paid draft and canceled invoices");
            Check(((TextBox)view.FindName("EditName")).IsReadOnly, "Contact fields start read-only");
            vm.EditCommand.Execute(null); Pump();
            vm.Draft!.Name = "Đang sửa";
            Check(vm.SelectedCustomer!.Name == "Nguyễn Minh Tuấn" && !vm.CanBrowse, "Draft is isolated and browsing locked while editing");
            vm.Draft.Phone = "abc"; Pump();
            Check(!vm.CanSave && vm.Draft.HasErrors, "Invalid phone blocks save");
            vm.CancelCommand.Execute(null); Pump();
            Check(vm.Draft.Name == "Nguyễn Minh Tuấn" && !vm.IsEditing, "Cancel restores original values");
            vm.DeleteCommand.Execute(null); Pump();
            Check(vm.IsDialogOpen && !vm.HasConfirmAction && vm.DialogMessage.Contains("4 hóa đơn"), "All linked invoices block deletion");
            Check(!grid.IsEnabled, "Modal blocks background controls");
            vm.CloseDialogCommand.Execute(null); Pump();
            vm.SelectedInvoice = vm.Invoices[0];
            vm.OpenInvoiceCommand.Execute(null); Pump();
            Check(vm.IsInvoiceOpen && vm.ViewedInvoice?.Id == vm.SelectedInvoice.Id, "Open invoice uses selected invoice");
            var document = CustomerManagementView.CreateInvoiceDocument(vm.SelectedInvoice, vm.SelectedCustomer!);
            Check(new TextRange(document.ContentStart, document.ContentEnd).Text.Contains("1.000.000"), "Print document contains actual invoice total");
            vm.CloseInvoiceCommand.Execute(null); Pump();
            SaveImage(view, "selected.png");
            vm.SearchText = "nguyen minh tuan"; Pump();
            Check(vm.Customers.Count == 1, "Search ignores Vietnamese accents");
            vm.SearchText = "0903456789"; Pump();
            Check(vm.Customers.Count == 1, "Phone search ignores spaces");
            vm.SearchText = "missing"; Pump();
            Check(vm.Customers.Count == 0 && !vm.HasDraft && vm.Invoices.Count == 0, "Empty search clears stale details and history");
            vm.SearchText = ""; vm.NextCommand.Execute(null); Pump();
            Check(vm.PageText == "2" && vm.Customers.Count == 2 && !vm.CanNext, "Pagination boundaries");
            vm.SelectedCustomer = vm.Customers.Last();
            vm.DeleteCommand.Execute(null); Pump();
            Check(vm.HasConfirmAction && vm.IsDestructive, "Unlinked customer requires destructive confirmation");
            vm.CloseDialogCommand.Execute(null);
            Check(repo.Deletes == 0, "Cancel confirmation performs no deletion");
            vm.DeleteCommand.Execute(null);
            vm.ConfirmCommand.ExecuteAsync(null).GetAwaiter().GetResult(); Pump();
            Check(repo.Deletes == 1 && vm.Customers.All(c => c.Id != 7), "Confirmed delete reloads data");
            var previousSelection = vm.SelectedCustomer;
            vm.AddCommand.Execute(null); Pump();
            Check(vm.IsAddOpen && !vm.IsEditing && !vm.CanSaveNew && !vm.CanBrowse, "Add opens separate modal and blocks browsing");
            Check(vm.SelectedCustomer == previousSelection, "Opening add preserves selected customer");
            var addForm = (LVTN_HoangHung.Views.Customers.Dialogs.AddCustomerForm)view.FindName("AddOverlay");
            var nameInput = (TextBox)addForm.FindName("CustomerName");
            Check(System.Windows.Controls.Validation.GetHasError(nameInput), "Blank modal name shows WPF validation");
            Check(nameInput.MaxLength == 150, "Name input enforces 150 characters");
            vm.AddDraft.Name = "Temporary"; Pump();
            vm.CancelAddCommand.Execute(null); Pump();
            Check(!vm.IsAddOpen && vm.SelectedCustomer == previousSelection && repo.Saves == 0, "Cancel add preserves selection without saving");
            vm.AddCommand.Execute(null); Pump();
            Check(vm.AddDraft.Name == "", "Reopening starts with empty draft");
            vm.AddDraft.Name = "New customer";
            vm.AddDraft.Phone = "abc"; Pump();
            Check(!vm.CanSaveNew, "Invalid modal phone blocks save");
            vm.AddDraft.Phone = ""; Pump();
            Check(vm.CanSaveNew, "Name alone enables save");
            SaveImage(view, "add-customer.png");
            repo.FailSave = true;
            vm.SaveNewCommand.ExecuteAsync(null).GetAwaiter().GetResult(); Pump();
            Check(vm.IsAddOpen && vm.IsDialogOpen && vm.AddDraft.Name == "New customer", "Write failure preserves modal input");
            vm.CloseDialogCommand.Execute(null); repo.FailSave = false;
            vm.SaveNewCommand.ExecuteAsync(null).GetAwaiter().GetResult(); Pump();
            Check(repo.Saves == 1 && vm.SelectedCustomer?.Name == "New customer" && !vm.IsAddOpen, "Add saves once and selects newly created customer");
            vm.EditCommand.Execute(null); vm.Draft!.Name = "Đã cập nhật";
            vm.SaveCommand.ExecuteAsync(null).GetAwaiter().GetResult(); Pump();
            Check(vm.SelectedCustomer?.Name == "Đã cập nhật", "Edit persists and refreshes details");
            repo.FailLoad = true;
            vm.EditCommand.Execute(null); vm.Draft!.Name = "Đã ghi nhưng mất kết nối";
            vm.SaveCommand.ExecuteAsync(null).GetAwaiter().GetResult(); Pump();
            Check(!vm.IsEditing && vm.Customers.Count == 0 && vm.DialogTitle == "Đã ghi dữ liệu", "Successful write plus failed reload cannot duplicate save");
            vm.CloseDialogCommand.Execute(null); repo.FailLoad = false;
            vm.LoadAsync().GetAwaiter().GetResult(); Pump();
            Check(vm.Customers.Count > 0, "Reload recovers from connection error");
            Check(CustomerValidation.Validate(new CustomerItem { Name = "A", Email = "bad" }) != null, "Email validated");
            Check(CustomerValidation.Validate(new CustomerItem { Name = new string('a', 151) }) != null, "Database name length enforced");
            Check(CustomerValidation.Validate(new CustomerItem { Name = "A", Address = new string('a', 301) }) != null, "Database address length enforced");
            Check(CustomerValidation.Validate(new CustomerItem { Name = "A", Notes = new string('a', 501) }) != null, "Database notes length enforced");
            Check(CustomerValidation.Validate(new CustomerItem { Name = "A" }) == null, "Only name required");
            var entity = new KHACH_HANG { ten_kh = "A" };
            var state = CatalogConcurrency.Capture(entity); entity.ten_kh = "B";
            try { CatalogConcurrency.EnsureUnchanged(entity, state); throw new Exception("Missing conflict"); }
            catch (InvalidOperationException) { checks++; }
            Check(errors.ToString().Length == 0, "No WPF binding errors: " + errors);
            if (args.Contains("--database-read"))
            {
                // Chỉ đọc dữ liệu thật để kiểm tra ánh xạ/truy vấn; không ghi hoặc seed.
                var customers = new CustomerRepository().LoadAsync().GetAwaiter().GetResult();
                Console.WriteLine($"Read-only SQL query passed: {customers.Count} customers.");
            }
            window.Close();
            Console.WriteLine($"PASS: {checks} customer checks; fake repository, real WPF controls.");
            return 0;
        }
        catch (Exception ex) { Console.Error.WriteLine(ex); window?.Close(); return 1; }
    }

    private static void Check(bool ok, string name) { if (!ok) throw new Exception(name); checks++; }
    private static void Pump()
    {
        var frame = new DispatcherFrame();
        Dispatcher.CurrentDispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle, new Action(() => frame.Continue = false));
        Dispatcher.PushFrame(frame);
    }
    private static void SaveImage(FrameworkElement view, string name)
    {
        var directory = Path.Combine(AppContext.BaseDirectory, "artifacts");
        Directory.CreateDirectory(directory);
        var bitmap = new RenderTargetBitmap((int)view.ActualWidth, (int)view.ActualHeight, 96, 96, PixelFormats.Pbgra32);
        bitmap.Render(view);
        var encoder = new PngBitmapEncoder(); encoder.Frames.Add(BitmapFrame.Create(bitmap));
        using var stream = File.Create(Path.Combine(directory, name)); encoder.Save(stream);
        Console.WriteLine("Preview: " + Path.Combine(directory, name));
    }

    private sealed class FakeCustomers : ICustomerRepository
    {
        public bool FailLoad, FailSave;
        public int Saves, Deletes;
        private readonly List<CustomerItem> rows = Enumerable.Range(1, 7).Select(i => new CustomerItem
        {
            Id = i, Name = i == 1 ? "Nguyễn Minh Tuấn" : $"Khách hàng {i}", Phone = i == 1 ? "0903 456 789" : "",
            Address = "125 Nguyễn Văn Cừ, TP. Hồ Chí Minh", Email = "tuan.nguyen@gmail.com",
            Invoices = i == 1 ? new List<CustomerInvoiceItem>
            {
                Invoice(1, true, "DA_XAC_NHAN"), Invoice(2, false, "DA_XAC_NHAN"),
                Invoice(3, true, "NHAP"), Invoice(4, true, "DA_HUY")
            } : new()
        }).ToList();
        private static CustomerInvoiceItem Invoice(int id, bool paid, string status) => new()
        {
            Id = id, Paid = paid, Status = status, Total = 1000000, Date = new DateTime(2026, 11, 24),
            Lines = new() { new("iPhone 15", "8 GB / 128 GB / Đen", 1, 1000000, 0, 1000000) }
        };
        public Task<List<CustomerItem>> LoadAsync() => FailLoad ? Task.FromException<List<CustomerItem>>(new IOException("Test disconnected")) : Task.FromResult(rows.Select(x => x.Copy()).ToList());
        public Task<int> SaveAsync(CustomerItem item)
        {
            if (FailSave) return Task.FromException<int>(new IOException("Test write failure"));
            Saves++;
            var id = item.Id == 0 ? rows.Max(x => x.Id) + 1 : item.Id;
            rows.RemoveAll(x => x.Id == id);
            rows.Add(new CustomerItem { Id = id, Name = item.Name, Phone = item.Phone, Address = item.Address, Email = item.Email, Notes = item.Notes, Invoices = item.Invoices });
            rows.Sort((a, b) => a.Id.CompareTo(b.Id));
            return Task.FromResult(id);
        }
        public Task DeleteAsync(int id, string? originalState) { Deletes++; rows.RemoveAll(x => x.Id == id); return Task.CompletedTask; }
    }
}
