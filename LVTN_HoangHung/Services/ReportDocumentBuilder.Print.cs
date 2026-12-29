using System.Data;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using LVTN_HoangHung.Items;

namespace LVTN_HoangHung.Services;

public static partial class ReportDocumentBuilder
{
    // Dàn trang một lần trên A4 ngang (đơn vị WPF là 1/96 inch).
    private static readonly Size A4 = new(297 * 96 / 25.4, 210 * 96 / 25.4);
    private const double Margin = 38;
    private static readonly CultureInfo Vietnamese = CultureInfo.GetCultureInfo("vi-VN");
    private static readonly Brush Ink = TaoMauTo(27, 43, 65);
    private static readonly Brush Blue = TaoMauTo(25, 70, 141);
    private static readonly Brush Negative = TaoMauTo(159, 40, 31);
    private static readonly Brush Muted = TaoMauTo(75, 91, 111);
    private static readonly Brush Rule = TaoMauTo(198, 209, 223);
    private static readonly Brush Tint = TaoMauTo(229, 238, 251);
    private static readonly Brush Stripe = TaoMauTo(246, 248, 252);

    private static Brush TaoMauTo(byte r, byte g, byte b)
    {
        var brush = new SolidColorBrush(Color.FromRgb(r, g, b));
        brush.Freeze();
        return brush;
    }

    public static FixedDocument TaoBanInBaoCao(ReportSnapshot report, string kind, Size? paper = null)
    {
        var size = paper ?? A4;
        var document = new FixedDocument();
        document.DocumentPaginator.PageSize = size;
        var data = report.TaoBangBaoCao(kind);
        var columns = data.Columns.Cast<DataColumn>().ToArray();
        var width = A4.Width - 2 * Margin;
        var available = A4.Height - 2 * Margin;
        var footers = new List<TextBlock>();
        var end = TaoPhanTongHop(report, kind, columns);
        var endHeight = DoChieuCao(end, width);
        var body = new StackPanel();
        double remaining = 0;

        void BatDauTrang()
        {
            var page = new FixedPage { Width = size.Width, Height = size.Height, Background = Brushes.White };
            var sheet = new Grid { Width = A4.Width, Height = A4.Height, Background = Brushes.White };
            page.Children.Add(new Viewbox { Width = size.Width, Height = size.Height, Stretch = Stretch.Uniform, Child = sheet });
            document.Pages.Add(new PageContent { Child = page });
            var footer = TaoNhan("", 12, true, Blue);
            footers.Add(footer);
            var bottom = GhepHaiCot(TaoNhan($"Cập nhật {report.Updated:HH:mm  ·  dd/MM/yyyy}", 12, false, Muted), footer);
            var band = new Border { BorderBrush = Rule, BorderThickness = new Thickness(0, 1, 0, 0),
                Padding = new Thickness(0, 9, 0, 0), Child = bottom, VerticalAlignment = VerticalAlignment.Bottom };
            var content = new Grid { Margin = new Thickness(Margin) };
            sheet.Children.Add(content);
            content.Children.Add(band);
            body = new StackPanel();
            content.Children.Add(body);
            var top = TaoDauTrang(report, kind);
            var header = TaoDongBang(columns, columns.Select(c => c.ColumnName).ToArray(), Tint, heading: true);
            body.Children.Add(top);
            body.Children.Add(header);
            remaining = available - DoChieuCao(top, width) - DoChieuCao(header, width) - DoChieuCao(band, width) - 12;
        }

        BatDauTrang();
        if (data.Rows.Count == 0)
        {
            var message = TaoNhan("Không có dữ liệu phù hợp với bộ lọc.", 13, false, Muted);
            message.Margin = new Thickness(10, 18, 10, 18);
            body.Children.Add(message);
        }
        // Giữ ba dòng cuối cùng tổng cộng nếu đủ chỗ trên một trang.
        var rows = data.Rows.Cast<DataRow>().Select((record, index) =>
        {
            var values = record.ItemArray.Select(DinhDangO).ToArray();
            var row = TaoDongBang(columns, values, index % 2 == 0 ? Brushes.White : Stripe);
            return (Row: row, Height: DoChieuCao(row, width));
        }).ToList();
        var lastGroup = Math.Max(0, rows.Count - 3);
        var groupHeight = rows.Skip(lastGroup).Sum(r => r.Height) + endHeight;
        var pageCapacity = remaining;
        for (int i = 0; i < rows.Count; i++)
        {
            var (row, height) = rows[i];
            var required = height + (i == rows.Count - 1 ? endHeight : 0);
            if (i == lastGroup && groupHeight <= pageCapacity) required = groupHeight;
            if (required > remaining && remaining < pageCapacity) BatDauTrang();
            body.Children.Add(row);
            remaining -= height;
        }
        body.Children.Add(end);
        for (int i = 0; i < footers.Count; i++)
            footers[i].Text = $"Trang {i + 1} / {footers.Count}";
        return document;
    }

    private static double DoChieuCao(FrameworkElement element, double width)
    {
        element.Measure(new Size(width, double.PositiveInfinity));
        return element.DesiredSize.Height;
    }

    private static TextBlock TaoNhan(string text, double size, bool bold, Brush color) => new()
    {
        Text = text, FontFamily = new FontFamily("Segoe UI"), FontSize = size, Foreground = color,
        FontWeight = bold ? FontWeights.SemiBold : FontWeights.Normal, TextWrapping = TextWrapping.Wrap,
        VerticalAlignment = VerticalAlignment.Center
    };

    private static DockPanel GhepHaiCot(TextBlock left, TextBlock right)
    {
        var panel = new DockPanel();
        DockPanel.SetDock(right, Dock.Right);
        right.Margin = new Thickness(16, 0, 0, 0);
        panel.Children.Add(right);
        panel.Children.Add(left);
        return panel;
    }

    private static StackPanel TaoDauTrang(ReportSnapshot report, string kind)
    {
        var panel = new StackPanel();
        var unit = kind is "Tồn kho" ? "Đơn vị tính: sản phẩm" : kind is "Bảo hành" ? "Đơn vị tính: phiếu" : "Đơn vị tiền tệ: VNĐ";
        var line = GhepHaiCot(TaoNhan(AppSettingsStore.Instance.Current.StoreName, 15, true, Blue), TaoNhan(unit, 12, false, Muted));
        panel.Children.Add(new Border { Child = line, BorderBrush = Blue, BorderThickness = new Thickness(0, 0, 0, 2), Padding = new Thickness(0, 0, 0, 10) });
        var title = GhepHaiCot(TaoNhan("Báo cáo " + kind.ToLower(Vietnamese), 26, true, Ink), TaoNhan(report.Filter.Period, 15, true, Ink));
        title.Margin = new Thickness(0, 12, 0, 4);
        panel.Children.Add(title);
        panel.Children.Add(TaoNhan(report.Filter.Label, 13, false, Muted));
        var scope = kind switch
        {
            "Thanh toán" => "Theo ngày thực nhận. Tính toàn bộ giao dịch thành công trên hóa đơn có hàng phù hợp.",
            "Nhập hàng" => "Phiếu nhập đã xác nhận trong kỳ, kể cả phiếu chưa thanh toán.",
            "Tồn kho" => $"Tồn kho lúc {report.Updated:HH:mm dd/MM/yyyy}, gồm cả biến thể ngừng kinh doanh. Số lượng nhập và bán tính theo kỳ đã chọn.",
            "Bảo hành" => "Phiếu tiếp nhận trong kỳ, theo trạng thái tại thời điểm lập báo cáo.",
            _ => "Theo ngày xác nhận bán, gồm cả hóa đơn trả góp chờ đối tác chuyển tiền. Hóa đơn cũ thiếu ngày xác nhận dùng ngày lập."
        };
        var caption = TaoNhan(scope, 12, false, Muted);
        caption.Margin = new Thickness(0, 4, 0, 16);
        panel.Children.Add(caption);
        return panel;
    }

    private static string DinhDangO(object? value) => value switch
    {
        DateTime d => d.ToString("dd/MM/yyyy", Vietnamese),
        decimal or long or int => Convert.ToDecimal(value, Vietnamese).ToString("#,##0.##", Vietnamese),
        _ => value?.ToString() ?? ""
    };

    private static double TinhTyLeCot(DataColumn column) => column.ColumnName switch
    {
        "Tên sản phẩm" => 245, "Cấu hình" => 152, "Sê-ri" => 165,
        "Mã biến thể" or "Mã phiếu" => 91, "Số hóa đơn" => 82,
        "SL bán" => 65, "SL nhập" => 95, "Ngày" or "Ngày tiếp nhận" => 115,
        "Doanh thu thuần" => 145,
        _ => 135
    };

    private static Border TaoDongBang(DataColumn[] columns, string[] values, Brush fill, bool heading = false, bool total = false)
    {
        var grid = new Grid { Background = fill };
        for (int i = 0; i < columns.Length; i++)
        {
            var column = columns[i];
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(TinhTyLeCot(column), GridUnitType.Star) });
            var numeric = column.DataType != typeof(string) && column.DataType != typeof(DateTime);
            var cell = TaoNhan(values[i], heading ? 12.5 : 13, heading || total, heading || total ? Blue : Ink);
            cell.TextAlignment = numeric ? TextAlignment.Right : TextAlignment.Left;
            FrameworkElement value = cell;
            if (numeric && !heading)
            {
                cell.TextWrapping = TextWrapping.NoWrap;
                value = new Viewbox { Child = cell, StretchDirection = StretchDirection.DownOnly, HorizontalAlignment = HorizontalAlignment.Right };
            }
            value.Margin = new Thickness(8, heading || total ? 10 : 8, 8, heading || total ? 10 : 8);
            Grid.SetColumn(value, i);
            grid.Children.Add(value);
        }
        return new Border { Child = grid, BorderBrush = total || heading ? Blue : Rule,
            BorderThickness = new Thickness(0, total ? 1 : 0, 0, 1) };
    }

    private static StackPanel TaoPhanTongHop(ReportSnapshot report, string kind, DataColumn[] columns)
    {
        var panel = new StackPanel();
        if (kind == "Bảo hành")
        {
            panel.Children.Add(new Border { Background = Tint, Padding = new Thickness(10),
                Child = TaoNhan($"Tổng cộng {report.Warranties.Count} phiếu     •     {report.WarrantySummary}", 13, true, Blue) });
            return panel;
        }
        // Một hóa đơn có thể chứa nhiều biến thể, nên lấy tổng số hóa đơn riêng biệt.
        var cells = columns.Select(c => c.Ordinal == 0 ? "Tổng cộng" : c.ColumnName switch
        {
            "Số hóa đơn" => DinhDangO(report.InvoiceCount), "Số phiếu nhập" => DinhDangO(report.ReceiptCount),
            "SL bán" or "SL bán trong kỳ" => DinhDangO(report.Sold),
            "SL nhập" or "SL nhập trong kỳ" => DinhDangO(report.Imported),
            "Tiền nhập" => DinhDangO(report.PurchaseTotal), "Tồn hiện tại" => DinhDangO(report.CurrentStock),
            "Tiền hàng" => DinhDangO(report.Gross), "Giảm giá" => DinhDangO(report.Discount),
            "Đã nhận" => DinhDangO(report.Collected), "Số giao dịch" => DinhDangO(report.Payments.Sum(x => x.Count)),
            "Doanh thu thuần" => DinhDangO(report.Net), _ => ""
        }).ToArray();
        panel.Children.Add(TaoDongBang(columns, cells, Tint, total: true));
        if (kind == "Thanh toán") return panel;
        if (kind != "Tồn kho")
        {
            var comparison = GhepHaiCot(TaoNhan("Chênh lệch bán – nhập", 14, true, Ink),
                TaoNhan(report.DifferenceText, 17, true, report.DifferenceSign < 0 ? Negative : Blue));
            comparison.Margin = new Thickness(0, 17, 0, 4);
            panel.Children.Add(comparison);
            panel.Children.Add(TaoNhan(report.DifferenceCalculation, 13, false, Ink));
            panel.Children.Add(TaoNhan(ReportSnapshot.DifferenceNote, 12, false, Muted));
        }
        return panel;
    }
}
