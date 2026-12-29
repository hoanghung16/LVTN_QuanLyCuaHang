using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using LVTN_HoangHung.ViewModels;

namespace LVTN_HoangHung.Views.Promotions;

public partial class PromotionManagementView : UserControl
{
    private readonly PromotionManagementViewModel viewModel;
    private IInputElement? previousFocus;

    public PromotionManagementView() : this(new PromotionManagementViewModel()) { }
    public PromotionManagementView(PromotionManagementViewModel viewModel, bool loadOnOpen = true)
    {
        InitializeComponent();
        this.viewModel = viewModel;
        DataContext = viewModel;
        if (loadOnOpen)
            Loaded += async (_, _) => await viewModel.TaiDuLieuAsync();
        viewModel.PropertyChanged += (_, e) =>
        {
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
            if (e.Key != Key.Escape || viewModel.IsBusy)
                return;
            if (viewModel.IsDialogOpen)
                viewModel.DongHopThoaiCommand.Execute(null);
            else if (viewModel.IsAddOpen || viewModel.IsPeriodOpen)
                viewModel.HuyCommand.Execute(null);
            else
                return;
            e.Handled = true;
        };
    }
}
