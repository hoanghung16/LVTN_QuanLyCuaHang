using ClosedXML.Excel;
using LVTN_HoangHung.Items;
using System.Data;
using System.Globalization;
using System.Windows;
using System.Windows.Documents;
using System.Windows.Media;

namespace LVTN_HoangHung.Services;

public static class ReportDocumentBuilder
{
    public static void Export(ReportSnapshot snapshot, string path)
    {
        using var book = new XLWorkbook();
        var info = book.Worksheets.Add("Thông tin");
        var metadata = new[] { ("Báo cáo cửa hàng", AppSettingsStore.Instance.Current.StoreName), ("Kỳ báo cáo", snapshot.Filter.Period),
            ("Bộ lọc", snapshot.Filter.Label), ("Cập nhật", snapshot.Updated.ToString("HH:mm:ss dd/MM/yyyy")),
            ("Đơn vị", "VNĐ / sản phẩm"), ("Doanh thu", "Hóa đơn đã xác nhận và thanh toán, theo ngày lập. Giảm giá tính một lần trên mỗi dòng hàng."),
            ("Nhập hàng", "Phiếu đã xác nhận, theo ngày nhập; gồm cả phiếu chưa thanh toán."),
            ("Tồn kho", "Tồn hiện tại tại thời điểm tải, không phải tồn cuối kỳ; gồm biến thể ngừng kinh doanh."),
            ("Bảo hành", "Ngày tiếp nhận trong kỳ, trạng thái hiện tại."),
            ("Tổng tiền hàng", ReportSnapshot.Money(snapshot.Gross)), ("Tổng giảm", ReportSnapshot.Money(snapshot.Discount)),
            ("Doanh thu thuần", ReportSnapshot.Money(snapshot.Net)), ("Số hóa đơn", snapshot.InvoiceCount.ToString()),
            ("SL bán", snapshot.Sold.ToString()), ("Tồn hiện tại", snapshot.CurrentStock.ToString()) };
        for (var i = 0; i < metadata.Length; i++) { info.Cell(i + 1, 1).Value = metadata[i].Item1; info.Cell(i + 1, 2).Value = metadata[i].Item2; }
        info.Column(1).Width = 24; info.Column(2).Width = 100; info.Column(2).Style.Alignment.WrapText = true;
        foreach (var kind in ViewModels.ReportViewModel.Kinds)
        {
            var table = snapshot.Table(kind);
            var sheet = book.Worksheets.Add(kind);
            sheet.Cell(1, 1).Value = $"{kind} • {snapshot.Filter.Period}";
            sheet.Cell(2, 1).Value = snapshot.Filter.Label;
            sheet.Cell(3, 1).Value = $"Cập nhật: {snapshot.Updated:HH:mm:ss dd/MM/yyyy} • VNĐ / sản phẩm";
            for (var c = 0; c < table.Columns.Count; c++) sheet.Cell(5, c + 1).Value = table.Columns[c].ColumnName;
            for (var r = 0; r < table.Rows.Count; r++)
                for (var c = 0; c < table.Columns.Count; c++)
                {
                    var cell = sheet.Cell(r + 6, c + 1);
                    // Assign strings as literal cells (including serial numbers), never formulas.
                    switch (table.Rows[r][c])
                    {
                        case DateTime date: cell.Value = date; cell.Style.DateFormat.Format = "dd/mm/yyyy"; break;
                        case decimal amount: cell.Value = amount; cell.Style.NumberFormat.Format = "#,##0"; break;
                        case long number: cell.Value = number; cell.Style.NumberFormat.Format = "#,##0"; break;
                        case int number: cell.Value = number; cell.Style.NumberFormat.Format = "#,##0"; break;
                        default: cell.Value = table.Rows[r][c].ToString(); break;
                    }
                }
            sheet.Range(5, 1, 5, table.Columns.Count).Style.Fill.BackgroundColor = XLColor.FromHtml("#E9EEFF");
            sheet.Range(5, 1, 5, table.Columns.Count).Style.Font.Bold = true;
            sheet.Range(5, 1, Math.Max(5, table.Rows.Count + 5), table.Columns.Count).SetAutoFilter();
            // Totals only for additive columns; invoice counts across variants must not be summed.
            var totalRow = table.Rows.Count + 7; sheet.Cell(totalRow, 1).Value = "Tổng cộng";
            for (var c = 1; c < table.Columns.Count; c++)
            {
                var column = table.Columns[c];
                if (column.DataType != typeof(decimal) && column.DataType != typeof(long)) continue;
                sheet.Cell(totalRow, c + 1).Value = table.Rows.Cast<DataRow>().Sum(row => Convert.ToDecimal(row[c], CultureInfo.InvariantCulture));
                sheet.Cell(totalRow, c + 1).Style.NumberFormat.Format = "#,##0";
            }
            sheet.Range(totalRow, 1, totalRow, table.Columns.Count).Style.Font.Bold = true;
            sheet.Columns(1, table.Columns.Count).AdjustToContents(5, Math.Max(5, table.Rows.Count + 5));
            foreach (var col in sheet.Columns(1, table.Columns.Count)) col.Width = Math.Clamp(col.Width, 15, 48);
            sheet.SheetView.FreezeRows(5);
        }
        book.SaveAs(path);
    }
    public static FlowDocument Create(ReportSnapshot snapshot, string kind)
    {
        var document = new FlowDocument { FontFamily = new FontFamily("Segoe UI"), FontSize = 10,
            PageWidth = 1122.5, PageHeight = 793.7, PagePadding = new Thickness(32), ColumnWidth = double.PositiveInfinity };
        void Text(string value, double size = 10) => document.Blocks.Add(new Paragraph(new Run(value)) { FontSize = size, Margin = new Thickness(0, 0, 0, 8) });
        Text(AppSettingsStore.Instance.Current.StoreName, 16); Text("BÁO CÁO " + kind.ToUpperInvariant(), 20);
        Text($"{snapshot.Filter.Period} • {snapshot.Filter.Label}");
        Text($"Cập nhật: {snapshot.Updated:HH:mm:ss dd/MM/yyyy} • Đơn vị: VNĐ / sản phẩm");
        Text("Doanh thu: hóa đơn đã xác nhận và thanh toán. Nhập: phiếu đã xác nhận. Tồn: hiện tại. Bảo hành: ngày tiếp nhận, trạng thái hiện tại.");
        var data = snapshot.Table(kind); var table = new Table { CellSpacing = 0 };
        for (var c = 0; c < data.Columns.Count; c++) table.Columns.Add(new TableColumn());
        var group = new TableRowGroup(); table.RowGroups.Add(group);
        void Row(IEnumerable<string> values, bool header = false)
        {
            var row = new TableRow { Background = header ? new SolidColorBrush(Color.FromRgb(233, 238, 255)) : Brushes.White };
            foreach (var value in values) row.Cells.Add(new TableCell(new Paragraph(new Run(value)) { Margin = new Thickness(0) })
            { Padding = new Thickness(6), BorderThickness = new Thickness(0, 0, 0, 0.5), BorderBrush = Brushes.LightGray, FontWeight = header ? FontWeights.SemiBold : FontWeights.Normal });
            group.Rows.Add(row);
        }
        Row(data.Columns.Cast<DataColumn>().Select(x => x.ColumnName), true);
        foreach (DataRow row in data.Rows) Row(row.ItemArray.Select(v => v switch { DateTime d => d.ToString("dd/MM/yyyy"), decimal m => m.ToString("N0", CultureInfo.GetCultureInfo("vi-VN")), _ => v?.ToString() ?? "" }));
        document.Blocks.Add(table);
        Text(kind switch { "Nhập hàng" => $"Tổng nhập: {snapshot.Imported:N0} sản phẩm • {ReportSnapshot.Money(snapshot.Purchases.Sum(x => x.Amount))}",
            "Tồn kho" => $"Tồn hiện tại: {snapshot.CurrentStock:N0} sản phẩm", "Bảo hành" => snapshot.WarrantySummary,
            _ => $"{snapshot.InvoiceCount:N0} hóa đơn • {snapshot.Sold:N0} sản phẩm • Tiền hàng {ReportSnapshot.Money(snapshot.Gross)} • Giảm {ReportSnapshot.Money(snapshot.Discount)} • Thuần {ReportSnapshot.Money(snapshot.Net)}" });
        return document;
    }
}
