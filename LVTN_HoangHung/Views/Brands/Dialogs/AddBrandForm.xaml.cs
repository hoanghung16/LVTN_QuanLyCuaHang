using System.Windows;
using System.Windows.Controls;
using LVTN_HoangHung.Items;

namespace LVTN_HoangHung.Views.Brands.Dialogs;

public partial class AddBrandForm : UserControl
{
    public event RoutedEventHandler? SaveRequested;
    public event RoutedEventHandler? CancelRequested;
    public Func<string, bool>? IsDuplicate
    {
        get; set;
    }
    public BrandItem FormDraft { get; } = new("", "", "", 0, 0, "Đang sử dụng");
    private bool initialized;

    public AddBrandForm()
    {
        InitializeComponent();
        FormDraft.NameExists = name => IsDuplicate?.Invoke(name) == true;
        initialized = true;
        IsVisibleChanged += (_, _) => ValidateInputs();
        FormDraft.ErrorsChanged += (_, _) => SaveButton.IsEnabled = !FormDraft.HasErrors;
        ValidateInputs();
    }

    private void Input_Changed(object sender, TextChangedEventArgs e) => ValidateInputs();
    private void Status_Changed(object sender, SelectionChangedEventArgs e) => ValidateInputs();

    private void ValidateInputs()
    {
        if (!initialized)
            return;
        NewBrandName.GetBindingExpression(TextBox.TextProperty)?.UpdateSource();
        NewBrandDescription.GetBindingExpression(TextBox.TextProperty)?.UpdateSource();
        NewBrandStatus.GetBindingExpression(ComboBox.SelectedValueProperty)?.UpdateSource();
        FormDraft.Validate();
        SaveButton.IsEnabled = !FormDraft.HasErrors;
        NewBrandError.Visibility = Visibility.Collapsed;
    }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        ValidateInputs();
        if (!FormDraft.HasErrors)
            SaveRequested?.Invoke(this, e);
    }

    private void Cancel_Click(object sender, RoutedEventArgs e) => CancelRequested?.Invoke(this, e);
}
