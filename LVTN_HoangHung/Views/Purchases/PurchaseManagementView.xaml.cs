using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using LVTN_HoangHung.ViewModels;

namespace LVTN_HoangHung.Views.Purchases;

public partial class PurchaseManagementView : UserControl
{
    private bool loaded;

    public PurchaseManagementView() : this(new PurchaseManagementViewModel()) { }
    public PurchaseManagementView(PurchaseManagementViewModel vm, bool loadOnOpen = true)
    {
        InitializeComponent();
        if (DesignerProperties.GetIsInDesignMode(this))
            return;
        DataContext = vm;
        IInputElement? previousFocus = null;
        vm.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(vm.IsEditorOpen))
                Dispatcher.BeginInvoke(() => PageScroll.ScrollToTop());
            if (e.PropertyName != nameof(vm.HasDialog))
                return;
            if (vm.HasDialog)
            {
                previousFocus = Keyboard.FocusedElement;
                Dispatcher.BeginInvoke(() => DialogOverlay.FocusFirstElement());
            }
            else
                previousFocus?.Focus();
        };
        Loaded += async (_, _) =>
        {
            if (loaded || !loadOnOpen)
                return;
            loaded = true;
            await vm.TaiDuLieuAsync();
        };
        PreviewKeyDown += (_, e) =>
        {
            if (e.Key == Key.Escape && vm.HasDialog && vm.IsIdle)
            {
                vm.DongHopThoaiCommand.Execute(null);
                e.Handled = true;
            }
        };
    }

    internal Task MoThanhToanTuDoiTacAsync(int receiptId, int supplierId)
    {
        // Lần mở từ đối tác đã tải dữ liệu, tránh tải song song trong Loaded.
        loaded = true;
        return ((PurchaseManagementViewModel)DataContext).MoThanhToanTuDoiTacAsync(receiptId, supplierId);
    }

    private void MoKiemKe(object sender, RoutedEventArgs e)
    {
        var dialog = new Dialogs.StockCheckWindow { Owner = Window.GetWindow(this) };
        dialog.ShowDialog();
    }

    private void MoDieuChinhTonKho(object sender, RoutedEventArgs e)
    {
        var dialog = new Dialogs.StockLossWindow { Owner = Window.GetWindow(this) };
        dialog.ShowDialog();
    }

    private void XuLyLoiNgayNhap(object? sender, DatePickerDateValidationErrorEventArgs e)
    {
        e.ThrowException = false;
        if (DataContext is PurchaseManagementViewModel vm)
        {
            vm.ReceiptDate = null;
            vm.Feedback = "Ngày nhập không hợp lệ. Hãy chọn ngày từ lịch hoặc nhập theo định dạng ngày/tháng/năm.";
        }
    }
}
