using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using LVTN_HoangHung.ViewModels;
using LVTN_HoangHung.Views.Common.Converters;

static class Program
{
    static int checks;
    static void Check(bool value, string label)
    { if (!value) throw new Exception(label); checks++; Console.WriteLine("PASS: " + label); }
    static void Pump() => Dispatcher.CurrentDispatcher.Invoke(() => { }, DispatcherPriority.ContextIdle);
    static Brush Brush(string key) => (Brush)Application.Current.FindResource(key);
    [STAThread] static void Main()
    {
        var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        app.Resources.MergedDictionaries.Add(new ResourceDictionary { Source = new Uri("/LVTN_HoangHung;component/Resources/Styles/Controls.xaml", UriKind.Relative) });
        var background = new StatusBrushConverter { IsBackground = true };
        var foreground = new StatusBrushConverter();
        var statuses = new[] { "Đang sử dụng", "Ngừng sử dụng", "DANG_KINH_DOANH", "NGUNG_KINH_DOANH",
            "Đang áp dụng", "Sắp diễn ra", "Đã kết thúc", "NHAP", "TIEP_NHAN", "DANG_XU_LY", "DA_XU_LY", "DA_TRA", "HUY",
            "Đã xác nhận", "Đã thanh toán", "Chưa thanh toán", "Đã hủy", "DANG_BAO_HANH", "HONG" };
        var content = new StackPanel { Margin = new Thickness(24), Background = Brushes.White };
        content.Children.Add(new TextBlock { Text = "Nút và trạng thái dùng chung", FontSize = 24, Margin = new Thickness(0,0,0,20) });
        foreach (var name in new[] { "Brand", "Category", "Product", "Supplier", "Purchase", "Customer", "Promotion", "Sale" })
        {
            var row = new WrapPanel { Margin = new Thickness(0,0,0,12) };
            row.Resources.MergedDictionaries.Add(new ResourceDictionary { Source = new Uri($"/LVTN_HoangHung;component/Resources/Styles/{name}Controls.xaml", UriKind.Relative) });
            row.Children.Add(new TextBlock { Text = name, Width = 110, VerticalAlignment = VerticalAlignment.Center });
            foreach (var (style, label) in new[] { ("ToolbarButton","Xem chi tiết"), ("PrimaryButton","Lưu thay đổi"), ("DangerButton","Xóa"), ("AppDestructiveButton","Xác nhận hủy") })
            {
                var button = new Button { Style = (Style)row.FindResource(style), Content = label, Margin = new Thickness(0,0,10,0) };
                row.Children.Add(button);
            }
            content.Children.Add(row);
        }
        var badges = new WrapPanel { MaxWidth = 1000, Margin = new Thickness(0,12,0,12) };
        foreach (var status in statuses)
        {
            var back = (Brush)background.Convert(status, typeof(Brush), null!, CultureInfo.InvariantCulture);
            var fore = (Brush)foreground.Convert(status, typeof(Brush), null!, CultureInfo.InvariantCulture);
            Check(Contrast(((SolidColorBrush)back).Color, ((SolidColorBrush)fore).Color) >= 4.5, "readable status: " + status);
            badges.Children.Add(new Border { Background = back, CornerRadius = new CornerRadius(2), Padding = new Thickness(10,6,10,6), Margin = new Thickness(0,0,8,8),
                Child = new TextBlock { Text = status, Foreground = fore, FontSize = 12, FontWeight = FontWeights.SemiBold } });
        }
        content.Children.Add(badges);
        Check(foreground.Convert("DA_TRA",typeof(Brush),null!,CultureInfo.InvariantCulture) == foreground.Convert("Đã trả",typeof(Brush),null!,CultureInfo.InvariantCulture), "database codes and display labels share colors");
        var window = new Window { Content = content, Width = 1150, Height = 900, ShowInTaskbar = false, WindowStyle = WindowStyle.None };
        window.Show(); Pump();
        foreach (var row in content.Children.OfType<WrapPanel>().Where(x => x != badges))
        foreach (var button in row.Children.OfType<Button>())
        {
            Check(button.ActualHeight >= 40 && button.FontSize >= 14, "readable button size: " + button.Content);
            var chrome = (Border)button.Template.FindName("ButtonChrome",button);
            Check(chrome.CornerRadius == new CornerRadius(2), "consistent button corners");
            Check(Contrast(((SolidColorBrush)button.Background).Color, ((SolidColorBrush)button.Foreground).Color) >= 4.5, "readable button colors");
        }
        Capture(content, "appearance.png");
        window.Close();
        InstantiateModules();
        Console.WriteLine($"PASS: {checks} appearance checks; no database access.");
    }

    static void InstantiateModules()
    {
        // Construct and lay out disconnected pages so Loaded never triggers SQL access.
        UserControl[] pages = [
            new LVTN_HoangHung.Views.Brands.BrandManagementView(),
            new LVTN_HoangHung.Views.Categories.CategoryManagementView(),
            new LVTN_HoangHung.Views.Products.ProductManagementView(),
            new LVTN_HoangHung.Views.Suppliers.SupplierManagementView(),
            new LVTN_HoangHung.Views.Purchases.PurchaseManagementView(),
            new LVTN_HoangHung.Views.Customers.CustomerManagementView(new CustomerManagementViewModel(),false),
            new LVTN_HoangHung.Views.Promotions.PromotionManagementView(new PromotionManagementViewModel(),false),
            new LVTN_HoangHung.Views.Sales.SaleManagementView(new SaleManagementViewModel(),false),
            new LVTN_HoangHung.Views.Warranties.WarrantyManagementView(new WarrantyManagementViewModel(),false),
            new LVTN_HoangHung.Views.Overview.DashboardView(new DashboardViewModel(),false),
            new LVTN_HoangHung.Views.Settings.SettingsView()
        ];
        foreach (var page in pages)
        {
            foreach (var size in new[] { new Size(1280,900), new Size(1000,720) })
            {
                page.Measure(size); page.Arrange(new Rect(size)); page.UpdateLayout();
                Check(page.ActualWidth == size.Width && !page.IsLoaded, $"page and dialogs resolve resources offline: {page.GetType().Name} at {size.Width}");
                Capture(page, $"{page.GetType().Name}-{size.Width}.png");
            }
        }
    }

    static double Contrast(Color a, Color b)
    {
        static double Linear(byte c) { var x=c/255d; return x<=0.04045 ? x/12.92 : Math.Pow((x+0.055)/1.055,2.4); }
        static double L(Color c) => 0.2126*Linear(c.R)+0.7152*Linear(c.G)+0.0722*Linear(c.B);
        return (Math.Max(L(a),L(b))+0.05)/(Math.Min(L(a),L(b))+0.05);
    }
    static void Capture(FrameworkElement element,string file)
    {
        Directory.CreateDirectory("artifacts");
        var bitmap=new RenderTargetBitmap((int)element.ActualWidth,(int)element.ActualHeight,96,96,PixelFormats.Pbgra32);
        bitmap.Render(element); var encoder=new PngBitmapEncoder(); encoder.Frames.Add(BitmapFrame.Create(bitmap));
        using var stream=File.Create(Path.Combine("artifacts",file)); encoder.Save(stream);
    }
}
