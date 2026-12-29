using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using Microsoft.Win32;
using LVTN_HoangHung.ViewModels;

namespace LVTN_HoangHung.Views.Settings;

public partial class SettingsView : UserControl
{
    private bool? isNarrow;

    public SettingsView() : this(new SettingsViewModel()) { }
    public SettingsView(SettingsViewModel viewModel)
    {
        InitializeComponent();
        DataContext = viewModel;
        viewModel.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(SettingsViewModel.Draft)) SePayTokenInput.Clear();
        };
        viewModel.PreviewInvoiceRequested += settings => new SampleInvoiceWindow(settings) { Owner = Window.GetWindow(this) }.ShowDialog();
        viewModel.ChooseLogoRequested += () =>
        {
            var picker = new OpenFileDialog { Filter = "Ảnh PNG, JPG|*.png;*.jpg;*.jpeg", CheckFileExists = true };
            if (picker.ShowDialog(Window.GetWindow(this)) == true)
                viewModel.DatLogo(picker.FileName);
        };
        Loaded += (_, _) => ResetScrollAfterLayout();
        SizeChanged += (_, _) =>
        {
            var narrow = ActualWidth < 950;
            if (isNarrow != narrow)
            {
                isNarrow = narrow;
                Grid.SetRow(InvoiceCards, narrow ? 1 : 0);
                Grid.SetColumn(InvoiceCards, narrow ? 0 : 2);
                Grid.SetColumnSpan(StoreCard, narrow ? 3 : 1);
                Grid.SetColumnSpan(InvoiceCards, narrow ? 3 : 1);
                InvoiceCards.Margin = new Thickness(0, narrow ? 20 : 0, 0, 0);
            }
            ResetScrollAfterLayout();
        };
    }

    private void NhapTokenSePay(object sender, RoutedEventArgs e)
    {
        if (DataContext is not SettingsViewModel vm) return;
        var token = SePayTokenInput.Password.Trim();
        try { vm.Draft.NewProtectedToken = token.Length == 0 ? "" : Services.SePayClient.BaoVe(token); }
        catch (System.Security.Cryptography.CryptographicException)
        {
            SePayTokenInput.Clear();
            vm.HasError = true;
            vm.Message = "Windows không mã hóa được token SePay. Hãy kiểm tra tài khoản Windows trước khi nhập lại.";
        }
    }

    private void ResetScrollAfterLayout() => Dispatcher.BeginInvoke(DispatcherPriority.Loaded, new Action(() =>
    {
        if (IsLoaded)
            SettingsScroller.ScrollToTop();
    }));

    private void SettingsScroller_RequestBringIntoView(object sender, RequestBringIntoViewEventArgs e)
    {
        // A whole card cannot fit in a short viewport. Bringing that container
        // into view can hide its heading; individual inputs still scroll normally.
        if (e.TargetObject is FrameworkElement target && SettingsScroller.ViewportHeight > 0 &&
            target.ActualHeight > SettingsScroller.ViewportHeight)
            e.Handled = true;
    }
}
