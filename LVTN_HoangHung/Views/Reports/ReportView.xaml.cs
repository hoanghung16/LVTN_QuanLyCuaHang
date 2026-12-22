using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using LVTN_HoangHung.Services;
using LVTN_HoangHung.ViewModels;
using Microsoft.Win32;

namespace LVTN_HoangHung.Views.Reports;

public partial class ReportView : UserControl
{
    private readonly ReportViewModel viewModel;

    public ReportView() : this(new ReportViewModel()) { }
    public ReportView(ReportViewModel viewModel, bool autoLoad = true)
    {
        InitializeComponent();
        this.viewModel = viewModel;
        DataContext = viewModel;
        Loaded += async (_, _) => { if (autoLoad) await viewModel.LoadAsync(); };
        Unloaded += (_, _) => viewModel.CancelLoading();
        SizeChanged += (_, _) =>
        {
            StatsGrid.Columns = ActualWidth < 1000 ? 2 : 4;
            Grid.SetRow(HeaderActions, ActualWidth < 720 ? 1 : 0);
            Grid.SetColumn(HeaderActions, ActualWidth < 720 ? 0 : 1);
            HeaderActions.HorizontalAlignment = ActualWidth < 720 ? HorizontalAlignment.Left : HorizontalAlignment.Right;
            var narrow = ActualWidth < 1000;
            Grid.SetRow(BrandCard, narrow ? 1 : 0);
            Grid.SetColumn(BrandCard, narrow ? 0 : 2);
            Grid.SetColumnSpan(BrandCard, narrow ? 3 : 1);
            Grid.SetColumnSpan(RevenueCard, narrow ? 3 : 1);
        };
    }

    private void Grid_AutoGeneratingColumn(object? sender, DataGridAutoGeneratingColumnEventArgs e)
    {
        if (e.Column is DataGridTextColumn column && column.Binding is Binding binding)
        {
            binding.StringFormat = e.PropertyType == typeof(DateTime) ? "dd/MM/yyyy" : e.PropertyType == typeof(decimal) || e.PropertyType == typeof(long) || e.PropertyType == typeof(int) ? "N0" : null;
            binding.ConverterCulture = System.Globalization.CultureInfo.GetCultureInfo("vi-VN");
            column.MinWidth = e.PropertyType == typeof(string) ? 150 : 115;
            column.Width = new DataGridLength(1, DataGridLengthUnitType.Star);
        }
    }

    private async void Export_Click(object sender, RoutedEventArgs e)
    {
        if (!viewModel.CanOutput || viewModel.Data is not { } snapshot)
            return;
        var dialog = new SaveFileDialog { Filter = "Excel (*.xlsx)|*.xlsx", FileName = $"BaoCao_{snapshot.Filter.From:yyyyMMdd}_{snapshot.Filter.To:yyyyMMdd}.xlsx" };
        if (dialog.ShowDialog(Window.GetWindow(this)) != true)
            return;
        try
        {
            IsEnabled = false;
            await Task.Run(() => ReportDocumentBuilder.Export(snapshot, dialog.FileName));
            MessageBox.Show(Window.GetWindow(this), "Đã xuất báo cáo Excel.", "Báo cáo", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception)
        {
            MessageBox.Show(Window.GetWindow(this), "Không xuất được Excel. Kiểm tra quyền ghi và đóng tệp nếu đang mở.", "Báo cáo", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
        finally
        {
            IsEnabled = true;
        }
    }

    private void Print_Click(object sender, RoutedEventArgs e)
    {
        if (!viewModel.CanOutput || viewModel.Data is not { } snapshot)
            return;
        var kind = viewModel.Kind;
        var preview = new FlowDocumentScrollViewer { Document = ReportDocumentBuilder.Create(snapshot, kind), IsToolBarVisible = true };
        var print = new Button { Content = "In báo cáo", Style = (Style)FindResource("AppPrimaryButton"), Margin = new Thickness(12) };
        var panel = new DockPanel();
        DockPanel.SetDock(print, Dock.Top);
        panel.Children.Add(print);
        panel.Children.Add(preview);
        var window = new Window { Title = "Xem trước báo cáo", Width = 1120, Height = 780, Owner = Window.GetWindow(this), Content = panel, WindowStartupLocation = WindowStartupLocation.CenterOwner };
        print.Click += (_, _) =>
        {
            try
            {
                var dialog = new PrintDialog();
                if (dialog.ShowDialog() != true)
                    return;
                var document = ReportDocumentBuilder.Create(snapshot, kind);
                document.PageWidth = dialog.PrintableAreaWidth;
                document.PageHeight = dialog.PrintableAreaHeight;
                dialog.PrintDocument(((IDocumentPaginatorSource)document).DocumentPaginator, "Báo cáo " + kind);
            }
            catch (Exception)
            {
                MessageBox.Show(window, "Không in được báo cáo. Kiểm tra máy in và thử lại.", "Báo cáo", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        };
        window.ShowDialog();
    }
}
