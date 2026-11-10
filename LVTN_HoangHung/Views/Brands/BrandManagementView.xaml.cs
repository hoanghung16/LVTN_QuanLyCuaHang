using System.Windows;
using System.Windows.Controls;
using LVTN_HoangHung.ViewModels;

namespace LVTN_HoangHung.Views.Brands;
public partial class BrandManagementView : UserControl
{
    private readonly BrandManagementViewModel _viewModel;
    public BrandManagementView()
    {
        InitializeComponent();
        _viewModel = new BrandManagementViewModel();
        _viewModel.FeedbackRequested += request =>
        {
            FeedbackOverlay.Show(request.Title, request.Message, request.Detail, request.Confirm, request.Action, request.Blocked);
            FeedbackOverlay.CancelAction = request.Cancel;
        };
        _viewModel.AddRequested += OpenAddForm;
        _viewModel.EditRequested += () =>
        {
            EditName.Focus();
            EditName.SelectAll();
        };
        DialogOverlay.IsDuplicate = name => _viewModel.Brands.Any(b => b.Name.Equals(name, StringComparison.OrdinalIgnoreCase));
        DataContext = _viewModel;
        Loaded += async (_, _) => await _viewModel.LoadAsync();
    }

    private void OpenAddForm()
    {
        DialogOverlay.NewBrandError.Visibility = Visibility.Collapsed;
        DialogOverlay.NewBrandStatus.SelectedIndex = 0;
        DialogOverlay.NewBrandName.Clear();
        DialogOverlay.NewBrandDescription.Clear();
        DialogOverlay.Visibility = Visibility.Visible;
        DialogOverlay.NewBrandName.Focus();
    }

    private void CloseDialog_Click(object sender, RoutedEventArgs e) => DialogOverlay.Visibility = Visibility.Collapsed;
    private async void SaveNewBrand_Click(object sender, RoutedEventArgs e)
    {
        var status = (DialogOverlay.NewBrandStatus.SelectedItem as ComboBoxItem)?.Content.ToString() ?? "";
        var error = await _viewModel.AddBrandAsync(DialogOverlay.NewBrandName.Text, DialogOverlay.NewBrandDescription.Text, status);
        if (error is not null)
        {
            DialogOverlay.NewBrandError.Text = error;
            DialogOverlay.NewBrandError.Visibility = Visibility.Visible;
            DialogOverlay.NewBrandName.Focus();
            return;
        }

        DialogOverlay.Visibility = Visibility.Collapsed;
        if (_viewModel.SelectedBrand is { } item)
            BrandList.ScrollIntoView(item);
    }

    private void SearchBox_TextChanged(object sender, TextChangedEventArgs e) => UpdateSearchHint();
    private void SearchBox_FocusChanged(object sender, System.Windows.Input.KeyboardFocusChangedEventArgs e) => UpdateSearchHint();
    private void UpdateSearchHint()
    {
        if (SearchHint is null || SearchBox is null)
            return;
        SearchHint.Visibility = string.IsNullOrEmpty(SearchBox.Text) && !SearchBox.IsKeyboardFocusWithin ? Visibility.Visible : Visibility.Collapsed;
    }

    private void BrandList_SizeChanged(object sender, SizeChangedEventArgs e)
    {
        if (BrandList.View is not GridView view || view.Columns.Count != 5)
            return;
        var available = Math.Max(0, BrandList.ActualWidth - 30);
        view.Columns[0].Width = 78;
        view.Columns[2].Width = 92;
        view.Columns[3].Width = 80;
        view.Columns[4].Width = 128;
        view.Columns[1].Width = Math.Max(110, available - 378);
    }
}
