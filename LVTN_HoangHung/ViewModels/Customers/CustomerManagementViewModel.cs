using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LVTN_HoangHung.Data.Repositories;
using LVTN_HoangHung.Items;
using LVTN_HoangHung.Validation;
using Microsoft.EntityFrameworkCore;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Text;

namespace LVTN_HoangHung.ViewModels;

public partial class CustomerManagementViewModel : ObservableObject, IOperationFeedback, IPageFeedback
{
    public PageFeedback Notices { get; } = new("danh sách khách hàng");

    public event Action<string>? OperationSucceeded;

    private readonly ICustomerRepository repository;
    private List<CustomerItem> all = new();
    private const int PageSize = 5;
    private int page = 1;
    private int filteredCount;
    private Func<Task>? confirmAction;
    public ObservableCollection<CustomerItem> Customers { get; } = new();
    public ObservableCollection<CustomerInvoiceItem> Invoices { get; } = new();

    [ObservableProperty] private CustomerItem? selectedCustomer;
    [ObservableProperty] private CustomerItem? draft;
    [ObservableProperty] private CustomerItem addDraft = new();
    [ObservableProperty] private bool isAddOpen;
    [ObservableProperty] private CustomerInvoiceItem? selectedInvoice;
    [ObservableProperty] private CustomerInvoiceItem? viewedInvoice;
    [ObservableProperty] private bool isInvoiceOpen;
    [ObservableProperty] private bool isEditing;
    [ObservableProperty] private bool isDetailOpen;
    [ObservableProperty] private bool isBusy;
    [ObservableProperty] private bool isDialogOpen;
    [ObservableProperty] private string searchText = "";
    [ObservableProperty] private string error = "";
    [ObservableProperty] private string connectionSummary = "Chưa tải dữ liệu CSDL";
    [ObservableProperty] private string lastUpdated = "";
    [ObservableProperty] private string dialogTitle = "";
    [ObservableProperty] private string dialogMessage = "";
    [ObservableProperty] private string dialogDetail = "";
    [ObservableProperty] private string confirmText = "Đóng";
    [ObservableProperty] private bool isDestructive;

    public CustomerManagementViewModel() : this(new CustomerRepository()) { }
    public CustomerPhoneLookup PhoneLookup { get; }
    public CustomerManagementViewModel(ICustomerRepository repository)
    {
        this.repository = repository;
        PhoneLookup = new(repository, ChonKhachHangCu);
    }

    private async void ChonKhachHangCu(SaleCustomerOption customer)
    {
        if (IsBusy) return;
        IsAddOpen = IsEditing = IsDetailOpen = false;
        SearchText = "";
        IsBusy = true;
        try
        {
            await TaiLaiDuLieuAsync(customer.Id);
        }
        catch (Exception ex) { BaoLoi(ex); }
        finally { IsBusy = false; }
    }
    public bool IsIdle => !IsBusy;
    public bool IsPageEnabled => !IsBusy && !IsDialogOpen && !IsInvoiceOpen && !IsAddOpen;
    public bool CanBrowse => IsPageEnabled && !IsEditing;
    public bool CanEditNew => IsAddOpen && !IsBusy && !IsDialogOpen;
    public bool CanSaveNew => CanEditNew && !AddDraft.HasErrors;
    public string AddStatus => IsBusy ? "Đang lưu..." : "Chưa lưu";
    public bool HasDraft => Draft != null;
    public bool HasCustomer => SelectedCustomer != null;
    public bool IsFormReadOnly => !IsEditing || IsBusy;
    public bool CanEdit => CanBrowse && HasCustomer;
    public bool CanSave => IsEditing && !IsBusy && Draft is { HasErrors: false };
    public bool CanPrevious => CanBrowse && page > 1;
    public bool CanNext => CanBrowse && page * PageSize < filteredCount;
    public bool CanViewInvoice => CanBrowse && SelectedInvoice != null;
    public bool HasConfirmAction => confirmAction != null;
    public string Summary => $"{all.Count} khách hàng";
    public string PageText => page.ToString();
    public string SelectionSummary => SelectedCustomer == null ? "Chưa chọn khách hàng" : $"Đã chọn: {SelectedCustomer.Name}";
    public string HistoryTitle => SelectedCustomer == null ? "Lịch sử mua hàng" : $"Lịch sử mua hàng · {SelectedCustomer.Name}";
    public string InvoiceSummary => $"{Invoices.Count} hóa đơn";
    public string SpendingSummary => $"Tổng chi tiêu: {SelectedCustomer?.TotalSpentText ?? CustomerInvoiceItem.DinhDangTien(0)}";
    public string HistoryNotice => Invoices.Count == 0 ? "Khách hàng chưa có hóa đơn."
        : $"{SelectedCustomer?.OrderCount ?? 0} hóa đơn được tính vào tổng chi tiêu.";
    public string PaginationSummary => filteredCount == 0 ? "Không có khách hàng phù hợp"
        : $"Hiển thị {(page - 1) * PageSize + 1}–{Math.Min(page * PageSize, filteredCount)} trên {filteredCount} khách hàng";

    partial void OnSelectedCustomerChanged(CustomerItem? value)
    {
        Draft = value?.SaoChep();
        Invoices.Clear();
        foreach (var invoice in value?.Invoices ?? new())
            Invoices.Add(invoice);
        SelectedInvoice = null;
        Error = "";
        CapNhatTrangThai();
    }

    partial void OnDraftChanged(CustomerItem? oldValue, CustomerItem? newValue)
    {
        if (oldValue != null)
            oldValue.ErrorsChanged -= XuLyThayDoiLoiBanNhap;
        if (newValue != null)
        {
            newValue.ErrorsChanged += XuLyThayDoiLoiBanNhap;
            newValue.KiemTraHopLe();
        }
        CapNhatTrangThai();
    }

    private void XuLyThayDoiLoiBanNhap(object? sender, System.ComponentModel.DataErrorsChangedEventArgs e) => CapNhatTrangThai();

    partial void OnAddDraftChanged(CustomerItem? oldValue, CustomerItem newValue)
    {
        if (oldValue != null)
            oldValue.ErrorsChanged -= XuLyThayDoiLoiBanNhap;
        newValue.ErrorsChanged += XuLyThayDoiLoiBanNhap;
        newValue.KiemTraHopLe();
        CapNhatTrangThai();
    }

    partial void OnIsAddOpenChanged(bool value)
    {
        PhoneLookup.TheoDoi(value ? AddDraft : null);
        CapNhatTrangThai();
    }
    partial void OnIsEditingChanged(bool value)
    {
        PhoneLookup.TheoDoi(value ? Draft : null);
        CapNhatTrangThai();
    }
    partial void OnIsBusyChanged(bool value) => CapNhatTrangThai();
    partial void OnIsDialogOpenChanged(bool value) => CapNhatTrangThai();
    partial void OnIsInvoiceOpenChanged(bool value) => CapNhatTrangThai();
    partial void OnSelectedInvoiceChanged(CustomerInvoiceItem? value) => CapNhatTrangThai();

    partial void OnSearchTextChanged(string value)
    {
        page = 1;
        LocDanhSach();
    }

    private void CapNhatTrangThai()
    {
        foreach (var property in new[]
        {
            nameof(IsIdle), nameof(IsPageEnabled), nameof(CanBrowse), nameof(HasDraft), nameof(HasCustomer), nameof(IsFormReadOnly),
            nameof(CanEditNew), nameof(CanSaveNew), nameof(AddStatus),
            nameof(CanEdit), nameof(CanSave), nameof(CanPrevious), nameof(CanNext), nameof(CanViewInvoice),
            nameof(SelectionSummary), nameof(HistoryTitle),
            nameof(InvoiceSummary), nameof(SpendingSummary), nameof(HistoryNotice), nameof(HasConfirmAction),
            nameof(Summary), nameof(PageText), nameof(PaginationSummary)
        })
            OnPropertyChanged(property);
    }

    // Tìm không phân biệt dấu tiếng Việt; số điện thoại bỏ ký tự định dạng.
    private static string ChuanHoaTuKhoa(string text) => new(text.Normalize(NormalizationForm.FormD)
        .Where(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark && char.IsLetterOrDigit(c))
        .Select(c => char.ToLowerInvariant(c == 'đ' || c == 'Đ' ? 'd' : c)).ToArray());

    private void LocDanhSach(int? selectId = null)
    {
        var key = ChuanHoaTuKhoa(SearchText.Trim());

        var rows = all
            .Where(customer =>
                string.IsNullOrEmpty(key) ||
                ChuanHoaTuKhoa(customer.Name).Contains(key) ||
                ChuanHoaTuKhoa(customer.Code).Contains(key) ||
                ChuanHoaTuKhoa(customer.Phone).Contains(key))
            .ToList();

        filteredCount = rows.Count;

        var idToSelect = selectId ?? SelectedCustomer?.Id;

        if (selectId.HasValue)
        {
            var index = rows.FindIndex(customer => customer.Id == selectId.Value);
            if (index >= 0)
                page = index / PageSize + 1;
        }

        var totalPages = Math.Max(1, (filteredCount + PageSize - 1) / PageSize);
        page = Math.Clamp(page, 1, totalPages);

        Customers.Clear();

        var startIndex = (page - 1) * PageSize;
        foreach (var customer in rows.Skip(startIndex).Take(PageSize))
            Customers.Add(customer);

        SelectedCustomer = Customers.FirstOrDefault(customer => customer.Id == idToSelect);

        CapNhatTrangThai();
    }

    [RelayCommand]
    private void TrangTruoc()
    {
        if (CanPrevious)
        {
            page--;
            LocDanhSach();
        }
    }

    [RelayCommand]
    private void TrangSau()
    {
        if (CanNext)
        {
            page++;
            LocDanhSach();
        }
    }

    [RelayCommand]
    private Task TaiLai() => TaiDuLieuAsync();

    public async Task TaiDuLieuAsync()
    {
        if (!CanBrowse)
            return;
        IsBusy = true;
        try
        {
            await TaiLaiDuLieuAsync();
            Notices.BaoTaiThanhCong();
        }
        catch (Exception ex)
        {
            Notices.BaoLoiTaiDuLieu(ex, TaiDuLieuAsync);
            ConnectionSummary = "Chưa tải được dữ liệu";
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task TaiLaiDuLieuAsync(int? id = null)
    {
        all = await repository.TaiDuLieuAsync();
        ConnectionSummary = "Đã kết nối cơ sở dữ liệu";
        LastUpdated = $"Dữ liệu cập nhật {DateTime.Now:HH:mm · dd/MM/yyyy}";
        LocDanhSach(id);
    }

    [RelayCommand]
    private void Them()
    {
        if (!CanBrowse)
            return;
        AddDraft = new CustomerItem();
        IsAddOpen = true;
    }

    [RelayCommand]
    private void HuyThem()
    {
        if (!CanEditNew)
            return;
        IsAddOpen = false;
        AddDraft = new CustomerItem();
    }

    [RelayCommand]
    private async Task LuuMoiAsync()
    {
        if (!CanEditNew)
            return;
        AddDraft.KiemTraHopLe();
        if (AddDraft.HasErrors || CustomerValidation.KiemTraHopLe(AddDraft) != null)
            return;
        var snapshot = AddDraft.SaoChep();
        await GhiDuLieuAsync(async () => await repository.LuuAsync(snapshot), "Đã thêm khách hàng.");
    }

    public IRelayCommand DongChiTietCommand => HuyCommand;

    [RelayCommand]
    private void XemChiTiet()
    {
        if (CanEdit)
            IsDetailOpen = true;
    }

    [RelayCommand]
    private void Sua()
    {
        if (!CanEdit)
            return;
        Draft = SelectedCustomer!.SaoChep();
        IsDetailOpen = true;
        IsEditing = true;
        Error = "";
    }

    [RelayCommand]
    private void Huy()
    {
        if (IsBusy)
            return;
        IsDetailOpen = false;
        IsEditing = false;
        Draft = SelectedCustomer?.SaoChep();
        Error = "";
    }

    [RelayCommand]
    private async Task LuuAsync()
    {
        if (!IsEditing || IsBusy || Draft == null)
            return;
        Draft.KiemTraHopLe();
        Error = CustomerValidation.KiemTraHopLe(Draft) ?? "";
        if (Draft.HasErrors || Error.Length > 0)
            return;
        var snapshot = Draft.SaoChep();
        await GhiDuLieuAsync(async () => await repository.LuuAsync(snapshot), "Đã lưu thông tin khách hàng.");
    }

    private async Task GhiDuLieuAsync(Func<Task<int?>> write, string message)
    {
        if (IsBusy)
            return;
        IsBusy = true;
        try
        {
            if ((IsAddOpen || IsEditing) && await PhoneLookup.KiemTraSoDienThoaiAsync()) return;
            var id = await write();
            IsAddOpen = false;
            var keepFilters = IsDetailOpen;
            IsDetailOpen = false;
            IsEditing = false;
            if (!keepFilters)
            {
                SearchText = "";
            }
            Error = "";
            try
            {
                await TaiLaiDuLieuAsync(id);
                Notices.XoaLoiTai();
                OperationSucceeded?.Invoke(message);
            }
            catch (Exception ex)
            {
                Notices.BaoLoiTaiDuLieu(ex, TaiDuLieuAsync, saved: true);
                all.Clear();
                Customers.Clear();
                SelectedCustomer = null;
                Draft = null;
                filteredCount = 0;
                ConnectionSummary = "Đã ghi dữ liệu, chưa tải lại được";
                HienHopThoai("Đã ghi dữ liệu", "Thao tác đã được lưu. Bấm Tải lại để cập nhật danh sách; không cần lưu lần nữa.");
            }
        }
        catch (DuplicatePhoneException ex)
        {
            PhoneLookup.Match = ex.Customer;
        }
        catch (Exception ex)
        {
            BaoLoi(ex);
        }
        finally
        {
            IsBusy = false;
            CapNhatTrangThai();
        }
    }

    [RelayCommand]
    private void Xoa()
    {
        if (!CanEdit)
            return;
        var item = SelectedCustomer!;
        if (item.Invoices.Count > 0)
        {
            HienHopThoai(
                "Không thể xóa khách hàng",
                $"Khách hàng có {item.Invoices.Count} hóa đơn liên kết.",
                $"{item.Code} · {item.Name}");
            return;
        }
        HienHopThoai(
            "Xác nhận xóa khách hàng",
            $"Xóa {item.Code} · {item.Name}?",
            "Thao tác này không thể hoàn tác.", "Xóa", async () => await GhiDuLieuAsync(async () =>
            {
                await repository.XoaAsync(item.Id, item.OriginalState);
                return null;
            }, "Đã xóa khách hàng."));
    }

    [RelayCommand]
    private void MoHoaDon()
    {
        if (!CanViewInvoice)
            return;
        ViewedInvoice = SelectedInvoice;
        IsInvoiceOpen = true;
    }

    [RelayCommand]
    private void DongHoaDon()
    {
        if (!IsBusy)
            IsInvoiceOpen = false;
    }

    [RelayCommand]
    private void DongHopThoai()
    {
        if (!IsBusy)
        {
            IsDialogOpen = false;
            confirmAction = null;
        }
    }

    [RelayCommand]
    private async Task XacNhanAsync()
    {
        if (IsBusy)
            return;
        var action = confirmAction;
        IsDialogOpen = false;
        confirmAction = null;
        if (action != null)
            await action();
    }

    private void HienHopThoai(string title, string message, string detail = "", string confirm = "Đóng", Func<Task>? action = null)
    {
        DialogTitle = title;
        DialogMessage = message;
        DialogDetail = detail;
        ConfirmText = confirm;
        confirmAction = action;
        IsDestructive = action != null;
        IsDialogOpen = true;
    }

    private void BaoLoi(Exception ex)
    {
        System.Diagnostics.Debug.WriteLine(ex);
        var message = ex is InvalidOperationException ? ex.Message
            : ex is DbUpdateConcurrencyException ? "Dữ liệu đã thay đổi trên máy khác. Hãy hủy chỉnh sửa và tải lại."
            : ex is DbUpdateException ? "Không thể ghi dữ liệu. Khách hàng có thể vừa được liên kết với hóa đơn. Hãy tải lại để kiểm tra."
            : "Không thể truy cập cơ sở dữ liệu. Kiểm tra SQL Server và cấu hình kết nối rồi bấm Tải lại.";
        ConnectionSummary = "Thao tác CSDL chưa thành công";
        HienHopThoai("Không thể hoàn tất", PageFeedback.MoTaLoiCoSoDuLieu(ex) ?? message);
    }
}
