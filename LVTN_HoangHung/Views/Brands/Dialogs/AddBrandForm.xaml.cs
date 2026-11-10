using System.Windows;
using System.Windows.Controls;

namespace LVTN_HoangHung.Views.Brands.Dialogs;
// Khởi tạo form và xử lý các sự kiện giao diện của dialog.
public partial class AddBrandForm : UserControl
{
    public event RoutedEventHandler? SaveRequested;
    public event RoutedEventHandler? CancelRequested;
    public Func<string, bool>? IsDuplicate { get; set; }

    private bool _isInitialized;
    public AddBrandForm()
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
        if (NewBrandName is null || NewBrandDescription is null || NewBrandError is null || NewBrandNameError is null || NewBrandDescriptionError is null || SaveButton is null || NewBrandStatus is null)
            return;
        var name = NewBrandName.Text.Trim();
        var nameError = LVTN_HoangHung.Validation.BrandValidation.Name(name, IsDuplicate?.Invoke(name) == true);
        NewBrandNameError.Text = nameError == "" ? "Tên hợp lệ · Tối đa 100 ký tự, không trùng thương hiệu đã có." : nameError;
        NewBrandNameError.Foreground = (System.Windows.Media.Brush)FindResource(nameError == "" ? "SuccessBrush" : "DangerBrush");
        NewBrandDescriptionError.Text = LVTN_HoangHung.Validation.BrandValidation.Description(NewBrandDescription.Text);
        var status = (NewBrandStatus.SelectedItem as ComboBoxItem)?.Content.ToString();
        SaveButton.IsEnabled = nameError == "" && NewBrandDescriptionError.Text == "" && LVTN_HoangHung.Validation.BrandValidation.Status(status) == "";
        NewBrandError.Visibility = Visibility.Collapsed;
    }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        ValidateInputs();
        if (SaveButton.IsEnabled)
            SaveRequested?.Invoke(this, e);
    }

    private void Cancel_Click(object sender, RoutedEventArgs e) => CancelRequested?.Invoke(this, e);
}
