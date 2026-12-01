using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using LVTN_HoangHung.Data.Repositories;
using LVTN_HoangHung.Items;
using LVTN_HoangHung.Validation;
using LVTN_HoangHung.ViewModels;
using LVTN_HoangHung.Views.Promotions;

internal static class Program
{
    static int checks;
    static void Check(bool ok, string name) { if (!ok) throw new Exception(name); checks++; Console.WriteLine("PASS " + name); }
    static void Pump() { Application.Current.MainWindow?.UpdateLayout(); var frame = new DispatcherFrame(); Dispatcher.CurrentDispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle, new Action(() => frame.Continue = false)); Dispatcher.PushFrame(frame); }
    static IEnumerable<T> Children<T>(DependencyObject root) where T : DependencyObject
    {
        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(root); i++)
        {
            var child = VisualTreeHelper.GetChild(root, i);
            if (child is T typed) yield return typed;
            foreach (var nested in Children<T>(child)) yield return nested;
        }
    }
    [STAThread] static int Main()
    {
        var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        Window? window = null;
        try
        {
            app.Resources.MergedDictionaries.Add(new ResourceDictionary { Source = new Uri("/LVTN_HoangHung;component/Resources/Styles/Controls.xaml", UriKind.Relative) });
            var errors = new StringWriter();
            PresentationTraceSources.DataBindingSource.Switch.Level = SourceLevels.Error;
            PresentationTraceSources.DataBindingSource.Listeners.Add(new TextWriterTraceListener(errors));
            var repo = new FakePromotions(); var vm = new PromotionManagementViewModel(repo);
            var view = new PromotionManagementView(vm, false);
            window = new Window { Content = view, Width = 1440, Height = 1000, Left = -10000, ShowInTaskbar = false };
            window.Show(); vm.LoadAsync().GetAwaiter().GetResult(); Pump();
            Check(vm.Promotions.Count == 5 && !vm.HasDetails, "Initial list has no automatic details");
            ((DataGrid)view.FindName("PromotionList")).SelectedItem = vm.Promotions[0]; Pump();

            Check(vm.HasDetails && vm.Draft?.Id == 1 && ((ColumnDefinition)view.FindName("DetailsColumn")).ActualWidth >= 320, "Click selection expands matching details");
            Check(vm.AvailableProducts.All(x => x.Id != 1), "Selecting program immediately excludes products already applied");
            Check(vm.IsFormReadOnly, "Details are initially read only");
            vm.EditCommand.Execute(null); vm.Draft!.Name = "Changed";
            Check(vm.SelectedPromotion!.Name != "Changed" && !vm.CanBrowse, "Edit draft is isolated");
            var editForm = Children<PromotionEditor>(view).Single(x => x.IsVisible);
            var productPicker = (ComboBox)editForm.FindName("PromotionProductPicker");
            productPicker.SelectedItem = vm.AvailableProducts.Single(x => x.Id == 2); Pump();
            Check(vm.SelectedProduct?.Id == 2, "Actual product picker updates view-model selection");
            vm.ProductSearch = "Galaxy"; Pump();
            Check(vm.SelectedProduct?.Id == 2, "Filtering keeps valid product selection");
            var addButton = (Button)editForm.FindName("AddPromotionProductButton");
            addButton.BringIntoView(); Pump();
            Check(addButton.IsEnabled && addButton.CommandParameter is PromotionProduct { Id: 2 }, "Add button carries product from its own picker");
            var addPeer = new System.Windows.Automation.Peers.ButtonAutomationPeer(addButton);
            ((System.Windows.Automation.Provider.IInvokeProvider)addPeer.GetPattern(System.Windows.Automation.Peers.PatternInterface.Invoke)).Invoke(); Pump();
            Check(vm.Draft.Products.Count == 2 && vm.SelectedPromotion!.Products.Count == 1,
                "Invoking actual add button adds product once to isolated draft");
            vm.AddProductCommand.Execute(repo.Catalog.Single(x => x.Id == 2));
            Check(vm.Draft.Products.Count == 2 && vm.ProductSelectionMessage.Contains("đã có"), "Duplicate add provides feedback without adding again");
            vm.RemoveProductCommand.Execute(vm.Draft.Products.Single(x => x.Id == 2));
            vm.ProductSearch = "";
            Check(vm.AvailableProducts.Any(x => x.Id == 2), "Removing applied product restores it to picker");
            vm.Draft.ValueText = "101"; vm.Draft.DiscountType = "PHAN_TRAM"; vm.Draft.Validate();
            Check(vm.Draft.HasErrors && PromotionValidation.Validate(vm.Draft) != null, "Reject percent over 100");
            vm.Draft.ValueText = "10"; vm.Draft.EndDate = vm.Draft.StartDate!.Value.AddDays(-1); vm.Draft.Validate();
            Check(vm.Draft.HasErrors, "Reject reversed date range");
            vm.CancelCommand.Execute(null); Check(vm.Draft!.Name == vm.SelectedPromotion.Name, "Cancel restores draft");
            vm.DeleteCommand.Execute(null); Check(vm.IsDialogOpen && !vm.HasConfirmAction && repo.Deletes == 0, "Linked products block deletion");
            vm.CloseDialogCommand.Execute(null);
            vm.AdjustPeriodCommand.Execute(null); Pump(); Check(vm.IsPeriodOpen && !vm.IsPageEnabled, "Period dialog blocks background");
            vm.Draft!.EndDate = DateTime.Today.AddDays(30); vm.SaveCommand.ExecuteAsync(null).GetAwaiter().GetResult(); Pump();
            Check(repo.Saves == 1 && !vm.IsPeriodOpen && !vm.IsEditing, "Save period and reload");
            vm.SearchText = "khuyen mai 6"; Check(vm.Promotions.Count == 1, "Accent insensitive search");
            vm.SearchText = ""; vm.NextCommand.Execute(null); Check(vm.PageText == "2" && !vm.CanNext, "Pagination boundaries");
            vm.SearchText = "KM006"; vm.SelectedPromotion = vm.Promotions.Single(); vm.DeleteCommand.Execute(null); Check(vm.HasConfirmAction, "Unlinked delete requires confirmation");
            vm.CloseDialogCommand.Execute(null); Check(repo.Deletes == 0, "Cancel delete leaves data");
            vm.DeleteCommand.Execute(null); vm.ConfirmCommand.ExecuteAsync(null).GetAwaiter().GetResult(); Check(repo.Deletes == 1, "Confirmed delete persists");
            vm.AddCommand.Execute(null); Pump(); Check(vm.IsAddOpen && !vm.HasDetails && !vm.IsPageEnabled, "Add modal opens separately");
            vm.Draft!.Name = "New promotion"; vm.Draft.StartDate = DateTime.Today; vm.Draft.EndDate = DateTime.Today;
            vm.Draft.DiscountType = "SO_TIEN"; vm.Draft.ValueText = "500.000";
            Check(vm.Draft.Value == 500000 && PromotionValidation.Validate(vm.Draft) == null, "Vietnamese amount parsing and same-day range");
            var editor = Children<PromotionEditor>(view).Single(x => x.IsVisible);
            ((ComboBox)editor.FindName("PromotionKindBox")).SelectedValue = "DAC_BIET"; Pump();
            Check(vm.Draft.IsSpecial && vm.Draft.DiscountType == "SO_TIEN", "Special category keeps valid SQL discount calculation type");
            Check(editor.FindName("SpecialTypeBox") == null && PromotionValidation.Validate(vm.Draft) == null,
                "Special offer can be saved without separate audience name field");
            Check(PromotionAudienceCodec.Decode(PromotionAudienceCodec.Encode(vm.Draft.Audience, "")).Audience.Length > 0,
                "Unnamed special offer retains special classification in existing notes column");
            vm.Draft.SpecialType = "HSSV"; Pump();
            vm.Draft.Notes = "Kiểm tra thẻ sinh viên; ghi chú được giữ nguyên.";
            Check(PromotionValidation.Validate(vm.Draft) == null && vm.Draft.DiscountText.Contains("Ưu đãi đặc biệt"),
                "Custom student category is validated and displayed with discount");
            var encoded = PromotionAudienceCodec.Encode(vm.Draft.SpecialType, vm.Draft.Notes);
            var decoded = PromotionAudienceCodec.Decode(encoded);
            Check(decoded.Audience == "HSSV" && decoded.Notes == vm.Draft.Notes && encoded.Length <= 500,
                "Special category and notes roundtrip within existing notes column");
            Check(PromotionAudienceCodec.Decode("Ghi chú cũ").Audience == "" && PromotionAudienceCodec.Decode("Ghi chú cũ").Notes == "Ghi chú cũ",
                "Legacy ordinary promotions keep original notes and classification");
            var literal = "@SHOP_AUDIENCE_V1:literal note";
            Check(PromotionAudienceCodec.Decode(PromotionAudienceCodec.Encode("", literal)).Notes == literal,
                "Ordinary notes resembling metadata are safely escaped");
            vm.Draft.SpecialType = "Giáo viên";
            Check(PromotionAudienceCodec.Decode(PromotionAudienceCodec.Encode(vm.Draft.SpecialType, "")).Audience == "Giáo viên",
                "New Unicode audience types are supported without a database lookup table");
            vm.Draft.SpecialType = "HSSV"; vm.Draft.Notes = new string('x', 500);
            Check(PromotionValidation.Validate(vm.Draft) != null, "Stored notes budget includes category metadata");
            vm.Draft.Notes = "Kiểm tra thẻ học sinh hoặc sinh viên còn hiệu lực.";
            var specialCopy = vm.Draft.Copy();
            Check(specialCopy.IsSpecial && specialCopy.SpecialType == "HSSV", "Editing copy preserves special category");
            var allBox = (CheckBox)editor.FindName("ApplyAllProductsBox");
            allBox.IsChecked = true; Pump();
            Check(vm.Draft.ApplyToAllProducts && vm.Draft.Products.Count == 2 && vm.Draft.Products.All(x => x.Active),
                "All-products checkbox selects all active products and excludes stopped products");
            Check(!vm.CanChangeProducts && vm.CanChangeProductScope && !((ComboBox)editor.FindName("PromotionProductPicker")).IsEnabled,
                "All-products mode disables individual picker but permits scope changes");
            var scoped = PromotionAudienceCodec.Decode(PromotionAudienceCodec.Encode("HSSV", "Ghi chú", true));
            Check(scoped.AllProducts && scoped.Audience == "HSSV" && scoped.Notes == "Ghi chú",
                "All-products scope and special category roundtrip through existing notes field");
            var emptyScoped = PromotionAudienceCodec.Decode(PromotionAudienceCodec.Encode("", "", true).Trim());
            Check(emptyScoped.AllProducts && emptyScoped.Notes == "", "All-products scope survives empty notes and legacy whitespace trimming");
            var emptySpecial = PromotionAudienceCodec.Decode(PromotionAudienceCodec.Encode("HSSV", "", true).Trim());
            Check(emptySpecial.AllProducts && emptySpecial.Audience == "HSSV" && emptySpecial.Notes == "",
                "Special all-products scope survives empty notes and trimmed metadata delimiter");
            Check(!PromotionAudienceCodec.Decode("Ghi chú cũ").AllProducts,
                "Legacy programs remain individually scoped");
            var literalAll = "@SHOP_ALL_PRODUCTS_V1:\nliteral note";
            Check(!PromotionAudienceCodec.Decode(PromotionAudienceCodec.Encode("", literalAll)).AllProducts,
                "Literal notes cannot accidentally enable all-products scope");
            allBox.IsChecked = false; Pump();
            Check(vm.CanChangeProducts && vm.Draft.Products.Count == 2, "Switching back to manual scope keeps selection available for adjustment");
            foreach (var product in vm.Draft.Products.ToList()) vm.RemoveProductCommand.Execute(product);
            editor.BringIntoView(); Pump();
            var specialBitmap = new RenderTargetBitmap((int)view.ActualWidth, (int)view.ActualHeight, 96, 96, PixelFormats.Pbgra32);
            specialBitmap.Render(view);
            Directory.CreateDirectory("D:/LuanVan/build-check/promotion-smoke");
            using (var specialFile = File.Create("D:/LuanVan/build-check/promotion-smoke/special-editor.png"))
            {
                var specialEncoder = new PngBitmapEncoder(); specialEncoder.Frames.Add(BitmapFrame.Create(specialBitmap)); specialEncoder.Save(specialFile);
            }
            vm.SelectedProduct = vm.AvailableProducts.First(); vm.AddProductCommand.Execute(null); Check(vm.Draft.Products.Count == 1, "Add selected product");
            vm.RemoveProductCommand.Execute(vm.Draft.Products.First()); Check(vm.Draft.Products.Count == 0, "Remove applied product");
            vm.SaveCommand.ExecuteAsync(null).GetAwaiter().GetResult(); Pump(); Check(repo.Saves == 2 && !vm.IsAddOpen && vm.HasDetails, "Create then show saved information");
            Check(vm.Draft!.IsSpecial && vm.Draft.SpecialType == "HSSV", "Saved special category is restored in promotion editor");
            vm.EditCommand.Execute(null); vm.Draft!.ApplyToAllProducts = true;
            vm.SaveCommand.ExecuteAsync(null).GetAwaiter().GetResult(); Pump();
            Check(vm.SelectedPromotion!.ApplyToAllProducts && vm.Draft!.ApplyToAllProducts && vm.Draft.Products.Count == 2,
                "Saved program restores all-products scope");
            repo.Catalog.Add(new(4, "Tai nghe mới", true));
            vm.LoadAsync().GetAwaiter().GetResult(); Pump();
            Check(vm.Draft!.ApplyToAllProducts && vm.Draft.Products.Any(x => x.Id == 4),
                "All-products scope includes newly added active products after reload");
            vm.SearchText = "hssv";
            Check(vm.Promotions.Count == 1 && vm.Promotions.Single().SpecialType == "HSSV", "Search promotion by custom audience name");
            vm.SearchText = "";
            vm.StatusFilter = "Sắp diễn ra"; Check(vm.Promotions.All(x => x.Status == "Sắp diễn ra"), "Status filter");
            vm.StatusFilter = "Tất cả trạng thái"; vm.SelectedPromotion = vm.Promotions.First(); Pump();
            var bitmap = new RenderTargetBitmap((int)view.ActualWidth, (int)view.ActualHeight, 96, 96, PixelFormats.Pbgra32); bitmap.Render(view);
            Directory.CreateDirectory("D:/LuanVan/build-check/promotion-smoke");
            using (var file = File.Create("D:/LuanVan/build-check/promotion-smoke/selected.png")) { var encoder = new PngBitmapEncoder(); encoder.Frames.Add(BitmapFrame.Create(bitmap)); encoder.Save(file); }
            Pump(); Check(errors.ToString().Length == 0, "No WPF binding errors: " + errors);
            Console.WriteLine($"{checks} checks passed"); return 0;
        }
        catch (Exception ex) { Console.Error.WriteLine(ex); return 1; }
        finally { window?.Close(); app.Shutdown(); }
    }
}
sealed class FakePromotions : IPromotionRepository
{
    public int Saves, Deletes;
    public List<PromotionProduct> Catalog { get; } = new() { new(1, "iPhone 15"), new(2, "Galaxy S24"), new(3, "Sản phẩm ngừng", false) };
    private readonly List<PromotionItem> rows = Enumerable.Range(1, 6).Select(id => new PromotionItem { Id = id, Name = $"Khuyến mãi {id}", StartDate = DateTime.Today, EndDate = DateTime.Today.AddDays(7), DiscountType = "SO_TIEN", ValueText = "500.000" }).ToList();
    public FakePromotions() { rows[0].Products.Add(new(1, "iPhone 15")); }
    public Task<List<PromotionItem>> LoadAsync() => Task.FromResult(rows.Select(x => x.Copy()).ToList());
    public Task<List<PromotionProduct>> LoadProductsAsync() => Task.FromResult(Catalog.ToList());
    public Task<int> SaveAsync(PromotionItem item) { Saves++; if (item.Id == 0) { var created = new PromotionItem { Id = 10, Name = item.Name, StartDate = item.StartDate, EndDate = item.EndDate, DiscountType = item.DiscountType, PromotionKind = item.PromotionKind, SpecialType = item.SpecialType, ApplyToAllProducts = item.ApplyToAllProducts, Notes = item.Notes, Description = item.Description, ValueText = item.ValueText }; foreach (var product in item.Products) created.Products.Add(product); rows.Add(created); return Task.FromResult(10); } rows.RemoveAll(x => x.Id == item.Id); rows.Add(item.Copy()); return Task.FromResult(item.Id); }
    public Task DeleteAsync(PromotionItem item) { Deletes++; rows.RemoveAll(x => x.Id == item.Id); return Task.CompletedTask; }
}
