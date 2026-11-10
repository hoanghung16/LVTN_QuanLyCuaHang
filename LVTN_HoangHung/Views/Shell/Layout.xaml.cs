using System.Windows.Controls;
using System.Windows;
using System.Windows.Input;
using LVTN_HoangHung.Views.Brands;
using LVTN_HoangHung.Views.Overview;

namespace LVTN_HoangHung.Views.Shell;
// Điều hướng các trang và thao tác thanh tiêu đề cửa sổ.
public partial class Layout : UserControl
{
    public Layout()
    {
        InitializeComponent();
        DashboardNavButton_Click(this, new RoutedEventArgs());
    }

    private void DashboardNavButton_Click(object sender, System.Windows.RoutedEventArgs e)
    {
        ProductNavButton.Style = (Style)FindResource("NavItem");
        CategoryNavButton.Style = (Style)FindResource("NavItem");
        MainContent.Content = new DashboardView();
        DashboardNavButton.Style = (System.Windows.Style)FindResource("NavItemSelected");
        BrandNavButton.Style = (System.Windows.Style)FindResource("NavItem");
    }

    private void BrandNavButton_Click(object sender, System.Windows.RoutedEventArgs e)
    {
        ProductNavButton.Style = (Style)FindResource("NavItem");
        CategoryNavButton.Style = (Style)FindResource("NavItem");
        MainContent.Content = new BrandManagementView();
        BrandNavButton.Style = (System.Windows.Style)FindResource("NavItemSelected");
        DashboardNavButton.Style = (System.Windows.Style)FindResource("NavItem");
    }

    private void CategoryNavButton_Click(object sender, RoutedEventArgs e)
    {
        ProductNavButton.Style = (Style)FindResource("NavItem");
        MainContent.Content = new LVTN_HoangHung.Views.Categories.CategoryManagementView();
        CategoryNavButton.Style = (Style)FindResource("NavItemSelected");
        BrandNavButton.Style = (Style)FindResource("NavItem");
        DashboardNavButton.Style = (Style)FindResource("NavItem");
    }

    private void ProductNavButton_Click(object sender, RoutedEventArgs e)
    {
        MainContent.Content = new LVTN_HoangHung.Views.Products.ProductManagementView();
        ProductNavButton.Style = (Style)FindResource("NavItemSelected");
        CategoryNavButton.Style = BrandNavButton.Style = DashboardNavButton.Style = (Style)FindResource("NavItem");
    }

    private void MinimizeButton_Click(object sender, RoutedEventArgs e)
    {
        if (Window.GetWindow(this)is Window window)
            window.WindowState = WindowState.Minimized;
    }

    private void MaximizeButton_Click(object sender, RoutedEventArgs e)
    {
        if (Window.GetWindow(this)is Window window)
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
