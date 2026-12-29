using LVTN_HoangHung.Configuration;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using LVTN_HoangHung.Items;
using LVTN_HoangHung.Views.Common.Converters;

namespace LVTN_HoangHung.Services;

public static class InvoiceDocumentBuilder
{
    public const double A4Width = 793.7;
    public const double A4Height = 1122.5;
    private static readonly Brush Ink = new SolidColorBrush(Color.FromRgb(25, 43, 70));
    private static readonly Brush Line = new SolidColorBrush(Color.FromRgb(215, 222, 233));
    private static readonly Brush Blue = new SolidColorBrush(Color.FromRgb(45, 77, 200));

    public static SaleInvoiceItem TaoHoaDonMau() => new()
    {
        Id = 1, Date = DateTime.Now, CustomerName = "Nguyễn Văn An", CustomerPhone = "0900 000 001",
        Status = "DA_XAC_NHAN", SellerName = "Trần Minh Anh",
        Payments = [new(SalePayment.Transfer, 13_600_000, PaymentItem.Success, "DEMO-001")],
        Lines = new()
        {
            new() { VariantId = 1, Name = "iPhone 15 128GB", Description = "6 GB / 128 GB / Đen", Quantity = 1,
                Price = 14000000, Discount = 700000, RequiresSerial = true, Serials = new() { "DEMO-SN-001" },
                Promotions = new() { new(1, "Giảm 5% sản phẩm mẫu", "PHAN_TRAM", 5, 700000) } },
            new() { VariantId = 2, Name = "Cáp sạc USB-C", Description = "Không có biến thể", Quantity = 2,
                Price = 150000, Discount = 0, RequiresSerial = false, SkipPromotions = true }
        }
    };

    public static FlowDocument TaoBanInHoaDon(SaleInvoiceItem invoice, StoreSettings? settings = null, bool sample = false,
        double pageWidth = A4Width, double pageHeight = A4Height)
    {
        settings ??= AppSettingsStore.Instance.Current;
        var document = new FlowDocument
        {
            FontFamily = new FontFamily("Segoe UI"), FontSize = 11, Foreground = Ink, Background = Brushes.White,
            PageWidth = pageWidth, PageHeight = pageHeight, PagePadding = new Thickness(34),
            ColumnWidth = double.PositiveInfinity, TextAlignment = TextAlignment.Left
        };
        Paragraph TaoDoanVan(string value, double size = 11, bool bold = false) => new(new Run(value))
        { FontSize = size, FontWeight = bold ? FontWeights.SemiBold : FontWeights.Normal, Margin = new Thickness(0, 0, 0, 5) };

        var heading = new Table { CellSpacing = 0, Margin = new Thickness(0, 0, 0, 12) };
        heading.Columns.Add(new TableColumn { Width = new GridLength(70) });
        heading.Columns.Add(new TableColumn { Width = GridLength.Auto });
        var headingGroup = new TableRowGroup(); var headingRow = new TableRow();
        headingGroup.Rows.Add(headingRow); heading.RowGroups.Add(headingGroup);
        var logoCell = new TableCell { Padding = new Thickness(0, 0, 12, 0), BorderThickness = new Thickness(0) };
        var logo = new ProductImageConverter().Convert(settings.LogoPath, typeof(ImageSource), null!, CultureInfo.CurrentCulture) as ImageSource;
        if (logo != null) logoCell.Blocks.Add(new BlockUIContainer(new Image { Source = logo, Width = 54, Height = 54, Stretch = Stretch.Uniform }));
        else logoCell.Blocks.Add(TaoDoanVan("H", 38, true));
        headingRow.Cells.Add(logoCell);
        var contact = new TableCell { Padding = new Thickness(0), BorderThickness = new Thickness(0) };
        contact.Blocks.Add(TaoDoanVan(settings.StoreName, 19, true));
        if (!string.IsNullOrWhiteSpace(settings.Address)) contact.Blocks.Add(TaoDoanVan(settings.Address, 10));
        var contacts = string.Join("   ·   ", new[] { settings.Phone, settings.Email }.Where(x => !string.IsNullOrWhiteSpace(x)));
        if (contacts.Length > 0) contact.Blocks.Add(TaoDoanVan(contacts, 10));
        headingRow.Cells.Add(contact); document.Blocks.Add(heading);

        var title = TaoDoanVan("HÓA ĐƠN BÁN HÀNG", 20, true); title.TextAlignment = TextAlignment.Center;
        title.BorderBrush = Line; title.BorderThickness = new Thickness(0, 1, 0, 0); title.Padding = new Thickness(0, 14, 0, 6);
        document.Blocks.Add(title);
        if (sample)
        {
            var watermark = TaoDoanVan("BẢN MẪU · DỮ LIỆU MINH HỌA", 10, true);
            watermark.TextAlignment = TextAlignment.Center; watermark.Foreground = Blue;
            document.Blocks.Add(watermark);
        }
        document.Blocks.Add(TaoDoanVan($"Số hóa đơn: {(sample ? "MẪU-001" : invoice.Code)}     |     Ngày lập: {invoice.DateText}"));
        if (invoice.ConfirmedAt is { } paidAt)
            document.Blocks.Add(TaoDoanVan($"Xác nhận bán: {paidAt:dd/MM/yyyy HH:mm}"));
        else if (invoice.Paid && !sample)
            document.Blocks.Add(TaoDoanVan("Hóa đơn cũ chưa ghi ngày thanh toán. Báo cáo dùng ngày lập."));
        document.Blocks.Add(TaoDoanVan($"Khách hàng: {invoice.CustomerName}     |     Điện thoại: {invoice.CustomerPhone}"));
        document.Blocks.Add(TaoDoanVan($"Người bán: {invoice.SellerDisplay}"));
        if (invoice.PaymentDetails.Length > 0) document.Blocks.Add(TaoDoanVan(invoice.PaymentDetails));
        var state = TaoDoanVan($"Trạng thái: {invoice.StatusText}", 11, true); state.Margin = new Thickness(0, 0, 0, 16);
        document.Blocks.Add(state);

        var table = new Table { CellSpacing = 0, Margin = new Thickness(0, 0, 0, 14) };
        var width = Math.Max(250, pageWidth - document.PagePadding.Left - document.PagePadding.Right);
        foreach (var fraction in new[] { 0.05, 0.37, 0.06, 0.18, 0.16, 0.18 })
            table.Columns.Add(new TableColumn { Width = new GridLength(width * fraction) });
        var rows = new TableRowGroup(); table.RowGroups.Add(rows);
        void ThemDong(bool header, params string[] values)
        {
            var row = new TableRow();
            for (var index = 0; index < values.Length; index++)
            {
                var paragraph = TaoDoanVan(values[index], header ? 10 : 10.5, header);
                paragraph.Margin = new Thickness(0); paragraph.TextAlignment = index >= 3 ? TextAlignment.Right : index is 0 or 2 ? TextAlignment.Center : TextAlignment.Left;
                row.Cells.Add(new TableCell(paragraph)
                {
                    Padding = new Thickness(5, 9, 5, 9), BorderBrush = Line, BorderThickness = new Thickness(0, 0, 0, 1),
                    Background = header ? new SolidColorBrush(Color.FromRgb(240, 244, 252)) : Brushes.White
                });
            }
            rows.Rows.Add(row);
        }
        ThemDong(true, "STT", "Sản phẩm / Sê-ri", "SL", "Đơn giá", "Giảm giá", "Thành tiền");
        var number = 0;
        foreach (var item in invoice.Lines)
        {
            var description = string.Join("\n", new[] { item.Name, item.Description, item.SerialText, item.WarrantyText,
                item.Promotions.Count == 0 ? "" : $"Khuyến mãi: {item.Promotion}" }.Where(x => !string.IsNullOrWhiteSpace(x)));
            ThemDong(false, (++number).ToString(), description, item.Quantity.ToString(), item.PriceText, item.DiscountText, item.TotalText);
        }
        document.Blocks.Add(table);
        foreach (var value in new[] { $"Tiền hàng: {SaleInvoiceItem.DinhDangTien(invoice.Subtotal)}", $"Tổng giảm giá: {SaleInvoiceItem.DinhDangTien(invoice.Discount)}", $"TỔNG THANH TOÁN: {invoice.TotalText}" })
        {
            var total = TaoDoanVan(value, value.StartsWith("TỔNG") ? 16 : 11, value.StartsWith("TỔNG"));
            total.TextAlignment = TextAlignment.Right;
            if (value.StartsWith("TỔNG")) total.Foreground = Blue;
            document.Blocks.Add(total);
        }
        var signatures = new Table { CellSpacing = 0, Margin = new Thickness(0, 22, 0, 30) };
        signatures.Columns.Add(new TableColumn { Width = new GridLength(width / 2) });
        signatures.Columns.Add(new TableColumn { Width = new GridLength(width / 2) });
        var signatureGroup = new TableRowGroup(); var signatureRow = new TableRow();
        foreach (var label in new[] { "KHÁCH HÀNG", "CỬA HÀNG" })
        {
            var cell = new TableCell { BorderThickness = new Thickness(0), TextAlignment = TextAlignment.Center };
            cell.Blocks.Add(TaoDoanVan(label, 10, true)); cell.Blocks.Add(TaoDoanVan("(Ký và ghi rõ họ tên)", 9));
            signatureRow.Cells.Add(cell);
        }
        signatureGroup.Rows.Add(signatureRow); signatures.RowGroups.Add(signatureGroup); document.Blocks.Add(signatures);
        if (!string.IsNullOrWhiteSpace(settings.ThankYou))
        { var thanks = TaoDoanVan(settings.ThankYou); thanks.TextAlignment = TextAlignment.Center; thanks.FontStyle = FontStyles.Italic; document.Blocks.Add(thanks); }
        if (!string.IsNullOrWhiteSpace(settings.InvoiceNote))
        { var note = TaoDoanVan(settings.InvoiceNote, 10); note.TextAlignment = TextAlignment.Center; document.Blocks.Add(note); }
        return document;
    }
}
