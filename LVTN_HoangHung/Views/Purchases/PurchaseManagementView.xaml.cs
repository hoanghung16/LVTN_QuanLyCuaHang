using System.ComponentModel;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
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
            await vm.LoadAsync();
        };
        PreviewKeyDown += (_, e) =>
        {
            if (e.Key == Key.Escape && vm.HasDialog && vm.IsIdle)
            {
                vm.CloseDialogCommand.Execute(null);
                e.Handled = true;
            }
        };
    }

    private void ReceiptDate_Error(object? sender, DatePickerDateValidationErrorEventArgs e)
    {
        e.ThrowException = false;
        if (DataContext is PurchaseManagementViewModel vm)
        {
            vm.ReceiptDate = null;
            vm.Feedback = "Ngày nhập không hợp lệ. Hãy chọn ngày từ lịch hoặc nhập theo định dạng ngày/tháng/năm.";
        }
    }
}

public sealed class PurchasePaidIndexConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture) => value is true ? 1 : 0;
    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => value is int index && index == 1;
}

public sealed class PurchaseInverseBoolConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture) => value is not true;
    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => value is not true;
}
