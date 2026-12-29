using LVTN_HoangHung.Data.Repositories;
using LVTN_HoangHung.Items;
using LVTN_HoangHung.Validation;
using System.Windows;
using System.Windows.Controls;

namespace LVTN_HoangHung.Views.Purchases.Dialogs;

public partial class StockCheckWindow : Window
{
    private readonly StockCheckRepository repository = new();
    private StockComparison? comparison;

    public StockCheckWindow()
    {
        InitializeComponent();
        Loaded += XuLyTaiLai;
        Closing += (_, e) =>
        {
            if (!Body.IsEnabled) e.Cancel = true;
            else if (!string.IsNullOrWhiteSpace(Codes.Text))
                e.Cancel = MessageBox.Show(this, "Bỏ danh sách mã đang nhập?", Title, MessageBoxButton.YesNo,
                    MessageBoxImage.Question, MessageBoxResult.No) != MessageBoxResult.Yes;
        };
    }

    private async void XuLyTaiLai(object sender, RoutedEventArgs e) => await TaiLaiAsync("");

    private async Task TaiLaiAsync(string message)
    {
        Body.IsEnabled = false;
        var id = (Variants.SelectedItem as StockCheckItem)?.Id;
        DatLaiDoiChieu();
        try
        {
            Result.Text = message + " Đang tải dữ liệu kho…";
            var items = await repository.TaiDuLieuAsync();
            Variants.ItemsSource = items;
            Variants.SelectedItem = items.FirstOrDefault(x => x.Id == id);
            Variants.IsEnabled = true;
            HienBienThe();
            if (items.Count == 0) Result.Text = "Chưa có biến thể để kiểm kê. Kiểm tra danh sách sản phẩm.";
            Result.Text = (message.Length > 0 ? message : "Đã tải dữ liệu kho.") + " " + Result.Text;
        }
        catch
        {
            Variants.IsEnabled = Codes.IsEnabled = CompareButton.IsEnabled = false;
            Result.Text = message + " Chưa tải được kho. Hãy thử tải lại.";
        }
        finally { Body.IsEnabled = true; }
    }

    private void XuLyChonBienThe(object sender, SelectionChangedEventArgs e)
    {
        if (!Body.IsEnabled) return;
        if (Codes.Text.Length > 0)
        {
            if (MessageBox.Show(this, "Đổi biến thể sẽ xóa danh sách mã đang nhập. Tiếp tục?", Title,
                MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.No) != MessageBoxResult.Yes)
            {
                Variants.SelectionChanged -= XuLyChonBienThe;
                Variants.SelectedItem = e.RemovedItems.Count == 0 ? null : e.RemovedItems[0];
                Variants.SelectionChanged += XuLyChonBienThe;
                return;
            }
            Codes.Clear();
        }
        HienBienThe();
        if (Codes.IsEnabled) Codes.Focus();
    }

    private void HienBienThe()
    {
        var item = Variants.SelectedItem as StockCheckItem;
        Codes.IsEnabled = CompareButton.IsEnabled = item != null;
        DatLaiDoiChieu();
        Known.Text = Summary.Text = "";
        if (item == null) return;
        Summary.Text = $"Tồn {item.Stock}   ·   Có mã {item.InStock.Count()}   ·   Hóa đơn giữ {item.InStock.Count(x => x.Reserved)}";
        Known.Text = string.Join(Environment.NewLine, item.Devices.Select(x =>
        {
            var status = x.Reserved ? "Hóa đơn giữ" : x.Status == "THAT_LAC" ? "Thất lạc" : "Tồn kho";
            var invalid = DeviceCodes.LayLoi(x.Code, item.Kind, allowLegacy: true) != null ? " · Kiểm tra lại mã" : "";
            var source = x.HasSource ? "" : " · Chưa có phiếu nhập";
            return $"{x.Code} · {status}{source}{invalid}";
        }));
    }

    private void XuLyThayDoiDanhSachMa(object sender, TextChangedEventArgs e) => DatLaiDoiChieu();

    private void DatLaiDoiChieu()
    {
        comparison = null;
        Register.IsEnabled = ReviewMissing.IsEnabled = false;
        ReviewMissing.Content = "Xem mã chưa quét";
        Result.Text = Variants.SelectedItem is StockCheckItem
            ? "Bấm Đối chiếu danh sách để kiểm tra các mã đã quét."
            : "Chọn biến thể để bắt đầu kiểm kê.";
    }

    private void DoiChieuTonKho(object sender, RoutedEventArgs e)
    {
        if (Variants.SelectedItem is not StockCheckItem item) return;
        DatLaiDoiChieu();
        if (string.IsNullOrWhiteSpace(Codes.Text) && MessageBox.Show(this,
            "Chưa có mã nào. Bạn đã kiểm tra và xác nhận thực tế có 0 máy?", Title,
            MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.No) != MessageBoxResult.Yes) return;
        try
        {
            comparison = item.DoiChieu(Codes.Text);
            Result.Text = comparison.Summary;
            if (item.Difference > 0)
            {
                Result.Text += $"\nCòn {item.Difference} máy chưa có mã. Chỉ ghi mã tồn cũ sau khi kiểm tra tem.";
                if (comparison.Extra.Any(code => code.Length > DeviceCodes.MaxSerialLength))
                    Result.Text += $"\nChỉ ghi mới sê-ri tối đa {DeviceCodes.MaxSerialLength} ký tự. Kiểm tra lại mã ngoài danh sách.";
                else Register.IsEnabled = comparison.Extra.Count > 0 && comparison.Extra.Count <= item.Difference;
            }
            else if (item.Difference < 0)
                Result.Text += "\nSố mã vượt tồn kho. Kiểm tra lại dữ liệu trước khi báo mất.";
            else if (comparison.Missing.Count > 0)
            {
                ReviewMissing.Content = $"Xem {comparison.Missing.Count} mã chưa quét để báo mất";
                ReviewMissing.IsEnabled = true;
            }
        }
        catch (InvalidOperationException ex) { Result.Text = ex.Message; }
    }

    private async void XemThietBiThieu(object sender, RoutedEventArgs e)
    {
        if (comparison == null || comparison.Missing.Count == 0) return;
        var dialog = new StockLossWindow(comparison) { Owner = this };
        dialog.ShowDialog();
        if (dialog.InventoryChanged) await TaiLaiAsync("Danh sách quét được giữ nguyên.");
    }

    private async void GhiNhanThietBi(object sender, RoutedEventArgs e)
    {
        if (Variants.SelectedItem is not StockCheckItem item || comparison == null) return;
        var codes = comparison.Extra;
        if (codes.Count == 0 || codes.Count > item.Difference) return;
        var question = $"{item.Label}\nGhi {codes.Count} mã ngoài danh sách cho máy đã tính vào tồn? Số tồn giữ nguyên.\n"
            + string.Join(", ", codes.Take(6)) + (codes.Count > 6 ? $" … và {codes.Count - 6} mã khác" : "");
        if (MessageBox.Show(this, question, Title, MessageBoxButton.YesNo, MessageBoxImage.Warning,
            MessageBoxResult.No) != MessageBoxResult.Yes) return;
        Body.IsEnabled = false;
        try
        {
            Result.Text = "Đang ghi mã tồn cũ…";
            await repository.DieuChinhTonKhoAsync(item, string.Join("\n", codes), StockAction.Register);
            await TaiLaiAsync($"Đã ghi {codes.Count} mã tồn cũ.");
        }
        catch (InvalidOperationException ex) { Result.Text = ex.Message; }
        catch
        {
            DatLaiDoiChieu();
            Variants.IsEnabled = Codes.IsEnabled = CompareButton.IsEnabled = false;
            Result.Text = "Chưa xác định kết quả. Tải lại kho và kiểm tra từng mã trước khi thử lại.";
        }
        finally { Body.IsEnabled = true; }
    }
}
