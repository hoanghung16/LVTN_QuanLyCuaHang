using System.Windows;
using System.Windows.Controls;
using LVTN_HoangHung.ViewModels;

namespace LVTN_HoangHung.Views.Brands;

public partial class BrandManagementView : UserControl
{
    private readonly BrandManagementViewModel _viewModel;

    public BrandManagementView() : this(true) { }

    public BrandManagementView(bool loadOnOpen)
    {
        InitializeComponent();
        _viewModel = new BrandManagementViewModel();
        _viewModel.FeedbackRequested += request =>
        {
            FeedbackOverlay.HienThongBao(request.Title, request.Message, request.Detail, request.Confirm, request.Action, request.Blocked);
            FeedbackOverlay.CancelAction = request.Cancel;
        };
        _viewModel.AddRequested += MoBieuMauThem;
        DialogOverlay.IsDuplicate = name => _viewModel.Brands.Any(b => b.Name.Equals(name, StringComparison.OrdinalIgnoreCase));
        DataContext = _viewModel;
        if (loadOnOpen)
            Loaded += async (_, _) => await _viewModel.TaiDuLieuAsync();
    }

    private void MoBieuMauThem()
    {
        DialogOverlay.NewBrandError.Visibility = Visibility.Collapsed;
        DialogOverlay.NewBrandStatus.SelectedIndex = 0;
        DialogOverlay.NewBrandName.Clear();
        DialogOverlay.NewBrandDescription.Clear();
        DialogOverlay.Visibility = Visibility.Visible;
        DialogOverlay.NewBrandName.Focus();
    }

    private void DongHopThoai(object sender, RoutedEventArgs e) => DialogOverlay.Visibility = Visibility.Collapsed;

    private async void LuuThuongHieuMoi(object sender, RoutedEventArgs e)
    {
        var status = (DialogOverlay.NewBrandStatus.SelectedItem as ComboBoxItem)?.Content.ToString() ?? "";
        var error = await _viewModel.ThemThuongHieuAsync(DialogOverlay.NewBrandName.Text, DialogOverlay.NewBrandDescription.Text, status);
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

    private void BrandList_SizeChanged(object sender, SizeChangedEventArgs e)
    {
        if (BrandList.View is not GridView view || view.Columns.Count != 6)
            return;
        // Chừa chỗ cho lề ô và thanh cuộn dọc.
        var available = Math.Max(0, e.NewSize.Width - 30);
        var fixedWidth = view.Columns.Where((_, index) => index != 1).Sum(column => column.Width);
        view.Columns[1].Width = Math.Max(80, available - fixedWidth);
    }
}
