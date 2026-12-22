using LVTN_HoangHung.Views.Common.Behaviors;
using LVTN_HoangHung.Configuration;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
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

    public SaleManagementView() : this(new SaleManagementViewModel()) { }
    public SaleManagementView(SaleManagementViewModel viewModel, bool autoLoad = true)
    {
        InitializeComponent();
        this.viewModel = viewModel;
        DataContext = viewModel;
        SizeChanged += (_, _) => UpdateResponsiveLayout();
        Loaded += (_, _) => UpdateResponsiveLayout();
        if (autoLoad)
            Loaded += async (_, _) =>
        {
            await viewModel.LoadAsync();
            if (pendingDashboardHistory && !viewModel.IsBusy)
            {
                pendingDashboardHistory = false;
                await viewModel.OpenDashboardHistoryAsync(dashboardInvoiceId);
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
            if (e.PropertyName == nameof(viewModel.IsDetailsOpen) && viewModel.IsDetailsOpen)
            {
                previousFocus = Keyboard.FocusedElement;
                Dispatcher.BeginInvoke(() => DetailsOverlay.FocusClose());
            }
            if (e.PropertyName == nameof(viewModel.SelectedVariant) && viewModel.NeedsSerial)
                Dispatcher.BeginInvoke(() => { if (viewModel.CanEdit) SerialBox.Focus(); });
            if (e.PropertyName == nameof(viewModel.SelectedVariant))
                UpdateResponsiveLayout();
            if (e.PropertyName is nameof(viewModel.IsAddOpen) or nameof(viewModel.IsDetailsOpen)
                && !viewModel.IsDialogOpen && !viewModel.IsAddOpen && !viewModel.IsDetailsOpen)
                previousFocus?.Focus();
        };
        PreviewKeyDown += (_, e) =>
        {
            if (e.Key != Key.Escape || viewModel.IsBusy)
                return;
            if (viewModel.IsDialogOpen)
                viewModel.CloseDialogCommand.Execute(null);
            else if (viewModel.IsDetailsOpen)
                viewModel.CloseDetailsCommand.Execute(null);
            else if (viewModel.IsAddOpen)
                viewModel.CancelAddCommand.Execute(null);
            else if (viewModel.IsCustomerSearchOpen)
                viewModel.CloseCustomerSearchCommand.Execute(null);
            else
                return;
            e.Handled = true;
        };
    }

    private void CustomerSearchBox_GotKeyboardFocus(object sender, KeyboardFocusChangedEventArgs e)
        => viewModel.ShowCustomerSearchCommand.Execute(null);

    private void CustomerSearchArea_LostKeyboardFocus(object sender, KeyboardFocusChangedEventArgs e)
    {
        Dispatcher.BeginInvoke(() =>
        {
            if (!CustomerSearchArea.IsKeyboardFocusWithin)
                viewModel.CloseCustomerSearchCommand.Execute(null);
        });
    }

    private void CustomerSearchBox_KeyDown(object sender, KeyEventArgs e)
    {
        if (!viewModel.CanEdit)
            return;
        if (e.Key is Key.Down or Key.Up)
        {
            if (!viewModel.IsCustomerSearchOpen)
                viewModel.ShowCustomerSearchCommand.Execute(null);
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
            viewModel.SelectCustomerCommand.Execute(viewModel.HighlightedCustomer);
            e.Handled = true;
        }
        else if (e.Key == Key.Escape)
        {
            viewModel.CloseCustomerSearchCommand.Execute(null);
            e.Handled = true;
        }
    }

    private void CustomerResults_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (ItemsControl.ContainerFromElement(CustomerResults, e.OriginalSource as DependencyObject) is ListBoxItem
            { DataContext: SaleCustomerOption customer })
            viewModel.SelectCustomerCommand.Execute(customer);
    }

    public void QueueDashboardHistory(int? invoiceId)
    {
        pendingDashboardHistory = true;
        dashboardInvoiceId = invoiceId;
    }

    private void UpdateResponsiveLayout()
    {
        var stacked = ActualWidth < 980;
        SalesColumns.ColumnDefinitions[0].Width = new GridLength(stacked ? 1 : 1.15, GridUnitType.Star);
        SalesColumns.ColumnDefinitions[1].Width = new GridLength(stacked ? 0 : 20);
        SalesColumns.ColumnDefinitions[2].Width = stacked ? new GridLength(0) : new GridLength(1, GridUnitType.Star);
        Grid.SetColumnSpan(ProductCard, stacked ? 3 : 1);
        Grid.SetColumn(InvoiceCard, stacked ? 0 : 2);
        Grid.SetRow(InvoiceCard, stacked ? 1 : 0);
        Grid.SetColumnSpan(InvoiceCard, stacked ? 3 : 1);
        InvoiceCard.Margin = new Thickness(0, stacked ? 16 : 0, 0, 0);

        Grid.SetRow(HeaderActions, stacked ? 1 : 0);
        Grid.SetColumn(HeaderActions, stacked ? 0 : 1);
        Grid.SetColumnSpan(HeaderActions, stacked ? 2 : 1);
        HeaderActions.Margin = new Thickness(0, stacked ? 12 : 0, 0, 0);
        HeaderActions.HorizontalAlignment = stacked ? HorizontalAlignment.Left : HorizontalAlignment.Right;

        var padding = ActualWidth < 720 ? 16 : 28;
        HeaderGrid.Margin = new Thickness(padding, 24, padding, 16);
        NoticePanel.Margin = new Thickness(padding, 0, padding, 8);
        SaleTabs.Margin = new Thickness(padding, 0, padding, 16);
        ProductScroller.MaxHeight = stacked ? double.PositiveInfinity : Math.Clamp(ActualHeight - 330, 220, 620);
        ProductScroller.VerticalScrollBarVisibility = stacked ? ScrollBarVisibility.Disabled : ScrollBarVisibility.Auto;
        ProductList.MaxHeight = viewModel.HasSelection ? 210 : Math.Clamp(ActualHeight - 420, 160, 340);
        InvoiceScroller.MaxHeight = Math.Clamp(ActualHeight - 600, 110, 380);
        HistoryList.MaxHeight = Math.Clamp(ActualHeight - 470, 180, 600);
        if (AddOverlay.Content is Grid customerRoot && customerRoot.Children.OfType<Border>().FirstOrDefault() is { } customerCard)
        {
            customerCard.Width = Math.Clamp(ActualWidth - 48, 260, 680);
            customerCard.MaxHeight = Math.Clamp(ActualHeight - 48, 220, 820);
        }
    }

    private void History_Click(object sender, RoutedEventArgs e) => viewModel.SelectedTab = 1;

    private async void SerialBox_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter)
            return;
        e.Handled = true;
        await viewModel.ScanCommand.ExecuteAsync(null);
        if (viewModel.CanEdit)
            SerialBox.Focus();
    }

    private void HistoryList_DoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (RowActions.IsDataRow(HistoryList, e))
            viewModel.ViewDetailsCommand.Execute(null);
    }

    private void PrintCurrent_Click(object sender, RoutedEventArgs e)
    {
        if (viewModel.CanPrint)
            PrintInvoice(viewModel.Snapshot(), this);
    }

    public static FlowDocument CreateInvoiceDocument(SaleInvoiceItem invoice, StoreSettings? settings = null) =>
        InvoiceDocumentBuilder.Create(invoice, settings);

    public static void PrintInvoice(SaleInvoiceItem invoice, FrameworkElement owner)
    {
        var print = new PrintDialog();
        try
        {
            if (print.ShowDialog() != true)
                return;
            var document = InvoiceDocumentBuilder.Create(invoice, pageWidth: print.PrintableAreaWidth, pageHeight: print.PrintableAreaHeight);
            print.PrintDocument(((IDocumentPaginatorSource)document).DocumentPaginator, invoice.Code);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine(ex);
            const string title = "Không thể in hóa đơn";
            const string message = "Hãy kiểm tra máy in rồi in lại hóa đơn.";
            if (owner.DataContext is SaleManagementViewModel model)
                model.ReportError(title, message);
            else
                MessageBox.Show(Window.GetWindow(owner), message, title, MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }
}
