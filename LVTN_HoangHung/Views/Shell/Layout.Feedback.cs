using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using LVTN_HoangHung.ViewModels;

namespace LVTN_HoangHung.Views.Shell;

public partial class Layout
{
    private readonly List<IPageFeedback> sources = [];
    private Action? undo;
    private bool Busy => sources.Any(source => source.IsBusy || source.Notices.Activity != null);
    private record Entry(string Title, string Message, Brush Color);

    private void DangKyThongBao()
    {
        if (CurrentPage is not IPageFeedback page) return;
        sources.Add(page);
        switch (page)
        {
            case SupplierManagementViewModel partners: sources.Add(partners.Finance); break;
            case SettingsViewModel settings: sources.Add(settings.DatabaseSettings); break;
            case ProductManagementViewModel products:
                sources.AddRange([products.RamManager, products.CapacityManager, products.ColorManager]);
                break;
        }
        foreach (var source in sources)
        {
            source.PropertyChanged += XuLyThayDoiTrangThai;
            source.Notices.PropertyChanged += XuLyThayDoiTrangThai;
            source.Notices.Published += HienThongBao;
        }
        if (page is IOperationFeedback writes) writes.OperationSucceeded += BaoThanhCong;
        CapNhatThongBao();
    }

    private void HuyDangKyThongBao()
    {
        if (CurrentPage is IOperationFeedback writes) writes.OperationSucceeded -= BaoThanhCong;
        foreach (var source in sources)
        {
            source.PropertyChanged -= XuLyThayDoiTrangThai;
            source.Notices.PropertyChanged -= XuLyThayDoiTrangThai;
            source.Notices.Published -= HienThongBao;
        }
        sources.Clear();
        AnThongBao();
    }

    private void XuLyThayDoiTrangThai(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(PageFeedback.LoadError)) CapNhatThongBao();
        if (e.PropertyName is nameof(IPageFeedback.IsBusy) or nameof(PageFeedback.Activity))
        {
            if (Busy) AnThongBao();
            else CapNhatThongBao();
        }
    }

    private PageFeedback? FailedLoad => sources.Select(x => x.Notices).FirstOrDefault(x => x.LoadError != null);

    private void CapNhatThongBao()
    {
        var busy = Busy;
        BusyProgress.Visibility = busy ? Visibility.Visible : Visibility.Collapsed;
        BusyLabel.Visibility = busy && Toast.Visibility != Visibility.Visible ? Visibility.Visible : Visibility.Collapsed;
        BusyLabel.Text = sources.Select(x => x.Notices.Activity).FirstOrDefault(x => x != null) ?? "Đang xử lý…";
        StoreHeader.Visibility = busy || Toast.Visibility == Visibility.Visible ? Visibility.Collapsed : Visibility.Visible;
        LoadMessage.Text = FailedLoad?.LoadError ?? "";
        LoadBanner.Visibility = FailedLoad == null ? Visibility.Collapsed : Visibility.Visible;
        RetryButton.IsEnabled = !busy;
    }

    private async void ThuLai(object sender, RoutedEventArgs e)
    {
        if (Busy || FailedLoad?.RetryLoad is not { } reload) return;
        if (EditingForm || CurrentPage is SaleManagementViewModel { IsPageEnabled: false }
            or PurchaseManagementViewModel { CanBrowse: false } or CustomerManagementViewModel { CanBrowse: false }
            or PromotionManagementViewModel { CanBrowse: false }
            or WarrantyManagementViewModel { CanBrowse: false } or BrandManagementViewModel { IsDetailOpen: true }
            or CategoryManagementViewModel { IsDetailOpen: true } or ProductManagementViewModel { IsDetailOpen: true }
            or SupplierManagementViewModel { CanSwitchPartnerTab: false } or SupplierManagementViewModel { Finance.CanBrowse: false }
            or CustomerManagementViewModel { IsDetailOpen: true } or PromotionManagementViewModel { IsDetailOpen: true }
            or WarrantyManagementViewModel { IsDetailOpen: true })
        {
            HienThongBao(new(NoticeKind.Warning, "Đóng biểu mẫu hoặc hoàn tất thao tác hiện tại trước khi tải lại."));
            return;
        }
        await reload();
        CapNhatThongBao();
    }

    private void BaoThanhCong(string text) => HienThongBao(new(NoticeKind.Success, text));

    private void HienThongBao(PageNotice notice)
    {
        var (label, tone) = notice.Kind switch
        {
            NoticeKind.Error => ("Lỗi", "Danger"),
            NoticeKind.Warning => ("Lưu ý", "Warning"),
            NoticeKind.Success => ("Thành công", "Success"),
            _ => ("Thông tin", "Primary")
        };
        var color = (Brush)FindResource(tone + "Brush");
        // Lịch sử chỉ giữ văn bản, không giữ biểu mẫu hoặc lệnh có thể thực thi lại.
        Notifications.Items.Insert(0, new Entry($"{DateTime.Now:HH:mm}  ·  {label}", notice.Text, color));
        if (Notifications.Items.Count > 30) Notifications.Items.RemoveAt(30);
        NoNotifications.Visibility = Visibility.Collapsed;
        AnThongBao();
        if (notice.Text == FailedLoad?.LoadError) return; // Đã có dải lỗi cố định kèm Thử lại.
        undo = notice.Undo;
        Toast.Background = (Brush)FindResource(tone + "SoftBrush");
        ToastLabel.Text = label;
        ToastLabel.Foreground = ToastText.Foreground = color;
        ToastText.Text = notice.Text;
        Toast.ToolTip = notice.Text;
        UndoButton.Visibility = undo == null ? Visibility.Collapsed : Visibility.Visible;
        Toast.Visibility = Visibility.Visible;
        StoreHeader.Visibility = BusyLabel.Visibility = Visibility.Collapsed;
        feedbackTimer.Interval = TimeSpan.FromSeconds(undo != null || notice.Kind is NoticeKind.Error or NoticeKind.Warning ? 10 : 5);
        feedbackTimer.Start();
    }

    private void AnThongBao()
    {
        feedbackTimer.Stop();
        undo = null;
        Toast.Visibility = Visibility.Collapsed;
        CapNhatThongBao();
    }

    private void HoanTac(object sender, RoutedEventArgs e)
    {
        var action = undo;
        AnThongBao();
        action?.Invoke();
    }

    private void XuLyAnThongBao(object sender, RoutedEventArgs e) => AnThongBao();
    private void MoDanhSachThongBao(object sender, RoutedEventArgs e)
    {
        NotificationPopup.IsOpen = true;
        Dispatcher.InvokeAsync(() => { if (NotificationPopup.IsOpen) NotificationClose.Focus(); });
    }
    private void DongDanhSachThongBao(object sender, RoutedEventArgs e)
    {
        NotificationPopup.IsOpen = false;
        NotificationButton.Focus();
    }
    private void XuLyPhimThongBao(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Escape) return;
        DongDanhSachThongBao(sender, e);
        e.Handled = true;
    }
}
