using System.Windows.Controls;
using System.Windows;
using System.Windows.Input;
using LVTN_HoangHung.ViewModels;
using LVTN_HoangHung.Views.Brands;
using LVTN_HoangHung.Views.Overview;
using LVTN_HoangHung.Services;
using LVTN_HoangHung.Data.Repositories;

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
    private Views.Reports.ReportView? reportView;
    private bool? manualCompact;
    private readonly bool loadDashboardData;
    private Views.Settings.SettingsView? settingsView;
    private Views.Purchases.PurchaseManagementView? purchaseView;
    private Views.Sales.SaleManagementView? salesView;
    private Views.Warranties.WarrantyManagementView? warrantyView;
    private readonly System.Windows.Threading.DispatcherTimer feedbackTimer = new() { Interval = TimeSpan.FromSeconds(5) };

    private readonly UserSession session;
    private readonly Button[] navigation;
    public event EventHandler? LogoutRequested;

    public Layout(UserSession session, bool loadDashboardData = true)
    {
        this.session = session ?? throw new ArgumentNullException(nameof(session));
        this.loadDashboardData = loadDashboardData;
        InitializeComponent();
        SessionName.Text = session.FullName;
        SessionName.ToolTip = session.FullName;
        SessionRole.Text = session.RoleName;
        navigation = [DashboardNavButton, ReportNavButton, BrandNavButton, CategoryNavButton,
            ProductNavButton, SupplierNavButton, PurchaseNavButton, SalesNavButton, CustomerNavButton,
            PromotionNavButton, WarrantyNavButton, AccountsNavButton, SettingsNavButton];
        foreach (var button in navigation)
            if (!DuocMo(button)) button.Visibility = Visibility.Collapsed;
        if (!session.IsManager)
            OverviewGroup.Visibility = InventoryGroup.Visibility = Visibility.Collapsed;
        feedbackTimer.Tick += (_, _) => AnThongBao();
        Unloaded += (_, _) => AnThongBao();
        SizeChanged += (_, _) => UpdateSidebarLayout();
        Loaded += (_, _) => UpdateSidebarLayout();
        if (session.IsManager) MoTongQuan(this, new RoutedEventArgs());
        else MoBanHang(this, new RoutedEventArgs());
    }

    private bool DuocMo(Button button) => session.IsManager ||
        button == SalesNavButton || button == CustomerNavButton || button == WarrantyNavButton;

    private void DangXuat(object sender, RoutedEventArgs e) => LogoutRequested?.Invoke(this, EventArgs.Empty);

    private void DoiMatKhau(object sender, RoutedEventArgs e)
    {
        var dialog = new Views.Accounts.ChangePasswordWindow(session) { Owner = Window.GetWindow(this) };
        if (dialog.ShowDialog() == true)
            HienThongBao(new(NoticeKind.Success, "Đã đổi mật khẩu. Dùng mật khẩu mới ở lần đăng nhập tiếp theo."));
    }

    private void MoTaiKhoan(object sender, RoutedEventArgs e) =>
        ChuyenTrang(AccountsNavButton, () => new Views.Accounts.AccountManagementView(session));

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

    private object? CurrentPage => (MainContent.Content as FrameworkElement)?.DataContext;

    private bool EditingForm => CurrentPage switch
    {
        BrandManagementViewModel vm => vm.IsEditing || MainContent.Content is BrandManagementView { DialogOverlay.IsVisible: true },
        CategoryManagementViewModel vm => vm.IsEditing || MainContent.Content is Views.Categories.CategoryManagementView { DialogOverlay.IsVisible: true },
        ProductManagementViewModel vm => vm.IsEditingProduct || vm.IsAddOpen || vm.IsVariantOpen ||
            vm.IsImageEditorOpen || vm.IsSpecificationOpen,
        SupplierManagementViewModel vm => vm.IsEditing || vm.IsAddOpen || vm.Finance.IsEditing,
        CustomerManagementViewModel vm => vm.IsEditing || vm.IsAddOpen,
        PromotionManagementViewModel vm => vm.IsEditing || vm.IsAddOpen || vm.IsPeriodOpen,
        _ => false
    };

    // Các truy vấn thống kê hủy được khi rời trang. Thao tác ghi cần hoàn tất trước.
    private bool PageBusy => Busy && CurrentPage is not (DashboardViewModel or ReportViewModel { Notices.Activity: null });

    private static bool XacNhanBoThayDoi(string message) => MessageBox.Show(message, "Dữ liệu chưa lưu",
        MessageBoxButton.YesNo, MessageBoxImage.Warning, MessageBoxResult.No) == MessageBoxResult.Yes;

    internal bool CoTheDong()
    {
        var purchase = purchaseView?.DataContext as PurchaseManagementViewModel;
        var sale = salesView?.DataContext as SaleManagementViewModel;
        var warranty = warrantyView?.DataContext as WarrantyManagementViewModel;
        var settings = settingsView?.DataContext as SettingsViewModel;
        if (PageBusy || purchase?.IsBusy == true || sale?.IsBusy == true || warranty?.IsBusy == true ||
            settings?.IsBusy == true || settings?.DatabaseSettings.IsBusy == true)
        {
            MessageBox.Show("Đang xử lý dữ liệu. Vui lòng chờ hoàn tất trước khi đóng.");
            return false;
        }
        if (purchase?.NeedsReview == true || sale?.NeedsReview == true)
            return XacNhanBoThayDoi("Có giao dịch chưa rõ kết quả. Phải tra cứu lịch sử trước khi ghi lại. Vẫn đóng và bỏ nội dung chưa lưu?");
        if (EditingForm || purchase?.HasChanges == true || purchase?.IsSupplier == true ||
            sale is { IsEditable: true, HasChanges: true } || sale?.IsAddOpen == true ||
            warranty?.IsEditing == true || warranty?.IsAddOpen == true || settings?.HasChanges == true)
            return XacNhanBoThayDoi("Kết thúc phiên sẽ bỏ các thay đổi chưa lưu và mã đã quét trên phiếu nháp. Tiếp tục?");
        return true;
    }

    private void ChuyenTrang(Button selected, Func<UserControl> open)
    {
        if (!DuocMo(selected)) return;
        if (PageBusy)
        {
            MessageBox.Show("Đang xử lý dữ liệu. Vui lòng chờ trước khi chuyển trang.");
            return;
        }
        if (EditingForm && !XacNhanBoThayDoi("Chuyển trang sẽ bỏ nội dung biểu mẫu đang sửa. Tiếp tục?")) return;
        var page = open();
        if (page == MainContent.Content)
        {
            HienThongBao(new(NoticeKind.Info, $"Bạn đang ở mục {selected.ToolTip}."));
            return;
        }
        HuyDangKyThongBao();
        MainContent.Content = page;
        DangKyThongBao();
        foreach (var button in navigation)
            button.Style = (Style)FindResource(button == selected ? "SidebarButtonSelected" : "SidebarButton");
    }

    private void MoTongQuan(object sender, RoutedEventArgs e) =>
        ChuyenTrang(DashboardNavButton, () =>
        {
            var dashboard = new DashboardView(new DashboardViewModel(), loadDashboardData);
            dashboard.NavigationRequested += DieuHuongTuTongQuan;
            return dashboard;
        });

    private void DieuHuongTuTongQuan(LVTN_HoangHung.Items.DashboardNavigationRequest request)
    {
        switch (request.Destination)
        {
            case LVTN_HoangHung.Items.DashboardDestination.Sales:
                MoBanHang(this, new RoutedEventArgs()); break;
            case LVTN_HoangHung.Items.DashboardDestination.Purchases:
                MoNhapHang(this, new RoutedEventArgs()); break;
            case LVTN_HoangHung.Items.DashboardDestination.Products:
                MoQuanLySanPham(this, new RoutedEventArgs()); break;
            case LVTN_HoangHung.Items.DashboardDestination.SalesHistory:
                TrangBanHang.YeuCauMoLichSuTuTongQuan(request.InvoiceId);
                MoBanHang(this, new RoutedEventArgs()); break;
        }
    }

    private void MoQuanLyThuongHieu(object sender, RoutedEventArgs e) =>
        ChuyenTrang(BrandNavButton, () => new BrandManagementView());

    private void MoQuanLyDanhMuc(object sender, RoutedEventArgs e) =>
        ChuyenTrang(CategoryNavButton, () => new Views.Categories.CategoryManagementView());

    private void MoQuanLySanPham(object sender, RoutedEventArgs e) =>
        ChuyenTrang(ProductNavButton, () => new Views.Products.ProductManagementView());

    private void MoQuanLyDoiTac(object sender, RoutedEventArgs e) =>
        ChuyenTrang(SupplierNavButton, () =>
        {
            var suppliers = new SupplierManagementViewModel();
            suppliers.PaymentRequested += MoThanhToanTuDoiTac;
            return new Views.Suppliers.SupplierManagementView(suppliers);
        });

    private async void MoThanhToanTuDoiTac(int receiptId, int supplierId)
    {
        MoNhapHang(this, new RoutedEventArgs());
        if (purchaseView != null && MainContent.Content == purchaseView)
            await purchaseView.MoThanhToanTuDoiTacAsync(receiptId, supplierId);
    }

    private void MoNhapHang(object sender, RoutedEventArgs e) =>
        ChuyenTrang(PurchaseNavButton, () => purchaseView ??= new Views.Purchases.PurchaseManagementView());

    private void MoQuanLyKhachHang(object sender, RoutedEventArgs e) =>
        ChuyenTrang(CustomerNavButton, () => new Views.Customers.CustomerManagementView());

    private void MoQuanLyKhuyenMai(object sender, RoutedEventArgs e) =>
        ChuyenTrang(PromotionNavButton, () => new Views.Promotions.PromotionManagementView());

    private Views.Sales.SaleManagementView TrangBanHang => salesView ??= new Views.Sales.SaleManagementView(
        new SaleManagementViewModel(new SaleRepository(session), new CustomerRepository()));

    private void MoBanHang(object sender, RoutedEventArgs e) =>
        ChuyenTrang(SalesNavButton, () => TrangBanHang);

    private void MoCaiDat(object sender, RoutedEventArgs e) =>
        ChuyenTrang(SettingsNavButton, () => settingsView ??= new Views.Settings.SettingsView());

    private void MoBaoHanh(object sender, RoutedEventArgs e) =>
        ChuyenTrang(WarrantyNavButton, () => warrantyView ??= new Views.Warranties.WarrantyManagementView());

    private void MoBaoCao(object sender, RoutedEventArgs e) =>
        ChuyenTrang(ReportNavButton, () => reportView ??= new Views.Reports.ReportView());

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
