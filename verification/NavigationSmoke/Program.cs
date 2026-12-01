using System.IO;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using LVTN_HoangHung.Views.Settings;
using LVTN_HoangHung.Views.Shell;

static class Program
{
    static int checks;
    static void Check(bool ok, string label) { if (!ok) throw new Exception(label); checks++; Console.WriteLine("PASS: " + label); }
    static void Pump()
    {
        var frame = new DispatcherFrame();
        Dispatcher.CurrentDispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle, new Action(() => frame.Continue = false));
        Dispatcher.PushFrame(frame);
    }
    static Rect Bounds(FrameworkElement item, FrameworkElement root) => item.TransformToAncestor(root).TransformBounds(new Rect(item.RenderSize));
    static void Capture(FrameworkElement view, string name)
    {
        var folder = "D:/LuanVan/build-check/navigation-smoke"; Directory.CreateDirectory(folder);
        var bitmap = new RenderTargetBitmap((int)view.ActualWidth, (int)view.ActualHeight, 96, 96, PixelFormats.Pbgra32);
        bitmap.Render(view);
        using var file = File.Create(Path.Combine(folder, name));
        var encoder = new PngBitmapEncoder(); encoder.Frames.Add(BitmapFrame.Create(bitmap)); encoder.Save(file);
    }
    [STAThread] static int Main()
    {
        try
        {
            var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
            app.Resources.MergedDictionaries.Add(new ResourceDictionary { Source = new Uri("/LVTN_HoangHung;component/Resources/Styles/Controls.xaml", UriKind.Relative) });
            var root = new Layout(false);
            var host = new Window { Width = 1600, Height = 1000, Left = -10000, ShowInTaskbar = false, Content = root };
            host.Show(); Pump();
            var sidebar = (Border)root.FindName("SidebarBorder");
            var settings = (Button)root.FindName("SettingsNavButton");
            var menu = (ScrollViewer)root.FindName("NavigationScroller");
            var header = (Grid)root.FindName("BrandHeader");
            var sales = (Button)root.FindName("SalesNavButton");
            Check(!root.IsSidebarCompact && sidebar.ActualWidth == 232, "Wide window displays the full sidebar");
            ((TextBlock)root.FindName("StoreNameText")).Text = "CỬA HÀNG ĐIỆN THOẠI CÓ TÊN RẤT DÀI";
            Pump();
            var brand = (TextBlock)root.FindName("StoreNameText");
            Check(brand.TextTrimming == TextTrimming.CharacterEllipsis && Bounds(brand, root).Right <= sidebar.ActualWidth,
                "Long store name stays inside the sidebar");
            Capture(root, "navigation-expanded.png");
            foreach (var width in new[] { 1366, 1280, 1024, 760 })
            {
                host.Width = width; host.Height = 800; Pump();
                Check(root.IsSidebarCompact == (root.ActualWidth < 1320), $"Automatic sidebar mode follows available width at {width}px");
                var bounds = Bounds(settings, root);
                Check(bounds.Left >= 0 && bounds.Right <= sidebar.ActualWidth + 1 && bounds.Bottom <= root.ActualHeight + 1,
                    $"Settings remains visible and inside the sidebar at {width}px");
            }
            Check(AutomationProperties.GetName(sales) == "Bán hàng" && (string)sales.ToolTip == "Bán hàng",
                "Compact icons retain full accessible labels and tooltips");
            host.Height = 520; Pump();
            Check(root.IsShortNavigation && menu.ScrollableHeight > 0, "Short window uses compact spacing and a scrollable menu");
            var headerBefore = Bounds(header, root).Top;
            var settingsBefore = Bounds(settings, root).Top;
            menu.ScrollToEnd(); Pump();
            Check(Bounds(header, root).Top == headerBefore && Bounds(settings, root).Top == settingsBefore,
                "Scrolling menu never moves the brand or settings footer");
            Capture(root, "navigation-compact-short.png");
            ((Button)root.FindName("SidebarToggleButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); Pump();
            Check(!root.IsSidebarCompact && sidebar.ActualWidth == 232, "Menu button manually expands the icon rail");
            ((Button)root.FindName("SidebarToggleButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); Pump();
            Check(root.IsSidebarCompact && sidebar.ActualWidth == 76, "Menu button manually collapses the sidebar");
            settings.RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); Pump();
            Check(((ContentControl)root.FindName("MainContent")).Content is SettingsView && settings.Style == root.FindResource("SidebarButtonSelected"),
                "Settings remains clickable and selected in compact mode");
            ((Button)root.FindName("DashboardNavButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); Pump();
            Check(settings.Style == root.FindResource("SidebarButton"), "Navigation clears the previous selection");
            host.Close(); app.Shutdown();
            Console.WriteLine($"PASS: {checks} navigation checks; no SQL access or settings writes.");
            return 0;
        }
        catch (Exception ex) { Console.Error.WriteLine(ex); return 1; }
    }
}
