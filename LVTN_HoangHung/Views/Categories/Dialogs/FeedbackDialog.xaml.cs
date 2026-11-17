using System;
using System.Windows;
using System.Windows.Controls;

namespace LVTN_HoangHung.Views.Categories.Dialogs;
// Hiển thị thông báo, xác nhận thao tác và khôi phục focus sau khi đóng.
public partial class FeedbackDialog : UserControl
{
    public FeedbackDialog() => InitializeComponent();
    public Action? CancelAction
    {
        get; set;
    }

    private Action? _feedbackAction;
    private IInputElement? _feedbackFocus;
    public void Show(string title, string message, string detail, string confirm, Action? action, bool blocked = false)
    {
        _feedbackFocus = System.Windows.Input.Keyboard.FocusedElement;
        CancelAction = null;
        _feedbackAction = action;
        FeedbackTitle.Text = title;
        LVTN_HoangHung.Views.Common.Behaviors.ConfirmationText.SetIsConfirmation(FeedbackMessage, action != null);
        LVTN_HoangHung.Views.Common.Behaviors.ConfirmationText.SetAction(FeedbackMessage, confirm);
        LVTN_HoangHung.Views.Common.Behaviors.ConfirmationText.SetMessage(FeedbackMessage, message);
        FeedbackDetail.Text = detail;
        FeedbackConfirm.Content = confirm;
        FeedbackCancel.Visibility = action is null ? Visibility.Collapsed : Visibility.Visible;
        FeedbackNoteBox.Visibility = blocked ? Visibility.Visible : Visibility.Collapsed;
        FeedbackConfirm.Background = action is null ? (System.Windows.Media.Brush)FindResource("PrimaryBrush") : new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(201, 71, 71));
        this.Visibility = Visibility.Visible;
        System.Windows.Input.KeyboardNavigation.SetTabNavigation(this, System.Windows.Input.KeyboardNavigationMode.Cycle);
        if (action is null)
            FeedbackConfirm.Focus();
        else
            FeedbackCancel.Focus();
    }

    private void Cancel_Click(object sender, RoutedEventArgs e)
    {
        var cancel = CancelAction;
        CancelAction = null;
        cancel?.Invoke();
        this.Visibility = Visibility.Collapsed;
        _feedbackAction = null;
        _feedbackFocus?.Focus();
    }

    private void Confirm_Click(object sender, RoutedEventArgs e)
    {
        var action = _feedbackAction;
        CancelAction = null;
        Cancel_Click(sender, e);
        action?.Invoke();
    }
}
