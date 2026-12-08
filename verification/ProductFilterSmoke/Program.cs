using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using LVTN_HoangHung.Data.Repositories;
using LVTN_HoangHung.Items;
using LVTN_HoangHung.Models;
using LVTN_HoangHung.ViewModels;
using LVTN_HoangHung.Views.Products;

static class Program
{
    static int checks;
    static void Check(bool result, string message)
    { if (!result) throw new Exception(message); checks++; Console.WriteLine("PASS: " + message); }
    static void Ids(ProductManagementViewModel vm, string message, params int[] ids)
        => Check(vm.VisibleProducts.Select(x => x.Id).Order().SequenceEqual(ids.Order()), message);

    [STAThread] static int Main()
    {
        try
        {
            var repository = new FakeProducts();
            var vm = new ProductManagementViewModel(repository);
            vm.LoadAsync().GetAwaiter().GetResult();
            Ids(vm, "no checked options means all products", 1,2,3,4,5);
            vm.BrandFilterOptions.Single(x => x.Id == 1).IsSelected = true;
            Ids(vm, "single brand", 1,3);
            vm.BrandFilterOptions.Single(x => x.Id == 2).IsSelected = true;
            Ids(vm, "two brands combine with OR", 1,2,3,5);
            vm.CategoryFilterOptions.Single(x => x.Id == 1).IsSelected = true;
            Ids(vm, "brand and category combine with AND", 1,2);
            vm.StatusFilterOptions[1].IsSelected = true;
            Ids(vm, "incompatible conditions produce an empty result");
            foreach (var option in vm.BrandFilterOptions) option.IsSelected = false;
            Ids(vm, "clearing one group keeps other conditions", 4);
            vm.CategoryFilterOptions.Single(x => x.Id == 2).IsSelected = true;
            Ids(vm, "two categories combine with OR", 4,5);
            vm.StatusFilterOptions[0].IsSelected = true;
            Ids(vm, "both statuses include active and inactive", 1,2,3,4,5);
            vm.SearchText = "IPHONE";
            Ids(vm, "case insensitive product search", 1);
            vm.SearchText = "SP005";
            Ids(vm, "product code search", 5);
            vm.ClearFiltersCommand.Execute(null);
            Check(vm.SearchText == "" && vm.BrandFilterOptions.Concat(vm.CategoryFilterOptions).Concat(vm.StatusFilterOptions).All(x => !x.IsSelected), "clear button resets text and all checkboxes");
            vm.SelectedProduct = vm.VisibleProducts.Single(x => x.Id == 1);
            vm.BrandFilterOptions.Single(x => x.Id == 2).IsSelected = true;
            Check(vm.SelectedProduct == null, "filtered-out selection is cleared");
            vm.SelectedProduct = vm.VisibleProducts.Single(x => x.Id == 2);
            vm.CategoryFilterOptions.Single(x => x.Id == 1).IsSelected = true;
            Check(vm.SelectedProduct?.Id == 2, "matching selection remains selected");
            var oldOption = vm.BrandFilterOptions.Single(x => x.Id == 2);
            repository.SamsungName = "Samsung mới";
            vm.LoadAsync().GetAwaiter().GetResult();
            Check(vm.BrandFilterOptions.Single(x => x.Id == 2) is { IsSelected: true, Name: "Samsung mới" }, "reload preserves checks by ID after a brand rename");
            Ids(vm, "filter remains effective after reload", 2);
            Check(vm.SelectedProduct?.Id == 2, "reload preserves a matching selection");
            var before = vm.VisibleProducts;
            oldOption.IsSelected = false;
            Check(ReferenceEquals(before, vm.VisibleProducts), "old options no longer trigger filtering");
            Check(vm.BrandFilterOptions.Any(x => x.Id == 3), "inactive brands remain available for finding old products");
            vm.ClearFiltersCommand.Execute(null);
            Ui(vm);
            Console.WriteLine($"PASS: {checks} product filter checks; fake data only, no SQL access.");
            return 0;
        }
        catch (Exception ex) { Console.Error.WriteLine(ex); return 1; }
    }

    static void Pump() => Dispatcher.CurrentDispatcher.Invoke(() => { },DispatcherPriority.ContextIdle);
    static IEnumerable<T> Children<T>(DependencyObject root) where T : DependencyObject
    {
        for (int i=0; i<VisualTreeHelper.GetChildrenCount(root); i++)
        {
            var child=VisualTreeHelper.GetChild(root,i);
            if (child is T value) yield return value;
            foreach (var nested in Children<T>(child)) yield return nested;
        }
    }
    static void Ui(ProductManagementViewModel vm)
    {
        var app=new Application { ShutdownMode=ShutdownMode.OnExplicitShutdown };
        app.Resources.MergedDictionaries.Add(new ResourceDictionary { Source=new Uri("/LVTN_HoangHung;component/Resources/Styles/Controls.xaml",UriKind.Relative) });
        var errors=new BindingErrors(); PresentationTraceSources.DataBindingSource.Listeners.Add(errors);
        var view=new ProductManagementView(vm,false);
        var host=new Window { Content=view, Width=1240, Height=980, Left=-10000, ShowInTaskbar=false };
        host.Show(); Pump();
        var brandList=(ItemsControl)view.FindName("BrandFilterList");
        var brandBoxes=Children<CheckBox>(brandList).ToList();
        Check(brandBoxes.Count==3, "brand checkboxes are rendered");
        brandBoxes.Single(x => ((ProductFilterOption)x.DataContext).Id==1).IsChecked=true;
        brandBoxes.Single(x => ((ProductFilterOption)x.DataContext).Id==2).IsChecked=true;
        Pump(); Ids(vm,"real checkbox binding selects multiple brands",1,2,3,5);
        var categoryList=(ItemsControl)view.FindName("CategoryFilterList");
        Children<CheckBox>(categoryList).Single(x => ((ProductFilterOption)x.DataContext).Id==1).IsChecked=true;
        var statusList=(ItemsControl)view.FindName("StatusFilterList");
        Children<CheckBox>(statusList).Single(x => ((ProductFilterOption)x.DataContext).Value=="DANG_KINH_DOANH").IsChecked=true;
        Pump(); Ids(vm,"real checkbox bindings combine all groups",1,2);
        Capture(view,"filters-wide.png");
        host.Width=860; Pump(); Capture(view,"filters-narrow.png");
        Check(Children<CheckBox>(brandList).All(x => x.ActualWidth>0),"checkboxes remain visible at narrow width");
        var clearButton=Children<Button>(view).Single(x => x.Content as string=="Bỏ bộ lọc");
        clearButton.Command.Execute(clearButton.CommandParameter);
        Pump(); Ids(vm,"bound clear button restores the full list",1,2,3,4,5);
        Check(!brandBoxes.Any(x => x.IsChecked==true),"clear button updates rendered checkboxes");
        Check(errors.Messages.Count==0,"no binding errors: "+string.Join(" | ",errors.Messages));
        host.Close(); app.Shutdown();
    }
    static void Capture(FrameworkElement view,string name)
    {
        Directory.CreateDirectory("artifacts");
        var bitmap=new RenderTargetBitmap((int)view.ActualWidth,(int)view.ActualHeight,96,96,PixelFormats.Pbgra32);
        bitmap.Render(view); var encoder=new PngBitmapEncoder();encoder.Frames.Add(BitmapFrame.Create(bitmap));
        using var stream=File.Create(Path.Combine("artifacts",name));encoder.Save(stream);
    }
    sealed class BindingErrors : TraceListener
    {
        public List<string> Messages { get; }=new();
        public override void Write(string? message) { }
        public override void WriteLine(string? message) { if (!string.IsNullOrEmpty(message)) Messages.Add(message); }
    }
    sealed class FakeProducts : ProductRepository
    {
        public string SamsungName="Samsung";
        public override Task<List<ProductItem>> LoadAsync() => Task.FromResult(new List<ProductItem>
        {
            Product(1,"iPhone 15",1,1,true), Product(2,"Galaxy A55",2,1,true),
            Product(3,"Cáp Apple",1,2,true), Product(4,"Xiaomi 14",3,1,false), Product(5,"Cáp Samsung",2,2,false)
        });
        static ProductItem Product(int id,string name,int brand,int category,bool active) => new()
        {
            Id=id,Name=name,BrandId=brand,CategoryId=category,BrandName=brand==1?"Apple":brand==2?"Samsung":"Xiaomi",
            CategoryName=category==1?"Điện thoại":"Phụ kiện",Status=active?"DANG_KINH_DOANH":"NGUNG_KINH_DOANH"
        };
        public override Task<(List<THUONG_HIEU> Brands,List<DANH_MUC> Categories)> GetLookupsAsync() => Task.FromResult((
            new List<THUONG_HIEU> { new() { ma_thuong_hieu=1,ten_thuong_hieu="Apple",trang_thai="DANG_SU_DUNG" }, new() { ma_thuong_hieu=2,ten_thuong_hieu=SamsungName,trang_thai="DANG_SU_DUNG" }, new() { ma_thuong_hieu=3,ten_thuong_hieu="Xiaomi",trang_thai="NGUNG_SU_DUNG" } },
            new List<DANH_MUC> { new() { ma_danh_muc=1,ten_danh_muc="Điện thoại",trang_thai="DANG_SU_DUNG" }, new() { ma_danh_muc=2,ten_danh_muc="Phụ kiện",trang_thai="DANG_SU_DUNG" } }));
        public override Task<(List<RAM> Rams,List<DUNG_LUONG> Capacities,List<MAU_SAC> Colors)> GetSpecificationsAsync()
            => Task.FromResult((new List<RAM>(),new List<DUNG_LUONG>(),new List<MAU_SAC>()));
    }
}
