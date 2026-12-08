using System.Windows.Controls;
using System.Windows;
using System.Windows.Input;
using LVTN_HoangHung.Views.Brands;
using LVTN_HoangHung.Views.Overview;

namespace LVTN_HoangHung.Views.Shell;
// Điều hướng các trang và thao tác thanh tiêu đề cửa sổ.
public partial class Layout : UserControl
{
    public static readonly DependencyProperty IsSidebarCompactProperty = DependencyProperty.Register(
        nameof(IsSidebarCompact), typeof(bool), typeof(Layout), new PropertyMetadata(false));
    public static readonly DependencyProperty IsShortNavigationProperty = DependencyProperty.Register(
        nameof(IsShortNavigation), typeof(bool), typeof(Layout), new PropertyMetadata(false));
    public bool IsSidebarCompact { get => (bool)GetValue(IsSidebarCompactProperty); private set => SetValue(IsSidebarCompactProperty, value); }
    public bool IsShortNavigation { get => (bool)GetValue(IsShortNavigationProperty); private set => SetValue(IsShortNavigationProperty, value); }
    private LVTN_HoangHung.Views.Reports.ReportView? reportView;
    private bool? manualCompact;
    private readonly bool loadDashboardData;
    private LVTN_HoangHung.Views.Settings.SettingsView? settingsView;
    private LVTN_HoangHung.Views.Purchases.PurchaseManagementView? purchaseView;
    private LVTN_HoangHung.Views.Sales.SaleManagementView? salesView;
    private LVTN_HoangHung.Views.Warranties.WarrantyManagementView? warrantyView;
    public Layout() : this(true) { }
    public Layout(bool loadDashboardData)
    {
        this.loadDashboardData = loadDashboardData;
        InitializeComponent();
        System.ComponentModel.DependencyPropertyDescriptor.FromProperty(ContentControl.ContentProperty, typeof(ContentControl))
            .AddValueChanged(MainContent, (_, _) =>
        {
            ReportNavButton.Style = (Style)FindResource(MainContent.Content is LVTN_HoangHung.Views.Reports.ReportView ? "SidebarButtonSelected" : "SidebarButton");
            WarrantyNavButton.Style = (Style)FindResource(MainContent.Content is LVTN_HoangHung.Views.Warranties.WarrantyManagementView
                ? "SidebarButtonSelected" : "SidebarButton");
        });
        SizeChanged += (_, _) => UpdateSidebarLayout();
        Loaded += (_, _) => UpdateSidebarLayout();
        DashboardNavButton_Click(this, new RoutedEventArgs());
    }

    private void UpdateSidebarLayout()
    {
        IsSidebarCompact = manualCompact ?? ActualWidth < 1320;
        IsShortNavigation = ActualHeight < 850;
        SidebarColumn.Width = new GridLength(IsSidebarCompact ? 76 : 232);
        BrandNamePanel.Visibility = IsSidebarCompact ? Visibility.Collapsed : Visibility.Visible;
        BrandGapColumn.Width = new GridLength(IsSidebarCompact ? 0 : 12);
        BrandTextColumn.Width = IsSidebarCompact ? new GridLength(0) : new GridLength(1, GridUnitType.Star);
        BrandHeader.HorizontalAlignment = IsSidebarCompact ? HorizontalAlignment.Center : HorizontalAlignment.Stretch;
        BrandHeader.Margin = new Thickness(IsSidebarCompact ? 8 : 16, IsShortNavigation ? 14 : 20, IsSidebarCompact ? 8 : 16, 14);
        var action = IsSidebarCompact ? "Mở rộng thanh điều hướng" : "Thu gọn thanh điều hướng";
        SidebarToggleButton.ToolTip = action;
        System.Windows.Automation.AutomationProperties.SetName(SidebarToggleButton, action);
    }

    private void SidebarToggle_Click(object sender, RoutedEventArgs e)
    {
        manualCompact = !IsSidebarCompact;
        UpdateSidebarLayout();
    }

    private void DashboardNavButton_Click(object sender, System.Windows.RoutedEventArgs e)
    {
        SettingsNavButton.Style = (Style)FindResource("SidebarButton");
        SalesNavButton.Style = (Style)FindResource("SidebarButton");
        PromotionNavButton.Style = (Style)FindResource("SidebarButton");
        CustomerNavButton.Style = (Style)FindResource("SidebarButton");
        PurchaseNavButton.Style = (Style)FindResource("SidebarButton");
        ProductNavButton.Style = (Style)FindResource("SidebarButton");
        CategoryNavButton.Style = (Style)FindResource("SidebarButton");
        SupplierNavButton.Style = (Style)FindResource("SidebarButton");
        var dashboard = new DashboardView(new LVTN_HoangHung.ViewModels.DashboardViewModel(), loadDashboardData);
        dashboard.NavigationRequested += DashboardNavigate;
        MainContent.Content = dashboard;
        DashboardNavButton.Style = (System.Windows.Style)FindResource("SidebarButtonSelected");
        BrandNavButton.Style = (System.Windows.Style)FindResource("SidebarButton");
    }

    private void DashboardNavigate(LVTN_HoangHung.Items.DashboardNavigationRequest request)
    {
        switch (request.Destination)
        {
            case LVTN_HoangHung.Items.DashboardDestination.Sales:
                SalesNavButton_Click(this, new RoutedEventArgs()); break;
            case LVTN_HoangHung.Items.DashboardDestination.Purchases:
                PurchaseNavButton_Click(this, new RoutedEventArgs()); break;
            case LVTN_HoangHung.Items.DashboardDestination.Products:
                ProductNavButton_Click(this, new RoutedEventArgs()); break;
            case LVTN_HoangHung.Items.DashboardDestination.SalesHistory:
                salesView ??= new LVTN_HoangHung.Views.Sales.SaleManagementView();
                salesView.QueueDashboardHistory(request.InvoiceId);
                SalesNavButton_Click(this, new RoutedEventArgs()); break;
        }
    }

    private void BrandNavButton_Click(object sender, System.Windows.RoutedEventArgs e)
    {
        SettingsNavButton.Style = (Style)FindResource("SidebarButton");
        SalesNavButton.Style = (Style)FindResource("SidebarButton");
        PromotionNavButton.Style = (Style)FindResource("SidebarButton");
        CustomerNavButton.Style = (Style)FindResource("SidebarButton");
        PurchaseNavButton.Style = (Style)FindResource("SidebarButton");
        ProductNavButton.Style = (Style)FindResource("SidebarButton");
        CategoryNavButton.Style = (Style)FindResource("SidebarButton");
        SupplierNavButton.Style = (Style)FindResource("SidebarButton");
        MainContent.Content = new BrandManagementView();
        BrandNavButton.Style = (System.Windows.Style)FindResource("SidebarButtonSelected");
        DashboardNavButton.Style = (System.Windows.Style)FindResource("SidebarButton");
    }

    private void CategoryNavButton_Click(object sender, RoutedEventArgs e)
    {
        SettingsNavButton.Style = (Style)FindResource("SidebarButton");
        SalesNavButton.Style = (Style)FindResource("SidebarButton");
        PromotionNavButton.Style = (Style)FindResource("SidebarButton");
        CustomerNavButton.Style = (Style)FindResource("SidebarButton");
        PurchaseNavButton.Style = (Style)FindResource("SidebarButton");
        ProductNavButton.Style = (Style)FindResource("SidebarButton");
        SupplierNavButton.Style = (Style)FindResource("SidebarButton");
        MainContent.Content = new LVTN_HoangHung.Views.Categories.CategoryManagementView();
        CategoryNavButton.Style = (Style)FindResource("SidebarButtonSelected");
        BrandNavButton.Style = (Style)FindResource("SidebarButton");
        DashboardNavButton.Style = (Style)FindResource("SidebarButton");
    }

    private void ProductNavButton_Click(object sender, RoutedEventArgs e)
    {
        SettingsNavButton.Style = (Style)FindResource("SidebarButton");
        SalesNavButton.Style = (Style)FindResource("SidebarButton");
        PromotionNavButton.Style = (Style)FindResource("SidebarButton");
        CustomerNavButton.Style = (Style)FindResource("SidebarButton");
        PurchaseNavButton.Style = (Style)FindResource("SidebarButton");
        SupplierNavButton.Style = (Style)FindResource("SidebarButton");
        MainContent.Content = new LVTN_HoangHung.Views.Products.ProductManagementView();
        ProductNavButton.Style = (Style)FindResource("SidebarButtonSelected");
        CategoryNavButton.Style = BrandNavButton.Style = DashboardNavButton.Style = (Style)FindResource("SidebarButton");
    }

    private void SupplierNavButton_Click(object sender, RoutedEventArgs e)
    {
        SettingsNavButton.Style = (Style)FindResource("SidebarButton");
        SalesNavButton.Style = (Style)FindResource("SidebarButton");
        PromotionNavButton.Style = (Style)FindResource("SidebarButton");
        CustomerNavButton.Style = (Style)FindResource("SidebarButton");
        PurchaseNavButton.Style = (Style)FindResource("SidebarButton");
        MainContent.Content = new LVTN_HoangHung.Views.Suppliers.SupplierManagementView();
        SupplierNavButton.Style = (Style)FindResource("SidebarButtonSelected");
        ProductNavButton.Style = CategoryNavButton.Style = BrandNavButton.Style = DashboardNavButton.Style = (Style)FindResource("SidebarButton");
    }
    private void PurchaseNavButton_Click(object sender, RoutedEventArgs e)
    {
        SettingsNavButton.Style = (Style)FindResource("SidebarButton");
        SalesNavButton.Style = (Style)FindResource("SidebarButton");
        PromotionNavButton.Style = (Style)FindResource("SidebarButton");
        CustomerNavButton.Style = (Style)FindResource("SidebarButton");
        MainContent.Content = purchaseView ??= new LVTN_HoangHung.Views.Purchases.PurchaseManagementView();
        PurchaseNavButton.Style = (Style)FindResource("SidebarButtonSelected");
        SupplierNavButton.Style = ProductNavButton.Style = CategoryNavButton.Style = BrandNavButton.Style = DashboardNavButton.Style = (Style)FindResource("SidebarButton");
    }

    private void CustomerNavButton_Click(object sender, RoutedEventArgs e)
    {
        SettingsNavButton.Style = (Style)FindResource("SidebarButton");
        SalesNavButton.Style = (Style)FindResource("SidebarButton");
        PromotionNavButton.Style = (Style)FindResource("SidebarButton");
        MainContent.Content = new LVTN_HoangHung.Views.Customers.CustomerManagementView();
        CustomerNavButton.Style = (Style)FindResource("SidebarButtonSelected");
        PurchaseNavButton.Style = SupplierNavButton.Style = ProductNavButton.Style = CategoryNavButton.Style = BrandNavButton.Style = DashboardNavButton.Style = (Style)FindResource("SidebarButton");
    }

    private void PromotionNavButton_Click(object sender, RoutedEventArgs e)
    {
        SettingsNavButton.Style = (Style)FindResource("SidebarButton");
        SalesNavButton.Style = (Style)FindResource("SidebarButton");
        MainContent.Content = new LVTN_HoangHung.Views.Promotions.PromotionManagementView();
        PromotionNavButton.Style = (Style)FindResource("SidebarButtonSelected");
        CustomerNavButton.Style = PurchaseNavButton.Style = SupplierNavButton.Style = ProductNavButton.Style = CategoryNavButton.Style = BrandNavButton.Style = DashboardNavButton.Style = (Style)FindResource("SidebarButton");
    }

    private void SalesNavButton_Click(object sender, RoutedEventArgs e)
    {
        SettingsNavButton.Style = (Style)FindResource("SidebarButton");
        MainContent.Content = salesView ??= new LVTN_HoangHung.Views.Sales.SaleManagementView();
        SalesNavButton.Style = (Style)FindResource("SidebarButtonSelected");
        PromotionNavButton.Style = CustomerNavButton.Style = PurchaseNavButton.Style = SupplierNavButton.Style =
            ProductNavButton.Style = CategoryNavButton.Style = BrandNavButton.Style = DashboardNavButton.Style = (Style)FindResource("SidebarButton");
    }

    private void SettingsNavButton_Click(object sender, RoutedEventArgs e)
    {
        foreach (var button in new[] { DashboardNavButton, BrandNavButton, CategoryNavButton, ProductNavButton,
            SupplierNavButton, PurchaseNavButton, CustomerNavButton, PromotionNavButton, SalesNavButton })
            button.Style = (Style)FindResource("SidebarButton");
        SettingsNavButton.Style = (Style)FindResource("SidebarButtonSelected");
        MainContent.Content = settingsView ??= new LVTN_HoangHung.Views.Settings.SettingsView();
    }

    private void WarrantyNavButton_Click(object sender, RoutedEventArgs e)
    {
        foreach (var button in new[] { DashboardNavButton, BrandNavButton, CategoryNavButton, ProductNavButton,
            SupplierNavButton, PurchaseNavButton, CustomerNavButton, PromotionNavButton, SalesNavButton, SettingsNavButton })
            button.Style = (Style)FindResource("SidebarButton");
        MainContent.Content = warrantyView ??= new LVTN_HoangHung.Views.Warranties.WarrantyManagementView();
        WarrantyNavButton.Style = (Style)FindResource("SidebarButtonSelected");
    }

    private void ReportNavButton_Click(object sender, RoutedEventArgs e)
    {
        foreach (var button in new[] { DashboardNavButton, BrandNavButton, CategoryNavButton, ProductNavButton,
            SupplierNavButton, PurchaseNavButton, CustomerNavButton, PromotionNavButton, SalesNavButton, SettingsNavButton })
            button.Style = (Style)FindResource("SidebarButton");
        MainContent.Content = reportView ??= new LVTN_HoangHung.Views.Reports.ReportView();
    }

    private void MinimizeButton_Click(object sender, RoutedEventArgs e)
    {
        if (Window.GetWindow(this) is Window window)
            window.WindowState = WindowState.Minimized;
    }

    private void MaximizeButton_Click(object sender, RoutedEventArgs e)
    {
        if (Window.GetWindow(this) is Window window)
            window.WindowState = window.WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
    }

    private void CloseButton_Click(object sender, RoutedEventArgs e)
    {
        Window.GetWindow(this)?.Close();
    }

    private void WindowBar_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ChangedButton != MouseButton.Left || e.Handled)
            return;
        if (e.ClickCount == 2)
        {
            MaximizeButton_Click(sender, e);
            return;
        }

        Window.GetWindow(this)?.DragMove();
    }
}
