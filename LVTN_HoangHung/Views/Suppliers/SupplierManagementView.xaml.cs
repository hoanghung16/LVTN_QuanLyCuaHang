using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using LVTN_HoangHung.ViewModels;

namespace LVTN_HoangHung.Views.Suppliers;

public partial class SupplierManagementView : UserControl
{
    private readonly SupplierManagementViewModel viewModel;
    private IInputElement? previousFocus;
    private IInputElement? addFocus;
    private IInputElement? receiptFocus;

    public SupplierManagementView() : this(new SupplierManagementViewModel()) { }
    public SupplierManagementView(SupplierManagementViewModel viewModel, bool loadOnOpen = true)
    {
        InitializeComponent();
        this.viewModel = viewModel;
        DataContext = viewModel;
        if (loadOnOpen)
            Loaded += async (_, _) => await viewModel.TaiDuLieuAsync();
        viewModel.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(viewModel.IsReceiptOpen))
            {
                if (viewModel.IsReceiptOpen)
                {
                    receiptFocus = Keyboard.FocusedElement;
                    Dispatcher.BeginInvoke(() => ReceiptOverlay.FocusClose());
                }
                else
                    receiptFocus?.Focus();
            }
            if (e.PropertyName == nameof(viewModel.IsAddOpen))
            {
                if (viewModel.IsAddOpen)
                {
                    addFocus = Keyboard.FocusedElement;
                    Dispatcher.BeginInvoke(() => AddOverlay.FocusName());
                }
                else
                    addFocus?.Focus();
            }
            if (e.PropertyName == nameof(viewModel.IsDialogOpen))
            {
                if (viewModel.IsDialogOpen)
                {
                    previousFocus = Keyboard.FocusedElement;
                    Dispatcher.BeginInvoke(() => FeedbackOverlay.FocusConfirm());
                }
                else
                    previousFocus?.Focus();
            }
        };
        PreviewKeyDown += (_, e) =>
        {
            if (e.Key == Key.Escape && viewModel.IsDialogOpen && !viewModel.IsBusy)
            {
                viewModel.DongHopThoaiCommand.Execute(null);
                e.Handled = true;
            }
            else if (e.Key == Key.Escape && viewModel.IsReceiptOpen && !viewModel.IsBusy)
            {
                viewModel.DongPhieuNhapCommand.Execute(null);
                e.Handled = true;
            }
            else if (e.Key == Key.Escape && viewModel.IsAddOpen && !viewModel.IsBusy)
            {
                viewModel.HuyThemCommand.Execute(null);
                e.Handled = true;
            }
        };
    }
}
