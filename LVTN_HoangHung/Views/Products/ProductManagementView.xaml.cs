using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using LVTN_HoangHung.ViewModels;

namespace LVTN_HoangHung.Views.Products;
// Nối sự kiện của ViewModel với chọn tệp, thông báo và focus giao diện.
public partial class ProductManagementView : UserControl
{
    readonly ProductManagementViewModel viewModel;
    public ProductManagementView() : this(new ProductManagementViewModel()) { }
    public ProductManagementView(ProductManagementViewModel viewModel, bool loadOnOpen = true)
    {
        this.viewModel = viewModel;
        InitializeComponent();
        DataContext = viewModel;
        viewModel.ChooseImageRequested += initial =>
        {
            var picker = new Microsoft.Win32.OpenFileDialog
            {
                Filter = "Ảnh|*.png;*.jpg;*.jpeg;*.webp;*.bmp;*.gif",
                CheckFileExists = true
            };
            if (picker.ShowDialog() == true)
                viewModel.SetChosenImage(picker.FileName, initial);
        };
        viewModel.EditRequested += () =>
        {
            DetailView.FocusName();
        };
        viewModel.FeedbackRequested += r => FeedbackOverlay.Show(r.Title, r.Message, r.Detail, r.Confirm, r.Action, r.Blocked);
        if (loadOnOpen) Loaded += async (_, _) => await viewModel.LoadAsync();
    }

    void CloseSpecification_Click(object sender, RoutedEventArgs e) => viewModel.CloseSpecificationCommand.Execute(null);
    void Grid_DoubleClick(object sender, MouseButtonEventArgs e)
    {
        var d = e.OriginalSource as DependencyObject;
        while (d != null)
        {
            if (d is DataGridRow)
            {
                DetailView.FocusName();
                return;
            }

            d = VisualTreeHelper.GetParent(d);
        }
    }

    void Export_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new Microsoft.Win32.SaveFileDialog
        {
            Filter = "CSV (*.csv)|*.csv",
            FileName = "Danh-sach-san-pham.csv"
        };
        if (dialog.ShowDialog() != true)
            return;
        try
        {
            System.IO.File.WriteAllLines(dialog.FileName, viewModel.ExportRows(), new System.Text.UTF8Encoding(true));
            viewModel.Feedback = "Đã xuất danh sách.";
        }
        catch (Exception)
        {
            viewModel.Feedback = "Không ghi được tệp. Vui lòng chọn vị trí khác.";
        }
    }
}
