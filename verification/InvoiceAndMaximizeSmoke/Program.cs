using LVTN_HoangHung.Configuration;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using LVTN_HoangHung.Items;
using LVTN_HoangHung.Services;
using LVTN_HoangHung.ViewModels;
using LVTN_HoangHung.Views.Settings;
using LVTN_HoangHung.Views.Shell;

static class Program
{
    static int checks;
    static readonly string output = "D:/LuanVan/build-check/invoice-maximize-smoke";
    static void Check(bool ok, string label) { if (!ok) throw new Exception(label); checks++; Console.WriteLine("PASS: " + label); }
    static void Pump()
    {
        var frame = new DispatcherFrame();
        Dispatcher.CurrentDispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle, new Action(() => frame.Continue = false));
        Dispatcher.PushFrame(frame);
    }
    static void SavePage(DocumentPage page, string filename)
    {
        Directory.CreateDirectory(output);
        var bitmap = new RenderTargetBitmap((int)Math.Ceiling(page.Size.Width), (int)Math.Ceiling(page.Size.Height), 96, 96, PixelFormats.Pbgra32);
        var paper = new DrawingVisual();
        using (var drawing = paper.RenderOpen()) drawing.DrawRectangle(Brushes.White, null, new Rect(page.Size));
        bitmap.Render(paper);
        bitmap.Render(page.Visual);
        using var file = File.Create(Path.Combine(output, filename));
        var encoder = new PngBitmapEncoder(); encoder.Frames.Add(BitmapFrame.Create(bitmap)); encoder.Save(file);
    }
    [STAThread] static int Main()
    {
        try
        {
            var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
            app.Resources.MergedDictionaries.Add(new ResourceDictionary { Source = new Uri("/LVTN_HoangHung;component/Resources/Styles/Controls.xaml", UriKind.Relative) });
            var main = new MainWindow();
            var hwnd = new WindowInteropHelper(main).EnsureHandle();
            var monitor = MonitorFromWindow(hwnd, 2); var monitorInfo = new MonitorInfo { Size = Marshal.SizeOf<MonitorInfo>() };
            Check(GetMonitorInfo(monitor, ref monitorInfo), "Monitor work area is available");
            var pointer = Marshal.AllocHGlobal(Marshal.SizeOf<MinMaxInfo>());
            try
            {
                Marshal.StructureToPtr(new MinMaxInfo(), pointer, false);
                SendMessage(hwnd, 0x0024, IntPtr.Zero, pointer);
                var result = Marshal.PtrToStructure<MinMaxInfo>(pointer);
                Check(result.MaxSize.X == monitorInfo.Work.Right - monitorInfo.Work.Left && result.MaxSize.Y == monitorInfo.Work.Bottom - monitorInfo.Work.Top,
                    "Native maximize hook uses the work area rather than the full screen");
                Check(result.MaxPosition.X == monitorInfo.Work.Left - monitorInfo.Monitor.Left && result.MaxPosition.Y == monitorInfo.Work.Top - monitorInfo.Monitor.Top,
                    "Native maximize position respects monitor and taskbar offsets");
            }
            finally { Marshal.FreeHGlobal(pointer); main.Close(); }

            var root = new Layout(false);
            var host = new Window { Left = -10000, Width = 1920, Height = 1030, ShowInTaskbar = false, Content = root };
            host.Show(); Pump();
            var settingsButton = (Button)root.FindName("SettingsNavButton");
            var rect = settingsButton.TransformToAncestor(root).TransformBounds(new Rect(settingsButton.RenderSize));
            Check(rect.Bottom <= root.ActualHeight && rect.Height >= 40, "Settings footer fits inside a maximized-size client area");
            host.Width = 1280; host.Height = 688; Pump();
            rect = settingsButton.TransformToAncestor(root).TransformBounds(new Rect(settingsButton.RenderSize));
            Check(rect.Bottom <= root.ActualHeight && rect.Height >= 40, "Settings remains visible in a high-DPI sized work area");
            host.Close();

            var settings = new StoreSettings { StoreName = "GENG", Phone = "0901 234 567", Address = "123 Nguyễn Trãi, TP. Hồ Chí Minh", Email = "geng@example.com" };
            var invoice = InvoiceDocumentBuilder.CreateSample();
            Check(invoice.Subtotal == 14300000 && invoice.Discount == 700000 && invoice.Total == 13600000, "Sample totals include one discounted phone and two full-price accessories");
            var document = InvoiceDocumentBuilder.Create(invoice, settings, true);
            var text = new TextRange(document.ContentStart, document.ContentEnd).Text;
            Check(text.Contains("BẢN MẪU") && text.Contains("MẪU-001") && text.Contains("DEMO-IMEI-001"), "Sample print identifies illustrative data and includes serials");
            Check(text.Contains(settings.StoreName) && text.Contains(settings.Phone) && text.Contains(settings.Address) && text.Contains(settings.ThankYou), "Invoice uses configured store and footer information");
            var paginator = ((IDocumentPaginatorSource)document).DocumentPaginator;
            paginator.ComputePageCount();
            Check(paginator.PageCount == 1, "Standard sample fits on one A4 page");
            SavePage(paginator.GetPage(0), "invoice-sample-a4.png");
            var real = InvoiceDocumentBuilder.Create(invoice, settings);
            Check(!new TextRange(real.ContentStart, real.ContentEnd).Text.Contains("BẢN MẪU"), "Real invoices do not inherit the sample watermark");
            var longInvoice = new SaleInvoiceItem { Lines = Enumerable.Range(1, 120).Select(i => new SaleLineItem
                { Name = $"Sản phẩm dòng {i}", Description = "Sản phẩm có mô tả để kiểm tra phân trang", VariantId = i, Quantity = 1, Price = 100000 }).ToList() };
            var manyPages = ((IDocumentPaginatorSource)InvoiceDocumentBuilder.Create(longInvoice, settings)).DocumentPaginator;
            manyPages.ComputePageCount();
            Check(manyPages.PageCount > 1 && manyPages.GetPage(manyPages.PageCount - 1).Visual != null, "Large invoices paginate instead of clipping later rows");
            var smaller = InvoiceDocumentBuilder.Create(invoice, settings, true, 650, 900);
            var table = smaller.Blocks.OfType<Table>().Single(t => t.Columns.Count == 6);
            Check(table.Columns.Sum(c => c.Width.Value) <= 650 - smaller.PagePadding.Left - smaller.PagePadding.Right + 0.1,
                "Print columns adapt to the selected printer page width");
            var temporary = Path.Combine(Path.GetTempPath(), "HungShopInvoiceDraft-" + Guid.NewGuid().ToString("N"));
            var vm = new SettingsViewModel(new AppSettingsStore(temporary)); StoreSettings? preview = null;
            vm.PreviewInvoiceRequested += value => preview = value;
            vm.Draft.StoreName = "Bản nháp cửa hàng"; vm.PreviewInvoiceCommand.Execute(null);
            Check(preview?.StoreName == vm.Draft.StoreName && !File.Exists(Path.Combine(temporary, "settings.json")), "Sample preview can use unsaved settings without persisting or touching SQL");
            var window = new SampleInvoiceWindow(settings) { Left = -10000, ShowInTaskbar = false };
            window.Show(); Pump();
            Check(((FlowDocumentPageViewer)window.FindName("InvoiceViewer")).Document != null, "Sample preview window loads the printable document");
            window.Close(); app.Shutdown();
            Console.WriteLine($"PASS: {checks} maximize/invoice checks; no SQL writes or printer jobs.");
            return 0;
        }
        catch (Exception ex) { Console.Error.WriteLine(ex); return 1; }
    }
    [StructLayout(LayoutKind.Sequential)] struct PointNative { public int X, Y; }
    [StructLayout(LayoutKind.Sequential)] struct RectNative { public int Left, Top, Right, Bottom; }
    [StructLayout(LayoutKind.Sequential)] struct MinMaxInfo { public PointNative Reserved, MaxSize, MaxPosition, MinTrackSize, MaxTrackSize; }
    [StructLayout(LayoutKind.Sequential)] struct MonitorInfo { public int Size; public RectNative Monitor, Work; public uint Flags; }
    [DllImport("user32.dll")] static extern IntPtr MonitorFromWindow(IntPtr hwnd, uint flags);
    [DllImport("user32.dll", CharSet = CharSet.Auto)] static extern bool GetMonitorInfo(IntPtr monitor, ref MonitorInfo info);
    [DllImport("user32.dll")] static extern IntPtr SendMessage(IntPtr hwnd, int message, IntPtr wParam, IntPtr lParam);
}
