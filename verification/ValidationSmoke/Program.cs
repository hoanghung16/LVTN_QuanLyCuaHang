using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using LVTN_HoangHung.Data.Repositories;
using LVTN_HoangHung.Items;
using LVTN_HoangHung.Validation;
using LVTN_HoangHung.ViewModels;
using LVTN_HoangHung.Views.Suppliers.Dialogs;

internal static class Program
{
    private static Window host = null!;
    private static int checks;

    [STAThread]
    private static int Main()
    {
        try
        {
            var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
            app.Resources.MergedDictionaries.Add(new ResourceDictionary
            {
                Source = new Uri("/LVTN_HoangHung;component/Resources/Styles/Controls.xaml", UriKind.Relative)
            });
            var trace = new StringWriter();
            PresentationTraceSources.DataBindingSource.Listeners.Add(new TextWriterTraceListener(trace));
            PresentationTraceSources.DataBindingSource.Switch.Level = SourceLevels.Error;
            host = new Window { Width = 1200, Height = 900, Left = -10000, ShowInTaskbar = false };
            host.Show();

            SupplierForms();
            CatalogCancellation();
            CatalogForms();
            ProductForms();
            PurchaseForms();
            QuantityAndDates();
            PlaceholderFocus();
            ConfirmationEmphasis();

            Check(trace.ToString().Length == 0, "No WPF binding errors: " + trace);
            host.Close();
            Console.WriteLine($"PASS: {checks} validation checks, real WPF lifecycle, no DB reads or writes.");
            return 0;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine(ex);
            host?.Close();
            return 1;
        }
    }

    private static void SupplierForms()
    {
        var vm = new SupplierManagementViewModel();
        typeof(SupplierManagementViewModel).GetField("all", BindingFlags.Instance | BindingFlags.NonPublic)!
            .SetValue(vm, new List<SupplierItem> { new() { Id = 1, Name = "Existing" } });
        vm.AddCommand.Execute(null);
        var form = new AddSupplierForm { DataContext = vm };
        Show(form);
        var name = (TextBox)form.FindName("SupplierName");
        Check(System.Windows.Controls.Validation.GetHasError(name), "Supplier blank name shows error on opening");
        Check(!vm.CanSaveNew && vm.CanEditNew && name.IsEnabled, "Invalid supplier disables save, keeps editing available");
        name.Text = "Existing";
        Pump();
        Check(vm.AddDraft.GetErrors(nameof(SupplierItem.Name)).Any(), "Supplier duplicate name is live");
        name.Text = "New supplier";
        Pump();
        Check(vm.CanSaveNew && !System.Windows.Controls.Validation.GetHasError(name), "Correct supplier name clears error");
        var phone = Input(form, "AddDraft.Phone");
        var email = Input(form, "AddDraft.Email");
        phone.Text = "abc";
        email.Text = "invalid";
        Pump();
        Check(System.Windows.Controls.Validation.GetHasError(phone) && System.Windows.Controls.Validation.GetHasError(email), "Phone and email errors appear under fields");
        Check(!vm.CanSaveNew && vm.CanEditNew, "Invalid contact does not lock form controls");
        Capture(form, "supplier-invalid.png");
        phone.Text = "02873008899";
        email.Text = "contact@example.com";
        Pump();
        Check(vm.CanSaveNew && !vm.AddDraft.HasErrors, "Contact correction enables save");
        phone.Text = "";
        email.Text = "";
        Pump();
        Check(vm.CanSaveNew, "Optional supplier fields accept empty values");
        vm.CancelAddCommand.Execute(null);
        vm.AddCommand.Execute(null);
        Pump();
        Check(System.Windows.Controls.Validation.GetHasError(name), "Reopening supplier form validates new blank draft");
        Capture(form, "supplier-empty.png");
    }

    private static void CatalogForms()
    {
        var brand = new LVTN_HoangHung.Views.Brands.Dialogs.AddBrandForm { IsDuplicate = text => text == "Apple" };
        Show(brand);
        var name = (TextBox)brand.FindName("NewBrandName");
        var save = (Button)brand.FindName("SaveButton");
        Check(System.Windows.Controls.Validation.GetHasError(name) && !save.IsEnabled, "Brand uses shared initial required validation");
        name.Text = "Apple";
        Pump();
        Check(System.Windows.Controls.Validation.GetHasError(name), "Brand duplicate uses model validation");
        name.Text = "New brand";
        Pump();
        Check(!System.Windows.Controls.Validation.GetHasError(name) && save.IsEnabled, "Brand correction clears errors");
        brand.FormDraft.Description = new string('x', 501);
        Pump();
        Check(brand.FormDraft.HasErrors && !save.IsEnabled, "Brand description limit disables save");
        var category = new LVTN_HoangHung.Views.Categories.Dialogs.AddCategoryForm { IsDuplicate = text => text == "Phone" };
        Show(category);
        name = (TextBox)category.FindName("NewCategoryName");
        save = (Button)category.FindName("SaveButton");
        Check(System.Windows.Controls.Validation.GetHasError(name) && !save.IsEnabled, "Category required field uses same template");
        name.Text = "Phone";
        Pump();
        Check(System.Windows.Controls.Validation.GetHasError(name), "Category duplicate is live");
        name.Text = "Accessory";
        Pump();
        Check(!System.Windows.Controls.Validation.GetHasError(name) && save.IsEnabled, "Category correction enables save");
        Capture(category, "category-valid.png");
    }

    private static void CatalogCancellation()
    {
        var categories = new CategoryManagementViewModel();
        categories.Categories.Add(new CategoryItem("DM001", "Phone", "", 0, 0, "Đang sử dụng"));
        categories.Categories.Add(new CategoryItem("DM002", "Accessory", "", 0, 0, "Đang sử dụng"));
        categories.SelectedCategory = categories.Categories[0];
        var oldCategory = categories.EditDraft!;
        categories.CancelCommand.Execute(null);
        oldCategory.Name = "Accessory";
        oldCategory.Validate();
        Check(categories.EditDraft == null && oldCategory.HasErrors, "Category cancel allows pending validation of old draft without null exception");
        categories.SelectedCategory = categories.Categories[1];
        oldCategory.Validate();
        Check(oldCategory.HasErrors, "Old category validator retains its own identity after changing selection");

        var brands = new BrandManagementViewModel();
        brands.Brands.Add(new BrandItem("TH001", "Apple", "", 0, 0, "Đang sử dụng"));
        brands.Brands.Add(new BrandItem("TH002", "Samsung", "", 0, 0, "Đang sử dụng"));
        brands.SelectedBrand = brands.Brands[0];
        var oldBrand = brands.EditDraft!;
        brands.CancelCommand.Execute(null);
        oldBrand.Name = "Samsung";
        oldBrand.Validate();
        Check(brands.EditDraft == null && oldBrand.HasErrors, "Brand cancel also handles pending validation safely");
    }

    private static void ProductForms()
    {
        var vm = new ProductManagementViewModel();
        vm.AddCommand.Execute(null);
        var form = new LVTN_HoangHung.Views.Products.Dialogs.AddProductForm { DataContext = vm };
        Show(form);
        Check(System.Windows.Controls.Validation.GetHasError(Input(form, "NewDraft.Name")), "Product name validates on opening");
        Check(!vm.CanSaveNewProduct, "Product save requires valid required fields");
        var variant = new ProductVariantItem();
        variant.Validate();
        Check(variant.GetErrors(nameof(variant.RamId)).Any() && variant.GetErrors(nameof(variant.CapacityId)).Any()
            && variant.GetErrors(nameof(variant.ColorId)).Any(), "Variant requires RAM, capacity and color");
        variant.PriceInput = "invalid";
        Check(variant.GetErrors(nameof(variant.PriceInput)).Any(), "Variant price validates while typing");
        variant.RamId = variant.CapacityId = variant.ColorId = 1;
        variant.PriceInput = "17990000.50";
        Check(!variant.HasErrors, "Valid variant clears all field errors");
        var image = new ProductImageItem { PathRequired = true };
        image.Validate();
        Check(image.HasErrors, "Required image path validates");
        var manager = new SpecificationManagementViewModel("RAM", new ProductRepository(), () => Task.CompletedTask, _ => { });
        Check(manager.HasErrors, "Specification initial value required");
        manager.Items = new() { new(1, "8 GB") };
        manager.Value = "8";
        Check(manager.HasErrors, "Specification duplicate participates in field errors");
        manager.Value = "16";
        Check(!manager.HasErrors && manager.CanAdd, "Valid specification enables add");
        Capture(form, "product-required.png");
    }

    private static void PurchaseForms()
    {
        var vm = new PurchaseManagementViewModel();
        vm.ManageSuppliersCommand.Execute(null);
        var form = new LVTN_HoangHung.Views.Purchases.Dialogs.SupplierForm { DataContext = vm };
        Show(form);
        Check(System.Windows.Controls.Validation.GetHasError(Input(form, "SupplierDraft.Name")), "Supplier in purchase screen uses shared validation");
        vm.QuantityInput = "0";
        vm.PriceInput = "bad";
        vm.ReceiptDate = DateTime.Today.AddDays(1);
        Check(vm.GetErrors(nameof(vm.QuantityInput)).Any() && vm.GetErrors(nameof(vm.PriceInput)).Any()
            && vm.GetErrors(nameof(vm.ReceiptDate)).Any(), "Purchase quantity, price and date validate live");
        vm.QuantityInput = "2";
        vm.PriceInput = "22.000.000,50";
        vm.ReceiptDate = DateTime.Today;
        Check(!vm.GetErrors(nameof(vm.QuantityInput)).Any() && !vm.GetErrors(nameof(vm.PriceInput)).Any()
            && !vm.GetErrors(nameof(vm.ReceiptDate)).Any(), "Purchase accepts valid quantity, price and date");
        vm.FromDate = DateTime.Today;
        vm.ToDate = DateTime.Today.AddDays(-1);
        Check(vm.GetErrors(nameof(vm.FromDate)).Any() && vm.GetErrors(nameof(vm.ToDate)).Any(), "Both date range fields show cross-field error");
        vm.ToDate = DateTime.Today;
        Check(!vm.GetErrors(nameof(vm.FromDate)).Any() && !vm.GetErrors(nameof(vm.ToDate)).Any(), "Correcting range clears both errors");

        var page = new LVTN_HoangHung.Views.Purchases.PurchaseManagementView();
        typeof(LVTN_HoangHung.Views.Purchases.PurchaseManagementView).GetField("loaded", BindingFlags.Instance | BindingFlags.NonPublic)!
            .SetValue(page, true);
        var pageVm = (PurchaseManagementViewModel)page.DataContext;
        pageVm.NewReceiptCommand.Execute(null);
        Show(page);
        var date = (DatePicker)page.FindName("ReceiptDateField0");
        pageVm.ReceiptDate = DateTime.Today.AddDays(1);
        Pump();
        Check(System.Windows.Controls.Validation.GetHasError(date), "Actual purchase page shows invalid date error");
        Check(!pageVm.CanSaveReceipt && !pageVm.CanConfirmReceipt, "Invalid receipt disables save and confirm");
        Capture(page, "purchase-invalid-date.png");
    }

    private static void Show(FrameworkElement element)
    {
        host.Content = element;
        Pump();
    }

    private static void QuantityAndDates()
    {
        Check(PurchaseFieldValidation.QuantityError("14312") == null && PurchaseFieldValidation.QuantityError(int.MaxValue.ToString()) == null,
            "Five-digit and maximum SQL int quantities remain valid");
        Check(PurchaseFieldValidation.QuantityError("2147483648")!.Contains("2.147.483.647")
            && PurchaseFieldValidation.QuantityError(new string('9', 50))!.Contains("quá lớn"), "Quantity overflow reports explicit maximum instead of truncating input");
        Check(PurchaseFieldValidation.QuantityError("0") != null && PurchaseFieldValidation.QuantityError("-1") != null
            && PurchaseFieldValidation.QuantityError("1.5") != null, "Quantity rejects zero, negative and fractional inputs");
        var product = new ProductItem { Variants = new() { new() { Stock = int.MaxValue }, new() { Stock = int.MaxValue } } };
        Check(product.Stock == 4294967294L, "Product stock total does not overflow SQL int when combining variants");
        var category = new CategoryItem("DM001", "Phone", "", 2, product.Stock, "Đang sử dụng");
        var brand = new BrandItem("TH001", "Brand", "", 2, product.Stock, "Đang sử dụng");
        Check(category.StockCount == product.Stock && brand.StockCount == product.Stock, "Category and brand preserve large stock totals");

        var page = new LVTN_HoangHung.Views.Purchases.PurchaseManagementView();
        typeof(LVTN_HoangHung.Views.Purchases.PurchaseManagementView).GetField("loaded", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(page, true);
        var vm = (PurchaseManagementViewModel)page.DataContext;
        vm.NewReceiptCommand.Execute(null);
        var supplier = new SupplierItem { Id = 1, Name = "Nhà cung cấp kiểm tra" };
        vm.Suppliers.Add(supplier);
        vm.SelectedSupplier = supplier;
        var variant = new PurchaseVariantItem { Id = 1, Name = "iPhone 15 - Demo", Description = "8 GB / 128 GB / Đen", IsActive = true };
        vm.Variants.Add(variant);
        vm.SelectedVariant = variant;
        vm.AddVariantCommand.Execute(null);
        vm.QuantityInput = "14312";
        vm.UpdateLineCommand.Execute(null);
        Show(page);
        var quantity = Children(page).OfType<TextBlock>().First(x => x.Text == "14312");
        var formatted = new FormattedText(quantity.Text, System.Globalization.CultureInfo.InvariantCulture, FlowDirection.LeftToRight,
            new Typeface(quantity.FontFamily, quantity.FontStyle, quantity.FontWeight, quantity.FontStretch), quantity.FontSize, quantity.Foreground,
            VisualTreeHelper.GetDpi(quantity).PixelsPerDip);
        Check(quantity.TextTrimming == TextTrimming.None && quantity.ActualWidth >= formatted.Width, "Quantity 14312 fits entirely in the actual table cell");
        vm.QuantityInput = int.MaxValue.ToString();
        vm.UpdateLineCommand.Execute(null);
        Pump();
        Check(vm.Lines[0].Quantity == int.MaxValue && Children(page).OfType<TextBlock>().Any(x => x.Text == int.MaxValue.ToString() && x.ActualWidth >= 65),
            "Maximum 10-digit quantity displays without clipping");
        vm.QuantityInput = "2147483648";
        vm.UpdateLineCommand.Execute(null);
        Check(vm.GetErrors(nameof(vm.QuantityInput)).Any() && vm.Feedback.Contains("2.147.483.647") && vm.Lines[0].Quantity == int.MaxValue,
            "Overflow stays visible as error and never replaces the valid line");
        Capture(page, "quantity-overflow.png");
        vm.QuantityInput = "14312";
        vm.UpdateLineCommand.Execute(null);

        var receiptDate = (DatePicker)page.FindName("ReceiptDateField0");
        receiptDate.ApplyTemplate();
        var entry = (System.Windows.Controls.Primitives.DatePickerTextBox)receiptDate.Template.FindName("PART_TextBox", receiptDate);
        Check(entry.Text == DateTime.Today.ToString("dd/MM/yyyy"), "Date entry uses Vietnamese dd/MM/yyyy format");
        var popup = (System.Windows.Controls.Primitives.Popup)receiptDate.Template.FindName("PART_Popup", receiptDate);
        Check(popup.Child is Calendar, "Custom date template retains native calendar integration");
        popup.Child.Opacity = 0;
        ((Button)receiptDate.Template.FindName("PART_Button", receiptDate)).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Pump();
        Check(receiptDate.IsDropDownOpen && popup.IsOpen, "Calendar button opens native date popup");
        ((Calendar)popup.Child).SelectedDate = DateTime.Today.AddDays(-1);
        Pump();
        Check(vm.ReceiptDate == DateTime.Today.AddDays(-1), "Selecting calendar day updates receipt date binding");
        receiptDate.IsDropDownOpen = false;
        popup.Child.Opacity = 1;
        vm.ShowHistoryCommand.Execute(null);
        vm.DiscardCommand.ExecuteAsync(null).GetAwaiter().GetResult();
        Pump();
        var from = (DatePicker)page.FindName("ReceiptDateField1");
        from.ApplyTemplate();
        var fromEntry = (System.Windows.Controls.Primitives.DatePickerTextBox)from.Template.FindName("PART_TextBox", from);
        fromEntry.ApplyTemplate();
        var hint = (TextBlock)fromEntry.Template.FindName("DateHint", fromEntry);
        Children(page).OfType<Button>().First(x => ReferenceEquals(x.Command, vm.NewReceiptCommand)).Focus();
        Pump();
        Check(hint.Text == "dd/MM/yyyy" && hint.Visibility == Visibility.Visible, "Empty date shows dd/MM/yyyy instead of Select a date");
        from.Text = "31/02/2026";
        Pump();
        Check(System.Windows.Controls.Validation.GetHasError(from), "Invalid calendar date produces visible field error");
        from.SelectedDate = DateTime.Today;
        Pump();
        Check(!System.Windows.Controls.Validation.GetHasError(from), "Valid date clears parsing error");
        Capture(page, "date-filters-redesigned.png");
        from.Text = "";
        Pump();
        Check(vm.FromDate == null && !System.Windows.Controls.Validation.GetHasError(from), "Clearing optional date removes filter without error");
    }

    private static void PlaceholderFocus()
    {
        var panel = new StackPanel { Margin = new Thickness(40), Width = 500 };
        panel.Resources.MergedDictionaries.Add(new ResourceDictionary
        {
            Source = new Uri("/LVTN_HoangHung;component/Resources/Styles/ValidationControls.xaml", UriKind.Relative)
        });
        var normal = new TextBox { Style = (Style)panel.FindResource("FieldBox"), Tag = "Nhập tên" };
        var multiline = new TextBox { Style = normal.Style, Tag = "Nhập ghi chú", AcceptsReturn = true, MinHeight = 64 };
        var search = new TextBox { Style = (Style)panel.FindResource("SearchField"), Tag = "Tìm kiếm" };
        var date = new DatePicker { Style = (Style)panel.FindResource("ValidationDatePicker") };
        var combo = new ComboBox { Style = (Style)panel.FindResource("DesignComboBox"), Tag = "Chọn giá trị", ItemsSource = new[] { "A", "B" } };
        var sink = new Button { Content = "Rời ô", Margin = new Thickness(0, 20, 0, 0) };
        foreach (var element in new FrameworkElement[] { normal, multiline, search, date, combo, sink }) panel.Children.Add(element);
        Show(panel);
        foreach (var (field, part) in new[] { (normal, "Hint"), (multiline, "Hint"), (search, "SearchPlaceholder") })
        {
            sink.Focus(); Pump();
            var hint = (TextBlock)field.Template.FindName(part, field);
            Check(hint.Visibility == Visibility.Visible, part + " visible on empty unfocused input");
            field.Focus(); Pump();
            Check(hint.Visibility == Visibility.Collapsed, part + " hides immediately on focus");
            sink.Focus(); Pump();
            Check(hint.Visibility == Visibility.Visible, part + " returns after leaving empty input");
            field.Text = "Đã nhập"; Pump();
            Check(hint.Visibility == Visibility.Collapsed, part + " remains hidden when text is present");
        }
        sink.Focus(); Pump();
        var dateEntry = (System.Windows.Controls.Primitives.DatePickerTextBox)date.Template.FindName("PART_TextBox", date);
        var dateHint = (TextBlock)dateEntry.Template.FindName("DateHint", dateEntry);
        Check(dateHint.Visibility == Visibility.Visible, "Empty date hint visible before focus");
        dateEntry.Focus(); Pump();
        Check(dateHint.Visibility == Visibility.Collapsed, "Date format hint hides on focus");
        sink.Focus(); Pump();
        Check(dateHint.Visibility == Visibility.Visible, "Date format hint returns on empty blur");
        var comboHint = (TextBlock)combo.Template.FindName("ComboHint", combo);
        combo.Focus(); Pump();
        Check(comboHint.Visibility == Visibility.Collapsed, "Combo hint hides when receiving focus");
        sink.Focus(); Pump();
        Check(comboHint.Visibility == Visibility.Visible, "Combo hint returns when empty and unfocused");
    }

    private static void ConfirmationEmphasis()
    {
        var block = new TextBlock();
        LVTN_HoangHung.Views.Common.Behaviors.ConfirmationText.SetMessage(block, "Bạn có muốn thay đổi từ Đã thanh toán sang Chưa thanh toán?");
        LVTN_HoangHung.Views.Common.Behaviors.ConfirmationText.SetEmphasis(block, "Chưa thanh toán");
        var runs = block.Inlines.OfType<System.Windows.Documents.Run>().ToList();
        Check(runs.Count == 3 && runs[1].Text == "Chưa thanh toán"
            && ((SolidColorBrush)runs[1].Foreground).Color == ((SolidColorBrush)Application.Current.FindResource("DangerBrush")).Color,
            "Only payment target is red, sentence prefix remains unchanged");
        Check(string.Concat(runs.Select(x => x.Text)) == "Bạn có muốn thay đổi từ Đã thanh toán sang Chưa thanh toán?", "Emphasis preserves the entire message");
        LVTN_HoangHung.Views.Common.Behaviors.ConfirmationText.SetEmphasis(block, "");
        LVTN_HoangHung.Views.Common.Behaviors.ConfirmationText.SetAction(block, "Lưu thay đổi");
        LVTN_HoangHung.Views.Common.Behaviors.ConfirmationText.SetIsConfirmation(block, true);
        LVTN_HoangHung.Views.Common.Behaviors.ConfirmationText.SetMessage(block, "Chuyển nhà cung cấp từ Đang sử dụng sang Ngừng sử dụng?");
        Check(block.Inlines.OfType<System.Windows.Documents.Run>().ElementAt(1).Text == "Ngừng sử dụng", "Generic status confirmation highlights destination");
        LVTN_HoangHung.Views.Common.Behaviors.ConfirmationText.SetAction(block, "Xóa");
        LVTN_HoangHung.Views.Common.Behaviors.ConfirmationText.SetMessage(block, "Xóa NCC001? Không xóa kèm dữ liệu khác.");
        Check(block.Inlines.OfType<System.Windows.Documents.Run>().ElementAt(1).Text == "Xóa", "Delete confirmation emphasizes the requested action");
        LVTN_HoangHung.Views.Common.Behaviors.ConfirmationText.SetIsConfirmation(block, false);
        Check(block.Inlines.Count == 1, "Informational message has no confirmation highlighting");

        var vm = new PurchaseManagementViewModel();
        vm.NewReceiptCommand.Execute(null);
        vm.Suppliers.Add(new SupplierItem { Id = 1, Name = "NCC" });
        typeof(PurchaseManagementViewModel).GetMethod("Apply", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(vm,
            new object[] { new PurchaseReceiptItem { Id = 1, SupplierId = 1, Date = DateTime.Today, Status = "DA_XAC_NHAN", Paid = true } });
        vm.ShowPaymentCommand.Execute(null);
        var dialog = new LVTN_HoangHung.Views.Purchases.Dialogs.PaymentStatusDialog { DataContext = vm };
        Show(dialog);
        var message = Children(dialog).OfType<TextBlock>().First(x => x.Inlines.OfType<System.Windows.Documents.Run>().Any(r => r.Text == "Chưa thanh toán"));
        Check(message.Inlines.OfType<System.Windows.Documents.Run>().ElementAt(1).Text == "Chưa thanh toán", "Actual payment dialog binds red target state");
        var feedback = new LVTN_HoangHung.Views.Brands.Dialogs.FeedbackDialog();
        Show(feedback);
        feedback.Show("Xác nhận ngừng sử dụng", "Chuyển Apple sang Ngừng sử dụng?", "", "Ngừng sử dụng", () => { });
        Pump();
        var generic = (TextBlock)feedback.FindName("FeedbackMessage");
        Check(generic.Inlines.OfType<System.Windows.Documents.Run>().ElementAt(1).Text == "Ngừng sử dụng", "Existing feedback dialogs render destination emphasis");
    }
    private static void Pump() => host.Dispatcher.Invoke(() => host.UpdateLayout(), DispatcherPriority.ContextIdle);
    private static TextBox Input(DependencyObject root, string path) => Children(root).OfType<TextBox>().First(x =>
        BindingOperations.GetBinding(x, TextBox.TextProperty)?.Path.Path == path);
    private static IEnumerable<DependencyObject> Children(DependencyObject parent)
    {
        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(parent); i++)
        {
            var child = VisualTreeHelper.GetChild(parent, i);
            yield return child;
            foreach (var descendant in Children(child)) yield return descendant;
        }
    }
    private static void Capture(FrameworkElement element, string name)
    {
        Pump();
        var bitmap = new RenderTargetBitmap((int)element.ActualWidth, (int)element.ActualHeight, 96, 96, PixelFormats.Pbgra32);
        bitmap.Render(element);
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(bitmap));
        var directory = Path.Combine(AppContext.BaseDirectory, "artifacts");
        Directory.CreateDirectory(directory);
        using var stream = File.Create(Path.Combine(directory, name));
        encoder.Save(stream);
    }
    private static void Check(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
        Console.WriteLine("PASS: " + message);
        checks++;
    }
}
