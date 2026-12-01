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
        this.viewModel = viewModel; DataContext = viewModel;
        if (loadOnOpen) Loaded += async (_, _) => await viewModel.LoadAsync();
        viewModel.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(viewModel.HasDetails))
            {
                DetailsColumn.Width = viewModel.HasDetails ? new GridLength(1, GridUnitType.Star) : new GridLength(0);
                DetailsColumn.MinWidth = viewModel.HasDetails ? 320 : 0;
                DetailsGap.Width = new GridLength(viewModel.HasDetails ? 20 : 0);
            }
            if (e.PropertyName == nameof(viewModel.IsDialogOpen))
            {
                if (viewModel.IsDialogOpen) { previousFocus = Keyboard.FocusedElement; Dispatcher.BeginInvoke(() => FeedbackOverlay.FocusConfirm()); }
                else previousFocus?.Focus();
            }
        };
        PreviewKeyDown += (_, e) =>
        {
            if (e.Key != Key.Escape || viewModel.IsBusy) return;
            if (viewModel.IsDialogOpen) viewModel.CloseDialogCommand.Execute(null);
            else if (viewModel.IsEditing) viewModel.CancelCommand.Execute(null);
            else viewModel.CloseDetailsCommand.Execute(null);
            e.Handled = true;
        };
    }
}
