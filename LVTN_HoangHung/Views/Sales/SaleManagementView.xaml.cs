using LVTN_HoangHung.Views.Common.Behaviors;
using LVTN_HoangHung.Configuration;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Threading;
using LVTN_HoangHung.Items;
using LVTN_HoangHung.Services;
using LVTN_HoangHung.ViewModels;

namespace LVTN_HoangHung.Views.Sales;

public partial class SaleManagementView : UserControl
{
    private readonly SaleManagementViewModel viewModel;
    private IInputElement? previousFocus;
    private IInputElement? focusOutsideFeedback;
    private bool pendingDashboardHistory;
    private int? dashboardInvoiceId;
    private CancellationTokenSource? sePaySession;

    private async void TheoDoiSePay(object sender, RoutedEventArgs e)
    {
        sePaySession?.Cancel();
        viewModel.SePayMessage = "";
        if (!AppSettingsStore.Instance.Current.SePayEnabled) return;
        using var session = new CancellationTokenSource();
        sePaySession = session;
        try
        {
            while (!session.IsCancellationRequested)
            {
                await Task.Delay(TimeSpan.FromSeconds(5), session.Token);
                await viewModel.DoiChieuSePayAsync(SePayClient.Live, AppSettingsStore.Instance.Current, session.Token);
            }
        }
        catch (OperationCanceledException) when (session.IsCancellationRequested) { }
        finally { if (sePaySession == session) sePaySession = null; }
    }

    public SaleManagementView() : this(new SaleManagementViewModel()) { }
    public SaleManagementView(SaleManagementViewModel viewModel, bool autoLoad = true)
    {
        InitializeComponent();
        this.viewModel = viewModel;
        DataContext = viewModel;
        if (autoLoad)
        {
            Loaded += TheoDoiSePay;
            Unloaded += (_, _) => sePaySession?.Cancel();
        }
        SizeChanged += (_, _) => UpdateResponsiveLayout();
        Loaded += (_, _) => UpdateResponsiveLayout();
        SalesScroller.SizeChanged += (_, _) => UpdateResponsiveLayout();
        if (autoLoad)
            Loaded += async (_, _) =>
        {
            await viewModel.TaiDuLieuAsync();
            if (pendingDashboardHistory && !viewModel.IsBusy && viewModel.Notices.LoadError == null)
            {
                pendingDashboardHistory = false;
                await viewModel.MoLichSuTuTongQuanAsync(dashboardInvoiceId);
            }
        };
        GotKeyboardFocus += (_, e) =>
        {
            if (!viewModel.IsBusy && !viewModel.IsDialogOpen)
                focusOutsideFeedback = e.NewFocus;
        };
        viewModel.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(viewModel.IsDialogOpen))
            {
                var returnFocus = focusOutsideFeedback;
                Dispatcher.InvokeAsync(() =>
                {
                    if (viewModel.IsDialogOpen && viewModel.IsIdle)
                        FeedbackOverlay.FocusConfirm();
                    else if (!viewModel.IsDialogOpen && viewModel.IsIdle)
                    {
                        if (viewModel.CanEdit && viewModel.NeedsSerial && (returnFocus == ScanButton || returnFocus == SerialBox))
                        {
                            SerialBox.Focus();
                            SerialBox.SelectAll();
                        }
                        else
                            returnFocus?.Focus();
                    }
                }, DispatcherPriority.Input);
            }
            if (e.PropertyName == nameof(viewModel.IsAddOpen) && viewModel.IsAddOpen)
            {
                previousFocus = Keyboard.FocusedElement;
                Dispatcher.BeginInvoke(() => AddOverlay.FocusName());
            }
            if (e.PropertyName == nameof(viewModel.IsQrOpen) && viewModel.IsDetailsOpen)
                Dispatcher.BeginInvoke(() => DetailsOverlay.FocusClose());
            if (e.PropertyName == nameof(viewModel.IsDetailsOpen) && viewModel.IsDetailsOpen)
            {
                previousFocus = Keyboard.FocusedElement;
                Dispatcher.BeginInvoke(() => DetailsOverlay.FocusClose());
            }
            if (e.PropertyName == nameof(viewModel.SelectedVariant) && viewModel.SelectedVariant is { } selected
                && !ProductSearchBox.IsKeyboardFocusWithin)
            {
                Dispatcher.InvokeAsync(() =>
                {
                    if (viewModel.SelectedVariant != selected || !viewModel.CanEdit) return;
                    ProductList.ScrollIntoView(selected);
                    if (viewModel.NeedsSerial) SerialBox.Focus();
                }, DispatcherPriority.Input);
            }
            if (e.PropertyName == nameof(viewModel.ScanMessage) && viewModel.NeedsSerial)
                Dispatcher.InvokeAsync(() => { if (viewModel.CanEdit && viewModel.NeedsSerial) SerialBox.Focus(); }, DispatcherPriority.Input);
            if (e.PropertyName is nameof(viewModel.IsAddOpen) or nameof(viewModel.IsDetailsOpen)
                && !viewModel.IsDialogOpen && !viewModel.IsAddOpen && !viewModel.IsDetailsOpen)
                previousFocus?.Focus();
        };
        PreviewKeyDown += (_, e) =>
        {
            if (viewModel.SelectedTab == 0 && viewModel.CanEdit)
            {
                if (e.Key == Key.F2 && viewModel.CanChooseVariant)
                {
                    ProductSearchBox.Focus();
                    ProductSearchBox.SelectAll();
                    e.Handled = true;
                }
                else if (e.Key == Key.F3)
                {
                    CustomerSearchBox.Focus();
                    CustomerSearchBox.SelectAll();
                    viewModel.MoTimKiemKhachHangCommand.Execute(null);
                    e.Handled = true;
                }
                else if (e.Key == Key.Enter && Keyboard.Modifiers == ModifierKeys.Control && AddLineButton.IsEnabled && viewModel.HasSelection)
                {
                    GhiNhanDongHang();
                    e.Handled = true;
                }
            }
            if (e.Key != Key.Escape || viewModel.IsBusy)
                return;
            if (viewModel.IsDialogOpen)
                viewModel.DongHopThoaiCommand.Execute(null);
            else if (viewModel.IsDetailsOpen)
                viewModel.DongChiTietCommand.Execute(null);
            else if (viewModel.IsAddOpen)
                viewModel.HuyThemCommand.Execute(null);
            else if (viewModel.IsCustomerSearchOpen)
                viewModel.DongTimKiemKhachHangCommand.Execute(null);
            else
                return;
            e.Handled = true;
        };
    }

    private void MoTimKiemKhachHang(object sender, KeyboardFocusChangedEventArgs e)
        => viewModel.MoTimKiemKhachHangCommand.Execute(null);

    private void DongTimKiemKhiRoiOChon(object sender, KeyboardFocusChangedEventArgs e)
    {
        Dispatcher.BeginInvoke(() =>
        {
            if (!CustomerSearchArea.IsKeyboardFocusWithin)
                viewModel.DongTimKiemKhachHangCommand.Execute(null);
        });
    }

    private void XuLyPhimTimKhachHang(object sender, KeyEventArgs e)
    {
        if (!viewModel.CanEdit)
            return;
        if (e.Key is Key.Down or Key.Up)
        {
            if (!viewModel.IsCustomerSearchOpen)
                viewModel.MoTimKiemKhachHangCommand.Execute(null);
            var count = viewModel.CustomerMatches.Count;
            if (count > 0)
            {
                var index = viewModel.HighlightedCustomer == null ? -1 : viewModel.CustomerMatches.IndexOf(viewModel.HighlightedCustomer);
                index = Math.Clamp(index + (e.Key == Key.Down ? 1 : -1), 0, count - 1);
                viewModel.HighlightedCustomer = viewModel.CustomerMatches[index];
                CustomerResults.ScrollIntoView(viewModel.HighlightedCustomer);
            }
            e.Handled = true;
        }
        else if (e.Key == Key.Enter && viewModel.IsCustomerSearchOpen)
        {
            var choice = viewModel.HighlightedCustomer;
            if (choice == null && viewModel.CustomerMatches.Count == 1 && !string.IsNullOrWhiteSpace(viewModel.CustomerSearchText))
                choice = viewModel.CustomerMatches[0];
            viewModel.ChonKhachHangCommand.Execute(choice);
            e.Handled = true;
        }
        else if (e.Key == Key.Escape)
        {
            viewModel.DongTimKiemKhachHangCommand.Execute(null);
            e.Handled = true;
        }
    }

    private void XuLyChonKhachHang(object sender, MouseButtonEventArgs e)
    {
        if (ItemsControl.ContainerFromElement(CustomerResults, e.OriginalSource as DependencyObject) is ListBoxItem
            { DataContext: SaleCustomerOption customer })
            viewModel.ChonKhachHangCommand.Execute(customer);
    }

    public void YeuCauMoLichSuTuTongQuan(int? invoiceId)
    {
        pendingDashboardHistory = true;
        dashboardInvoiceId = invoiceId;
    }

    private void UpdateResponsiveLayout()
    {
        var stacked = ActualWidth < 920;
        var padding = ActualWidth < 1020 ? 14 : 24;
        var compactHeader = ActualWidth < 750;
        SaleTabs.Margin = new Thickness(padding, compactHeader ? 64 : 16, padding, 14);
        HeaderActions.Margin = new Thickness(0, 16, Math.Max(padding, (ActualWidth - 1480) / 2), 0);
        SalesColumns.Height = stacked ? 1280 : Math.Max(565, SalesScroller.ActualHeight);
        SalesColumns.RowDefinitions[1].Height = stacked ? new GridLength(1, GridUnitType.Star) : new GridLength(0);
        Grid.SetColumnSpan(ProductCard, stacked ? 3 : 1);
        Grid.SetColumn(InvoiceCard, stacked ? 0 : 2);
        Grid.SetRow(InvoiceCard, stacked ? 1 : 0);
        Grid.SetColumnSpan(InvoiceCard, stacked ? 3 : 1);
        InvoiceCard.Margin = new Thickness(0, stacked ? 16 : 0, 0, 0);
        HistoryList.MaxHeight = Math.Clamp(ActualHeight - 470, 180, 600);
        if (AddOverlay.Content is Grid customerRoot && customerRoot.Children.OfType<Border>().FirstOrDefault() is { } customerCard)
        {
            customerCard.Width = Math.Clamp(ActualWidth - 48, 260, 680);
            customerCard.MaxHeight = Math.Clamp(ActualHeight - 48, 220, 820);
        }
    }

    private void XuLyPhimTimSanPham(object sender, KeyEventArgs e)
    {
        if (e.Key is not (Key.Enter or Key.Down) || !viewModel.CanChooseVariant || viewModel.Variants.Count == 0)
            return;
        viewModel.SelectedVariant = viewModel.Variants[0];
        ProductList.ScrollIntoView(viewModel.SelectedVariant);
        if (viewModel.NeedsSerial)
            SerialBox.Focus();
        else
        {
            QuantityBox.Focus();
            QuantityBox.SelectAll();
        }
        e.Handled = true;
    }

    private void XuLyPhimNhapSoLuong(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter || !AddLineButton.IsEnabled) return;
        e.Handled = true;
        GhiNhanDongHang();
    }

    private void GhiNhanDongHang()
    {
        viewModel.ThemDongHangCommand.Execute(null);
        if (viewModel.CanChooseVariant)
        {
            ProductSearchBox.Focus();
            ProductSearchBox.SelectAll();
        }
    }

    private async void XuLyPhimQuetSeri(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter)
            return;
        e.Handled = true;
        await viewModel.QuetSeriCommand.ExecuteAsync(null);
        if (viewModel.CanEdit)
            SerialBox.Focus();
    }

    private void MoHoaDonTuLichSu(object sender, MouseButtonEventArgs e)
    {
        if (RowActions.IsDataRow(HistoryList, e))
            viewModel.XemChiTietCommand.Execute(null);
    }

    private async void InHoaDonHienTai(object sender, RoutedEventArgs e)
    {
        if (viewModel.CanPrint)
            await InHoaDonAsync(viewModel.LayDuLieuHoaDon(), this);
    }

    public static FlowDocument TaoBanInHoaDon(SaleInvoiceItem invoice, StoreSettings? settings = null) =>
        InvoiceDocumentBuilder.TaoBanInHoaDon(invoice, settings);

    public static Task InHoaDonAsync(SaleInvoiceItem invoice, FrameworkElement owner) =>
        InvoicePrinter.InHoaDonAsync(owner, invoice.Code, (width, height) =>
            InvoiceDocumentBuilder.TaoBanInHoaDon(invoice, pageWidth: width, pageHeight: height));
}
