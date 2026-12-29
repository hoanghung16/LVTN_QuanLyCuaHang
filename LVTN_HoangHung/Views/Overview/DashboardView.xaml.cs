using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using LVTN_HoangHung.Items;
using LVTN_HoangHung.Services;
using LVTN_HoangHung.ViewModels;

namespace LVTN_HoangHung.Views.Overview;

public partial class DashboardView : UserControl
{
    private readonly DashboardViewModel viewModel;
    public event Action<DashboardNavigationRequest>? NavigationRequested;

    public DashboardView() : this(new DashboardViewModel()) { }
    public DashboardView(DashboardViewModel viewModel, bool autoLoad = true)
    {
        InitializeComponent();
        this.viewModel = viewModel;
        DataContext = viewModel;
        viewModel.NavigationRequested += request => NavigationRequested?.Invoke(request);
        SizeChanged += (_, _) => UpdateLayoutForWidth();
        Loaded += async (_, _) =>
        {
            UpdateLayoutForWidth();
            if (autoLoad)
            {
                AppSettingsStore.Instance.PropertyChanged += XuLyThayDoiCaiDat;
                await viewModel.TaiDuLieuAsync();
            }
        };
        Unloaded += (_, _) => { AppSettingsStore.Instance.PropertyChanged -= XuLyThayDoiCaiDat; viewModel.HuyTaiDuLieu(); };
    }

    private async void XuLyThayDoiCaiDat(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(AppSettingsStore.Current))
            await viewModel.TaiDuLieuAsync();
    }

    private void UpdateLayoutForWidth()
    {
        StatsGrid.Columns = ActualWidth < 1000 ? 2 : 4;
        var narrow = ActualWidth < 1180;
        SetCard(RevenueCard, 0, 0, narrow);
        SetCard(LowStockCard, narrow ? 1 : 0, narrow ? 0 : 2, narrow);
        SetCard(RecentCard, narrow ? 2 : 1, 0, narrow);
        SetCard(OperationsCard, narrow ? 3 : 1, narrow ? 0 : 2, narrow);
        var stackedHeader = ActualWidth < 820;
        Grid.SetRow(HeaderActions, stackedHeader ? 1 : 0);
        Grid.SetColumn(HeaderActions, stackedHeader ? 0 : 1);
        HeaderActions.HorizontalAlignment = stackedHeader ? HorizontalAlignment.Left : HorizontalAlignment.Right;
        HeaderActions.Margin = new Thickness(0, stackedHeader ? 14 : 0, 0, 0);
    }

    private static void SetCard(FrameworkElement card, int row, int column, bool span)
    {
        Grid.SetRow(card, row);
        Grid.SetColumn(card, column);
        Grid.SetColumnSpan(card, span ? 3 : 1);
    }
}
