using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace LVTN_HoangHung.Views.Common;

public sealed class ManagementDialog : ContentControl
{
    public static readonly DependencyProperty OwnerListProperty = DependencyProperty.Register(
        nameof(OwnerList), typeof(Selector), typeof(ManagementDialog));

    public Selector? OwnerList
    {
        get => (Selector?)GetValue(OwnerListProperty);
        set => SetValue(OwnerListProperty, value);
    }

    public static readonly DependencyProperty SaveCommandProperty = DependencyProperty.Register(
        nameof(SaveCommand), typeof(ICommand), typeof(ManagementDialog));

    public ICommand? SaveCommand
    {
        get => (ICommand?)GetValue(SaveCommandProperty);
        set => SetValue(SaveCommandProperty, value);
    }

    public static readonly DependencyProperty IsEditingProperty = DependencyProperty.Register(
        nameof(IsEditing), typeof(bool), typeof(ManagementDialog),
        new PropertyMetadata(false, (sender, _) => ((ManagementDialog)sender).FocusDialog()));

    public bool IsEditing
    {
        get => (bool)GetValue(IsEditingProperty);
        set => SetValue(IsEditingProperty, value);
    }

    public static readonly DependencyProperty IsAddingProperty = DependencyProperty.Register(
        nameof(IsAdding), typeof(bool), typeof(ManagementDialog));

    public bool IsAdding
    {
        get => (bool)GetValue(IsAddingProperty);
        set => SetValue(IsAddingProperty, value);
    }

    public ManagementDialog()
    {
        IsVisibleChanged += (_, _) =>
        {
            if (IsVisible)
                FocusDialog();
            else
                Dispatcher.InvokeAsync(RestoreFocus, DispatcherPriority.Input);
        };
    }

    private void RestoreFocus()
    {
        if (IsVisible || OwnerList is not { IsVisible: true, IsEnabled: true } list ||
            Keyboard.FocusedElement is UIElement { IsVisible: true, IsEnabled: true })
            return;

        if (list.SelectedItem is { } item && list.ItemContainerGenerator.ContainerFromItem(item) is Control row && row.Focus())
            return;
        list.Focus();
    }

    private void FocusDialog()
    {
        if (!IsVisible)
            return;

        // Đợi menu của dòng đóng và mẫu giao diện cập nhật xong.
        Dispatcher.InvokeAsync(() =>
        {
            if (!IsVisible || !IsEnabled || GetTemplateChild("Body") is not ScrollViewer body)
                return;
            body.ScrollToTop();
            if (IsEditing && FirstInput(body) is { } input)
            {
                input.Focus();
                input.SelectAll();
            }
            else
                ((Button)GetTemplateChild("Close")).Focus();
        }, DispatcherPriority.Input);
    }

    private static TextBox? FirstInput(DependencyObject parent)
    {
        if (parent is TextBox { IsReadOnly: false, IsEnabled: true, IsVisible: true } input)
            return input;
        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(parent); i++)
            if (FirstInput(VisualTreeHelper.GetChild(parent, i)) is { } child)
                return child;
        return null;
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.Key == Key.Escape && !e.Handled && GetTemplateChild("Close") is Button { IsEnabled: true } close)
        {
            close.Command.Execute(null);
            e.Handled = true;
        }
    }
}
