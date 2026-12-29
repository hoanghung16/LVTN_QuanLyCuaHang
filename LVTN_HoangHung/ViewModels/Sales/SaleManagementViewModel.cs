using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LVTN_HoangHung.Data.Repositories;
using LVTN_HoangHung.Items;
using LVTN_HoangHung.Services;

namespace LVTN_HoangHung.ViewModels;

public partial class SaleManagementViewModel : ObservableObject, IOperationFeedback, IPageFeedback
{
    public PageFeedback Notices { get; } = new("dữ liệu bán hàng");

    public event Action<string>? OperationSucceeded;

    private readonly ISaleRepository repository;
    private readonly AppSettingsStore settings;
    private Func<Task>? confirmAction;
    private bool reviewingSettlement;
    [ObservableProperty] private int selectedTab;
    [ObservableProperty] private bool isBusy;
    [ObservableProperty] private bool isDialogOpen;
    [ObservableProperty] private string notice = "Chọn biến thể để bắt đầu bán hàng.";
    [ObservableProperty] private string error = "";
    [ObservableProperty] private string connectionSummary = "Chưa tải dữ liệu";
    [ObservableProperty] private string dialogTitle = "";
    [ObservableProperty] private string dialogMessage = "";
    [ObservableProperty] private string confirmText = "Xác nhận";
    [ObservableProperty] private bool isDestructive;

    public SaleManagementViewModel() : this(new SaleRepository(), new CustomerRepository()) { }

    public SaleManagementViewModel(ISaleRepository repository, ICustomerRepository customers, AppSettingsStore? settings = null)
    {
        this.repository = repository;
        this.settings = settings ?? AppSettingsStore.Instance;
        this.customers = customers;
        PhoneLookup = new(customers, ChonKhachHangCu, Customers);
        PendingSerials.CollectionChanged += (_, _) => CapNhatTrangThai();
        Lines.CollectionChanged += (_, _) =>
        {
            if (!replacingLines)
                CapNhatDanhSachKhuyenMai();
            CapNhatTrangThai();
        };
    }

    public bool IsIdle => !IsBusy;
    public bool IsPageEnabled => !NeedsReview && !IsBusy && !IsDialogOpen && !IsAddOpen && !IsDetailsOpen;
    public bool CanEdit => IsPageEnabled && IsEditable;
    public bool HasConfirmAction => confirmAction != null;

    private void CapNhatTrangThai()
    {
        foreach (var name in new[] { nameof(IsIdle), nameof(IsPageEnabled), nameof(IsEditable), nameof(CanEdit), nameof(CanSave), nameof(SaveHint),
            nameof(RequiresPromotionSelection), nameof(CanCheckout), nameof(CanReload),
            nameof(IsEditingLine), nameof(CanChangeLines), nameof(CanChooseVariant),
            nameof(CanCancel), nameof(CanPrint), nameof(HasPendingTransfer), nameof(CanEditNew), nameof(CanSaveNew), nameof(AddStatus), nameof(HasSelection),
            nameof(NeedsSerial), nameof(NeedsQuantity), nameof(InvoiceTitle), nameof(InvoiceStatus), nameof(InvoiceSubtitle),
            nameof(PendingSummary), nameof(SubtotalText), nameof(DiscountText), nameof(TotalText), nameof(LineSummary),
            nameof(HasConfirmAction), nameof(CanOpenHistory), nameof(HistorySummary), nameof(HasChanges),
            nameof(SelectedCustomerSummary), nameof(HasCustomerMatches), nameof(CustomerSearchSummary),
            nameof(HasAvailablePromotions), nameof(CanClearPromotions), nameof(OfferSummary), nameof(PromotionPreviewText) })
            OnPropertyChanged(name);
        BoKhuyenMaiCommand.NotifyCanExecuteChanged();
    }

    partial void OnIsBusyChanged(bool value)
    {
        if (value)
            IsCustomerSearchOpen = false;
        CapNhatTrangThai();
    }

    partial void OnIsDialogOpenChanged(bool value)
    {
        if (value)
            IsCustomerSearchOpen = false;
        CapNhatTrangThai();
    }

    partial void OnSelectedTabChanged(int value) => IsCustomerSearchOpen = false;

    [RelayCommand]
    private async Task TaiLaiAsync()
    {
        if (!CanReload)
            return;
        await ThucHienAsync("Không thể tải dữ liệu bán hàng", async () =>
        {
            var variants = await repository.TaiBienTheAsync();
            var options = await repository.TaiKhachHangAsync();
            var history = await repository.TaiLichSuAsync();
            allVariants = variants;
            var customerId = SelectedCustomer?.Id;
            Customers.Clear();
            foreach (var option in options.Where(x => x.Id > 0))
                Customers.Add(option);
            SelectedCustomer = Customers.FirstOrDefault(x => x.Id == customerId);
            LocKhachHang();
            Brands.Clear();
            Brands.Add("Tất cả thương hiệu");
            foreach (var brand in allVariants.Select(x => x.Brand).Distinct().OrderBy(x => x))
                Brands.Add(brand);
            Categories.Clear();
            Categories.Add("Tất cả danh mục");
            foreach (var category in allVariants.Select(x => x.Category).Distinct().OrderBy(x => x))
                Categories.Add(category);
            SelectedBrand = Brands.Contains(SelectedBrand) ? SelectedBrand : Brands[0];
            SelectedCategory = Categories.Contains(SelectedCategory) ? SelectedCategory : Categories[0];
            LocBienThe();
            CapNhatDanhSachKhuyenMai();
            allHistory = history;
            LocLichSuHoaDon();
            ConnectionSummary = $"Đã tải dữ liệu · {DateTime.Now:HH:mm dd/MM/yyyy}";
            Notices.BaoTaiThanhCong();
        }, loading: true);
    }

    public Task TaiDuLieuAsync() => TaiLaiAsync();

    private void HoiXacNhan(string title, string message, string confirm, Func<Task> action, bool destructive = false)
    {
        DialogTitle = title;
        DialogMessage = message;
        ConfirmText = confirm;
        confirmAction = action;
        IsDestructive = destructive;
        IsDialogOpen = true;
    }

    internal void BaoLoi(string title, string message)
    {
        CheckoutForm = null;
        Error = message;
        DialogTitle = title;
        DialogMessage = message;
        ConfirmText = "Đóng";
        confirmAction = null;
        IsDestructive = false;
        IsDialogOpen = true;
    }

    [RelayCommand]
    private void DongHopThoai()
    {
        if (IsBusy)
            return;
        if (confirmAction != null) ConfirmationCode = null;
        if (confirmAction != null && CheckoutForm is { QrImage: not null } form)
        {
            var invoice = IsDetailsOpen ? ViewedInvoice! : persisted;
            interruptedPayment = (invoice.Fingerprint, form);
        }
        if (confirmAction != null && CheckoutForm != null && !IsDetailsOpen)
        {
            var held = string.Join(", ", persisted.Lines.SelectMany(x => x.Serials));
            Notice = $"Đã giữ nháp {persisted.Code}. Tồn chưa trừ." + (held.Length > 0 ? $" Mã đang giữ: {held}." : "");
            if (CheckoutForm.QrImage != null) Notice += " Bấm Thanh toán để mở lại mã QR.";
        }
        confirmAction = null;
        IsDialogOpen = false;
        CheckoutForm = null;
    }

    [RelayCommand]
    private async Task XacNhanAsync()
    {
        if (IsBusy || !IsDialogOpen || CheckoutForm is { CanConfirm: false } ||
            !ValidConfirmationCode)
            return;
        var action = confirmAction;
        confirmAction = null;
        DongHopThoai();
        try { if (action != null) await action(); }
        finally { ConfirmationCode = null; }
    }

    private async Task ThucHienAsync(string errorTitle, Func<Task> action, bool writesInvoice = false, bool settlement = false, bool loading = false)
    {
        if (IsBusy || NeedsReview)
            return;
        IsBusy = true;
        Error = "";
        if (writesInvoice)
            Notice = "";
        try
        {
            await action();
        }
        catch (DuplicatePhoneException ex)
        {
            PhoneLookup.Match = ex.Customer;
        }
        catch (CommitUnknownException ex)
        {
            reviewingSettlement = settlement;
            PendingId = ex.Id;
            await DoiChieuHoaDonChoXuLyAsync();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine(ex);
            var message = ex is InvalidOperationException ? ex.Message
                : writesInvoice ? "Hãy kiểm tra kết nối và tra cứu lịch sử hóa đơn trước khi thử lại."
                : "Hãy kiểm tra kết nối cơ sở dữ liệu rồi thử lại.";
            if (writesInvoice && !settlement && persisted.Id > 0 && IsEditable)
                Notice = $"Hãy kiểm tra hóa đơn {persisted.Code} trong lịch sử trước khi tiếp tục.";
            if (loading)
            {
                Notices.BaoLoiTaiDuLieu(ex, TaiDuLieuAsync);
                Error = Notices.LoadError!;
                ConnectionSummary = "Chưa tải được dữ liệu";
            }
            else
                BaoLoi(errorTitle, PageFeedback.MoTaLoiCoSoDuLieu(ex) is { } reason ? reason + " " + message : message);
        }
        finally
        {
            IsBusy = false;
            CapNhatTrangThai();
        }
    }
}
