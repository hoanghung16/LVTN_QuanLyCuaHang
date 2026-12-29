using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Globalization;
using LVTN_HoangHung.Validation;

namespace LVTN_HoangHung.Views.Common.Behaviors;

// Kiểm tra cả giá trị chưa thay đổi: mở form, thay bản nhập và rời ô.
public static class FormValidation
{
    public static readonly DependencyProperty IsEnabledProperty = DependencyProperty.RegisterAttached(
        "IsEnabled", typeof(bool), typeof(FormValidation), new PropertyMetadata(false, Changed));
    private static readonly DependencyProperty IsRestoringDateProperty = DependencyProperty.RegisterAttached(
        "IsRestoringDate", typeof(bool), typeof(FormValidation), new PropertyMetadata(false));

    public static bool GetIsEnabled(DependencyObject element) => (bool)element.GetValue(IsEnabledProperty);
    public static void SetIsEnabled(DependencyObject element, bool value) => element.SetValue(IsEnabledProperty, value);

    private static void Changed(DependencyObject sender, DependencyPropertyChangedEventArgs e)
    {
        if (sender is not FrameworkElement element) return;
        if ((bool)e.NewValue)
        {
            element.Loaded += Validate;
            element.IsVisibleChanged += VisibilityChanged;
            element.DataContextChanged += ContextChanged;
            element.IsEnabledChanged += ContextChanged;
            element.LostKeyboardFocus += Validate;
            element.AddHandler(Binding.TargetUpdatedEvent, new EventHandler<DataTransferEventArgs>(TargetUpdated));
            if (element is DatePicker date)
            {
                date.DateValidationError += XuLyLoiNgay;
                date.SelectedDateChanged += DateChanged;
                date.AddHandler(TextBoxBase.TextChangedEvent, new TextChangedEventHandler(DateTextChanged));
            }
        }
        else
        {
            element.Loaded -= Validate;
            element.IsVisibleChanged -= VisibilityChanged;
            element.DataContextChanged -= ContextChanged;
            element.IsEnabledChanged -= ContextChanged;
            element.LostKeyboardFocus -= Validate;
            element.RemoveHandler(Binding.TargetUpdatedEvent, new EventHandler<DataTransferEventArgs>(TargetUpdated));
            if (element is DatePicker date)
            {
                date.DateValidationError -= XuLyLoiNgay;
                date.SelectedDateChanged -= DateChanged;
                date.RemoveHandler(TextBoxBase.TextChangedEvent, new TextChangedEventHandler(DateTextChanged));
            }
        }
    }

    private static void Validate(object sender, RoutedEventArgs e) => KiemTraDuLieuNhap((FrameworkElement)sender);
    private static void VisibilityChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        if ((bool)e.NewValue) KiemTraDuLieuNhap((FrameworkElement)sender);
    }
    private static void ContextChanged(object sender, DependencyPropertyChangedEventArgs e) => KiemTraDuLieuNhap((FrameworkElement)sender);
    private static void TargetUpdated(object? sender, DataTransferEventArgs e)
    {
        if (sender is FrameworkElement element && ReferenceEquals(e.TargetObject, element)) KiemTraDuLieuNhap(element);
    }

    private static void KiemTraDuLieuNhap(FrameworkElement element)
    {
        if (!element.IsVisible || !element.IsEnabled || element is TextBox { IsReadOnly: true }) return;
        var property = element switch
        {
            TextBox => TextBox.TextProperty,
            DatePicker => DatePicker.SelectedDateProperty,
            Selector => Selector.SelectedValueProperty,
            _ => null
        };
        if (property == null) return;
        var binding = element.GetBindingExpression(property);
        if (binding == null && element is Selector) binding = element.GetBindingExpression(Selector.SelectedItemProperty);
        if (binding?.ResolvedSource is FormModel form) form.KiemTraHopLe();
    }

    private sealed class DateTextRule : ValidationRule
    {
        public override ValidationResult Validate(object value, CultureInfo cultureInfo) => ValidationResult.ValidResult;
    }

    private static void XuLyLoiNgay(object? sender, DatePickerDateValidationErrorEventArgs e)
    {
        e.ThrowException = false;
        if (sender is DatePicker date && date.GetBindingExpression(DatePicker.SelectedDateProperty) is { } binding)
        {
            // DatePicker tự phục hồi ngày cũ sau lỗi parse; giữ thông báo qua bước phục hồi đó.
            date.SetValue(IsRestoringDateProperty, true);
            date.Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.ContextIdle,
                new Action(() => date.ClearValue(IsRestoringDateProperty)));
            System.Windows.Controls.Validation.MarkInvalid(binding, new ValidationError(new DateTextRule(), binding,
                "Ngày không hợp lệ. Nhập theo dd/MM/yyyy hoặc chọn từ lịch.", e.Exception));
        }
    }

    private static void DateChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (sender is DatePicker date)
        {
            if (!(bool)date.GetValue(IsRestoringDateProperty)) XoaLoiNhapNgay(date);
            KiemTraDuLieuNhap(date);
        }
    }

    private static void DateTextChanged(object sender, TextChangedEventArgs e)
    {
        if (sender is DatePicker date && !(bool)date.GetValue(IsRestoringDateProperty) && e.OriginalSource is DatePickerTextBox text &&
            (string.IsNullOrWhiteSpace(text.Text) || DateTime.TryParse(text.Text, CultureInfo.GetCultureInfo("vi-VN"), DateTimeStyles.None, out _)))
            XoaLoiNhapNgay(date);
    }

    private static void XoaLoiNhapNgay(DatePicker date)
    {
        if (date.GetBindingExpression(DatePicker.SelectedDateProperty) is { ValidationError.RuleInError: DateTextRule } binding)
            System.Windows.Controls.Validation.ClearInvalid(binding);
    }
}
