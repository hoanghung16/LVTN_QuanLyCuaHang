using System.Windows;
using System.Windows.Controls;
using LVTN_HoangHung.Data.Repositories;
using LVTN_HoangHung.Items;
using LVTN_HoangHung.Validation;

namespace LVTN_HoangHung.Views.Purchases.Dialogs;

public partial class StockLossWindow : Window
{
    private sealed class Choice(string code, string? reason)
    {
        public string Code => code;
        public string Label => reason == null ? code : $"{code} · {reason}";
        public bool Enabled => reason == null;
        public bool Selected { get; set; }
    }

    private readonly StockCheckRepository repository = new();
    private readonly StockComparison? comparison;
    private List<Choice> choices = [];
    private StockAction Action => Found.IsChecked == true ? StockAction.Found : StockAction.Missing;
    public bool InventoryChanged { get; private set; }

    public StockLossWindow(StockComparison? comparison = null)
    {
        InitializeComponent();
        this.comparison = comparison;
        if (comparison != null) Modes.Visibility = Visibility.Collapsed;
        Missing.Checked += XuLyDoiCheDo;
        Found.Checked += XuLyDoiCheDo;
        Loaded += XuLyTaiLai;
        Closing += (_, e) => e.Cancel = !Body.IsEnabled;
    }

    private async void XuLyTaiLai(object sender, RoutedEventArgs e) => await TaiLaiAsync();

    private async Task TaiLaiAsync(string message = "")
    {
        Body.IsEnabled = false;
        var id = comparison?.VariantId ?? (Variants.SelectedItem as StockCheckItem)?.Id;
        try
        {
            Notice.Text = message + " Đang tải dữ liệu kho…";
            var items = await repository.TaiDuLieuAsync();
            Variants.ItemsSource = items;
            Variants.SelectedItem = items.FirstOrDefault(x => x.Id == id);
            Variants.IsEnabled = comparison == null;
            Modes.IsEnabled = true;
            HienDanhSachLuaChon();
            if (items.Count == 0) Notice.Text = "Chưa có biến thể để kiểm kê. Kiểm tra danh sách sản phẩm.";
            Notice.Text = (message.Length > 0 ? message : "Đã tải dữ liệu kho.") + " " + Notice.Text;
        }
        catch
        {
            KhoaChinhSua(message + " Chưa tải được kho. Hãy thử tải lại.");
        }
        finally { Body.IsEnabled = true; }
    }

    private void KhoaChinhSua(string message)
    {
        Variants.IsEnabled = Modes.IsEnabled = Devices.IsEnabled = Search.IsEnabled = Apply.IsEnabled = false;
        Notice.Text = message;
    }

    private void XuLyDoiCheDo(object sender, RoutedEventArgs e) => HienDanhSachLuaChon();

    private void XuLyChonBienThe(object sender, SelectionChangedEventArgs e)
    {
        if (Body.IsEnabled) HienDanhSachLuaChon();
    }

    private void HienDanhSachLuaChon()
    {
        var lost = Action == StockAction.Missing;
        Heading.Text = lost ? "Báo mất thiết bị" : "Ghi nhận thiết bị tìm lại";
        Hint.Text = comparison != null ? "Chỉ hiển thị mã chưa quét khi kiểm kê. Chọn từng máy đã xác minh bị mất."
            : lost ? "Chọn những máy đã xác minh bị mất. Kiểm tra danh sách bên phải trước khi xác nhận."
            : "Chọn những máy đã tìm lại để đưa về kho.";
        Apply.Style = (Style)FindResource(lost ? "AppDestructiveButton" : "AppPrimaryButton");
        Apply.Content = lost ? "Xác nhận báo mất" : "Xác nhận tìm lại";
        Preview.Foreground = (System.Windows.Media.Brush)FindResource(lost ? "DangerBrush" : "SuccessBrush");
        var item = Variants.SelectedItem as StockCheckItem;
        choices = item == null ? [] : item.LayThietBiCanDieuChinh(Action, comparison)
            .Select(d => new Choice(d.Code, d.Reserved ? "Hóa đơn đang giữ" : DeviceCodes.LayLoi(d.Code, item.Kind, allowLegacy: true))).ToList();
        Search.Clear();
        Devices.IsEnabled = item?.Difference == 0;
        Search.IsEnabled = choices.Count > 0;
        Notice.Text = item == null ? "Chọn biến thể để bắt đầu."
            : item.Difference != 0 ? "Số mã trong kho chưa khớp với tồn. Hãy kiểm kê trước khi điều chỉnh."
            : choices.Any(c => !c.Enabled) ? "Không thể chọn mã sai định dạng hoặc đang được hóa đơn giữ." : "";
        CapNhatDanhSach();
        CapNhatXemTruoc();
    }

    private void XuLyTimKiem(object sender, TextChangedEventArgs e) => CapNhatDanhSach();

    private void CapNhatDanhSach()
    {
        var query = Search.Text.Trim();
        Devices.ItemsSource = query.Length == 0 ? choices
            : choices.Where(c => c.Code.Contains(query, StringComparison.OrdinalIgnoreCase)).ToList();
        ListTitle.Text = $"Tìm mã sê-ri ({Devices.Items.Count}/{choices.Count})";
        Empty.Text = Devices.Items.Count > 0 ? "" : choices.Count > 0 ? "Không có mã phù hợp."
            : Variants.SelectedItem == null ? "Chưa chọn biến thể."
            : comparison != null ? "Không còn mã chưa quét trong kho."
            : Action == StockAction.Found ? "Không có thiết bị thất lạc." : "Không có thiết bị trong kho.";
    }

    private void XuLyChonThietBi(object sender, RoutedEventArgs e) => CapNhatXemTruoc();

    private string[] LayMaDaChon() => choices.Where(c => c.Enabled && c.Selected).Select(c => c.Code).ToArray();

    private void CapNhatXemTruoc()
    {
        var codes = LayMaDaChon();
        SelectionTitle.Text = $"Đã chọn {codes.Length} thiết bị";
        SelectedCodes.Text = string.Join(Environment.NewLine, codes);
        Apply.IsEnabled = Devices.IsEnabled && codes.Length > 0;
        Preview.Text = Variants.SelectedItem is StockCheckItem item
            ? $"Tồn kho   {item.Stock} → {item.Stock + (Action == StockAction.Missing ? -codes.Length : codes.Length)}"
            : "";
    }

    private async void ApDungDieuChinh(object sender, RoutedEventArgs e)
    {
        if (!Apply.IsEnabled || Variants.SelectedItem is not StockCheckItem item) return;
        var codes = LayMaDaChon();
        if (codes.Length == 0) return;
        var action = Action;
        var operation = action == StockAction.Missing ? "Báo mất" : "Tìm lại";
        var question = $"{item.Label}\n{operation} {codes.Length} thiết bị?   {Preview.Text}\n"
            + string.Join(", ", codes.Take(6)) + (codes.Length > 6 ? $" … và {codes.Length - 6} mã khác" : "");
        if (MessageBox.Show(this, question, Title, MessageBoxButton.YesNo, MessageBoxImage.Warning,
            MessageBoxResult.No) != MessageBoxResult.Yes) return;
        Body.IsEnabled = false;
        try
        {
            Notice.Text = "Đang cập nhật trạng thái thiết bị…";
            await repository.DieuChinhTonKhoAsync(item, string.Join("\n", codes), action);
            InventoryChanged = true;
            await TaiLaiAsync($"Đã cập nhật {codes.Length} thiết bị. {Preview.Text}.");
        }
        catch (InvalidOperationException ex) { Notice.Text = ex.Message; }
        catch
        {
            InventoryChanged = true;
            KhoaChinhSua("Chưa xác định kết quả. Tải lại kho và kiểm tra từng mã trước khi thử lại.");
        }
        finally { Body.IsEnabled = true; }
    }
}
