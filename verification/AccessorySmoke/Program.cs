using System.Reflection;
using LVTN_HoangHung.Data;
using LVTN_HoangHung.Data.Repositories;
using LVTN_HoangHung.Items;
using LVTN_HoangHung.Models;
using LVTN_HoangHung.Validation;
using LVTN_HoangHung.ViewModels;
using Microsoft.EntityFrameworkCore;

static class Program
{
    static int checks;
    static void Check(bool ok, string label)
    {
        if (!ok) throw new Exception(label);
        checks++;
        Console.WriteLine("PASS: " + label);
    }

    static async Task Main()
    {
        var repository = new FakeRepository();
        var vm = new ProductManagementViewModel(repository);
        await vm.LoadAsync();
        vm.AddCommand.Execute(null);
        vm.NewDraft.Name = "Cáp sạc";
        vm.NewDraft.BrandId = 1;
        vm.NewDraft.CategoryId = 1;
        Check(vm.IsNewAccessory && vm.InitialVariant.IsSimple && vm.NeedsInitialStockItem, "Accessory selects a default stock item");
        Check(!vm.CanSaveNewProduct, "Default stock item still requires a price");
        vm.InitialPrice = "125000";
        Check(vm.CanSaveNewProduct && !vm.InitialVariant.HasErrors, "No RAM, capacity or color required");
        await vm.SaveNewCommand.ExecuteAsync(null);
        Check(repository.SavedVariant is { IsSimple: true, Price: 125000 }, "Saving passes the priced default item atomically");
        vm.AddCommand.Execute(null);
        Check(!vm.IsNewAccessory && !vm.NeedsInitialStockItem, "Opening a new form resets accessory state");
        vm.NewDraft.CategoryId = 1;
        vm.NewDraft.CategoryId = 2;
        Check(!vm.InitialVariant.IsSimple && !vm.IsNewAccessory, "Switching to phones clears simple mode");
        vm.HasInitialVariant = true;
        Check(vm.NeedsInitialStockItem && vm.InitialVariant.HasErrors, "Phone variants require all configuration fields");
        vm.InitialVariant.RamId = 1;
        vm.InitialVariant.CapacityId = 1;
        vm.InitialVariant.ColorId = 1;
        Check(ProductManagementValidation.Variant(vm.InitialVariant, "100000") == null, "Configured variants still validate");
        Check(ProductConfiguration.IsAccessory("PHỤ KIỆN") && ProductConfiguration.IsAccessory("Phu kien dien thoai") && !ProductConfiguration.IsAccessory("Điện thoại"), "Category matching supports accents and casing");
        Check(ProductConfiguration.Label(new BIEN_THE_SAN_PHAM()) == "Không có biến thể", "Absent navigation properties have a readable label");
        var defaultItem = new ProductVariantItem { IsSimple = true, Price = 50000 };
        vm.SelectedProduct = new ProductItem { Id = 5, CategoryName = "Phụ kiện", Variants = new() { defaultItem } };
        Check(!vm.CanAddVariant && vm.VariantDraft.IsSimple, "Default item cannot coexist with extra variants");

        using var db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlServer("Server=unused;Database=unused;Integrated Security=True;TrustServerCertificate=True").Options);
        var entity = db.Model.FindEntityType(typeof(BIEN_THE_SAN_PHAM))!;
        Check(new[] { "ma_ram", "ma_dung_luong", "ma_mau" }.All(x => entity.FindProperty(x)!.IsNullable), "EF allows missing specifications");
        var stockItems = typeof(AppDbContext).Assembly.GetType("LVTN_HoangHung.Data.AccessoryStockItems")!;
        var missingQuery = (IQueryable<SAN_PHAM>)stockItems.GetMethod("MissingItems", BindingFlags.Static | BindingFlags.NonPublic)!
            .Invoke(null, new object[] { db })!;
        var missingSql = missingQuery.ToQueryString();
        Check(missingSql.Contains("NOT EXISTS") && missingSql.Contains("BIEN_THE_SAN_PHAM"),
            "Repair targets only products without any stock item, never existing variants");
        var createStockItem = stockItems.GetMethod("Create", BindingFlags.Static | BindingFlags.NonPublic)!;
        var repairedItem = (BIEN_THE_SAN_PHAM)createStockItem.Invoke(null, new object[] { 27, "NGUNG_KINH_DOANH" })!;
        Check(repairedItem.ma_sp == 27 && ProductConfiguration.IsSimple(repairedItem) && repairedItem.so_luong_ton == 0 &&
            repairedItem.gia_ban == 0 && repairedItem.trang_thai == "NGUNG_KINH_DOANH",
            "Repair preserves product identity and status without inventing stock or price");
        var sales = new SaleManagementViewModel(new FakeSaleRepository(), new CustomerRepository());
        await sales.LoadAsync();
        Check(sales.Variants.Count == 2, "Sales picker displays simple accessories, including zero-stock items");
        sales.SelectedVariant = sales.Variants.Single(x => x.Stock == 0);
        sales.AddLineCommand.Execute(null);
        Check(sales.Lines.Count == 0 && sales.Error.Length > 0, "A repaired accessory cannot be sold before receiving stock");
        sales.SelectedVariant = sales.Variants.Single(x => x.Stock > 0);
        sales.QuantityText = "2";
        sales.AddLineCommand.Execute(null);
        Check(sales.Lines.Single() is { Quantity: 2, RequiresSerial: false, Total: 250000 },
            "An in-stock accessory can be added to the invoice without configuration or serials");
        var map = typeof(ProductRepository).GetMethod("ToItem", BindingFlags.Static | BindingFlags.NonPublic)!;
        var mapped = (ProductItem)map.Invoke(null, new object[] { new SAN_PHAM
        {
            ten_sp = "Cáp", trang_thai = "DANG_KINH_DOANH",
            thuong_hieuNavigation = new THUONG_HIEU { ten_thuong_hieu = "Test" },
            ma_danh_mucNavigation = new DANH_MUC { ten_danh_muc = "Phụ kiện" },
            BIEN_THE_SAN_PHAMs = new List<BIEN_THE_SAN_PHAM> { new() { gia_ban = 50000, so_luong_ton = 12, trang_thai = "DANG_KINH_DOANH" } }
        } })!;
        Check(mapped.Stock == 12 && mapped.ConfigurationLabel == "Không có biến thể" && mapped.Variants.Single().IsSimple,
            "Product mapping retains default stock and handles null specifications");
        var toEntity = typeof(ProductRepository).GetMethod("ToEntity", BindingFlags.Static | BindingFlags.NonPublic,
            new[] { typeof(ProductVariantItem) })!;
        var saved = (BIEN_THE_SAN_PHAM)toEntity.Invoke(null, new object[] { defaultItem })!;
        Check(ProductConfiguration.IsSimple(saved), "Default item persists null foreign keys, never zero or fake specifications");
        var ensure = typeof(ProductRepository).GetMethod("EnsureConfiguration", BindingFlags.Static | BindingFlags.NonPublic)!;
        try
        {
            ensure.Invoke(null, new object[] { saved, "Điện thoại" });
            throw new Exception("Repository must reject simple phone configuration");
        }
        catch (TargetInvocationException ex) when (ex.InnerException is InvalidOperationException)
        {
            Check(true, "Repository rejects simple mode outside accessories");
        }
        try
        {
            ProductEditValidation.EnsureConfigurationEditable(
                new BIEN_THE_SAN_PHAM { ma_ram = 1, ma_dung_luong = 1, ma_mau = 1, so_luong_ton = 3 }, saved, false);
            throw new Exception("Configuration change must preserve stock history");
        }
        catch (InvalidOperationException)
        {
            Check(true, "Existing stock prevents changing configured goods to simple mode");
        }
        Console.WriteLine($"PASS: {checks} accessory checks; no database writes.");
    }

    sealed class FakeSaleRepository : ISaleRepository
    {
        public Task<List<SaleVariantItem>> LoadVariantsAsync() => Task.FromResult(new List<SaleVariantItem>
        {
            new() { Id = 31, ProductId = 21, Name = "Cáp sạc", Description = "Không có biến thể", Category = "Phụ kiện", Stock = 5, Price = 125000 },
            new() { Id = 32, ProductId = 22, Name = "Ốp lưng", Description = "Không có biến thể", Category = "Phụ kiện", Stock = 0, Price = 0 }
        });
        public Task<List<SaleCustomerOption>> LoadCustomersAsync() => Task.FromResult(new List<SaleCustomerOption>());
        public Task<List<SaleInvoiceItem>> LoadHistoryAsync() => Task.FromResult(new List<SaleInvoiceItem>());
        public Task<SaleInvoiceItem> LoadAsync(int id) => throw new NotSupportedException();
        public Task CheckSerialAsync(string serial, int variantId, int invoiceId) => throw new NotSupportedException();
        public Task<SaleInvoiceItem> SaveAsync(SaleInvoiceItem draft, string? expected, string action) => throw new NotSupportedException();
    }

    sealed class FakeRepository : ProductRepository
    {
        public ProductVariantItem? SavedVariant;
        public override Task<List<ProductItem>> LoadAsync() => Task.FromResult(new List<ProductItem>());
        public override Task<(List<THUONG_HIEU> Brands, List<DANH_MUC> Categories)> GetLookupsAsync() => Task.FromResult((
            new List<THUONG_HIEU> { new() { ma_thuong_hieu = 1, ten_thuong_hieu = "Test", trang_thai = "DANG_SU_DUNG" } },
            new List<DANH_MUC> {
                new() { ma_danh_muc = 1, ten_danh_muc = "Phụ kiện", trang_thai = "DANG_SU_DUNG" },
                new() { ma_danh_muc = 2, ten_danh_muc = "Điện thoại", trang_thai = "DANG_SU_DUNG" } }));
        public override Task<(List<RAM> Rams, List<DUNG_LUONG> Capacities, List<MAU_SAC> Colors)> GetSpecificationsAsync() =>
            Task.FromResult((new List<RAM>(), new List<DUNG_LUONG>(), new List<MAU_SAC>()));
        public override Task<int> SaveAsync(ProductItem draft, bool create, ProductVariantItem? initialVariant = null, ProductImageItem? initialImage = null)
        {
            SavedVariant = initialVariant;
            return Task.FromResult(10);
        }
    }
}
