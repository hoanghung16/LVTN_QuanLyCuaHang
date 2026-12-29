using System.Windows;
using System.Windows.Controls;
using LVTN_HoangHung.ViewModels;

namespace LVTN_HoangHung.Views.Categories;

public partial class CategoryManagementView : UserControl
{
    private readonly CategoryManagementViewModel _viewModel;

    public CategoryManagementView() : this(true) { }

    public CategoryManagementView(bool loadOnOpen)
    {
        InitializeComponent();
        _viewModel = new CategoryManagementViewModel();
        _viewModel.FeedbackRequested += request =>
        {
            FeedbackOverlay.HienThongBao(request.Title, request.Message, request.Detail, request.Confirm, request.Action, request.Blocked);
            FeedbackOverlay.CancelAction = request.Cancel;
        };
        _viewModel.AddRequested += MoBieuMauThem;
        DialogOverlay.IsDuplicate = name => _viewModel.Categories.Any(b => b.Name.Equals(name, StringComparison.OrdinalIgnoreCase));
        DataContext = _viewModel;
        _viewModel.PropertyChanged += (_, args) =>
        {
            if (args.PropertyName == "CategorySummary")
                CapNhatBieuDoTonKho();
        };
        CapNhatBieuDoTonKho();
        if (loadOnOpen)
            Loaded += async (_, _) => await _viewModel.TaiDuLieuAsync();
    }

    private void CapNhatBieuDoTonKho()
    {
        StockChart.Children.Clear();
        StockChart.ColumnDefinitions.Clear();
        StockLegend.Children.Clear();
        var total = _viewModel.Categories.Sum(c => c.StockCount);
        string[] colors =
        {
            "#335CFF",
            "#8CA4FF",
            "#19A88A",
            "#F2AD49",
            "#9672D8",
            "#E47795"
        };
        var index = 0;
        foreach (var category in _viewModel.Categories.Where(c => c.StockCount > 0))
        {
            var color = (System.Windows.Media.Brush)new System.Windows.Media.BrushConverter().ConvertFromString(colors[index % colors.Length])!;
            StockChart.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(category.StockCount, GridUnitType.Star) });
            var segment = new Border
            {
                Background = color,
                CornerRadius = new CornerRadius(2),
                Margin = new Thickness(0, 0, 2, 0),
                ToolTip = $"{category.Name}: {category.StockCount} sản phẩm ({(double)category.StockCount / total:P0})"
            };
            Grid.SetColumn(segment, index++);
            StockChart.Children.Add(segment);
            StockLegend.Children.Add(new TextBlock { Text = $"● {category.Name}: {category.StockCount} sản phẩm ({(double)category.StockCount / total:P0})", Foreground = color, Margin = new Thickness(0, 0, 20, 8), FontSize = 12 });
        }

        StockTotal.Text = total == 0 ? "Chưa có sản phẩm tồn kho" : $"Tổng: {total} sản phẩm";
    }

    private void MoBieuMauThem()
    {
        DialogOverlay.NewCategoryError.Visibility = Visibility.Collapsed;
        DialogOverlay.NewCategoryStatus.SelectedIndex = 0;
        DialogOverlay.NewCategoryName.Clear();
        DialogOverlay.NewCategoryDescription.Clear();
        DialogOverlay.Visibility = Visibility.Visible;
        DialogOverlay.NewCategoryName.Focus();
    }

    private void DongHopThoai(object sender, RoutedEventArgs e) => DialogOverlay.Visibility = Visibility.Collapsed;

    private async void LuuDanhMucMoi(object sender, RoutedEventArgs e)
    {
        var status = (DialogOverlay.NewCategoryStatus.SelectedItem as ComboBoxItem)?.Content.ToString() ?? "";
        var error = await _viewModel.ThemDanhMucAsync(DialogOverlay.NewCategoryName.Text, DialogOverlay.NewCategoryDescription.Text, status);
        if (error is not null)
        {
            DialogOverlay.NewCategoryError.Text = error;
            DialogOverlay.NewCategoryError.Visibility = Visibility.Visible;
            DialogOverlay.NewCategoryName.Focus();
            return;
        }

        DialogOverlay.Visibility = Visibility.Collapsed;
        if (_viewModel.SelectedCategory is { } item)
            CategoryList.ScrollIntoView(item);
    }

    private void CategoryList_SizeChanged(object sender, SizeChangedEventArgs e)
    {
        if (CategoryList.View is not GridView view || view.Columns.Count != 6)
            return;
        // Chừa chỗ cho lề ô và thanh cuộn dọc.
        var available = Math.Max(0, e.NewSize.Width - 30);
        var fixedWidth = view.Columns.Where((_, index) => index != 1).Sum(column => column.Width);
        view.Columns[1].Width = Math.Max(80, available - fixedWidth);
    }
}
