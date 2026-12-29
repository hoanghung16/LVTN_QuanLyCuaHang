using ClosedXML.Excel;
using LVTN_HoangHung.Items;
using System.Data;
using System.Globalization;

namespace LVTN_HoangHung.Services;

public static partial class ReportDocumentBuilder
{
    public static void XuatExcel(ReportSnapshot snapshot, string path)
    {
        using var book = new XLWorkbook();
        var info = book.Worksheets.Add("Thông tin");
        var metadata = new[] { ("Báo cáo cửa hàng", AppSettingsStore.Instance.Current.StoreName), ("Kỳ báo cáo", snapshot.Filter.Period),
            ("Bộ lọc", snapshot.Filter.Label), ("Cập nhật", snapshot.Updated.ToString("HH:mm:ss dd/MM/yyyy")),
            ("Đơn vị", "VNĐ / sản phẩm"), ("Doanh thu", "Theo ngày xác nhận bán, gồm cả hóa đơn trả góp chờ đối tác chuyển tiền. Hóa đơn cũ thiếu ngày xác nhận dùng ngày lập."),
            ("Nhập hàng", "Phiếu đã xác nhận, theo ngày nhập; gồm cả phiếu chưa thanh toán."),
            ("Tồn kho", "Tồn hiện tại tại thời điểm tải, không phải tồn cuối kỳ; gồm biến thể ngừng kinh doanh."),
            ("Bảo hành", "Ngày tiếp nhận trong kỳ, trạng thái hiện tại."),
            ("Tổng tiền hàng", ReportSnapshot.DinhDangTien(snapshot.Gross)), ("Tổng giảm", ReportSnapshot.DinhDangTien(snapshot.Discount)),
            ("Doanh thu thuần", ReportSnapshot.DinhDangTien(snapshot.Net)), ("Số hóa đơn", snapshot.InvoiceCount.ToString()),
            ("SL bán", snapshot.Sold.ToString()), ("Tồn hiện tại", snapshot.CurrentStock.ToString()) };
        for (var i = 0; i < metadata.Length; i++) { info.Cell(i + 1, 1).Value = metadata[i].Item1; info.Cell(i + 1, 2).Value = metadata[i].Item2; }
        var purchaseRow = metadata.Length + 1;
        info.Cell(purchaseRow, 1).Value = "Giá trị hàng nhập";
        info.Cell(purchaseRow, 2).Value = snapshot.PurchaseTotal;
        info.Cell(purchaseRow + 1, 1).Value = "Chênh lệch bán – nhập";
        info.Cell(purchaseRow + 1, 2).Value = snapshot.SalesPurchaseDifference;
        foreach (var cell in info.Range(purchaseRow, 2, purchaseRow + 1, 2).Cells())
            cell.Style.NumberFormat.Format = cell.GetValue<decimal>() % 1 == 0 ? "#,##0;[Red]-#,##0;0" : "#,##0.00;[Red]-#,##0.00;0";
        info.Cell(purchaseRow + 2, 1).Value = "Cách tính";
        info.Cell(purchaseRow + 2, 2).Value = "Doanh thu thuần trừ giá trị hàng nhập trong kỳ. " + ReportSnapshot.DifferenceNote;
        info.Cell(purchaseRow + 3, 1).Value = "Thực thu";
        info.Cell(purchaseRow + 3, 2).Value = snapshot.PaymentSummary;
        info.Column(1).Width = 28; info.Column(2).Width = 100; info.Column(2).Style.Alignment.WrapText = true;
        foreach (var kind in ViewModels.ReportViewModel.Kinds)
        {
            var table = snapshot.TaoBangBaoCao(kind);
            var sheet = book.Worksheets.Add(kind);
            sheet.Cell(1, 1).Value = $"{kind} • {snapshot.Filter.Period}";
            sheet.Cell(2, 1).Value = snapshot.Filter.Label + (kind == "Thanh toán" ? " • Toàn bộ giao dịch thành công trên hóa đơn phù hợp, theo ngày nhận" : "");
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
            sheet.Columns(1, table.Columns.Count).AdjustToContents(5, totalRow);
            foreach (var col in sheet.Columns(1, table.Columns.Count)) col.Width = Math.Clamp(col.Width, 15, 48);
            if (table.Rows.Count > 0)
                sheet.Range(6, 1, table.Rows.Count + 5, table.Columns.Count).Style.Alignment.WrapText = true;
            sheet.SheetView.FreezeRows(5);
        }
        book.SaveAs(path);
    }
}
