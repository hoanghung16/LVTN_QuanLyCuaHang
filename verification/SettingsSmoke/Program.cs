using LVTN_HoangHung.Configuration;
using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using LVTN_HoangHung.Items;
using LVTN_HoangHung.Services;
using LVTN_HoangHung.ViewModels;
using LVTN_HoangHung.Views.Common.Converters;
using LVTN_HoangHung.Views.Sales;
using LVTN_HoangHung.Views.Settings;

static class Program
{
    static int checks;
    static readonly string folder = Path.Combine(Path.GetTempPath(), "HungShopSettingsSmoke-" + Guid.NewGuid().ToString("N"));
    static readonly StoreSettings valid = new() { StoreName = "HƯNG SHOP", Phone = "0901 234 567", Address = "123 Nguyễn Trãi, TP. Hồ Chí Minh", Email = "hungshop@example.com" };
    static void Check(bool ok, string label) { if (!ok) throw new Exception(label); checks++; Console.WriteLine("PASS: " + label); }
    [STAThread] static int Main()
    {
        try
        {
            StorageAsync().GetAwaiter().GetResult();
            Ui();
            Console.WriteLine($"PASS: {checks} settings checks. Only temporary test settings were written; no SQL connection or user settings changes.");
            return 0;
        }
        catch (Exception ex) { Console.Error.WriteLine(ex); return 1; }
    }

    static async Task StorageAsync()
    {
        var store = new AppSettingsStore(folder);
        Check(store.Current.StoreName == "HƯNG SHOP" && store.Current.LowStockThreshold == 5, "First launch uses safe defaults");
        var published = false;
        store.PropertyChanged += (_, args) => { if (args.PropertyName == nameof(AppSettingsStore.Current)) published = true; };
        await store.SaveAsync(valid);
        Check(published && store.WindowTitle.Contains(valid.StoreName), "Successful save publishes branding changes");
        Check(new AppSettingsStore(folder).Current == valid, "Settings survive reopening");
        var vm = new SettingsViewModel(store);
        vm.Draft.StoreName = "Bản nháp chưa lưu";
        Check(store.Current.StoreName == valid.StoreName, "Editing a draft does not alter active branding");
        vm.CancelCommand.Execute(null);
        Check(vm.Draft.StoreName == valid.StoreName, "Cancel restores the saved values");
        vm.Draft.LowStockInput = "-1";
        await vm.SaveCommand.ExecuteAsync(null);
        Check(vm.HasError && store.Current.LowStockThreshold == 5, "Invalid threshold cannot replace saved settings");
        vm.Draft.LowStockInput = "0";
        vm.Draft.Phone = "0       ";
        await vm.SaveCommand.ExecuteAsync(null);
        Check(vm.HasError, "Spaces cannot satisfy phone digit requirements");
        vm.Draft.Phone = valid.Phone;
        vm.Draft.Email = "bad@email@";
        await vm.SaveCommand.ExecuteAsync(null);
        Check(vm.HasError, "Invalid email is rejected");
        vm.Draft.Email = "";
        await vm.SaveCommand.ExecuteAsync(null);
        Check(!vm.HasError && store.Current.LowStockThreshold == 0 && store.Current.Email == "", "Optional email and zero threshold are accepted");
        await store.SaveAsync(valid);

        var source = Path.Combine(folder, "source.png");
        var pixels = BitmapSource.Create(1, 1, 96, 96, PixelFormats.Bgra32, null, new byte[] { 255, 100, 20, 255 }, 4);
        var encoder = new PngBitmapEncoder(); encoder.Frames.Add(BitmapFrame.Create(pixels));
        using (var output = File.Create(source)) encoder.Save(output);
        await store.SaveAsync(valid with { LogoPath = source });
        Check(Path.GetDirectoryName(store.Current.LogoPath) == Path.Combine(folder, "Resources", "Images", "logo"),
            "Logo is stored in Resources/Images/logo");
        var savedLogo = store.Current.LogoPath;
        await store.SaveAsync(store.Current);
        Check(store.Current.LogoPath == savedLogo, "Saving settings again reuses the owned logo");
        var images = new ImageStorage(Path.Combine(folder, "Resources", "Images"));
        var productImage = images.Import(source, "products", out var copied);
        var productImageAgain = images.Import(productImage, "products", out var copiedAgain);
        Check(copied && !copiedAgain && productImage == productImageAgain &&
            Path.GetDirectoryName(productImage) == Path.Combine(folder, "Resources", "Images", "products"),
            "Product images are copied into Resources/Images/products and reused on edit");
        File.Delete(source);
        Check(File.Exists(productImage), "Product copy survives deletion of the source");
        ImageStorage.Discard(productImage);
        Check(!File.Exists(productImage), "Failed save can discard its new image copy");
        Check(File.Exists(store.Current.LogoPath) && new AppSettingsStore(folder).Current.LogoPath == store.Current.LogoPath,
            "Saved logo is independent of the selected source image");
        var invalid = Path.Combine(folder, "bad.png"); await File.WriteAllTextAsync(invalid, "not an image");
        var before = store.Current;
        var rejected = false;
        try { await store.SaveAsync(valid with { LogoPath = invalid }); }
        catch (Exception) { rejected = true; }
        Check(rejected && store.Current == before, "Corrupt logo leaves active settings intact");
        var oversized = Path.Combine(folder, "large.png"); await File.WriteAllBytesAsync(oversized, new byte[2 * 1024 * 1024 + 1]);
        try { AppSettingsStore.ValidateLogo(oversized); throw new Exception("Oversized logo accepted"); }
        catch (InvalidOperationException) { Check(true, "Logo size limit is enforced"); }

        var brokenFolder = Path.Combine(folder, "broken"); Directory.CreateDirectory(brokenFolder);
        await File.WriteAllTextAsync(Path.Combine(brokenFolder, "settings.json"), "{invalid");
        var recovered = new AppSettingsStore(brokenFolder);
        Check(recovered.LoadWarning.Length > 0 && recovered.Current.LowStockThreshold == 5, "Malformed file reports a warning and safe defaults");
        var blockedFolder = Path.Combine(folder, "file-not-folder"); await File.WriteAllTextAsync(blockedFolder, "blocked");
        var blocked = new AppSettingsStore(blockedFolder);
        var blockedVm = new SettingsViewModel(blocked) { Draft = new SettingsDraft(valid) };
        await blockedVm.SaveCommand.ExecuteAsync(null);
        Check(blockedVm.HasError && blocked.Current.Phone == "", "Failed disk write is reported without publishing changes");
    }

    static void Pump()
    {
        var frame = new DispatcherFrame();
        Dispatcher.CurrentDispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle, new Action(() => frame.Continue = false));
        Dispatcher.PushFrame(frame);
    }
    static void Ui()
    {
        var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        app.Resources.MergedDictionaries.Add(new ResourceDictionary { Source = new Uri("/LVTN_HoangHung;component/Resources/Styles/Controls.xaml", UriKind.Relative) });
        var store = new AppSettingsStore(folder);
        var vm = new SettingsViewModel(store) { Draft = new SettingsDraft(valid) };
        var view = new SettingsView(vm);
        var window = new Window { Width = 1200, Height = 960, Content = view, Left = -10000, ShowInTaskbar = false };
        window.Show(); Pump();
        var card = (Border)view.FindName("StoreCard");
        var invoices = (StackPanel)view.FindName("InvoiceCards");
        Check(Grid.GetColumn(invoices) == 2 && card.ActualWidth > 400, "Desktop layout displays two balanced columns");
        var doc = SaleManagementView.CreateInvoiceDocument(new SaleInvoiceItem { Paid = true }, valid);
        var printed = new TextRange(doc.ContentStart, doc.ContentEnd).Text;
        Check(printed.Contains(valid.StoreName) && printed.Contains(valid.Phone) && printed.Contains(valid.Address) &&
            printed.Contains(valid.ThankYou) && printed.Contains(valid.InvoiceNote), "Printed invoice includes store contacts and configured footer");
        var converter = new LowStockVisibilityConverter();
        Check((Visibility)converter.Convert(new object[] { 5L, 5 }, typeof(Visibility), null!, CultureInfo.InvariantCulture) == Visibility.Visible &&
            (Visibility)converter.Convert(new object[] { 6L, 5 }, typeof(Visibility), null!, CultureInfo.InvariantCulture) == Visibility.Collapsed,
            "Stock warning includes the threshold boundary");
        var screenshotFolder = "D:/LuanVan/build-check/settings-smoke"; Directory.CreateDirectory(screenshotFolder);
        var bitmap = new RenderTargetBitmap((int)view.ActualWidth, (int)view.ActualHeight, 96, 96, PixelFormats.Pbgra32);
        bitmap.Render(view);
        using (var file = File.Create(Path.Combine(screenshotFolder, "settings-desktop.png")))
        {
            var encoder = new PngBitmapEncoder(); encoder.Frames.Add(BitmapFrame.Create(bitmap)); encoder.Save(file);
        }
        window.Width = 850; Pump();
        Check(Grid.GetRow(invoices) == 1 && Grid.GetColumnSpan(card) == 3, "Narrow layout stacks the cards without horizontal scrolling");
        var scroller = (ScrollViewer)view.FindName("SettingsScroller");
        scroller.ScrollToVerticalOffset(160); Pump();
        Check(scroller.VerticalOffset > 0, "Normal scrolling still reaches lower settings cards");
        window.Width = 1200; Pump();
        Check(scroller.VerticalOffset == 0, "Switching to two columns clears the old stacked scroll position");
        window.Height = 700; Pump();
        card.BringIntoView(); Pump();
        Check(scroller.VerticalOffset == 0, "Oversized card cannot scroll its own heading out of view");
        scroller.ScrollToVerticalOffset(80); Pump();
        window.Content = null; Pump(); window.Content = view; Pump();
        Check(scroller.VerticalOffset == 0, "Reopening the cached page restores the top of the form");
        var shell = new LVTN_HoangHung.Views.Shell.Layout(false);
        var settingsButton = (Button)shell.FindName("SettingsNavButton");
        settingsButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Check(((ContentControl)shell.FindName("MainContent")).Content is SettingsView,
            "Sidebar settings button opens the settings page");
        var selectedStyle = settingsButton.Style;
        ((Button)shell.FindName("DashboardNavButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Check(settingsButton.Style != selectedStyle, "Navigating away clears the selected settings state");
        settingsButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        window.Content = null;
        ((ContentControl)shell.FindName("MainContent")).Content = view;
        window.Content = shell; window.Width = 1440; window.Height = 1000; Pump();
        Check(!Descendants<TextBlock>(shell).Any(x => x.Text == "Hướng dẫn sử dụng"), "Sidebar no longer contains the user guide entry");
        var shellBitmap = new RenderTargetBitmap((int)shell.ActualWidth, (int)shell.ActualHeight, 96, 96, PixelFormats.Pbgra32);
        shellBitmap.Render(shell);
        using (var file = File.Create(Path.Combine(screenshotFolder, "settings-shell.png")))
        {
            var encoder = new PngBitmapEncoder(); encoder.Frames.Add(BitmapFrame.Create(shellBitmap)); encoder.Save(file);
        }
        window.Close(); app.Shutdown();
    }

    static IEnumerable<T> Descendants<T>(DependencyObject parent) where T : DependencyObject
    {
        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(parent); i++)
        {
            var child = VisualTreeHelper.GetChild(parent, i);
            if (child is T match) yield return match;
            foreach (var descendant in Descendants<T>(child)) yield return descendant;
        }
    }
}
