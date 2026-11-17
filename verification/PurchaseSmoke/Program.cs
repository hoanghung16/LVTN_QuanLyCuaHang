using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using LVTN_HoangHung.Items;
using LVTN_HoangHung.Validation;
using LVTN_HoangHung.ViewModels;
using LVTN_HoangHung.Views.Purchases;

internal static class Program
{
    private static int checks;
    private static void Check(bool success, string label) { if (!success) throw new Exception(label); checks++; }
    [STAThread]
    private static int Main(string[] args)
    {
        try
        {
            if (args.Contains("--db-read"))
            {
                var repository = new LVTN_HoangHung.Data.Repositories.PurchaseRepository();
                var variants = repository.LoadVariantsAsync().WaitAsync(TimeSpan.FromSeconds(18)).GetAwaiter().GetResult();
                var history = repository.LoadHistoryAsync().WaitAsync(TimeSpan.FromSeconds(18)).GetAwaiter().GetResult();
                if (history.FirstOrDefault() is { } receipt)
                    Check(repository.LoadAsync(receipt.Id).GetAwaiter().GetResult().Fingerprint == receipt.Fingerprint, "Read receipt matches history");
                Console.WriteLine($"PASS: SQL read {variants.Count} variants, {history.Count} receipts; no database writes.");
                return 0;
            }
            var app = new Application();
            app.Resources.MergedDictionaries.Add(new ResourceDictionary { Source = new Uri("/LVTN_HoangHung;component/Resources/Styles/Controls.xaml", UriKind.Relative) });
            var trace = new StringWriter();
            PresentationTraceSources.DataBindingSource.Listeners.Add(new TextWriterTraceListener(trace));
            PresentationTraceSources.DataBindingSource.Switch.Level = SourceLevels.Error;
            var shell = new LVTN_HoangHung.Views.Shell.Layout();
            var purchaseButton = (Button)shell.FindName("PurchaseNavButton");
            Check(purchaseButton.Content is StackPanel nav && nav.Children.OfType<TextBlock>().Any(x => x.Text == "Nhập hàng"), "Purchase navigation belongs to correct menu item");
            purchaseButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            var content = (ContentControl)shell.FindName("MainContent"); var cached = content.Content;
            Check(cached is PurchaseManagementView, "Purchase menu opens purchase screen");
            ((Button)shell.FindName("DashboardNavButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            purchaseButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Check(ReferenceEquals(cached, content.Content), "Navigation preserves purchase draft instance");
            var view = new PurchaseManagementView();
            typeof(PurchaseManagementView).GetField("loaded", BindingFlags.NonPublic | BindingFlags.Instance)!.SetValue(view, true);
            var vm = (PurchaseManagementViewModel)view.DataContext;
            Check(!vm.HasDialog && !vm.HasChanges, "Initial state must be clean with overlays hidden");
            Check(vm.IsHistoryVisible && !vm.IsEditorOpen && !vm.CanEdit, "Page starts in history-only mode");
            view.Measure(new Size(1180, 920)); view.Arrange(new Rect(0, 0, 1180, 920)); view.UpdateLayout();
            Check(((FrameworkElement)view.FindName("HistoryCard")).Visibility == Visibility.Visible
                && ((FrameworkElement)view.FindName("ReceiptEditor")).Visibility == Visibility.Collapsed, "Only history is visible initially");
            Render(view, AppContext.BaseDirectory, "history-initial", 1180, 920);
            vm.NewReceiptCommand.Execute(null);
            Check(vm.IsEditorOpen && !vm.IsHistoryVisible && vm.CanEdit, "New receipt opens editor");
            vm.ShowHistoryCommand.Execute(null);
            Check(vm.IsHistoryVisible && !vm.HasDialog, "Clean new receipt returns directly to history");
            vm.NewReceiptCommand.Execute(null);
            var supplier = new SupplierItem { Id = 1, Name = "Công ty CP Synnex FPT", Phone = "028 7300 8899", Address = "Khu Công nghệ cao, TP. Hồ Chí Minh" };
            vm.Suppliers.Add(supplier); vm.SelectedSupplier = supplier;
            vm.ShowConfirmCommand.Execute(null);
            Check(!vm.HasDialog && vm.Feedback.Contains("rỗng"), "Reject empty confirmation");
            var names = new[] { "iPhone 15 Pro 256GB", "OPPO Reno12 F 256GB", "Samsung Galaxy A55 128GB" };
            var quantities = new[] { 3, 5, 2 }; var prices = new[] { 22000000m, 7100000m, 7800000m };
            for (int i = 0; i < 3; i++)
            {
                var variant = new PurchaseVariantItem { Id = i + 1, Name = names[i], Description = $"BT{i + 1:D3} · SP{i + 1:D3} · 8 GB / 256 GB · Xanh", IsActive = true, Stock = 4 };
                vm.Variants.Add(variant); vm.SelectedVariant = variant; vm.AddVariantCommand.Execute(null);
                vm.QuantityInput = quantities[i].ToString(); vm.PriceInput = prices[i].ToString(); vm.UpdateLineCommand.Execute(null);
            }
            Check(vm.TotalQuantity == 10 && vm.TotalText == "117.100.000 ₫", "Reference receipt totals");
            vm.AddVariantCommand.Execute(null); Check(vm.Lines.Count == 3, "Duplicate variant is selected, not duplicated");
            vm.QuantityInput = "0"; vm.UpdateLineCommand.Execute(null); Check(vm.Lines[2].Quantity == 2, "Reject zero quantity");
            vm.QuantityInput = "2"; vm.PriceInput = "22.5"; vm.UpdateLineCommand.Execute(null); Check(vm.Lines[2].Price == 7800000m, "Reject ambiguous price grouping");
            vm.PriceInput = "7.800.000"; vm.UpdateLineCommand.Execute(null);
            vm.LineSearch = "iPhone"; Check(vm.LinesView.Cast<object>().Count() == 1 && vm.TotalQuantity == 10, "Filtering never changes totals"); vm.LineSearch = "";
            vm.Notes = "Bổ sung các mẫu sắp hết hàng";
            vm.ShowHistoryCommand.Execute(null);
            Check(vm.IsDiscard && vm.IsEditorOpen && vm.Lines.Count == 3, "Returning to history guards unsaved changes");
            vm.CloseDialogCommand.Execute(null);
            Check(vm.IsEditorOpen && vm.Lines.Count == 3, "Cancel discard keeps editing data");
            vm.NewReceiptCommand.Execute(null); Check(vm.IsDiscard && vm.Lines.Count == 3, "Guard unsaved new receipt"); vm.CloseDialogCommand.Execute(null);
            vm.History.Add(new PurchaseReceiptItem { Id = 1, SupplierId = 1, SupplierName = supplier.Name, Date = DateTime.Today, Lines = vm.Lines.ToList() });
            vm.HistorySearch = "Synnex"; Check(vm.HistoryView.Cast<object>().Count() == 1, "Search supplier in history");
            vm.HistoryStatus = "Đã hủy"; Check(vm.HistoryView.Cast<object>().Count() == 0, "History status filter"); vm.HistoryStatus = "Tất cả trạng thái";
            Check(PurchaseValidation.Line(int.MaxValue, PurchaseValidation.MaxMoney) is not null, "Reject overflowing amount");
            Check(PurchaseValidation.Line(1, -1) is not null, "Reject negative price");
            Check(PurchaseValidation.Line(1, 0.001m) is not null, "Reject precision beyond SQL scale");
            var integerPrice = new PurchaseReceiptItem { Date = DateTime.SpecifyKind(DateTime.Today, DateTimeKind.Local), Lines = new() { new() { VariantId = 1, Quantity = 1, Price = 100m } } };
            var sqlPrice = new PurchaseReceiptItem { Date = DateTime.SpecifyKind(DateTime.Today, DateTimeKind.Unspecified), Lines = new() { new() { VariantId = 1, Quantity = 1, Price = 100.00m } } };
            Check(integerPrice.Fingerprint == sqlPrice.Fingerprint, "Concurrency comparison ignores SQL decimal scale and DateOnly kind");
            Check(PurchaseLineItem.Money(0.50m) == "0,50 ₫", "Fractional currency is not silently rounded");
            var bad = new PurchaseReceiptItem { SupplierId = 1, Date = DateTime.Today.AddDays(1) };
            Check(PurchaseValidation.Receipt(bad, false) is not null, "Reject future date");
            var output = args.Length == 0 ? AppContext.BaseDirectory : args[0]; Directory.CreateDirectory(output);
            Render(view, output, "page", 1180, 920);
            Render(view, output, "full-page", 1180, 1600);
            vm.ShowConfirmCommand.Execute(null); Check(vm.IsConfirm, "Open confirm overlay"); Render(view, output, "confirm", 1180, 920);
            vm.CloseDialogCommand.Execute(null); vm.ShowPickerCommand.Execute(null); Check(vm.IsPicker, "Open picker"); Render(view, output, "picker", 1180, 920);
            vm.CloseDialogCommand.Execute(null); vm.ManageSuppliersCommand.Execute(null); Check(vm.IsSupplier && vm.SupplierDraft.Id == 1, "Edit supplier copy"); Render(view, output, "supplier", 1180, 920);
            vm.CloseDialogCommand.Execute(null);
            var apply = typeof(PurchaseManagementViewModel).GetMethod("Apply", BindingFlags.NonPublic | BindingFlags.Instance)!;
            apply.Invoke(vm, new object[] { vm.History[0] }); vm.ShowCancelCommand.Execute(null); Check(vm.IsCancel, "Cancel persisted draft"); Render(view, output, "cancel", 1180, 920); vm.CloseDialogCommand.Execute(null);
            apply.Invoke(vm, new object[] { new PurchaseReceiptItem { Id = 2, SupplierId = 1, Date = DateTime.Today, Status = "DA_XAC_NHAN", Lines = vm.Lines.ToList() } });
            Check(!vm.CanEdit && !vm.CanCancel && vm.StockText.Contains("1 lần"), "Confirmed receipt locked");
            vm.RemoveLineCommand.Execute(vm.Lines[0]); Check(vm.Lines.Count == 3, "Locked receipt cannot remove lines");
            apply.Invoke(vm, new object[] { new PurchaseReceiptItem { Id = 3, SupplierId = 1, Date = DateTime.Today, Status = "DA_HUY" } });
            Check(!vm.CanEdit && vm.StockText == "Chưa cập nhật", "Cancelled receipt locked without stock update");
            vm.ShowHistoryCommand.Execute(null);
            Check(vm.IsHistoryVisible && !vm.CanEdit, "Read-only receipt returns to history");
            vm.NewReceiptCommand.Execute(null);
            vm.Notes = "Unsaved receipt";
            vm.ShowHistoryCommand.Execute(null);
            vm.DiscardCommand.ExecuteAsync(null).GetAwaiter().GetResult();
            Check(vm.IsHistoryVisible && !vm.HasChanges && vm.Notes == "", "Confirm discard clears local draft and returns to history");
            Check(vm.History.Count == 1, "Discarding local draft does not delete history");
            Render(view, output, "history-with-preview", 1180, 920);
            MultiSelectionAndPayment(output);
            using (var db = LVTN_HoangHung.Data.DbConnection.CreateContext())
            {
                var withDetails = typeof(LVTN_HoangHung.Data.Repositories.PurchaseRepository).GetMethod("WithDetails", BindingFlags.Static | BindingFlags.NonPublic)!;
                var query = (IQueryable<LVTN_HoangHung.Models.PHIEU_NHAP>)withDetails.Invoke(null, new object[] {
                    Microsoft.EntityFrameworkCore.RelationalQueryableExtensions.FromSqlRaw(db.PHIEU_NHAPs, "SELECT * FROM dbo.PHIEU_NHAP WITH (UPDLOCK, HOLDLOCK) WHERE ma_phieu_nhap = 1") })!;
                var sql = Microsoft.EntityFrameworkCore.EntityFrameworkQueryableExtensions.ToQueryString(query);
                Check(sql.Contains("UPDLOCK, HOLDLOCK") && sql.Contains("CT_PHIEU_NHAP"), "EF translates locked receipt query without database access");
                var navigation = db.Model.FindEntityType(typeof(LVTN_HoangHung.Models.CT_PHIEU_NHAP))!;
                Check(navigation.FindProperty("thanh_tien")!.ValueGenerated == Microsoft.EntityFrameworkCore.Metadata.ValueGenerated.OnAddOrUpdate, "Receipt amount uses computed database column");
            }
            Dispatcher.CurrentDispatcher.Invoke(() => { }, DispatcherPriority.ApplicationIdle);
            Check(!trace.ToString().Contains("Error:"), "WPF binding errors: " + trace);
            Console.WriteLine($"PASS: {checks} checks; no database writes. Screenshots: {output}");
            return 0;
        }
        catch (Exception ex) { Console.Error.WriteLine(ex); return 1; }
    }
    private static void Render(FrameworkElement view, string output, string name, int width, int height)
    {
        view.Measure(new Size(width, height)); view.Arrange(new Rect(0, 0, width, height)); view.UpdateLayout();
        Dispatcher.CurrentDispatcher.Invoke(() => { }, DispatcherPriority.ApplicationIdle);
        var bitmap = new RenderTargetBitmap(width, height, 96, 96, PixelFormats.Pbgra32); bitmap.Render(view);
        var png = new PngBitmapEncoder(); png.Frames.Add(BitmapFrame.Create(bitmap));
        using var stream = File.Create(Path.Combine(output, name + ".png")); png.Save(stream);
    }

    private static void MultiSelectionAndPayment(string output)
    {
        var page = new PurchaseManagementView();
        typeof(PurchaseManagementView).GetField("loaded", BindingFlags.NonPublic | BindingFlags.Instance)!.SetValue(page, true);
        var vm = (PurchaseManagementViewModel)page.DataContext;
        vm.NewReceiptCommand.Execute(null);
        var supplier = new SupplierItem { Id = 1, Name = "Công ty CP Synnex FPT" };
        vm.Suppliers.Add(supplier);
        vm.SelectedSupplier = supplier;
        foreach (var id in Enumerable.Range(1, 4))
            vm.Variants.Add(new PurchaseVariantItem { Id = id, Name = $"Sản phẩm {id}", Description = "16 GB / 128 GB / Trắng", IsActive = id != 4 });
        vm.ShowPickerCommand.Execute(null);
        vm.Variants[0].IsSelected = true;
        vm.VariantSearch = "Sản phẩm 2";
        vm.SelectVisibleVariantsCommand.Execute(null);
        Check(vm.VariantSelectionCount == 2, "Batch selections survive filtering and select visible results");
        vm.VariantSearch = "";
        Render(page, output, "multi-product-picker", 1180, 920);
        vm.AddSelectedVariantsCommand.Execute(null);
        Check(vm.Lines.Count == 2 && !vm.HasDialog && vm.Lines.All(x => x.Quantity == 1), "Add multiple selected products in one operation");
        vm.QuantityInput = "3";
        vm.PriceInput = "20.000.000";
        vm.UpdateLineCommand.Execute(null);
        vm.ShowPickerCommand.Execute(null);
        vm.Variants[1].IsSelected = true;
        vm.Variants[2].IsSelected = true;
        vm.Variants[3].IsSelected = true;
        vm.AddSelectedVariantsCommand.Execute(null);
        Check(vm.Lines.Count == 3 && vm.Lines.Single(x => x.VariantId == 2).Quantity == 3, "Batch add preserves existing lines and excludes inactive variants");
        Check(vm.VariantSelectionCount == 0, "Batch selection resets after successful add");

        var apply = typeof(PurchaseManagementViewModel).GetMethod("Apply", BindingFlags.NonPublic | BindingFlags.Instance)!;
        var receipt = new PurchaseReceiptItem
        {
            Id = 1, SupplierId = 1, SupplierName = supplier.Name, SupplierPhone = "02873008899", SupplierEmail = "lienhe@supplier.vn",
            SupplierAddress = "Lô T2, đường D1, Khu Công nghệ cao, TP. Hồ Chí Minh", Date = DateTime.Today,
            Paid = false, Status = "DA_XAC_NHAN", Notes = "Đã kiểm tra đủ hàng và cấu hình.",
            Lines = new() { new() { VariantId = 1, Name = "iPhone với tên sản phẩm dài cần xuống dòng", Description = "BT001 · 16 GB / 128 GB / Trắng", Quantity = 20, Price = 20000000 } }
        };
        apply.Invoke(vm, new object[] { receipt });
        Check(vm.CanChangePayment && !vm.CanEdit && !vm.CanEditInitialPayment, "Confirmed receipt allows separate payment update but locks merchandise");
        vm.ShowPaymentCommand.Execute(null);
        Check(vm.IsPayment && vm.PaymentMessage.Contains("Đã thanh toán"), "Mark paid opens confirmation");
        Render(page, output, "payment-confirm", 1180, 920);
        vm.CloseDialogCommand.Execute(null);
        Check(!vm.Paid && vm.TotalText == "400.000.000 ₫", "Cancelling payment leaves current receipt unchanged");
        Check(PurchaseValidation.Payment(receipt, receipt.Fingerprint) == null, "Payment validation accepts confirmed persisted receipt");
        Check(PurchaseValidation.Payment(receipt, "stale") != null, "Payment update rejects stale receipt fingerprint");
        Check(!PurchaseValidation.CanChangePayment(new PurchaseReceiptItem()), "Unsaved receipt cannot use payment update endpoint");
        var paid = new PurchaseReceiptItem { Id = 1, SupplierId = 1, SupplierName = supplier.Name, Date = receipt.Date, Status = "DA_XAC_NHAN", Paid = true, Lines = receipt.Lines };
        apply.Invoke(vm, new object[] { paid });
        vm.ShowPaymentCommand.Execute(null);
        Check(vm.IsPayment && vm.PaymentMessage.Contains("Chưa thanh toán"), "Reversing payment also requires confirmation");
        vm.CloseDialogCommand.Execute(null);
        var cancelled = new PurchaseReceiptItem { Id = 1, Date = receipt.Date, Status = "DA_HUY" };
        Check(PurchaseValidation.Payment(cancelled, cancelled.Fingerprint) != null, "Cancelled receipt rejects payment changes");
        apply.Invoke(vm, new object[] { cancelled });
        Check(!vm.CanChangePayment, "Cancelled receipt disables payment button");

        vm.ViewedReceipt = receipt;
        vm.Dialog = "preview";
        Render(page, output, "receipt-preview", 1180, 920);
        var details = new LVTN_HoangHung.Views.Common.PurchaseReceiptDetails { DataContext = receipt };
        Render(details, output, "receipt-detail-narrow", 720, 700);
        var supplierVm = new SupplierManagementViewModel { ViewedReceipt = receipt, IsReceiptOpen = true };
        var supplierDialog = new LVTN_HoangHung.Views.Suppliers.Dialogs.ReceiptDetailsDialog { DataContext = supplierVm };
        Render(supplierDialog, output, "supplier-receipt-preview", 1180, 920);
        supplierVm.CloseReceiptCommand.Execute(null);
        Check(!supplierVm.IsReceiptOpen, "Supplier receipt preview closes independently of feedback dialogs");

        using var db = LVTN_HoangHung.Data.DbConnection.CreateContext();
        var entity = new LVTN_HoangHung.Models.PHIEU_NHAP { ma_phieu_nhap = 123, ma_ncc = 1, ngay_nhap = DateOnly.FromDateTime(DateTime.Today), trang_thai = "DA_XAC_NHAN", tong_tien = 400000000 };
        db.Attach(entity);
        entity.da_thanh_toan = true;
        db.ChangeTracker.DetectChanges();
        var changed = db.Entry(entity).Properties.Where(x => x.IsModified).Select(x => x.Metadata.Name).ToList();
        Check(changed.SequenceEqual(new[] { "da_thanh_toan" }), "EF payment mutation changes only payment column, no stock or receipt totals");

        vm.Dialog = "";
        var draft = new PurchaseReceiptItem { Id = 8, SupplierId = 1, SupplierName = supplier.Name, Date = DateTime.Today,
            Status = "NHAP", Notes = "Ghi chú đã lưu", Lines = receipt.Lines };
        vm.History.Add(draft);
        apply.Invoke(vm, new object[] { draft });
        vm.Notes = "Nội dung chưa lưu";
        vm.Paid = true;
        vm.Variants[0].IsSelected = true;
        vm.QuantityInput = "invalid";
        vm.PriceInput = "invalid";
        vm.ClearReceiptCommand.Execute(null);
        Check(vm.IsEditorOpen && vm.CanEdit && vm.SelectedSupplier == null && vm.Notes == "" && !vm.Paid && vm.Lines.Count == 0,
            "Quick cancel clears supplier, notes, payment and all current lines while keeping editor open");
        Check(vm.SelectedLine == null && vm.SelectedVariant == null && vm.QuantityInput == "1" && vm.PriceInput == "0" && vm.VariantSelectionCount == 0,
            "Quick cancel also clears invalid line inputs and picker selection");
        Check(vm.History.Contains(draft) && draft.Notes == "Ghi chú đã lưu" && draft.Lines.Count == 1 && !vm.CanChangePayment,
            "Quick cancel starts a new blank receipt without modifying persisted receipt or history");
        apply.Invoke(vm, new object[] { receipt });
        vm.ClearReceiptCommand.Execute(null);
        Check(vm.Code == receipt.Code && vm.Lines.Count == receipt.Lines.Count, "Quick cancel does not clear confirmed receipt");

        SupplierTableLayout(output);
    }

    private static void SupplierTableLayout(string output)
    {
        var row = new SupplierItem { Id = 2, Name = "Nhà cung cấp tạm ngừng", Status = SupplierItem.Inactive,
            Receipts = new() { new() { Id = 1, Date = DateOnly.FromDateTime(DateTime.Today), Quantity = 10, Total = 123123, Status = "Nháp" },
                new() { Id = 2, Date = DateOnly.FromDateTime(DateTime.Today), Quantity = 20, Total = 400000000, Status = "Đã xác nhận" } } };
        row.Receipts[1] = new SupplierReceiptItem { Id = 2, Date = DateOnly.FromDateTime(DateTime.Today),
            Quantity = 20, Total = 400000000, Status = "Đã xác nhận", Paid = true };
        var vm = new SupplierManagementViewModel();
        typeof(SupplierManagementViewModel).GetField("all", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(vm, new List<SupplierItem> { row });
        vm.SearchCommand.Execute(null);
        var page = new LVTN_HoangHung.Views.Suppliers.SupplierManagementView { DataContext = vm };
        Render(page, output, "supplier-aligned-status", 1180, 1000);
        var table = (DataGrid)page.FindName("ReceiptList");
        Check(table.Columns.Sum(x => x.ActualWidth) <= table.ActualWidth, "Linked receipt columns fit available width");
        Check(table.Columns.Count == 6, "Linked receipt list includes separate payment column");
        foreach (var receipt in row.Receipts)
        {
            var payment = Descendants(table).OfType<TextBlock>().First(x => ReferenceEquals(x.DataContext, receipt)
                && ReferenceEquals(x.Style, page.FindResource("PaymentStatusText")));
            Check(payment.Text == (receipt.Paid ? "Đã thanh toán" : "Chưa thanh toán"), "Payment label matches receipt data");
            Check(((SolidColorBrush)payment.Foreground).Color == ((SolidColorBrush)page.FindResource(
                receipt.Paid ? "SuccessBrush" : "WarningBrush")).Color, "Payment label uses semantic status color");
            Check(payment.ActualWidth > 0 && payment.ActualHeight > 0, "Payment label is visible in receipt list");
        }
        var badge = Descendants(page).OfType<Border>().First(x => ReferenceEquals(x.DataContext, row)
            && ReferenceEquals(x.Style, page.FindResource("SupplierBadge")));
        var text = Descendants(badge).OfType<TextBlock>().First(x => x.Text == SupplierItem.Inactive);
        Check(((SolidColorBrush)badge.Background).Color == ((SolidColorBrush)page.FindResource("WarningSoftBrush")).Color
            && ((SolidColorBrush)text.Foreground).Color == ((SolidColorBrush)page.FindResource("WarningBrush")).Color,
            "Inactive supplier uses same warning colors as catalog pages");
        var brand = new LVTN_HoangHung.Views.Brands.BrandManagementView();
        Render(brand, output, "brand-search-aligned", 1180, 920);
        var search = (TextBox)brand.FindName("SearchBox");
        var filter = (ComboBox)brand.FindName("StatusFilter");
        var border = (Border)search.Template.FindName("SearchBorder", search);
        Check(Math.Abs(search.ActualHeight - 36) < 1 && Math.Abs(border.ActualHeight - search.ActualHeight) < 1
            && Math.Abs(search.TranslatePoint(new Point(), brand).Y - filter.TranslatePoint(new Point(), brand).Y) < 1,
            "Search border, placeholder and status filter share aligned 36px row");
    }

    private static IEnumerable<DependencyObject> Descendants(DependencyObject parent)
    {
        for (var index = 0; index < VisualTreeHelper.GetChildrenCount(parent); index++)
        {
            var child = VisualTreeHelper.GetChild(parent, index);
            yield return child;
            foreach (var descendant in Descendants(child)) yield return descendant;
        }
    }
}
