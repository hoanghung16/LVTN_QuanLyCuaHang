using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Media3D;

namespace LVTN_HoangHung.Views.Common.Behaviors;

// Bảng/ô nhập hết vùng cuộn thì chuyển con lăn về trang, tránh các điểm cuộn bị đứng.
public static class MouseWheelScrollBehavior
{
    public static readonly DependencyProperty IsEnabledProperty = DependencyProperty.RegisterAttached(
        "IsEnabled", typeof(bool), typeof(MouseWheelScrollBehavior),
        new PropertyMetadata(false, OnIsEnabledChanged));

    public static bool GetIsEnabled(DependencyObject element) => (bool)element.GetValue(IsEnabledProperty);
    public static void SetIsEnabled(DependencyObject element, bool value) => element.SetValue(IsEnabledProperty, value);

    private static void OnIsEnabledChanged(DependencyObject element, DependencyPropertyChangedEventArgs e)
    {
        if (element is not ScrollViewer viewer)
            return;
        if ((bool)e.OldValue)
            viewer.PreviewMouseWheel -= OnPreviewMouseWheel;
        if ((bool)e.NewValue)
            viewer.PreviewMouseWheel += OnPreviewMouseWheel;
    }

    private static void OnPreviewMouseWheel(object sender, MouseWheelEventArgs e)
    {
        if (e.Handled || e.Delta == 0 || sender is not ScrollViewer page)
            return;

        // Giữ cuộn riêng cho bảng hoặc textarea còn nội dung theo hướng đang cuộn.
        for (var node = e.OriginalSource as DependencyObject; node != null && node != page; node = Parent(node))
        {
            if (node is ScrollViewer inner && CanScroll(inner, e.Delta))
                return;
        }

        if (!CanScroll(page, e.Delta))
            return;
        var lines = SystemParameters.WheelScrollLines;
        if (lines == 0)
            return;
        var distance = lines < 0 ? page.ViewportHeight : lines * 16.0;
        page.ScrollToVerticalOffset(page.VerticalOffset - e.Delta / 120.0 * distance);
        e.Handled = true;
    }

    private static bool CanScroll(ScrollViewer viewer, int delta) =>
        viewer.VerticalScrollBarVisibility != ScrollBarVisibility.Disabled && viewer.ScrollableHeight > 0 &&
        (delta > 0 ? viewer.VerticalOffset > 0.1 : viewer.VerticalOffset < viewer.ScrollableHeight - 0.1);

    private static DependencyObject? Parent(DependencyObject node) => node switch
    {
        Visual or Visual3D => VisualTreeHelper.GetParent(node),
        FrameworkContentElement content => content.Parent,
        _ => LogicalTreeHelper.GetParent(node)
    };
}
