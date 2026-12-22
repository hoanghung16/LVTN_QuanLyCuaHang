using System.Windows;
using System.Windows.Controls;
using LVTN_HoangHung.Items;

namespace LVTN_HoangHung.Views.Categories.Dialogs;

public partial class AddCategoryForm : UserControl
{
    public event RoutedEventHandler? SaveRequested;
    public event RoutedEventHandler? CancelRequested;
    public Func<string, bool>? IsDuplicate
    {
        get; set;
    }
    public CategoryItem FormDraft { get; } = new("", "", "", 0, 0, "Đang sử dụng");
    private bool initialized;

    public AddCategoryForm()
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
        NewCategoryName.GetBindingExpression(TextBox.TextProperty)?.UpdateSource();
        NewCategoryDescription.GetBindingExpression(TextBox.TextProperty)?.UpdateSource();
        NewCategoryStatus.GetBindingExpression(ComboBox.SelectedValueProperty)?.UpdateSource();
        FormDraft.Validate();
        SaveButton.IsEnabled = !FormDraft.HasErrors;
        NewCategoryError.Visibility = Visibility.Collapsed;
    }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        ValidateInputs();
        if (!FormDraft.HasErrors)
            SaveRequested?.Invoke(this, e);
    }

    private void Cancel_Click(object sender, RoutedEventArgs e) => CancelRequested?.Invoke(this, e);
}
