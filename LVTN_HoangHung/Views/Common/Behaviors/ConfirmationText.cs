using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;

namespace LVTN_HoangHung.Views.Common.Behaviors;

// Giữ câu thông báo nguyên vẹn, chỉ nhấn đỏ trạng thái đích hoặc hành động xác nhận.
public static class ConfirmationText
{
    public static readonly DependencyProperty MessageProperty = DependencyProperty.RegisterAttached(
        "Message", typeof(string), typeof(ConfirmationText), new PropertyMetadata("", Changed));
    public static readonly DependencyProperty EmphasisProperty = DependencyProperty.RegisterAttached(
        "Emphasis", typeof(string), typeof(ConfirmationText), new PropertyMetadata("", Changed));
    public static readonly DependencyProperty ActionProperty = DependencyProperty.RegisterAttached(
        "Action", typeof(string), typeof(ConfirmationText), new PropertyMetadata("", Changed));
    public static readonly DependencyProperty IsConfirmationProperty = DependencyProperty.RegisterAttached(
        "IsConfirmation", typeof(bool), typeof(ConfirmationText), new PropertyMetadata(false, Changed));

    public static string GetMessage(DependencyObject element) => (string)element.GetValue(MessageProperty);
    public static void SetMessage(DependencyObject element, string value) => element.SetValue(MessageProperty, value);
    public static string GetEmphasis(DependencyObject element) => (string)element.GetValue(EmphasisProperty);
    public static void SetEmphasis(DependencyObject element, string value) => element.SetValue(EmphasisProperty, value);
    public static string GetAction(DependencyObject element) => (string)element.GetValue(ActionProperty);
    public static void SetAction(DependencyObject element, string value) => element.SetValue(ActionProperty, value);
    public static bool GetIsConfirmation(DependencyObject element) => (bool)element.GetValue(IsConfirmationProperty);
    public static void SetIsConfirmation(DependencyObject element, bool value) => element.SetValue(IsConfirmationProperty, value);

    private static void Changed(DependencyObject element, DependencyPropertyChangedEventArgs e)
    {
        if (element is not TextBlock block) return;
        var message = GetMessage(block) ?? "";
        var emphasis = GetEmphasis(block) ?? "";
        var index = -1;
        if (emphasis.Length > 0)
            index = message.LastIndexOf(emphasis, StringComparison.OrdinalIgnoreCase);
        else if (GetIsConfirmation(block))
            (index, emphasis) = FindAction(message, GetAction(block) ?? "");

        block.Inlines.Clear();
        if (index < 0)
        {
            block.Inlines.Add(new Run(message));
            return;
        }
        block.Inlines.Add(new Run(message[..index]));
        block.Inlines.Add(new Run(message.Substring(index, emphasis.Length))
        {
            Foreground = block.TryFindResource("DangerBrush") as Brush ?? Brushes.Red,
            FontWeight = FontWeights.SemiBold
        });
        block.Inlines.Add(new Run(message[(index + emphasis.Length)..]));
    }

    private static (int Index, string Text) FindAction(string message, string action)
    {
        string[] states = { "Chưa thanh toán", "Đã thanh toán", "Ngừng sử dụng", "Đang sử dụng", "Ngừng hợp tác", "Đang hợp tác", "Ngừng kinh doanh", "Đang kinh doanh", "Đã xác nhận", "Đã hủy" };
        var transition = message.LastIndexOf(" sang ", StringComparison.OrdinalIgnoreCase);
        if (transition >= 0)
        {
            foreach (var state in states)
            {
                var index = message.IndexOf(state, transition, StringComparison.OrdinalIgnoreCase);
                if (index >= 0) return (index, state);
            }
        }
        foreach (var candidate in new[] { "Ngừng hợp tác", "Hợp tác lại", "Ngừng sử dụng", "Ngừng kinh doanh", "Sử dụng lại", "Xóa", "Bỏ thay đổi", "Xác nhận nhập" })
        {
            if (!action.Contains(candidate, StringComparison.OrdinalIgnoreCase)) continue;
            var index = message.IndexOf(candidate, StringComparison.OrdinalIgnoreCase);
            if (index >= 0) return (index, candidate);
        }
        return (-1, "");
    }
}
