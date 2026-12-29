using Microsoft.Win32;
using System.IO;
using System.IO.Packaging;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Xps.Packaging;

namespace LVTN_HoangHung.Services;

internal static class InvoicePrinter
{
    internal static SaveFileDialog TaoHopThoaiLuuPdf(string code) => new()
    {
        Title = "Lưu hóa đơn PDF",
        FileName = code + ".pdf",
        DefaultExt = ".pdf",
        Filter = "PDF (*.pdf)|*.pdf",
        AddExtension = true,
        OverwritePrompt = true
    };

    public static async Task InHoaDonAsync(FrameworkElement owner, string code, Func<double, double, FlowDocument> create)
    {
        var window = Window.GetWindow(owner);
        var pdf = false;
        try
        {
            var print = new PrintDialog();
            if (print.ShowDialog() != true) return;
            pdf = string.Equals(print.PrintQueue.QueueDriver.Name, "Microsoft Print To PDF", StringComparison.OrdinalIgnoreCase);
            if (!pdf)
            {
                var document = create(print.PrintableAreaWidth, print.PrintableAreaHeight);
                print.PrintDocument(((IDocumentPaginatorSource)document).DocumentPaginator, code);
                MessageBox.Show(window, $"Đã gửi lệnh in {code}.", "In hóa đơn", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            // Tên lệnh in không điền vào ô File name của trình điều khiển PDF.
            var save = TaoHopThoaiLuuPdf(code);
            if (save.ShowDialog(window) != true) return;
            var invoice = create(print.PrintableAreaWidth, print.PrintableAreaHeight);
            var page = owner.DataContext as ViewModels.IPageFeedback;
            if (page != null) page.Notices.Activity = $"Đang lưu {code} dưới dạng PDF…";
            window.IsEnabled = false;
            try
            {
                await LuuPdfAsync(print, invoice, save.FileName);
            }
            finally
            {
                if (page != null) page.Notices.Activity = null;
                window.IsEnabled = true;
            }
            MessageBox.Show(window, $"Đã lưu hóa đơn vào {save.FileName}", "Lưu hóa đơn PDF", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine(ex);
            var message = pdf ? "Không lưu được PDF. Hãy kiểm tra thư mục lưu và đóng tệp đang mở."
                : "Không in được hóa đơn. Hãy kiểm tra máy in và thử lại.";
            MessageBox.Show(window, message, "In hóa đơn", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    internal static Task LuuPdfAsync(PrintDialog print, FlowDocument invoice, string path)
    {
        // Đóng gói trên luồng WPF để giữ nguyên phông chữ, hình ảnh và phân trang khi in.
        using var data = new MemoryStream();
        using (var package = Package.Open(data, FileMode.Create, FileAccess.ReadWrite))
        using (var xps = new XpsDocument(package))
            XpsDocument.CreateXpsDocumentWriter(xps).Write(((IDocumentPaginatorSource)invoice).DocumentPaginator, print.PrintTicket);
        var bytes = data.ToArray();
        var printer = print.PrintQueue.FullName;
        return Task.Run(() => PdfPrintJob.LuuTepPdf(printer, bytes, path));
    }
}
