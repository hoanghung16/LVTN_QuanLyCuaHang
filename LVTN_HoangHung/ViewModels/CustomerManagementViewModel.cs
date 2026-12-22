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

public partial class CustomerManagementViewModel : ObservableObject
{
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
    [ObservableProperty] private string notice = "Thông tin khách hàng và lịch sử mua hàng.";
    [ObservableProperty] private string connectionSummary = "Chưa tải dữ liệu CSDL";
    [ObservableProperty] private string lastUpdated = "";
    [ObservableProperty] private string dialogTitle = "";
    [ObservableProperty] private string dialogMessage = "";
    [ObservableProperty] private string dialogDetail = "";
    [ObservableProperty] private string confirmText = "Đóng";
    [ObservableProperty] private bool isDestructive;

    public CustomerManagementViewModel() : this(new CustomerRepository()) { }
    public CustomerManagementViewModel(ICustomerRepository repository) => this.repository = repository;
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
    public string SpendingSummary => $"Tổng chi tiêu: {SelectedCustomer?.TotalSpentText ?? CustomerInvoiceItem.Money(0)}";
    public string HistoryNotice => Invoices.Count == 0 ? "Khách hàng chưa có hóa đơn."
        : $"{SelectedCustomer?.OrderCount ?? 0} hóa đơn được tính vào tổng chi tiêu.";
    public string PaginationSummary => filteredCount == 0 ? "Không có khách hàng phù hợp"
        : $"Hiển thị {(page - 1) * PageSize + 1}–{Math.Min(page * PageSize, filteredCount)} trên {filteredCount} khách hàng";

    partial void OnSelectedCustomerChanged(CustomerItem? value)
    {
        Draft = value?.Copy();
        Invoices.Clear();
        foreach (var invoice in value?.Invoices ?? new())
            Invoices.Add(invoice);
        SelectedInvoice = null;
        Error = "";
        NotifyState();
    }

    partial void OnDraftChanged(CustomerItem? oldValue, CustomerItem? newValue)
    {
        if (oldValue != null)
            oldValue.ErrorsChanged -= DraftErrorsChanged;
        if (newValue != null)
        {
            newValue.ErrorsChanged += DraftErrorsChanged;
            newValue.Validate();
        }
        NotifyState();
    }

    private void DraftErrorsChanged(object? sender, System.ComponentModel.DataErrorsChangedEventArgs e) => NotifyState();

    partial void OnAddDraftChanged(CustomerItem? oldValue, CustomerItem newValue)
    {
        if (oldValue != null)
            oldValue.ErrorsChanged -= DraftErrorsChanged;
        newValue.ErrorsChanged += DraftErrorsChanged;
        newValue.Validate();
        NotifyState();
    }

    partial void OnIsAddOpenChanged(bool value) => NotifyState();
    partial void OnIsEditingChanged(bool value) => NotifyState();
    partial void OnIsBusyChanged(bool value) => NotifyState();
    partial void OnIsDialogOpenChanged(bool value) => NotifyState();
    partial void OnIsInvoiceOpenChanged(bool value) => NotifyState();
    partial void OnSelectedInvoiceChanged(CustomerInvoiceItem? value) => NotifyState();

    partial void OnSearchTextChanged(string value)
    {
        page = 1;
        Filter();
    }

    private void NotifyState()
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
    private static string SearchKey(string text) => new(text.Normalize(NormalizationForm.FormD)
        .Where(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark && char.IsLetterOrDigit(c))
        .Select(c => char.ToLowerInvariant(c == 'đ' || c == 'Đ' ? 'd' : c)).ToArray());

    private void Filter(int? selectId = null)
    {
        var key = SearchKey(SearchText.Trim());

        var rows = all
            .Where(customer =>
                string.IsNullOrEmpty(key) ||
                SearchKey(customer.Name).Contains(key) ||
                SearchKey(customer.Code).Contains(key) ||
                SearchKey(customer.Phone).Contains(key))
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

        NotifyState();
    }

    [RelayCommand]
    private void Previous()
    {
        if (CanPrevious)
        {
            page--;
            Filter();
        }
    }

    [RelayCommand]
    private void Next()
    {
        if (CanNext)
        {
            page++;
            Filter();
        }
    }

    [RelayCommand]
    private Task Reload() => LoadAsync();

    public async Task LoadAsync()
    {
        if (!CanBrowse)
            return;
        IsBusy = true;
        try
        {
            await ReloadDataAsync();
        }
        catch (Exception ex)
        {
            Report(ex);
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task ReloadDataAsync(int? id = null)
    {
        all = await repository.LoadAsync();
        ConnectionSummary = "Đã kết nối cơ sở dữ liệu";
        LastUpdated = $"Dữ liệu cập nhật {DateTime.Now:HH:mm · dd/MM/yyyy}";
        Filter(id);
    }

    [RelayCommand]
    private void Add()
    {
        if (!CanBrowse)
            return;
        AddDraft = new CustomerItem();
        IsAddOpen = true;
    }

    [RelayCommand]
    private void CancelAdd()
    {
        if (!CanEditNew)
            return;
        IsAddOpen = false;
        AddDraft = new CustomerItem();
    }

    [RelayCommand]
    private async Task SaveNewAsync()
    {
        if (!CanEditNew)
            return;
        AddDraft.Validate();
        if (AddDraft.HasErrors || CustomerValidation.Validate(AddDraft) != null)
            return;
        var snapshot = AddDraft.Copy();
        await PersistAsync(async () => await repository.SaveAsync(snapshot), "Đã thêm khách hàng.");
    }

    public IRelayCommand CloseDetailsCommand => CancelCommand;

    [RelayCommand]
    private void ViewDetails()
    {
        if (CanEdit)
            IsDetailOpen = true;
    }

    [RelayCommand]
    private void Edit()
    {
        if (!CanEdit)
            return;
        Draft = SelectedCustomer!.Copy();
        IsDetailOpen = true;
        IsEditing = true;
        Error = "";
    }

    [RelayCommand]
    private void Cancel()
    {
        if (IsBusy)
            return;
        IsDetailOpen = false;
        IsEditing = false;
        Draft = SelectedCustomer?.Copy();
        Error = "";
    }

    [RelayCommand]
    private async Task SaveAsync()
    {
        if (!IsEditing || IsBusy || Draft == null)
            return;
        Draft.Validate();
        Error = CustomerValidation.Validate(Draft) ?? "";
        if (Draft.HasErrors || Error.Length > 0)
            return;
        var snapshot = Draft.Copy();
        await PersistAsync(async () => await repository.SaveAsync(snapshot), "Đã lưu thông tin khách hàng.");
    }

    private async Task PersistAsync(Func<Task<int?>> write, string message)
    {
        if (IsBusy)
            return;
        IsBusy = true;
        try
        {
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
                await ReloadDataAsync(id);
                Notice = message;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine(ex);
                all.Clear();
                Customers.Clear();
                SelectedCustomer = null;
                Draft = null;
                filteredCount = 0;
                ConnectionSummary = "Đã ghi dữ liệu, chưa tải lại được";
                ShowDialog("Đã ghi dữ liệu", "Thao tác đã được lưu. Bấm Tải lại để cập nhật danh sách; không cần lưu lần nữa.");
            }
        }
        catch (Exception ex)
        {
            Report(ex);
        }
        finally
        {
            IsBusy = false;
            NotifyState();
        }
    }

    [RelayCommand]
    private void Delete()
    {
        if (!CanEdit)
            return;
        var item = SelectedCustomer!;
        if (item.Invoices.Count > 0)
        {
            ShowDialog(
                "Không thể xóa khách hàng",
                $"{item.Code} còn {item.Invoices.Count} hóa đơn liên kết nên không thể xóa. Giữ lịch sử để dữ liệu mua hàng và hóa đơn không bị mất.",
                $"{item.Code} · {item.Name}");
            return;
        }
        ShowDialog(
            "Xác nhận xóa khách hàng",
            $"Xóa {item.Code} · {item.Name}? Chỉ xóa khi khách hàng không còn hóa đơn liên kết. Không xóa kèm dữ liệu giao dịch. Hành động này không thể hoàn tác.",
            "Chỉ áp dụng cho hồ sơ đủ điều kiện xóa", "Xóa", async () => await PersistAsync(async () =>
            {
                await repository.DeleteAsync(item.Id, item.OriginalState);
                return null;
            }, "Đã xóa khách hàng."));
    }

    [RelayCommand]
    private void OpenInvoice()
    {
        if (!CanViewInvoice)
            return;
        ViewedInvoice = SelectedInvoice;
        IsInvoiceOpen = true;
    }

    [RelayCommand]
    private void CloseInvoice()
    {
        if (!IsBusy)
            IsInvoiceOpen = false;
    }

    [RelayCommand]
    private void CloseDialog()
    {
        if (!IsBusy)
        {
            IsDialogOpen = false;
            confirmAction = null;
        }
    }

    [RelayCommand]
    private async Task ConfirmAsync()
    {
        if (IsBusy)
            return;
        var action = confirmAction;
        IsDialogOpen = false;
        confirmAction = null;
        if (action != null)
            await action();
    }

    private void ShowDialog(string title, string message, string detail = "", string confirm = "Đóng", Func<Task>? action = null)
    {
        DialogTitle = title;
        DialogMessage = message;
        DialogDetail = detail;
        ConfirmText = confirm;
        confirmAction = action;
        IsDestructive = action != null;
        IsDialogOpen = true;
    }

    private void Report(Exception ex)
    {
        System.Diagnostics.Debug.WriteLine(ex);
        var message = ex is InvalidOperationException ? ex.Message
            : ex is DbUpdateConcurrencyException ? "Dữ liệu đã thay đổi trên máy khác. Hãy hủy chỉnh sửa và tải lại."
            : ex is DbUpdateException ? "Không thể ghi dữ liệu. Khách hàng có thể vừa được liên kết với hóa đơn. Hãy tải lại để kiểm tra."
            : "Không thể truy cập cơ sở dữ liệu. Kiểm tra SQL Server và cấu hình kết nối rồi bấm Tải lại.";
        ConnectionSummary = "Thao tác CSDL chưa thành công";
        ShowDialog("Không thể hoàn tất", message);
    }
}
