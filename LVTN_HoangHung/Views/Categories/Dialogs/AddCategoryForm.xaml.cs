using System.Windows;
using System.Windows.Controls;

namespace LVTN_HoangHung.Views.Categories.Dialogs;
// Khởi tạo form và xử lý các sự kiện giao diện của dialog.
public partial class AddCategoryForm : UserControl
{
    public event RoutedEventHandler? SaveRequested;
    public event RoutedEventHandler? CancelRequested;
    public Func<string, bool>? IsDuplicate { get; set; }

    private bool _isInitialized;
    public AddCategoryForm()
    {
        InitializeComponent();
        _isInitialized = true;
        IsVisibleChanged += (_, _) => ValidateInputs();
        ValidateInputs();
    }

    private void Input_Changed(object sender, TextChangedEventArgs e) => ValidateInputs();
    private void Status_Changed(object sender, SelectionChangedEventArgs e) => ValidateInputs();
    private void ValidateInputs()
    {
        if (!_isInitialized)
            return;
        if (NewCategoryName is null || NewCategoryDescription is null || NewCategoryError is null || NewCategoryNameError is null || NewCategoryDescriptionError is null || SaveButton is null || NewCategoryStatus is null)
            return;
        var name = NewCategoryName.Text.Trim();
        var nameError = LVTN_HoangHung.Validation.CategoryValidation.Name(name, IsDuplicate?.Invoke(name) == true);
        NewCategoryNameError.Text = nameError == "" ? "Tên hợp lệ · Tối đa 100 ký tự, không trùng danh mục đã có." : nameError;
        NewCategoryNameError.Foreground = (System.Windows.Media.Brush)FindResource(nameError == "" ? "SuccessBrush" : "DangerBrush");
        NewCategoryDescriptionError.Text = LVTN_HoangHung.Validation.CategoryValidation.Description(NewCategoryDescription.Text);
        var status = (NewCategoryStatus.SelectedItem as ComboBoxItem)?.Content.ToString();
        SaveButton.IsEnabled = nameError == "" && NewCategoryDescriptionError.Text == "" && LVTN_HoangHung.Validation.CategoryValidation.Status(status) == "";
        NewCategoryError.Visibility = Visibility.Collapsed;
    }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        ValidateInputs();
        if (SaveButton.IsEnabled)
            SaveRequested?.Invoke(this, e);
    }

    private void Cancel_Click(object sender, RoutedEventArgs e) => CancelRequested?.Invoke(this, e);
}
