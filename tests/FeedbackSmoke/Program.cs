using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using LVTN_HoangHung.Items;
using LVTN_HoangHung.Data.Repositories;
using LVTN_HoangHung.Services;
using LVTN_HoangHung.ViewModels;
using LVTN_HoangHung.Views.Shell;
using Views = LVTN_HoangHung.Views;

internal static partial class Program
{
    private sealed class DashboardStub : IDashboardRepository
    {
        public TaskCompletionSource<DashboardSnapshot> Response = new();
        public Task<DashboardSnapshot> TaiDuLieuAsync(DateTime day, int lowStockThreshold, CancellationToken cancellationToken = default)
            => Response.Task;
    }

    private static void Check(bool condition, string label)
    {
        if (!condition) throw new Exception(label);
        Console.WriteLine($"PASS {label}");
    }

    private static IEnumerable<DependencyObject> Descendants(DependencyObject root)
    {
        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(root); i++)
        {
            var child = VisualTreeHelper.GetChild(root, i);
            yield return child;
            foreach (var nested in Descendants(child)) yield return nested;
        }
    }

    private static void CheckTypography(UserControl page)
    {
        var titleStyle = (Style)page.FindResource("AppPageTitle");
        var font = (FontFamily)page.FindResource("AppFontFamily");
        var elements = Descendants(page).ToList();
        var titles = elements.OfType<TextBlock>().Where(t => t.Style == titleStyle).ToList();
        Check(titles.Count > 0 && titles.All(t => t.FontFamily.Equals(font) && t.FontWeight == FontWeights.SemiBold
            && t.FontSize == 26), $"{page.GetType().Name} page title");
        var fields = elements.OfType<Control>().Where(c => c is TextBox or ComboBox or DatePicker);
        Check(fields.All(c => c.FontWeight == FontWeights.Normal), $"{page.GetType().Name} input weight");
        var headers = elements.OfType<Control>().Where(c => c.ActualWidth > 0 &&
            c is GridViewColumnHeader or System.Windows.Controls.Primitives.DataGridColumnHeader);
        foreach (var header in headers)
            if (!header.FontFamily.Equals(font) || header.FontSize != 12 || header.FontWeight != FontWeights.SemiBold)
                throw new Exception($"{page.GetType().Name} header: {header.FontFamily} {header.FontSize} {header.FontWeight}");
    }

    private static void Render(FrameworkElement view, string? file = null, int width = 1200, int height = 800, Action? inspect = null)
    {
        var host = new Border { Child = view, Background = Brushes.White };
        host.Measure(new Size(width, height));
        host.Arrange(new Rect(0, 0, width, height));
        host.UpdateLayout();
        Dispatcher.CurrentDispatcher.Invoke(() => { }, DispatcherPriority.ApplicationIdle);
        host.UpdateLayout();
        if (file != null)
        {
            var bitmap = new RenderTargetBitmap(width, height, 96, 96, PixelFormats.Pbgra32);
            bitmap.Render(host);
            var encoder = new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(bitmap));
            using var stream = File.Create(Path.Combine(AppContext.BaseDirectory, file + ".png"));
            encoder.Save(stream);
        }
        inspect?.Invoke();
        host.Child = null;
    }

    private static void CheckReceiptPayment()
    {
        var vm = new PurchaseManagementViewModel();
        var screen = new Views.Purchases.PurchaseManagementView(vm, false);
        var host = (UserControl)screen.FindName("DialogOverlay");
        var preview = (Button)host.FindName("PayPreviewButton");
        var confirm = (Button)host.FindName("ConfirmPaymentButton");
        PurchaseReceiptItem Receipt(int id, string status, bool paid = false) => new()
        {
            Id = id, Date = DateTime.Today, Status = status, Paid = paid,
            SupplierId = 1, SupplierName = "Nhà cung cấp mẫu",
            Lines = [new() { VariantId = 2, Name = "Củ sạc", Price = 150000, Quantity = 4 }]
        };
        var unpaid = Receipt(1, "DA_XAC_NHAN");
        vm.History.Add(unpaid);
        vm.History.Add(Receipt(2, "NHAP"));
        vm.History.Add(Receipt(3, "DA_HUY"));
        vm.History.Add(Receipt(4, "DA_XAC_NHAN", true));
        Render(screen, "receipt-history", 1080, 750, () =>
        {
            var actions = Descendants(screen).OfType<Button>()
                .Where(b => b.Name == "PayReceiptButton" && b.Visibility == Visibility.Visible).ToArray();
            Check(actions.Length == 2 && actions.All(b => b.IsEnabled && b.Command == vm.MoThanhToanTuLichSuCommand &&
                b.CommandParameter is PurchaseReceiptItem { Id: 1 or 2 }), "Only unpaid, active receipts have a payment action");
            var action = actions.Single(b => b.CommandParameter == unpaid);
            action.Command.Execute(action.CommandParameter);
        });
        Render(screen, "receipt-payment");
        Check(vm.IsPayment && vm.PaymentMessage.Contains(unpaid.Code) && vm.PaymentMessage.Contains(unpaid.TotalText)
            && confirm.Visibility == Visibility.Visible && confirm.Command == vm.XacNhanThanhToanCommand,
            "History asks before marking the selected receipt paid");
        vm.DongHopThoaiCommand.Execute(null);
        Check(!vm.HasDialog && !unpaid.Paid, "Cancel leaves receipt unpaid");
        vm.ViewedReceipt = unpaid;
        vm.Dialog = "preview";
        Render(screen, "receipt-preview");
        Check(preview.Visibility == Visibility.Visible && preview.IsEnabled && preview.CommandParameter == unpaid,
            "Receipt preview offers payment");
        preview.Command.Execute(preview.CommandParameter);
        Check(vm.IsPayment, "Preview asks for confirmation");
        vm.DongHopThoaiCommand.Execute(null);
        Check(vm.IsPreview && vm.ViewedReceipt == unpaid && !unpaid.Paid, "Cancel returns to preview");
        vm.DongHopThoaiCommand.Execute(null);
        foreach (var blocked in vm.History.Skip(2))
        {
            vm.ViewedReceipt = blocked;
            vm.Dialog = "preview";
            vm.MoThanhToanTuLichSuCommand.Execute(blocked);
            Check(!vm.CanPayPreview && vm.IsPreview, "Paid or cancelled preview blocks payment");
            vm.DongHopThoaiCommand.Execute(null);
        }
    }

    [STAThread]
    private static void Main()
    {
        ButtonInventory.Check(Path.GetDirectoryName(SourcePath())! + "/../../LVTN_HoangHung");
        static string SourcePath([System.Runtime.CompilerServices.CallerFilePath] string file = "") => file;
        var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        app.Resources.MergedDictionaries.Add(new ResourceDictionary
        {
            Source = new Uri("/LVTN_HoangHung;component/Resources/Styles/Controls.xaml", UriKind.Relative)
        });
        CheckAccountScreens();
        var shell = new Layout(new UserSession(1, "Quản lý thử", "QUAN_LY", "Quản lý"), false);
        Check(shell.ChangePasswordButton.Visibility == Visibility.Visible, "Manager can open password change");
        Check(shell.AccountsNavButton.Visibility == Visibility.Visible && shell.SettingsNavButton.Visibility == Visibility.Visible,
            "Manager tools visible");
        var page = (Views.Overview.DashboardView)((ContentControl)shell.FindName("MainContent")).Content;
        var vm = (DashboardViewModel)page.DataContext;
        bool Visible(string name) => ((UIElement)shell.FindName(name)).Visibility == Visibility.Visible;
        void Click(string name) => ((Button)shell.FindName(name)).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Render(shell);
        CheckTypography(page);
        vm.IsBusy = true;
        Render(shell, "loading");
        Check(Visible("BusyProgress") && ((FrameworkElement)page.FindName("Skeleton")).ActualHeight > 100, "Busy and skeleton");
        vm.IsBusy = false;
        int attempts = 0;
        vm.Notices.BaoLoiTaiDuLieu(new Exception("private"), () => {
            attempts++;
            vm.Notices.BaoTaiThanhCong();
            return Task.CompletedTask;
        });
        Check(Visible("LoadBanner") && !vm.Notices.LoadError!.Contains("private"), "Load failure, sanitized message");
        Render(shell, "retry");
        vm.IsBusy = true;
        Check(!((Button)shell.FindName("RetryButton")).IsEnabled, "Block overlapping retries");
        vm.IsBusy = false;
        Click("RetryButton");
        Check(attempts == 1 && !Visible("LoadBanner"), "Retry only reloads once");
        bool undone = false;
        vm.Notices.PhatThongBao(NoticeKind.Info, "Đã bỏ dòng hàng khỏi phiếu nháp.", () => undone = true);
        Render(shell, "undo");
        Check(Visible("UndoButton"), "Undo available");
        Click("UndoButton");
        Check(undone && !Visible("Toast"), "Undo consumed");
        foreach (var kind in Enum.GetValues<NoticeKind>())
        {
            vm.Notices.PhatThongBao(kind, "Nội dung");
            Check(Visible("Toast"), kind.ToString());
        }
        for (int i = 0; i < 35; i++) vm.Notices.PhatThongBao(NoticeKind.Info, i.ToString());
        Check(((ItemsControl)shell.FindName("Notifications")).Items.Count == 30, "Bounded notification history");
        var stub = new DashboardStub();
        var dashboard = new DashboardViewModel(stub, AppSettingsStore.Instance);
        stub.Response.SetResult(new DashboardSnapshot { Day = DateTime.Today });
        dashboard.TaiDuLieuAsync().GetAwaiter().GetResult();
        stub.Response = new();
        stub.Response.SetException(new IOException("test"));
        dashboard.TaiDuLieuAsync().GetAwaiter().GetResult();
        Check(dashboard.HasData && dashboard.HasError && dashboard.Notices.RetryLoad != null, "Keep stale data on read error");
        stub.Response = new();
        stub.Response.SetResult(new DashboardSnapshot { Day = DateTime.Today });
        dashboard.Notices.RetryLoad!().GetAwaiter().GetResult();
        Check(!dashboard.HasError && dashboard.Notices.LoadError == null, "Successful read clears error");

        var suppliers = new SupplierManagementViewModel();
        var supplierView = new Views.Suppliers.SupplierManagementView(suppliers, false);
        suppliers.Suppliers.Add(new SupplierItem
        {
            Id = 1, Name = "Mẫu", Receipts = { new SupplierReceiptItem
            {
                Id = 7, Date = DateOnly.FromDateTime(DateTime.Today), Status = "Đã xác nhận",
                Total = 600000, Quantity = 4, CanConfirmPayment = true
            } }
        });
        suppliers.SelectedSupplier = suppliers.Suppliers[0];
        var paymentLinks = new List<(int Receipt, int Supplier)>();
        suppliers.PaymentRequested += (id, supplier) => paymentLinks.Add((id, supplier));
        Render(supplierView, "supplier-payment", 1120, 980, () =>
        {
            var link = Descendants(supplierView).OfType<Button>().Single(b => b.Name == "GoToPaymentButton" &&
                b.DataContext is SupplierReceiptItem);
            Check(link.Visibility == Visibility.Visible && link.IsEnabled, "Supplier receipt row has payment link");
            link.Command.Execute(link.CommandParameter);
        });
        suppliers.ViewedReceipt = new PurchaseReceiptItem
        {
            Id = 7, SupplierId = 1, SupplierName = "Mẫu", Date = DateTime.Today, Status = "DA_XAC_NHAN",
            Lines = [new() { VariantId = 2, Name = "Củ sạc", Price = 150000, Quantity = 4 }]
        };
        suppliers.IsReceiptOpen = true;
        var receiptOverlay = (UserControl)supplierView.FindName("ReceiptOverlay");
        var detailLink = (Button)receiptOverlay.FindName("GoToPaymentButton");
        Render(supplierView, "supplier-payment-preview");
        Check(detailLink.Visibility == Visibility.Visible && detailLink.IsEnabled, "Supplier receipt preview has payment link");
        detailLink.Command.Execute(null);
        Check(paymentLinks.SequenceEqual([(7, 1), (7, 1)]), "Both links request the correct receipt and supplier");
        suppliers.ViewedReceipt = new PurchaseReceiptItem { Id = 7, Paid = true, SupplierId = 1 };
        Render(supplierView);
        detailLink.Command.Execute(null);
        Check(detailLink.Visibility == Visibility.Collapsed && paymentLinks.Count == 2, "Paid receipt has no payment link");
        suppliers.DongPhieuNhapCommand.Execute(null);
        Check(!suppliers.IsDialogOpen && suppliers.Receipts.Count == 1, "Supplier selection shows receipts without a dialog");
        suppliers.XoaCommand.Execute(null);
        Render(supplierView);
        Check(suppliers.IsDialogOpen && !suppliers.HasConfirmAction && suppliers.DialogMessage.Contains("1 phiếu nhập"),
            "Linked supplier deletion blocked with receipt count");
        suppliers.DongHopThoaiCommand.Execute(null);
        suppliers.Suppliers.Add(new SupplierItem { Id = 2, Name = "Mẫu" });
        suppliers.SelectedSupplier = suppliers.Suppliers[1];
        suppliers.XoaCommand.Execute(null);
        Check(suppliers.IsDialogOpen && suppliers.HasConfirmAction && suppliers.DialogMessage.Contains("NCC002"),
            "Supplier deletion requires explicit confirmation");

        var brand = new BrandManagementViewModel();
        BrandFeedbackRequest? prompt = null;
        brand.FeedbackRequested += request => prompt = request;
        brand.SelectedBrand = new BrandItem("TH001", "Mẫu", "", 1, 0, "Đang sử dụng");
        brand.XoaCommand.Execute(null);
        Check(prompt is { Blocked: true, Action: null } && prompt.Detail.Length > 0, "Linked brand deletion blocked with reason");
        brand.SelectedBrand = new BrandItem("TH002", "Mẫu", "", 0, 0, "Đang sử dụng");
        brand.XoaCommand.Execute(null);
        Check(prompt is { Blocked: false, Action: not null } && prompt.Message.Contains("TH002"), "Deletion requires explicit confirmation");
        var report = new ReportViewModel { From = DateTime.Today, To = DateTime.Today.AddDays(-1) };
        report.TaiDuLieuAsync().GetAwaiter().GetResult();
        Check(!report.CanOutput && report.Error.Length > 0 && report.Notices.RetryLoad == null, "Invalid dates require correction, not a retry");
        CheckInvoiceEditor();
        var sale = new SaleManagementViewModel();
        PageNotice? notice = null;
        sale.Notices.Published += n => notice = n;
        sale.ConfirmationCode = "AB CD";
        Check(!sale.ValidConfirmationCode && sale.ConfirmationError.Length > 0, "Invalid payment reference");
        sale.ConfirmationCode = "ABC12";
        Check(sale.ValidConfirmationCode && sale.ConfirmationError == "", "Valid payment reference");
        sale.ConfirmationCode = null;
        sale.PendingSerials.Add("SERIAL-1");
        sale.SerialInput = "ABC";
        sale.XoaDanhSachSeriCommand.Execute(null);
        notice!.Undo!();
        Check(sale.PendingSerials.Single() == "SERIAL-1" && sale.SerialInput == "ABC", "Restore scanned serials and input");
        sale.XoaDanhSachSeriCommand.Execute(null);
        var line = new SaleLineItem { VariantId = 1, Quantity = 2, Price = 100, Name = "Phụ kiện" };
        sale.Lines.Add(line);
        sale.BoDongHangCommand.Execute(line);
        notice!.Undo!();
        Check(sale.Lines.Single() == line, "Restore unsaved cart line");
        sale.BoDongHangCommand.Execute(line);
        sale.TaoHoaDonMoiCommand.Execute(null);
        notice!.Undo!();
        Check(sale.Lines.Count == 0 && notice.Kind == NoticeKind.Warning, "Reject stale undo on new invoice");
        var purchase = new PurchaseManagementViewModel();
        purchase.Notices.Published += n => notice = n;
        purchase.TaoPhieuNhapMoiCommand.Execute(null);
        var product = new PurchaseLineItem { VariantId = 2, Quantity = 1, Name = "Mẫu" };
        purchase.Lines.Add(product);
        purchase.SelectedLine = product;
        purchase.QuantityInput = "3";
        purchase.BoDongHangCommand.Execute(product);
        notice!.Undo!();
        Check(purchase.Lines.Single() == product && purchase.QuantityInput == "3", "Restore pending receipt quantity");
        purchase.TaoPhieuNhapMoiCommand.Execute(null);
        Check(purchase.IsDiscard && purchase.Lines.Count == 1, "Unsaved receipt requires confirmation");
        purchase.DongHopThoaiCommand.Execute(null);
        Check(!purchase.HasDialog && purchase.Lines.Count == 1, "Cancel discard preserves draft");
        CheckReceiptPayment();
        var settings = new SettingsViewModel();
        settings.Notices.Published += n => notice = n;
        settings.Draft.LogoPath = "sample.png";
        settings.BoLogoCommand.Execute(null);
        notice!.Undo!();
        Check(settings.Draft.LogoPath == "sample.png", "Restore draft logo");
        var screens = new UserControl[]
        {
            new Views.Brands.BrandManagementView(false), new Views.Categories.CategoryManagementView(false),
            new Views.Customers.CustomerManagementView(new(), false), new Views.Products.ProductManagementView(new(),false),
            new Views.Promotions.PromotionManagementView(new(), false), new Views.Purchases.PurchaseManagementView(purchase, false),
            new Views.Reports.ReportView(new(),false), new Views.Sales.SaleManagementView(sale, false),
            new Views.Settings.SettingsView(new()), new Views.Suppliers.SupplierManagementView(new(),false),
            new Views.Warranties.WarrantyManagementView(new(),false)
        };
        foreach (var screen in screens)
        {
            Render(screen, screen is Views.Brands.BrandManagementView ? "empty" : null);
            CheckTypography(screen);
            Check(screen.DataContext is IPageFeedback, screen.GetType().Name);
        }
        var list = new Views.Brands.BrandManagementView(false);
        Render(list);
        var model = (BrandManagementViewModel)list.DataContext;
        model.ThemCommand.Execute(null);
        Render(list);
        var form = (FrameworkElement)list.FindName("DialogOverlay");
        Check(form.Visibility == Visibility.Visible && !((Button)form.FindName("SaveButton")).IsEnabled,
            "Empty brand form cannot be saved");
        var finance = new Views.Suppliers.FinanceCompanyView { DataContext = new FinanceCompanyViewModel() };
        Render(finance);
        CheckTypography(finance);
        var dialog = new Views.Sales.Dialogs.SaleFeedbackDialog { DataContext = sale };
        sale.ConfirmationCode = "wrong reference";
        Render(dialog);
        var confirm = (Button)dialog.FindName("ConfirmButton");
        Check(!confirm.IsEnabled, "Invalid payment disables confirmation in WPF");
        sale.ConfirmationCode = "ABC";
        Render(dialog);
        Check(confirm.IsEnabled, "Valid payment enables confirmation in WPF");
        Click("SettingsNavButton");
        vm.Notices.PhatThongBao(NoticeKind.Info, "Old notification");
        Check(!Visible("Toast"), "Inactive page detached");
        app.Shutdown();
    }
}
