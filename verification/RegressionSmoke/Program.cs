using System.Reflection;
using System.Windows;
using System.Windows.Threading;
using LVTN_HoangHung.Data;
using LVTN_HoangHung.Data.Repositories;
using LVTN_HoangHung.Items;
using LVTN_HoangHung.Models;
using LVTN_HoangHung.Validation;
using LVTN_HoangHung.ViewModels;
using LVTN_HoangHung.Views.Purchases;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

internal static class Program
{
    private static int checks;
    private static Window host = null!;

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
            host = new Window { Width = 1200, Height = 900, Left = -10000, ShowInTaskbar = false };
            host.Show();
            VariantHistoryRules();
            ConcurrencyRules();
            ProductVisibility();
            PurchaseLineDrafts();
            CommittedWrites();
            host.Close();
            app.Shutdown();
            Console.WriteLine($"PASS: {checks} regression checks; no database connections or writes.");
            return 0;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine(ex);
            host?.Close();
            return 1;
        }
    }

    private static void Check(bool condition, string label)
    {
        if (!condition) throw new Exception(label);
        checks++;
        Console.WriteLine("PASS: " + label);
    }

    private static void Reject(Action action, string label)
    {
        try { action(); }
        catch (InvalidOperationException) { Check(true, label); return; }
        throw new Exception(label);
    }

    private static BIEN_THE_SAN_PHAM Variant() => new()
    {
        ma_bien_the = 1, ma_sp = 1, ma_ram = 1, ma_dung_luong = 1, ma_mau = 1,
        gia_ban = 100, so_luong_ton = 5, trang_thai = "DANG_KINH_DOANH"
    };

    private static void VariantHistoryRules()
    {
        Action<BIEN_THE_SAN_PHAM>[] changes = [v => v.ma_ram = 2, v => v.ma_dung_luong = 2, v => v.ma_mau = 2];
        foreach (var change in changes)
        {
            var current = Variant();
            var draft = Variant();
            change(draft);
            Reject(() => ProductEditValidation.EnsureConfigurationEditable(current, draft, false), "Stock protects variant configuration");
            current.so_luong_ton = 0;
            Reject(() => ProductEditValidation.EnsureConfigurationEditable(current, draft, true), "Past transactions protect configuration after stock reaches zero");
            ProductEditValidation.EnsureConfigurationEditable(current, draft, false);
            Check(true, "Unused zero-stock variant can change configuration");
        }
        var priceDraft = Variant();
        priceDraft.gia_ban = 200;
        priceDraft.trang_thai = "NGUNG_KINH_DOANH";
        ProductEditValidation.EnsureConfigurationEditable(Variant(), priceDraft, true);
        Check(true, "Price and status remain editable on used variant");
        Reject(() => ProductEditValidation.EnsureSpecificationEditable("RAM", "8 GB", "16 GB", true), "Used RAM cannot be repurposed");
        Reject(() => ProductEditValidation.EnsureSpecificationEditable("Dung lượng", "128 GB", "256 GB", true), "Used capacity cannot be repurposed");
        Reject(() => ProductEditValidation.EnsureSpecificationEditable("Màu sắc", "Đen", "Xanh", true), "Used color cannot be repurposed");
        ProductEditValidation.EnsureSpecificationEditable("RAM", "008GB", "8 GB", true);
        ProductEditValidation.EnsureSpecificationEditable("Màu sắc", "Đen", "Xanh", false);
        Check(true, "Equivalent normalization and unused specification edits remain allowed");
    }

    private static void ConcurrencyRules()
    {
        using var db = DbConnection.CreateContext();
        foreach (var type in new[] { typeof(THUONG_HIEU), typeof(DANH_MUC), typeof(SAN_PHAM), typeof(BIEN_THE_SAN_PHAM),
                     typeof(ANH_SAN_PHAM), typeof(NHA_CUNG_CAP), typeof(RAM), typeof(DUNG_LUONG), typeof(MAU_SAC) })
            Check(db.Model.FindEntityType(type)!.GetProperties().Any(x => x.IsConcurrencyToken), type.Name + " uses SQL concurrency predicates");
        Check(!db.Model.FindEntityType(typeof(BIEN_THE_SAN_PHAM))!.FindProperty("so_luong_ton")!.IsConcurrencyToken,
            "Stock changes do not block independent price/status edits");
        var variant = Variant();
        var original = CatalogConcurrency.Capture(variant);
        variant.so_luong_ton += 10;
        CatalogConcurrency.EnsureUnchanged(variant, original);
        variant.gia_ban = 100.00m;
        CatalogConcurrency.EnsureUnchanged(variant, original);
        Check(true, "Snapshot ignores stock and SQL decimal scale");
        variant.gia_ban = 101;
        Reject(() => CatalogConcurrency.EnsureUnchanged(variant, original), "Stale variant price is rejected");
        var supplier = new NHA_CUNG_CAP { ma_ncc = 1, ten_ncc = "Demo", trang_thai = "DANG_SU_DUNG" };
        original = CatalogConcurrency.Capture(supplier);
        supplier.trang_thai = "NGUNG_SU_DUNG";
        Reject(() => CatalogConcurrency.EnsureUnchanged(supplier, original), "Old supplier edit cannot reactivate a supplier stopped elsewhere");
        Reject(() => CatalogConcurrency.EnsureUnchanged(supplier, null), "Existing edits require an original snapshot");
        Check(new SupplierItem { Id = 1, OriginalState = original }.Copy().OriginalState == original, "Supplier copy preserves original snapshot");
        var brand = new BrandItem("TH001", "Apple", "", 0, 0, "Đang sử dụng") { OriginalState = "brand-original" };
        var brandVm = new BrandManagementViewModel { SelectedBrand = brand };
        var category = new CategoryItem("DM001", "Phone", "", 0, 0, "Đang sử dụng") { OriginalState = "category-original" };
        var categoryVm = new CategoryManagementViewModel { SelectedCategory = category };
        Check(brandVm.EditDraft!.OriginalState == brand.OriginalState && categoryVm.EditDraft!.OriginalState == category.OriginalState,
            "Brand and category drafts preserve original snapshots");
        Check(db.Model.FindEntityType(typeof(NHA_CUNG_CAP))!.GetIndexes().Any(x => x.IsUnique && x.Properties.Single().Name == "ten_ncc"),
            "Supplier name is unique in EF schema");
        var options = new DbContextOptionsBuilder<AppDbContext>().UseSqlServer("Server=unreachable;Database=test;Integrated Security=true;TrustServerCertificate=true")
            .AddInterceptors(new ConcurrentWrite()).Options;
        using var intercepted = new AppDbContext(options);
        Reject(() => intercepted.SaveChangesAsync().GetAwaiter().GetResult(), "Concurrent write failure becomes a clear reload message before any database connection");
    }

    private static void ProductVisibility()
    {
        using var db = DbConnection.CreateContext();
        Check(!ProductRepository.ProductsQuery(db).ToQueryString().Contains("DANG_SU_DUNG"), "Actual product SQL keeps products from inactive parents");
        var vm = new ProductManagementViewModel(new FakeProducts());
        vm.LoadAsync().GetAwaiter().GetResult();
        vm.SelectedProduct = vm.VisibleProducts.Single();
        Check(vm.VisibleProducts.Count == 1 && vm.SelectedProduct.Stock == 5, "Existing product and stock remain visible");
        Check(vm.BrandFilterOptions.Any(x => x.Name == "Old brand") && vm.CategoryFilterOptions.Any(x => x.Name == "Old category"), "Search filters include inactive parents");
        Check(!vm.NewBrands.Any() && !vm.NewCategories.Any(), "Inactive parents are excluded from new-product choices");
        Check(vm.EditBrands.Count == 1 && vm.EditCategories.Count == 1, "Existing product retains inactive parent selections");
        Check(vm.EditDraft!.OriginalState == "product-original" && vm.VariantDraft.OriginalState == "variant-original", "Product and variant drafts preserve snapshots");
        vm.SelectedImage = new ProductImageItem { Id = 4, OriginalState = "image-original", Path = "C:\\old.png" };
        vm.SetChosenImage("C:\\new.png", false);
        Check(vm.ImageDraft.OriginalState == "image-original", "Choosing replacement image preserves original snapshot");
    }

    private static void Apply(PurchaseManagementViewModel vm, PurchaseReceiptItem receipt) =>
        typeof(PurchaseManagementViewModel).GetMethod("Apply", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(vm, new object[] { receipt });

    private static void PurchaseLineDrafts()
    {
        var page = new PurchaseManagementView();
        typeof(PurchaseManagementView).GetField("loaded", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(page, true);
        var vm = (PurchaseManagementViewModel)page.DataContext;
        vm.Suppliers.Add(new SupplierItem { Id = 1, Name = "Demo" });
        var receipt = new PurchaseReceiptItem { Id = 1, SupplierId = 1, Date = DateTime.Today, Lines = new()
        {
            new() { VariantId = 1, Name = "A", Quantity = 1, Price = 10 },
            new() { VariantId = 2, Name = "B", Quantity = 1, Price = 20 }
        } };
        Apply(vm, receipt);
        vm.IsEditorOpen = true;
        host.Content = page;
        Pump();
        vm.SelectedLine = vm.Lines[0];
        vm.QuantityInput = "12";
        vm.PriceInput = "100";
        vm.SelectedLine = vm.Lines[1];
        Pump();
        Check(vm.HasChanges, "Switching purchase rows retains dirty state");
        vm.SelectedLine = vm.Lines[0];
        Check(vm.QuantityInput == "12" && vm.PriceInput == "100", "Switching back restores pending quantity and price");
        vm.SelectedLine = vm.Lines[1];
        vm.QuantityInput = "3";
        vm.SelectedLine = null;
        vm.LineSearch = "B";
        Check(vm.HasChanges, "Filtering or clearing selection cannot discard pending inputs");
        vm.ShowConfirmCommand.Execute(null);
        Check(vm.IsConfirm && vm.Lines[0].Quantity == 12 && vm.Lines[0].Price == 100 && vm.Lines[1].Quantity == 3,
            "Confirmation applies all pending rows, including hidden rows");
        Check(receipt.Lines[0].Quantity == 1, "Local line edits do not mutate the saved receipt");
        vm.CloseDialogCommand.Execute(null);
        Apply(vm, receipt);
        vm.SelectedLine = vm.Lines[0];
        vm.QuantityInput = "2147483648";
        vm.SelectedLine = vm.Lines[1];
        Pump();
        Check(!vm.CanSaveReceipt && vm.HasChanges, "Invalid pending row keeps save disabled after selecting a valid row");
        vm.ShowConfirmCommand.Execute(null);
        Check(!vm.HasDialog && vm.SelectedLine!.VariantId == 1 && vm.QuantityInput == "2147483648", "Invalid hidden row is restored for correction");
        Check(vm.Lines[0].Quantity == 1 && vm.Lines[1].Quantity == 1, "Invalid batch applies no partial edits");
        vm.QuantityInput = "2";
        vm.SelectedLine = vm.Lines[1];
        Check(vm.CanSaveReceipt, "Correcting pending invalid input enables save");
        vm.SelectedLine = vm.Lines[0];
        vm.PriceInput = "invalid";
        vm.SelectedLine = vm.Lines[1];
        vm.RemoveLineCommand.Execute(vm.Lines[0]);
        Check(vm.CanSaveReceipt && vm.Lines.Count == 1, "Removing invalid row removes its pending errors");
        Apply(vm, receipt);
        Check(!vm.HasChanges, "Opening saved state clears previous pending inputs");
        vm.SelectedLine = vm.Lines[0];
        vm.QuantityInput = "invalid";
        vm.ClearReceiptCommand.Execute(null);
        Check(vm.Lines.Count == 0 && !vm.HasChanges && vm.QuantityInput == "1", "Quick cancel clears pending input drafts");
    }

    private static ProductManagementViewModel LoadedProduct(FakeProducts repository)
    {
        var vm = new ProductManagementViewModel(repository);
        vm.LoadAsync().GetAwaiter().GetResult();
        vm.SelectedProduct = vm.VisibleProducts.Single();
        return vm;
    }

    private static void CommittedWrites()
    {
        var repository = new FakeProducts { FailAfterWrite = true };
        var vm = new ProductManagementViewModel(repository);
        vm.AddCommand.Execute(null);
        vm.NewDraft.Name = "New product";
        vm.NewDraft.BrandId = 1;
        vm.NewDraft.CategoryId = 1;
        vm.SaveNewCommand.ExecuteAsync(null).GetAwaiter().GetResult();
        Check(repository.ProductWrites == 1 && vm.NewDraft.Id == 42 && !vm.IsAddOpen, "Committed create retains ID and closes form when reload fails");
        Check(vm.NewError == "" && vm.Feedback.Contains("Đã lưu") && vm.Feedback.Contains("chưa tải lại"), "Committed create reports success plus refresh failure");
        vm.SaveNewCommand.ExecuteAsync(null).GetAwaiter().GetResult();
        Check(repository.ProductWrites == 1, "Repeating old create command cannot insert a duplicate");

        repository = new FakeProducts();
        vm = LoadedProduct(repository);
        vm.EditDraft!.Name = "Edited product";
        repository.FailAfterWrite = true;
        vm.SaveCommand.ExecuteAsync(null).GetAwaiter().GetResult();
        Check(vm.DetailError == "" && vm.Feedback.Contains("chưa tải lại"), "Committed edit is not reported as failed write");
        repository.FailWrite = true;
        vm.SaveCommand.ExecuteAsync(null).GetAwaiter().GetResult();
        Check(vm.DetailError == CatalogConcurrency.ConflictMessage, "Actual write conflict remains a clear error");
        repository.FailWrite = false;
        vm.SaveCommand.ExecuteAsync(null).GetAwaiter().GetResult();
        Check(vm.DetailError == "" && vm.Feedback.Contains("chưa tải lại"), "Successful retry clears previous write errors even if reload fails");

        repository = new FakeProducts();
        vm = LoadedProduct(repository);
        vm.AddVariantCommand.Execute(null);
        vm.VariantDraft.RamId = vm.VariantDraft.CapacityId = vm.VariantDraft.ColorId = 2;
        vm.VariantPrice = "200";
        repository.FailAfterWrite = true;
        vm.SaveVariantCommand.ExecuteAsync(null).GetAwaiter().GetResult();
        Check(repository.VariantCreates == 1 && vm.VariantDraft.Id == 77 && vm.VariantError == "", "Committed variant retains ID when refreshing fails");
        vm.SaveVariantCommand.ExecuteAsync(null).GetAwaiter().GetResult();
        Check(repository.VariantCreates == 1, "Repeated variant save cannot insert again");

        repository = new FakeProducts();
        vm = LoadedProduct(repository);
        vm.NewImageCommand.Execute(null);
        vm.SetChosenImage("C:\\photo.png", false);
        repository.FailAfterWrite = true;
        vm.AddImageCommand.ExecuteAsync(null).GetAwaiter().GetResult();
        vm.AddImageCommand.ExecuteAsync(null).GetAwaiter().GetResult();
        Check(repository.ImageWrites == 1 && !vm.IsImageEditorOpen, "Committed image clears create input even if refreshing fails");
        var specifications = new SpecificationManagementViewModel("RAM", repository,
            () => throw new System.IO.IOException("Simulated refresh failure"), _ => { });
        specifications.Value = "32";
        specifications.AddCommand.ExecuteAsync(null).GetAwaiter().GetResult();
        Check(specifications.Value == "" && specifications.Error.Contains("Đã lưu CSDL"), "Committed specification distinguishes refresh failure");
    }

    private static void Pump() => Dispatcher.CurrentDispatcher.Invoke(() => { }, DispatcherPriority.ApplicationIdle);

    private sealed class ConcurrentWrite : SaveChangesInterceptor
    {
        public override ValueTask<InterceptionResult<int>> SavingChangesAsync(DbContextEventData eventData,
            InterceptionResult<int> result, CancellationToken cancellationToken = default) => throw new DbUpdateConcurrencyException();
    }

    private sealed class FakeProducts : ProductRepository
    {
        public bool FailAfterWrite;
        public bool FailWrite;
        private bool readFails;
        public int ProductWrites;
        public int VariantCreates;
        public int ImageWrites;
        public override Task<List<ProductItem>> LoadAsync()
        {
            if (readFails) throw new System.IO.IOException("Simulated read failure after commit");
            return Task.FromResult(new List<ProductItem> { new()
            {
                Id = 1, Name = "Existing", BrandId = 1, CategoryId = 1, BrandName = "Old brand", CategoryName = "Old category", OriginalState = "product-original",
                Variants = new() { new() { Id = 1, ProductId = 1, RamId = 1, CapacityId = 1, ColorId = 1, Stock = 5, Price = 100, OriginalState = "variant-original" } }
            } });
        }
        public override Task<(List<THUONG_HIEU> Brands, List<DANH_MUC> Categories)> GetLookupsAsync() => Task.FromResult((
            new List<THUONG_HIEU> { new() { ma_thuong_hieu = 1, ten_thuong_hieu = "Old brand", trang_thai = "NGUNG_SU_DUNG" } },
            new List<DANH_MUC> { new() { ma_danh_muc = 1, ten_danh_muc = "Old category", trang_thai = "NGUNG_SU_DUNG" } }));
        public override Task<(List<RAM> Rams, List<DUNG_LUONG> Capacities, List<MAU_SAC> Colors)> GetSpecificationsAsync() =>
            Task.FromResult((new List<RAM>(), new List<DUNG_LUONG>(), new List<MAU_SAC>()));
        public override Task<int> SaveAsync(ProductItem draft, bool create, ProductVariantItem? initialVariant = null, ProductImageItem? initialImage = null)
        {
            if (FailWrite) throw new InvalidOperationException(CatalogConcurrency.ConflictMessage);
            ProductWrites++;
            draft.Id = create ? 42 : draft.Id;
            draft.OriginalState = "committed-product";
            readFails = FailAfterWrite;
            return Task.FromResult(draft.Id);
        }
        public override Task<int> SaveVariantAsync(ProductVariantItem draft)
        {
            if (draft.Id == 0) VariantCreates++;
            draft.Id = 77;
            draft.OriginalState = "committed-variant";
            readFails = FailAfterWrite;
            return Task.FromResult(draft.Id);
        }
        public override Task<int> SaveImageAsync(ProductImageItem draft)
        {
            ImageWrites++;
            draft.Id = 88;
            readFails = FailAfterWrite;
            return Task.FromResult(draft.Id);
        }
        public override Task SaveSpecificationAsync(string kind, int id, string value, bool delete = false, string? originalState = null) => Task.CompletedTask;
    }
}
