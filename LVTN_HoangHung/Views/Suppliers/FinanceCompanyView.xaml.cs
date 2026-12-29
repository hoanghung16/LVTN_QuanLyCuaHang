using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using LVTN_HoangHung.ViewModels;

namespace LVTN_HoangHung.Views.Suppliers;

public partial class FinanceCompanyView : UserControl
{
    private IInputElement? previousFocus;

    public FinanceCompanyView()
    {
        InitializeComponent();
        Loaded += async (_, _) =>
        {
            if (DataContext is FinanceCompanyViewModel { CanBrowse: true } vm)
                await vm.TaiLaiCommand.ExecuteAsync(null);
        };
        FeedbackOverlay.IsVisibleChanged += (_, _) =>
        {
            if (FeedbackOverlay.IsVisible)
            {
                previousFocus = Keyboard.FocusedElement;
                Dispatcher.BeginInvoke(() => FeedbackOverlay.FocusConfirm());
            }
            else if (IsVisible)
                Dispatcher.BeginInvoke(() =>
                {
                    if (previousFocus?.Focus() != true && CompanyList.IsEnabled)
                        CompanyList.Focus();
                });
        };
    }

    protected override void OnPreviewKeyDown(KeyEventArgs e)
    {
        base.OnPreviewKeyDown(e);
        if (e.Key == Key.Escape && DataContext is FinanceCompanyViewModel { IsDialogOpen: true } vm)
        {
            vm.DongHopThoaiCommand.Execute(null);
            e.Handled = true;
        }
    }
}
