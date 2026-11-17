using System.Windows;
using System.Windows.Controls;

namespace LVTN_HoangHung.Views.Common;

public partial class PurchaseReceiptDetails : UserControl
{
    public PurchaseReceiptDetails() => InitializeComponent();

    private void Table_SizeChanged(object sender, SizeChangedEventArgs e)
    {
        // Dành đủ chỗ cho tiền; tên và cấu hình xuống dòng khi cửa sổ nhỏ.
        var available = Math.Max(160, DetailTable.ActualWidth - 402);
        DetailTable.Columns[0].Width = new DataGridLength(available * 0.46);
        DetailTable.Columns[1].Width = new DataGridLength(available * 0.54);
    }
}
