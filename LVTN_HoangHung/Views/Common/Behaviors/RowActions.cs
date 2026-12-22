using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;

namespace LVTN_HoangHung.Views.Common.Behaviors;

// Dùng chung cho DataGrid và ListView. Mỗi bảng giữ một menu, kể cả khi tái sử dụng dòng.
public static class RowActions
{
    private const string TriggerName = "RowActionButton";

    public static readonly DependencyProperty MenuProperty = DependencyProperty.RegisterAttached(
        "Menu", typeof(ContextMenu), typeof(RowActions), new PropertyMetadata(null, MenuChanged));

    public static ContextMenu? GetMenu(Selector list) => (ContextMenu?)list.GetValue(MenuProperty);

    public static void SetMenu(Selector list, ContextMenu value) => list.SetValue(MenuProperty, value);

    public static readonly DependencyProperty ViewCommandProperty = DependencyProperty.RegisterAttached(
        "ViewCommand", typeof(ICommand), typeof(RowActions), new PropertyMetadata(null, ViewCommandChanged));

    public static ICommand? GetViewCommand(Selector list) => (ICommand?)list.GetValue(ViewCommandProperty);

    public static void SetViewCommand(Selector list, ICommand value) => list.SetValue(ViewCommandProperty, value);

    private static void ViewCommandChanged(DependencyObject sender, DependencyPropertyChangedEventArgs e)
    {
        var list = (Selector)sender;
        list.MouseDoubleClick -= ViewRow;
        if (e.NewValue != null)
            list.MouseDoubleClick += ViewRow;
    }

    private static void ViewRow(object sender, MouseButtonEventArgs e)
    {
        var list = (Selector)sender;
        if (!IsDataRow(list, e) || GetViewCommand(list) is not { } command)
            return;

        var row = (FrameworkElement)ItemsControl.ContainerFromElement(list, (DependencyObject)e.OriginalSource);
        if (row.DataContext != list.SelectedItem || !command.CanExecute(null))
            return;
        e.Handled = true;
        command.Execute(null);
    }

    private static void MenuChanged(DependencyObject sender, DependencyPropertyChangedEventArgs e)
    {
        if (sender is not Selector list)
            return;

        if (e.OldValue != null)
        {
            list.RemoveHandler(ButtonBase.ClickEvent, new RoutedEventHandler(ButtonClicked));
            list.PreviewKeyDown -= KeyPressed;
            list.SelectionChanged -= SelectionChanged;
        }

        if (e.NewValue != null)
        {
            list.AddHandler(ButtonBase.ClickEvent, new RoutedEventHandler(ButtonClicked));
            list.PreviewKeyDown += KeyPressed;
            list.SelectionChanged += SelectionChanged;
        }
    }

    private static void SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (sender == e.OriginalSource && GetMenu((Selector)sender) is { IsOpen: true } menu)
            menu.IsOpen = false;
    }

    private static void ButtonClicked(object sender, RoutedEventArgs e)
    {
        if (e.OriginalSource is Button { Name: TriggerName } button)
        {
            e.Handled = true;
            Open((Selector)sender, button);
        }
    }

    private static void KeyPressed(object sender, KeyEventArgs e)
    {
        var list = (Selector)sender;
        var key = e.Key == Key.System ? e.SystemKey : e.Key;
        var shortcut = key == Key.Apps || (key == Key.F10 && Keyboard.Modifiers == ModifierKeys.Shift);
        if (!shortcut && e.Key is not (Key.Enter or Key.Space))
            return;

        if (e.OriginalSource is Button { Name: TriggerName } focused)
        {
            e.Handled = true;
            Open(list, focused);
            return;
        }

        var current = list is DataGrid grid ? grid.CurrentItem ?? grid.SelectedItem : list.SelectedItem;
        if (list.ItemContainerGenerator.ContainerFromItem(current) is not FrameworkElement row)
            return;

        var button = FindButton(row);
        if (button == null || !button.IsEnabled)
            return;

        var inActionCell = list is DataGrid table &&
            table.CurrentColumn?.GetCellContent(current)?.IsAncestorOf(button) == true;
        if (!shortcut && !inActionCell)
            return;

        e.Handled = true;
        Open(list, button);
    }

    private static Button? FindButton(DependencyObject parent)
    {
        if (parent is Button { Name: TriggerName } button)
            return button;

        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(parent); i++)
        {
            if (FindButton(VisualTreeHelper.GetChild(parent, i)) is { } child)
                return child;
        }

        return null;
    }

    private static void Open(Selector list, Button button)
    {
        if (!button.IsEnabled || button.DataContext is not { } item || GetMenu(list) is not { } menu)
            return;

        // Chọn đúng đối tượng trước khi tính trạng thái lệnh.
        list.SetCurrentValue(Selector.SelectedItemProperty, item);
        list.UpdateLayout();
        if (list.SelectedItem != item || button.DataContext != item || !button.IsVisible)
            return;

        button.BringIntoView();
        menu.DataContext = list.DataContext;
        menu.Tag = item;
        menu.PlacementTarget = button;
        menu.IsOpen = true;
    }

    public static bool IsDataRow(Selector grid, MouseButtonEventArgs e)
    {
        if (e.ChangedButton != MouseButton.Left || e.OriginalSource is not DependencyObject source)
            return false;

        if (ItemsControl.ContainerFromElement(grid, source) is not (DataGridRow or ListViewItem))
            return false;

        return source is not Visual visual || FindParentButton(visual) == null;
    }

    private static ButtonBase? FindParentButton(Visual node)
    {
        for (DependencyObject? current = node; current != null && current is not (DataGridRow or ListViewItem);
             current = VisualTreeHelper.GetParent(current))
        {
            if (current is ButtonBase button)
                return button;
        }

        return null;
    }
}
