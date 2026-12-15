using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using LVTN_HoangHung.Data;
using LVTN_HoangHung.Data.Repositories;
using LVTN_HoangHung.Items;
using LVTN_HoangHung.Validation;
using LVTN_HoangHung.ViewModels;
using LVTN_HoangHung.Views.Sales;
using Microsoft.EntityFrameworkCore;

internal static class Program
{
    private static int checks;
    private static void Check(bool condition, string name)
    {
        if (!condition) throw new Exception(name);
        checks++; Console.WriteLine("PASS " + name);
    }
    private static void Pump()
    {
        Application.Current.MainWindow?.UpdateLayout();
        var frame = new DispatcherFrame();
        Dispatcher.CurrentDispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle, new Action(() => frame.Continue = false));
        Dispatcher.PushFrame(frame);
    }
    private static void Capture(FrameworkElement view, string name)
    {
        Pump();
        var bitmap = new RenderTargetBitmap((int)view.ActualWidth, (int)view.ActualHeight, 96, 96, PixelFormats.Pbgra32);
        bitmap.Render(view);
        Directory.CreateDirectory("D:/LuanVan/build-check/sale-smoke");
        using var file = File.Create($"D:/LuanVan/build-check/sale-smoke/{name}.png");
        var encoder = new PngBitmapEncoder(); encoder.Frames.Add(BitmapFrame.Create(bitmap)); encoder.Save(file);
    }

    private static void ProductPromotionCapture(FrameworkElement view)
    {
        ((Border)view.FindName("InvoicePromotionPicker")).BringIntoView();
        Capture(view, "invoice-special-promotions");
    }

    private static IEnumerable<T> Descendants<T>(DependencyObject parent) where T : DependencyObject
    {
        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(parent); i++)
        {
            var child = VisualTreeHelper.GetChild(parent, i);
            if (child is T match) yield return match;
            foreach (var nested in Descendants<T>(child)) yield return nested;
        }
    }
    private static void TogglePromotion(FrameworkElement view, int id)
    {
        Pump();
        var box = Descendants<CheckBox>(view).Single(x => x.DataContext is SalePromotionOption option && option.Id == id);
        box.BringIntoView(); Pump();
        var peer = new System.Windows.Automation.Peers.CheckBoxAutomationPeer(box);
        ((System.Windows.Automation.Provider.IToggleProvider)peer.GetPattern(System.Windows.Automation.Peers.PatternInterface.Toggle)).Toggle();
        Pump();
    }

    [STAThread] private static int Main()
    {
        if (Environment.GetCommandLineArgs().Contains("--database-read"))
        {
            try
            {
                using var db = DbConnection.CreateContext();
                db.Database.SetCommandTimeout(10);
                if (!db.Database.CanConnect()) { Console.WriteLine("SQL_READ_UNAVAILABLE: Cannot connect to configured SQL Server. No data was changed."); return 2; }
                var sqlRepository = new SaleRepository();
                Console.WriteLine($"SQL_READ variants={sqlRepository.LoadVariantsAsync().GetAwaiter().GetResult().Count}");
                Console.WriteLine($"SQL_READ customers={sqlRepository.LoadCustomersAsync().GetAwaiter().GetResult().Count}");
                Console.WriteLine($"SQL_READ invoices={sqlRepository.LoadHistoryAsync().GetAwaiter().GetResult().Count}");
                sqlRepository.CheckSerialAsync("SMOKE-" + Guid.NewGuid().ToString("N"), -1, 0).GetAwaiter().GetResult();
                Console.WriteLine("SQL_READ_OK: Catalog, customers, invoices and serial lookup. No data was changed."); return 0;
            }
            catch (Exception ex) { Console.WriteLine("SQL_READ_FAILED: " + ex.GetType().Name + ". No data was changed."); return 1; }
        }
        var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        Window? window = null;
        try
        {
            app.Resources.MergedDictionaries.Add(new ResourceDictionary { Source = new Uri("/LVTN_HoangHung;component/Resources/Styles/Controls.xaml", UriKind.Relative) });
            var errors = new StringWriter();
            PresentationTraceSources.DataBindingSource.Switch.Level = SourceLevels.Error;
            PresentationTraceSources.DataBindingSource.Listeners.Add(new TextWriterTraceListener(errors));
            var repo = new FakeSales();
            var vm = new SaleManagementViewModel(repo, new FakeCustomers());
            var view = new SaleManagementView(vm, false);
            window = new Window { Content = view, Width = 1240, Height = 900, Left = -10000, ShowInTaskbar = false };
            window.Show(); vm.LoadAsync().GetAwaiter().GetResult(); Pump();
            Check(vm.Variants.Count == 3 && vm.Lines.Count == 0, "Load variants with empty invoice");
            vm.CustomerSearchText = "nguyen";
            Check(vm.CustomerMatches.Count == 2 && vm.SelectedCustomer == null && vm.IsCustomerSearchOpen,
                "Search existing customers by accent-insensitive partial name");
            Pump(); Capture(view, "customer-search-results");
            var customerSearchBox = (TextBox)view.FindName("CustomerSearchBox");
            customerSearchBox.Focus(); Pump();
            customerSearchBox.RaiseEvent(new System.Windows.Input.KeyEventArgs(System.Windows.Input.Keyboard.PrimaryDevice,
                PresentationSource.FromVisual(view)!, 0, System.Windows.Input.Key.Enter)
                { RoutedEvent = System.Windows.Input.Keyboard.PreviewKeyDownEvent });
            Check(vm.SelectedCustomer?.Id == 1 && !vm.IsCustomerSearchOpen,
                "Enter in search box selects highlighted existing customer");
            vm.CustomerSearchText = "090 123";
            Check(vm.CustomerMatches.Count == 2, "Customer phone search ignores formatting");
            vm.CustomerSearchText = "876543";
            Check(vm.CustomerMatches.Single().Id == 3, "Search customer by partial phone number");
            vm.SelectCustomerCommand.Execute(vm.CustomerMatches.Single());
            Check(vm.Snapshot().CustomerId == 3 && !vm.IsCustomerSearchOpen && vm.CustomerSearchText.Contains("Hoàng Hưng"),
                "Choosing result attaches existing customer and closes suggestions");
            vm.CustomerSearchText = "KH001";
            Check(vm.CustomerMatches.Single().Id == 1, "Search customer by customer code");
            vm.CustomerSearchText = "khachkhongtontai";
            Check(vm.CustomerMatches.Count == 0 && vm.SelectedCustomer == null && !vm.CanSave &&
                vm.CustomerSearchSummary.Contains("Không tìm thấy"), "Unmatched text is not treated as selected customer");
            Capture(view, "customer-no-results");
            vm.RetailCustomerCommand.Execute(null);
            Check(vm.SelectedCustomer?.Id == 0 && vm.CustomerSearchText == "" && !vm.IsCustomerSearchOpen,
                "Guest button clears search and restores explicit guest selection");
            vm.ShowCustomerSearchCommand.Execute(null);
            Check(vm.CustomerMatches.Count == 3, "Empty customer search suggests existing customers only");
            vm.CloseCustomerSearchCommand.Execute(null);
            Check(((Border)view.FindName("EmptyInvoice")).Visibility == Visibility.Visible &&
                ((Border)view.FindName("InvoiceCard")).ActualHeight < 800, "Empty invoice shows guidance without a full-height blank card");
            Check(SaleValidation.RequiresSerial("Điện thoại") && SaleValidation.RequiresSerial("Tai nghe Bluetooth") && !SaleValidation.RequiresSerial("Củ sạc"), "Serial rules for phones, earphones and accessories");
            vm.SearchText = "dien thoai"; Check(vm.Variants.Count == 1, "Accent-insensitive product search"); vm.SearchText = "";
            vm.SelectedBrand = "Apple"; Check(vm.Variants.Count == 2, "Brand filter"); vm.SelectedBrand = "Tất cả thương hiệu";
            vm.SelectedCategory = "Tai nghe"; Check(vm.Variants.Count == 1, "Category filter"); vm.SelectedCategory = "Tất cả danh mục";
            ((DataGrid)view.FindName("ProductList")).SelectedItem = vm.Variants[0]; Pump();
            Check(vm.NeedsSerial && !vm.NeedsQuantity, "Phone selection enables scanner, hides manual quantity");
            Check(vm.PromotionChoices.Count == 0, "Special choices depend on invoice contents, not product being browsed");
            Check(view.FindName("PromotionPicker") == null, "Product entry area no longer contains promotion selector");
            var serialBox = (TextBox)view.FindName("SerialBox");
            serialBox.Focus();
            vm.SerialInput = "OTHER-VARIANT";
            serialBox.RaiseEvent(new System.Windows.Input.KeyEventArgs(System.Windows.Input.Keyboard.PrimaryDevice,
                PresentationSource.FromVisual(view)!, 0, System.Windows.Input.Key.Enter)
                { RoutedEvent = System.Windows.Input.Keyboard.PreviewKeyDownEvent });
            Pump();
            var feedback = (UserControl)view.FindName("FeedbackOverlay");
            var dismiss = (Button)feedback.FindName("ConfirmButton");
            Check(vm.IsDialogOpen && !vm.HasConfirmAction && !vm.IsPageEnabled && !vm.IsBusy &&
                vm.DialogMessage == "Sê-ri thuộc biến thể khác." && vm.SerialInput == "OTHER-VARIANT" &&
                feedback.IsVisible && dismiss.Content as string == "Đóng" &&
                Descendants<Button>(feedback).Count(button => button.IsVisible) == 1,
                "Enter shows a dismiss-only dialog for a serial belonging to another variant");
            Capture(view, "serial-error");
            dismiss.Command.Execute(null);
            Pump();
            Check(vm.CanEdit && vm.SerialInput == "OTHER-VARIANT" && !feedback.IsVisible,
                "Dismissing a serial error returns to the editor with typed serial intact");
            vm.SerialInput = "a001"; vm.ScanCommand.ExecuteAsync(null).GetAwaiter().GetResult();
            vm.SerialInput = "a002"; vm.ScanCommand.ExecuteAsync(null).GetAwaiter().GetResult();
            Check(vm.PendingSerials.SequenceEqual(new[] { "A001", "A002" }) && vm.SerialInput == "", "Consecutive scans normalize and retain both serials");
            vm.SerialInput = "A001"; vm.ScanCommand.ExecuteAsync(null).GetAwaiter().GetResult();
            Check(vm.PendingSerials.Count == 2 && vm.Error.Contains("đã có") && vm.IsDialogOpen, "Duplicate pending serial is rejected");
            vm.CloseDialogCommand.Execute(null); vm.SerialInput = "";
            vm.SelectedVariant = vm.Variants[1];
            Check(vm.SelectedVariant!.Id == 1 && vm.PendingSerials.Count == 2 && vm.IsDialogOpen, "Changing variant cannot discard pending serials");
            vm.CloseDialogCommand.Execute(null);
            vm.AddLineCommand.Execute(null);
            Check(vm.Lines.Single().Quantity == 2 && vm.Lines.Single().Serials.Count == 2, "Quantity derives from scanned serial count");
            Pump(); Check(((Border)view.FindName("EmptyInvoice")).Visibility == Visibility.Collapsed, "Empty guidance disappears after adding products");
            Check(vm.Lines.Single().Discount == 0 && vm.Snapshot().Total == 35980000 && !vm.CanClearPromotions,
                "Adding products never automatically applies any promotion");
            Check(vm.PromotionChoices.Count == 3 && vm.PromotionChoices.All(x => !x.IsSelected),
                "Invoice selector shows ordinary and special programs, all initially unchecked");
            Check(SalePromotionPricing.ForLine(vm.Variants.Single(x => x.Id == 1), new SaleLineItem()).Count == 0,
                "Repository pricing never auto-selects ordinary promotions for an unselected line");
            TogglePromotion(view, 1);
            Check(vm.Lines.Single().Discount == 1000000 && vm.Snapshot().Total == 34980000,
                "Actual ordinary promotion checkbox applies discount per unit");
            Pump();
            var clearSpecialButton = (Button)view.FindName("ClearSpecialPromotionsButton");
            Check(clearSpecialButton.IsEnabled && vm.ClearPromotionsCommand.CanExecute(null),
                "Clear button and command work for ordinary promotions without selected special offers");
            var ordinaryPeer = new System.Windows.Automation.Peers.ButtonAutomationPeer(clearSpecialButton);
            ((System.Windows.Automation.Provider.IInvokeProvider)ordinaryPeer.GetPattern(System.Windows.Automation.Peers.PatternInterface.Invoke)).Invoke(); Pump();
            Check(vm.Lines.Single().Discount == 0 && vm.Lines.Single().SkipPromotions && !clearSpecialButton.IsEnabled,
                "Actual clear button removes ordinary discounts without any special selection");
            TogglePromotion(view, 1);
            Check(vm.Lines.Single().Discount == 1000000 && !vm.Lines.Single().SkipPromotions,
                "Explicit checkbox selection restores ordinary promotion and clears opt-out");
            vm.PromotionChoices.Single(x => x.Id == 2).IsSelected = true;
            Check(vm.Lines.Single().Discount == 2799000, "Selecting invoice HSSV recalculates existing quantities immediately");
            TogglePromotion(view, 1);
            Check(vm.Lines.Single().Discount == 1799000 && vm.Lines.Single().Promotions.Single().Id == 2,
                "Unchecking ordinary promotion retains selected HSSV alone");
            Check(SalePromotionPricing.ForLine(vm.Variants.Single(x => x.Id == 1), vm.Lines.Single()).Single().Id == 2,
                "Repository pricing only recalculates selected programs and does not add ordinary offers");
            TogglePromotion(view, 1);
            vm.PromotionChoices.Single(x => x.Id == 3).IsSelected = true;
            Check(vm.Lines.Single().Discount == 2999000 && vm.Lines.Single().Promotions.Count == 3,
                "Invoice can stack multiple custom special categories with normal promotion");
            ProductPromotionCapture(view);
            clearSpecialButton.BringIntoView(); Pump();
            Check(clearSpecialButton.IsEnabled && vm.ClearPromotionsCommand.CanExecute(null),
                "Clear button becomes enabled after choosing special promotions");
            var clearPeer = new System.Windows.Automation.Peers.ButtonAutomationPeer(clearSpecialButton);
            ((System.Windows.Automation.Provider.IInvokeProvider)clearPeer.GetPattern(System.Windows.Automation.Peers.PatternInterface.Invoke)).Invoke(); Pump();
            Check(vm.PromotionChoices.All(x => !x.IsSelected) && !clearSpecialButton.IsEnabled,
                "Clicking actual clear button deselects all special offers and disables itself");
            Check(vm.Lines.Single().Discount == 0 && vm.Lines.Single().Promotions.Count == 0 && vm.Lines.Single().SkipPromotions,
                "Clear removes ordinary and special promotions, restoring full amount due");
            Check(SalePromotionPricing.ForLine(vm.Variants.Single(x => x.Id == 1), vm.Lines.Single()).Count == 0,
                "Repository pricing respects explicit opt-out instead of auto-reapplying ordinary promotions");
            Check(!vm.ShowApplyPromotions && vm.TotalText.Contains("35.980.000"), "Cleared invoice returns to unchecked choices and correct full total");
            Check(vm.Lines.Single().Quantity == 2 && vm.Lines.Single().Serials.SequenceEqual(new[] { "A001", "A002" }),
                "Clearing special offers preserves quantity and device serials");
            vm.PromotionChoices.Single(x => x.Id == 1).IsSelected = true;
            vm.SerialInput = "a001"; vm.ScanCommand.ExecuteAsync(null).GetAwaiter().GetResult();
            Check(vm.PendingSerials.Count == 0 && vm.Error.Contains("đã có") && vm.IsDialogOpen, "Serial already in cart is rejected");
            vm.CloseDialogCommand.Execute(null); vm.SerialInput = "";
            vm.SerialInput = "A003"; vm.ScanCommand.ExecuteAsync(null).GetAwaiter().GetResult();
            Check(vm.PendingSerials.Count == 0 && vm.Error.Contains("Chỉ còn") && vm.IsDialogOpen, "Aggregate serial count cannot exceed variant stock");
            vm.CloseDialogCommand.Execute(null); vm.SerialInput = "";
            vm.SelectedVariant = vm.Variants.Single(x => x.Id == 2);
            Check(!vm.NeedsSerial && vm.NeedsQuantity, "Accessory uses manual quantity");
            vm.QuantityText = "100000000000"; vm.AddLineCommand.Execute(null);
            Check(vm.Lines.Count == 1 && vm.IsDialogOpen && !vm.HasConfirmAction, "Quantity overflow shows error without adding a line");
            vm.CloseDialogCommand.Execute(null);
            vm.QuantityText = "3"; vm.AddLineCommand.Execute(null);
            Check(vm.Lines.Count == 2 && vm.Snapshot().Total == 36450000, "Add accessory quantity and compute invoice total");
            vm.PromotionChoices.Single(x => x.Id == 2).IsSelected = true;
            Check(vm.Lines.Single(x => x.VariantId == 2).Discount == 0 && vm.Lines.Single(x => x.VariantId == 1).Discount == 2799000,
                "Invoice special offer does not discount unrelated products");
            vm.ClearPromotionsCommand.Execute(null);
            vm.PromotionChoices.Single(x => x.Id == 1).IsSelected = true;
            vm.QuantityText = "3"; vm.AddLineCommand.Execute(null);
            Check(vm.Lines[1].Quantity == 3 && vm.IsDialogOpen, "Repeated accessory additions show an error when exceeding stock");
            Pump();
            dismiss.RaiseEvent(new System.Windows.Input.KeyEventArgs(System.Windows.Input.Keyboard.PrimaryDevice,
                PresentationSource.FromVisual(view)!, 0, System.Windows.Input.Key.Escape)
                { RoutedEvent = System.Windows.Input.Keyboard.PreviewKeyDownEvent });
            Check(vm.CanEdit && !vm.IsDialogOpen, "Escape dismisses an error dialog");
            Check(SaleValidation.UnitDiscount(999, "PHAN_TRAM", 10) == 100 && SaleValidation.UnitDiscount(99, "SO_TIEN", 200) == 99, "Percent rounding and discount cap");
            var stacked = SalePromotionPricing.Apply(1000000, new[]
            {
                new SalePromotionOption { Id = 1, Name = "Chung", DiscountType = "PHAN_TRAM", Value = 10 },
                new SalePromotionOption { Id = 2, Name = "HSSV", DiscountType = "PHAN_TRAM", Value = 20 }
            });
            Check(stacked.Sum(x => x.UnitDiscount) == 300000, "Stacked percentages each use original price, not sequential remaining price");
            var capped = SalePromotionPricing.Apply(1000, new[]
            {
                new SalePromotionOption { Id = 1, Name = "A", DiscountType = "SO_TIEN", Value = 800 },
                new SalePromotionOption { Id = 2, Name = "B", DiscountType = "SO_TIEN", Value = 500 }
            });
            Check(capped.Sum(x => x.UnitDiscount) == 1000 && capped[1].UnitDiscount == 200,
                "Discount allocation caps total at price and preserves actual contributions");
            bool duplicateRejected = false;
            try { SalePromotionPricing.Apply(1000, new[] { new SalePromotionOption { Id = 1 }, new SalePromotionOption { Id = 1 } }); }
            catch (InvalidOperationException) { duplicateRejected = true; }
            Check(duplicateRejected, "Duplicate program cannot be stacked twice");
            var clearRepo = new FakeSales();
            var clearVm = new SaleManagementViewModel(clearRepo, new FakeCustomers());
            clearVm.LoadAsync().GetAwaiter().GetResult();
            clearVm.SelectedVariant = clearVm.Variants.First(x => x.Id == 1);
            clearVm.SelectedVariant.AvailablePromotions.Clear();
            clearVm.SelectedVariant.AvailablePromotions.Add(new SalePromotionOption { Id = 9, Name = "Legacy HSSV", DiscountType = "PHAN_TRAM", Value = 100 });
            clearVm.SerialInput = "CLEAR001"; clearVm.ScanCommand.ExecuteAsync(null).GetAwaiter().GetResult();
            clearVm.AddLineCommand.Execute(null);
            Check(clearVm.Lines.Single().Discount == 0 && clearVm.PromotionChoices.Single().Id == 9,
                "Ordinary legacy HSSV is offered as an unchecked checkbox");
            clearVm.SaveDraftCommand.ExecuteAsync(null).GetAwaiter().GetResult();
            Check(clearVm.Lines.Single().Discount == 0 && clearVm.CanCheckout,
                "Saving an invoice without selecting promotions preserves full price");
            clearVm.PromotionChoices.Single(x => x.Id == 9).IsSelected = true;
            Check(clearVm.Lines.Single().Total == 0 && clearVm.CanClearPromotions && clearVm.PromotionChoices.Count == 1,
                "Manually selected ordinary HSSV with full discount enables clear");
            clearVm.ClearPromotionsCommand.Execute(null);
            Check(clearVm.Lines.Single().Total == 17990000 && !clearVm.CanClearPromotions,
                "Clear restores full price even for 100 percent ordinary discount");
            clearVm.SaveDraftCommand.ExecuteAsync(null).GetAwaiter().GetResult();
            Check(clearVm.Lines.Single().SkipPromotions && clearVm.Lines.Single().Discount == 0 && clearVm.CanCheckout,
                "Saving cleared draft keeps opt-out and allows checkout");
            clearVm.SelectedHistory = clearVm.History.Single();
            clearVm.OpenHistoryCommand.ExecuteAsync(null).GetAwaiter().GetResult();
            Check(clearVm.Lines.Single().SkipPromotions && clearVm.Lines.Single().Discount == 0,
                "Reopened zero-discount draft preserves choice without schema changes");
            clearVm.SelectedVariant = clearVm.Variants.First(x => x.Id == 2);
            clearVm.AddLineCommand.Execute(null);
            Check(clearVm.Lines.All(x => x.SkipPromotions), "Adding another item after clearing preserves invoice opt-out");
            clearVm.CheckoutCommand.ExecuteAsync(null).GetAwaiter().GetResult();
            clearVm.ConfirmCommand.ExecuteAsync(null).GetAwaiter().GetResult();
            Check(clearRepo.Checkouts == 1 && clearVm.Lines.All(x => x.Discount == 0), "Checkout keeps cleared discounts at zero");
            var optedOut = new SaleInvoiceItem { Lines = new() { new() { VariantId = 1, Quantity = 1, Price = 100, Discount = 10, SkipPromotions = true } } };
            Check(SaleValidation.Invoice(optedOut) != null, "Validation rejects contradictory opt-out with nonzero discount");
            var stackVm = new SaleManagementViewModel(new FakeSales(), new FakeCustomers());
            stackVm.LoadAsync().GetAwaiter().GetResult();
            stackVm.SelectedVariant = stackVm.Variants.First(x => x.Id == 1);
            stackVm.SerialInput = "STACK001"; stackVm.ScanCommand.ExecuteAsync(null).GetAwaiter().GetResult();
            stackVm.AddLineCommand.Execute(null);
            stackVm.PromotionChoices.Single(x => x.Id == 1).IsSelected = true;
            stackVm.PromotionChoices.Single(x => x.Id == 2).IsSelected = true;
            Check(stackVm.Lines.Single().Promotions.Count == 2 && stackVm.Lines.Single().Discount == 1399500,
                "Manually selected ordinary and special discounts stack");
            stackVm.SaveDraftCommand.ExecuteAsync(null).GetAwaiter().GetResult();
            Check(stackVm.Snapshot().Lines.Single().Promotions.Count == 2 && !stackVm.HasChanges,
                "Current session retains chosen promotions after saving money-only draft");
            stackVm.SelectedHistory = stackVm.History.Single();
            stackVm.OpenHistoryCommand.ExecuteAsync(null).GetAwaiter().GetResult();
            Check(stackVm.Lines.Single().Discount == 1399500 && stackVm.Lines.Single().Promotions.Count == 0 &&
                stackVm.RequiresPromotionSelection && !stackVm.CanCheckout && stackVm.CanSave,
                "Reopening draft preserves discount amount and requires fresh promotion selection");
            stackVm.CheckoutCommand.ExecuteAsync(null).GetAwaiter().GetResult();
            Check(stackVm.IsDialogOpen && !stackVm.HasConfirmAction && stackVm.Error.Length > 0, "Unreviewed draft shows an error before payment confirmation");
            stackVm.CloseDialogCommand.Execute(null);
            bool persistedCheckoutRejected = false;
            try { new SaleRepository().SaveAsync(stackVm.Snapshot(), stackVm.Snapshot().Fingerprint, "DA_XAC_NHAN").GetAwaiter().GetResult(); }
            catch (InvalidOperationException ex) { persistedCheckoutRejected = ex.Message.Contains("chọn lại"); }
            Check(persistedCheckoutRejected, "Repository rejects unreviewed stored discount before accessing SQL Server");
            stackVm.SaveDraftCommand.ExecuteAsync(null).GetAwaiter().GetResult();
            Check(stackVm.Lines.Single().Discount == 1399500 && stackVm.RequiresPromotionSelection,
                "Saving unreviewed draft never silently clears existing discount");
            Check(stackVm.PromotionChoices.All(x => !x.IsSelected), "Reopened draft never guesses program identity from stored amount");
            stackVm.ApplyInvoicePromotionsCommand.Execute(null);
            Check(stackVm.Lines.Single().Discount == 0 && stackVm.CanCheckout,
                "Reviewing stored draft without choosing programs confirms no discount instead of automatic offers");
            stackVm.PromotionChoices.Single(x => x.Id == 1).IsSelected = true;
            stackVm.PromotionChoices.Single(x => x.Id == 2).IsSelected = true;
            Check(!stackVm.RequiresPromotionSelection && stackVm.CanCheckout && stackVm.Lines.Single().Discount == 1399500,
                "Reselecting programs restores eligibility for checkout");
            stackVm.CheckoutCommand.ExecuteAsync(null).GetAwaiter().GetResult();
            stackVm.ConfirmCommand.ExecuteAsync(null).GetAwaiter().GetResult();
            stackVm.SelectedHistory = stackVm.History.First();
            stackVm.ViewDetailsCommand.ExecuteAsync(null).GetAwaiter().GetResult();
            Check(stackVm.ViewedInvoice!.Paid && stackVm.ViewedInvoice.Lines.Single().Promotions.Count == 0 &&
                stackVm.ViewedInvoice.Discount == 1399500, "Paid history retains money only without reconstructed program names");
            var storedPrint = SaleManagementView.CreateInvoiceDocument(stackVm.ViewedInvoice);
            var storedPrintText = new System.Windows.Documents.TextRange(storedPrint.ContentStart, storedPrint.ContentEnd).Text;
            Check(!storedPrintText.Contains("Ưu đãi HSSV") && storedPrintText.Contains("1.399.500"),
                "Reprinted stored invoice shows correct discount without invented promotion names");
            using (var modelDb = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>()
                .UseSqlServer("Server=(local);Database=SaleSmoke;Integrated Security=true;TrustServerCertificate=true").Options))
            {
                Check(modelDb.Model.GetEntityTypes().Count() == 18,
                    "EF model uses original 18 tables without schema additions");
            }
            var fingerprintDate = DateTime.Today;
            var integerMoney = new SaleInvoiceItem { Date = fingerprintDate, Lines = new() { new() { VariantId = 1, Quantity = 1, Price = 100m, Discount = 10m } } };
            var sqlMoney = new SaleInvoiceItem { Date = fingerprintDate, Lines = new() { new() { VariantId = 1, Quantity = 1, Price = 100.00m, Discount = 10.00m } } };
            Check(integerMoney.Fingerprint == sqlMoney.Fingerprint, "SQL decimal scale does not cause false concurrency conflicts");
            var invalid = new SaleInvoiceItem { Lines = new() { new SaleLineItem { VariantId = 1, RequiresSerial = true, Quantity = 2, Price = 1, Serials = new() { "A" } } } };
            Check(SaleValidation.Invoice(invalid) != null, "Validation rejects serial quantity mismatch");
            vm.AddCustomerCommand.Execute(null); Pump(); Check(vm.IsAddOpen && !vm.IsPageEnabled, "Customer modal blocks background");
            vm.SaveNewCommand.ExecuteAsync(null).GetAwaiter().GetResult(); Pump();
            Check(vm.IsDialogOpen && vm.IsAddOpen && !vm.HasConfirmAction, "Customer validation shows an error above the add form");
            vm.CloseDialogCommand.Execute(null);
            Check(vm.CanEditNew && !vm.IsPageEnabled, "Closing customer validation returns to the add form");
            vm.AddDraft.Name = "Khách mới"; vm.AddDraft.Phone = "0912345678";
            vm.SaveNewCommand.ExecuteAsync(null).GetAwaiter().GetResult(); Pump();
            Check(vm.SelectedCustomer?.Id == 2 && !vm.IsAddOpen, "Quick add customer selects persisted customer");
            Check(((TextBox)view.FindName("CustomerSearchBox")).Text.Contains("Khách mới"), "Customer search displays quick-added selection");
            vm.SelectedCustomer = null; Check(!vm.CanSave, "Unresolved customer input cannot silently become guest sale");
            vm.SelectedCustomer = vm.Customers.Single(x => x.Id == 2);
            var phoneLine = vm.Lines.First(x => x.VariantId == 1);
            vm.EditLineCommand.Execute(phoneLine);
            Check(vm.PromotionChoices.All(x => !x.IsSelected), "Editing line does not automatically select a special offer");
            Check(vm.PendingSerials.Count == 2 && vm.Lines.All(x => x.VariantId != 1), "Editing serialized line restores serial list for correction");
            vm.RemoveSerialCommand.Execute("A002");
            Check(vm.PendingSerials.Count == 1 && !vm.CanSave, "Remove one serial while editing blocks saving unfinished line");
            vm.SerialInput = "A002"; vm.ScanCommand.ExecuteAsync(null).GetAwaiter().GetResult(); vm.AddLineCommand.Execute(null);
            Check(vm.Lines.Single(x => x.VariantId == 1).Quantity == 2, "Edited serial line returns to cart with derived quantity");
            vm.CheckoutCommand.ExecuteAsync(null).GetAwaiter().GetResult(); Pump();
            Check(repo.Saves == 1 && repo.Checkouts == 0 && vm.IsDialogOpen && !vm.IsPageEnabled, "Checkout saves draft then requires explicit confirmation");
            Capture(view, "checkout");
            vm.CloseDialogCommand.Execute(null); Check(repo.Checkouts == 0 && vm.IsEditable, "Back from confirmation does not sell");
            Check(!vm.HasChanges, "Saved draft fingerprint matches current editor");
            Capture(view, "sale");
            vm.CheckoutCommand.ExecuteAsync(null).GetAwaiter().GetResult();
            vm.ConfirmCommand.ExecuteAsync(null).GetAwaiter().GetResult(); Pump();
            Check(repo.Checkouts == 1 && !vm.IsEditable && vm.CanPrint, "Confirmed payment locks editor and enables printing");
            Check(vm.Snapshot().Lines.Single(x => x.VariantId == 1).Promotions.Single().Name == "Ưu đãi tháng 11",
                "Current sale session retains selected program names for immediate review");
            vm.ConfirmCommand.ExecuteAsync(null).GetAwaiter().GetResult();
            Check(repo.Checkouts == 1, "Repeated confirmation does not repeat sale");
            vm.CancelInvoiceCommand.Execute(null); Check(!vm.IsDialogOpen, "Cannot cancel paid invoice");
            var document = SaleManagementView.CreateInvoiceDocument(vm.Snapshot());
            Check(new System.Windows.Documents.TextRange(document.ContentStart, document.ContentEnd).Text.Contains("A001"), "Printed invoice includes serials");
            Check(new System.Windows.Documents.TextRange(document.ContentStart, document.ContentEnd).Text.Contains("Ưu đãi tháng 11"),
                "Printed invoice includes selected promotion names");
            vm.SelectedTab = 1; vm.HistorySearch = "a002"; Check(vm.History.Count == 1, "Invoice history searches serial");
            vm.HistorySearch = ""; vm.HistoryStatus = "Đã thanh toán"; Check(vm.History.Count == 1, "Invoice history filters status");
            vm.SelectedHistory = vm.History[0]; vm.ViewDetailsCommand.ExecuteAsync(null).GetAwaiter().GetResult(); Pump();
            Check(vm.IsDetailsOpen && vm.ViewedInvoice!.Lines.Count == 2, "History opens fresh invoice details"); Capture(view, "details");
            vm.CloseDetailsCommand.Execute(null);
            vm.FromDate = DateTime.Today.AddDays(1); vm.ToDate = DateTime.Today;
            Check(vm.History.Count == 0 && vm.HistoryFilterError.Length > 0 && !vm.IsDialogOpen, "Invalid date interval shows inline validation");
            vm.FromDate = null; vm.ToDate = null; vm.HistoryStatus = "Tất cả trạng thái";
            Check(vm.HistoryFilterError.Length == 0, "Correcting history dates clears inline validation");
            vm.NewInvoiceCommand.Execute(null);
            Check(vm.PromotionChoices.Count == 0, "New empty invoice does not inherit prior customer promotions");
            vm.SelectedVariant = vm.Variants.First(x => x.Id == 3);
            vm.SerialInput = "E001"; vm.ScanCommand.ExecuteAsync(null).GetAwaiter().GetResult(); vm.AddLineCommand.Execute(null);
            Check(vm.Lines.Single().Serials.Single() == "E001", "Earphone also requires and retains serial");
            vm.SaveDraftCommand.ExecuteAsync(null).GetAwaiter().GetResult();
            vm.CancelInvoiceCommand.Execute(null); Check(vm.IsDialogOpen && vm.IsDestructive, "Draft cancellation requires destructive confirmation");
            Capture(view, "cancel"); vm.ConfirmCommand.ExecuteAsync(null).GetAwaiter().GetResult();
            Check(repo.Cancels == 1 && vm.InvoiceStatus == "Đã hủy" && !vm.CanEdit, "Confirmed cancellation locks draft");
            vm.NewInvoiceCommand.Execute(null); vm.SelectedVariant = vm.Variants.First(x => x.Id == 2); vm.AddLineCommand.Execute(null);
            vm.NewInvoiceCommand.Execute(null); Check(vm.IsDialogOpen && vm.Lines.Count == 1, "New invoice protects unsaved changes");
            vm.CloseDialogCommand.Execute(null); Check(vm.Lines.Count == 1, "Cancel discard preserves cart");
            repo.FailWrites = true; vm.SaveDraftCommand.ExecuteAsync(null).GetAwaiter().GetResult();
            Check(vm.IsDialogOpen && !vm.HasConfirmAction && vm.DialogTitle == "Không thể lưu hóa đơn nháp" &&
                vm.Lines.Count == 1 && !vm.IsBusy, "Write failure shows error and retains cart");
            vm.CloseDialogCommand.Execute(null);
            Check(vm.CanSave, "Closing a write error allows the draft to be retried");
            window.Width = 1050; window.Height = 760; Pump(); Capture(view, "compact");
            repo.FailWrites = false;
            foreach (var (width, height) in new[] { (1920, 1080), (1366, 768), (920, 760), (760, 700), (640, 640) })
            {
                window.Width = width; window.Height = height; Pump();
                var product = (Border)view.FindName("ProductCard");
                var invoice = (Border)view.FindName("InvoiceCard");
                var productBounds = product.TransformToAncestor(view).TransformBounds(new Rect(product.RenderSize));
                var invoiceBounds = invoice.TransformToAncestor(view).TransformBounds(new Rect(invoice.RenderSize));
                Check(productBounds.Left >= 0 && productBounds.Right <= view.ActualWidth + 1 &&
                    invoiceBounds.Left >= 0 && invoiceBounds.Right <= view.ActualWidth + 1,
                    $"Cards remain inside viewport at {width}x{height}");
                Check(view.ActualWidth < 980 ? Grid.GetRow(invoice) == 1 : Grid.GetColumn(invoice) == 2,
                    $"Layout switches between stacked and side-by-side at {width}");
                Capture(view, $"responsive-{width}");
            }
            vm.SelectedTab = 1; Pump();
            var fromPicker = (DatePicker)view.FindName("FromDatePicker");
            Check(((DataGrid)view.FindName("HistoryList")).ActualHeight >= 180, "Short windows keep invoice rows usable with page scrolling");
            Capture(view, "history-narrow");
            Check(fromPicker.Language.IetfLanguageTag.Equals("vi-VN", StringComparison.OrdinalIgnoreCase) && (string)fromPicker.Tag == "dd/MM/yyyy",
                $"History date filter uses Vietnamese language and date hint ({fromPicker.Language.IetfLanguageTag}, {fromPicker.Tag})");
            vm.SelectedTab = 0; vm.AddCustomerCommand.Execute(null); Pump();
            var customerOverlay = (UserControl)view.FindName("AddOverlay");
            var customerCard = ((Grid)customerOverlay.Content).Children.OfType<Border>().Single();
            Check(customerCard.ActualWidth <= view.ActualWidth - 40 && customerCard.ActualHeight <= view.ActualHeight - 40,
                "Customer dialog fits narrow viewport in both dimensions");
            Capture(view, "customer-narrow"); vm.CancelAddCommand.Execute(null);
            Check(errors.ToString().Length == 0, "No WPF binding errors: " + errors);
            Console.WriteLine($"{checks} checks passed"); return 0;
        }
        catch (Exception ex) { Console.Error.WriteLine(ex); return 1; }
        finally { window?.Close(); app.Shutdown(); }
    }
}

sealed class FakeSales : ISaleRepository
{
    public int Saves, Checkouts, Cancels;
    public bool FailWrites;
    private int nextId = 1;
    private readonly List<SaleInvoiceItem> history = new();
    public Task<List<SaleVariantItem>> LoadVariantsAsync() => Task.FromResult(new List<SaleVariantItem>
    {
        new() { Id = 1, ProductId = 1, Name = "Điện thoại iPhone 15", Description = "BT001 · 6GB / 128GB · Đen", Brand = "Apple", Category = "Điện thoại", Stock = 2, Price = 17990000, RequiresSerial = true,
            AvailablePromotions = new()
            {
                new() { Id = 1, Name = "Ưu đãi tháng 11", DiscountType = "SO_TIEN", Value = 500000, Conditions = "Áp dụng cho sản phẩm được chọn trong chương trình." },
                new() { Id = 2, Name = "Ưu đãi HSSV", SpecialType = "HSSV", DiscountType = "PHAN_TRAM", Value = 5, Conditions = "Khách xuất trình thẻ học sinh, sinh viên còn hiệu lực." },
                new() { Id = 3, Name = "Tri ân giáo viên", SpecialType = "Giáo viên", DiscountType = "SO_TIEN", Value = 100000, Conditions = "Khách đủ điều kiện chương trình tri ân." }
            } },
        new() { Id = 2, ProductId = 2, Name = "Củ sạc Apple 20W", Description = "BT002 · USB-C · Trắng", Brand = "Apple", Category = "Củ sạc", Stock = 5, Price = 490000 },
        new() { Id = 3, ProductId = 3, Name = "Tai nghe Samsung", Description = "BT003 · Đen", Brand = "Samsung", Category = "Tai nghe", Stock = 5, Price = 990000, RequiresSerial = true }
    });
    public Task<List<SaleCustomerOption>> LoadCustomersAsync() => Task.FromResult(new List<SaleCustomerOption>
    {
        new(1, "Nguyễn Thị Lan", "0901234567"),
        new(3, "Trần Hoàng Hưng", "0987654321"),
        new(4, "Nguyễn Văn Lâm", "0901234000")
    });
    public Task<List<SaleInvoiceItem>> LoadHistoryAsync() => Task.FromResult(history.ToList());
    public Task<SaleInvoiceItem> LoadAsync(int id) => Task.FromResult(history.Single(x => x.Id == id));
    public Task CheckSerialAsync(string serial, int variantId, int invoiceId) =>
        serial == "OTHER-VARIANT"
            ? Task.FromException(new InvalidOperationException("Sê-ri thuộc biến thể khác."))
            : Task.CompletedTask;
    public Task<SaleInvoiceItem> SaveAsync(SaleInvoiceItem draft, string? expected, string action)
    {
        if (FailWrites) throw new InvalidOperationException("Simulated write failure");
        if (action == "NHAP") Saves++; else if (action == "DA_XAC_NHAN") Checkouts++; else Cancels++;
        var saved = new SaleInvoiceItem
        {
            Id = draft.Id == 0 ? nextId++ : draft.Id, Date = draft.Date, CustomerId = draft.CustomerId,
            CustomerName = draft.CustomerName, CustomerPhone = draft.CustomerPhone, Status = action, Paid = action == "DA_XAC_NHAN",
            Lines = draft.Lines.Select(x => x.Copy()).ToList()
        };
        var stored = new SaleInvoiceItem
        {
            Id = saved.Id, Date = saved.Date, CustomerId = saved.CustomerId, CustomerName = saved.CustomerName,
            CustomerPhone = saved.CustomerPhone, Status = saved.Status, Paid = saved.Paid,
            Lines = saved.Lines.Select(x => x.Copy(includePromotionDetails: false)).ToList()
        };
        history.RemoveAll(x => x.Id == saved.Id); history.Insert(0, stored); return Task.FromResult(saved);
    }
}
sealed class FakeCustomers : ICustomerRepository
{
    public Task<List<CustomerItem>> LoadAsync() => Task.FromResult(new List<CustomerItem>());
    public Task<int> SaveAsync(CustomerItem item) => Task.FromResult(2);
    public Task DeleteAsync(int id, string? originalState) => Task.CompletedTask;
}
