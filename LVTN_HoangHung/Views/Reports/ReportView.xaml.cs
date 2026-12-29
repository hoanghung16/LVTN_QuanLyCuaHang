using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Threading;
using System.ComponentModel;
using System.Printing;
using LVTN_HoangHung.Services;
using LVTN_HoangHung.ViewModels;
using Microsoft.Win32;

namespace LVTN_HoangHung.Views.Reports;

public partial class ReportView : UserControl
{
    private readonly ReportViewModel viewModel;
    private readonly DispatcherTimer refreshTimer = new();

    public ReportView() : this(new ReportViewModel()) { }
    public ReportView(ReportViewModel viewModel, bool autoLoad = true)
    {
        InitializeComponent();
        this.viewModel = viewModel;
        DataContext = viewModel;
        refreshTimer.Tick += async (_, _) =>
        {
            refreshTimer.Stop();
            if (!viewModel.MatchesApplied || viewModel.Error.Length > 0)
                await viewModel.TaiDuLieuAsync();
        };
        Loaded += async (_, _) =>
        {
            viewModel.PropertyChanged += XuLyThayDoiBoLoc;
            if (autoLoad) await viewModel.TaiDuLieuAsync();
        };
        Unloaded += (_, _) =>
        {
            refreshTimer.Stop();
            viewModel.PropertyChanged -= XuLyThayDoiBoLoc;
            viewModel.HuyTaiDuLieu();
        };
        SizeChanged += (_, _) =>
        {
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

    private void XuLyThayDoiBoLoc(object? sender, PropertyChangedEventArgs e)
    {
        if (viewModel.IsBusy)
        {
            refreshTimer.Stop();
            return;
        }
        if (e.PropertyName is not (nameof(viewModel.From) or nameof(viewModel.To) or nameof(viewModel.Period)
            or nameof(viewModel.Brand) or nameof(viewModel.Category) or nameof(viewModel.Product)))
            return;
        // Gộp các thay đổi liên tiếp do chọn kỳ hoặc lọc lại danh sách sản phẩm.
        refreshTimer.Stop();
        refreshTimer.Interval = TimeSpan.FromMilliseconds(e.PropertyName is nameof(viewModel.From) or nameof(viewModel.To) ? 500 : 50);
        refreshTimer.Start();
    }

    private void MetricsGrid_SizeChanged(object sender, SizeChangedEventArgs e)
    {
        ((UniformGrid)sender).Columns = e.NewSize.Width < 860 ? 2 : 4;
    }

    private void XuLyChonLoaiBaoCao(object sender, SelectionChangedEventArgs e)
    {
        if (IsLoaded && e.AddedItems.Count > 0)
            PageScroll.ScrollToTop();
    }

    private void Grid_AutoGeneratingColumn(object? sender, DataGridAutoGeneratingColumnEventArgs e)
    {
        if (e.Column is DataGridTextColumn column && column.Binding is Binding binding)
        {
            var numeric = e.PropertyType == typeof(decimal) || e.PropertyType == typeof(long) || e.PropertyType == typeof(int);
            binding.StringFormat = e.PropertyType == typeof(DateTime) ? "dd/MM/yyyy" : numeric ? "N0" : null;
            binding.ConverterCulture = System.Globalization.CultureInfo.GetCultureInfo("vi-VN");
            column.HeaderTemplate = (DataTemplate)FindResource("ReportHeaderText");
            column.HeaderStyle = (Style)FindResource(numeric ? "ReportNumberHeader" : "ReportHeader");
            column.ElementStyle = (Style)FindResource(numeric ? "ReportNumberText" : "ReportCellText");
            var (minimum, weight) = e.PropertyName switch
            {
                "Tên sản phẩm" => (148, 2.4),
                "Cấu hình" or "Sê-ri" => (115, 1.7),
                "Mã biến thể" or "Mã phiếu" => (92, 0.85),
                _ when e.PropertyType == typeof(int) => (90, 1.0),
                _ when e.PropertyType == typeof(decimal) => (122, 1.3),
                _ => (100, 1.0)
            };
            column.MinWidth = minimum;
            column.Width = new DataGridLength(weight, DataGridLengthUnitType.Star);
        }
    }

    private async void XuatBaoCao(object sender, RoutedEventArgs e)
    {
        if (!viewModel.CanOutput || viewModel.Data is not { } snapshot)
            return;
        var dialog = new SaveFileDialog { Filter = "Excel (*.xlsx)|*.xlsx", FileName = $"BaoCao_{snapshot.Filter.From:yyyyMMdd}_{snapshot.Filter.To:yyyyMMdd}.xlsx" };
        if (dialog.ShowDialog(Window.GetWindow(this)) != true)
            return;
        try
        {
            viewModel.Notices.Activity = "Đang xuất Excel…";
            IsEnabled = false;
            await Task.Run(() => ReportDocumentBuilder.XuatExcel(snapshot, dialog.FileName));
            MessageBox.Show(Window.GetWindow(this), "Đã xuất báo cáo Excel.", "Báo cáo", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception)
        {
            MessageBox.Show(Window.GetWindow(this), "Không xuất được Excel. Kiểm tra quyền ghi và đóng tệp nếu đang mở.", "Báo cáo", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
        finally
        {
            viewModel.Notices.Activity = null;
            IsEnabled = true;
        }
    }

    private void MoBanInBaoCao(object sender, RoutedEventArgs e)
    {
        if (!viewModel.CanOutput || viewModel.Data is not { } snapshot)
            return;
        var kind = viewModel.Kind;
        var preview = new DocumentViewer();
        try { preview.Document = ReportDocumentBuilder.TaoBanInBaoCao(snapshot, kind); }
        catch (Exception)
        {
            viewModel.Notices.PhatThongBao(NoticeKind.Error, "Không tạo được bản xem trước. Hãy tải lại báo cáo rồi thử in lại.");
            return;
        }
        preview.Loaded += (_, _) => preview.FitToWidth();
        var print = new Button { Content = "In báo cáo", Style = (Style)FindResource("AppPrimaryButton"), Margin = new Thickness(12) };
        var panel = new DockPanel();
        DockPanel.SetDock(print, Dock.Top);
        panel.Children.Add(print);
        panel.Children.Add(preview);
        var window = new Window { Title = "Xem trước báo cáo", Width = 1120, Height = 780, Owner = Window.GetWindow(this), Content = panel, WindowStartupLocation = WindowStartupLocation.CenterOwner };
        void InBaoCao()
        {
            try
            {
                var dialog = new PrintDialog();
                dialog.PrintTicket.PageOrientation = PageOrientation.Landscape;
                dialog.PrintTicket.PageMediaSize = new PageMediaSize(PageMediaSizeName.ISOA4);
                if (dialog.ShowDialog() != true)
                    return;
                var area = new Size(dialog.PrintableAreaWidth, dialog.PrintableAreaHeight);
                var document = ReportDocumentBuilder.TaoBanInBaoCao(snapshot, kind, area);
                dialog.PrintDocument(document.DocumentPaginator, "Báo cáo " + kind);
                MessageBox.Show(window, "Đã gửi lệnh in báo cáo.", "In báo cáo", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception)
            {
                MessageBox.Show(window, "Không in được báo cáo. Kiểm tra máy in và thử lại.", "Báo cáo", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }
        print.Click += (_, _) => InBaoCao();
        preview.CommandBindings.Add(new CommandBinding(ApplicationCommands.Print, (_, args) =>
        {
            args.Handled = true;
            InBaoCao();
        }));
        window.ShowDialog();
    }
}
