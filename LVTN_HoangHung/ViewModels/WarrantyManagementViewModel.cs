using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LVTN_HoangHung.Data.Repositories;
using LVTN_HoangHung.Items;
using LVTN_HoangHung.Validation;
using System.Collections.ObjectModel;

namespace LVTN_HoangHung.ViewModels;

public partial class WarrantyManagementViewModel : ObservableObject
{
    private readonly IWarrantyRepository repository;
    private List<WarrantyItem> all = new();
    private int page = 1;
    private int filteredCount;
    private const int PageSize = 8;
    public ObservableCollection<WarrantyItem> Receipts { get; } = new();
    public ObservableCollection<WarrantyItem> History { get; } = new();
    public IReadOnlyList<WarrantyStatus> Statuses => WarrantyValidation.Statuses;
    public IReadOnlyList<WarrantyStatus> Filters { get; } = new[] { new WarrantyStatus("", "Tất cả trạng thái") }.Concat(WarrantyValidation.Statuses).ToList();

    [ObservableProperty] private string searchText = "";
    [ObservableProperty] private string statusFilter = "";
    [ObservableProperty] private WarrantyItem? selectedReceipt;
    [ObservableProperty] private WarrantyItem? draft;
    [ObservableProperty] private WarrantyDeviceItem? device;
    [ObservableProperty] private bool isBusy;
    [ObservableProperty] private bool isEditing;
    [ObservableProperty] private bool isDetailOpen;
    [ObservableProperty] private bool isAddOpen;
    [ObservableProperty] private string notice = "";
    [ObservableProperty] private string lookupNotice = "Nhập sê-ri và chọn Tra cứu.";
    [ObservableProperty] private string dialogMode = "";

    public bool CanBrowse => !IsBusy && !IsEditing && DialogMode == "";
    public bool CanChange => CanBrowse && SelectedReceipt is { IsClosed: false };
    public bool CanPrint => CanBrowse && SelectedReceipt != null;
    public bool CanEditSerial => IsEditing && IsAddOpen && !IsBusy;
    public bool CanSave => IsEditing && !IsBusy;
    public bool CanInteract => !IsBusy;
    public bool IsDialogOpen => DialogMode != "";
    public bool IsCancelDialog => DialogMode == "cancel";
    public string DialogTitle => IsCancelDialog ? "Xác nhận hủy phiếu bảo hành" : "Xác nhận bàn giao thiết bị";
    public string DialogDescription => IsCancelDialog
        ? "Chuyển phiếu sang Hủy và giữ lịch sử tiếp nhận."
        : "Thiết bị sẽ được chuyển sang Đã trả theo ngày bàn giao dưới đây.";
    public string DialogConfirmText => IsCancelDialog ? "Đồng ý hủy" : "Xác nhận bàn giao";
    public string Summary => $"{all.Count} phiếu · {all.Count(x => x.Status == "DANG_XU_LY")} đang xử lý · {all.Count(x => x.Status == "TIEP_NHAN")} tiếp nhận";
    public string PageText => page.ToString();
    public string PaginationSummary => $"Hiển thị {Receipts.Count} trên {filteredCount} bản ghi";
    public string HistoryTitle => $"Lịch sử phiếu · {Device?.Serial ?? SelectedReceipt?.Serial ?? "Chưa chọn thiết bị"}";
    public bool CanPrevious => CanBrowse && page > 1;
    public bool CanNext => CanBrowse && page * PageSize < filteredCount;

    public WarrantyManagementViewModel() : this(new WarrantyRepository()) { }
    public WarrantyManagementViewModel(IWarrantyRepository repository) => this.repository = repository;

    partial void OnSearchTextChanged(string value)
    {
        page = 1;
        Filter();
    }

    partial void OnStatusFilterChanged(string value)
    {
        page = 1;
        Filter();
    }

    partial void OnIsBusyChanged(bool value) => NotifyState();
    partial void OnIsEditingChanged(bool value) => NotifyState();
    partial void OnIsAddOpenChanged(bool value) => NotifyState();
    partial void OnDialogModeChanged(string value) => NotifyState();
    partial void OnDraftChanged(WarrantyItem? value) => NotifyState();
    partial void OnDeviceChanged(WarrantyDeviceItem? value) => NotifyState();

    partial void OnSelectedReceiptChanged(WarrantyItem? value)
    {
        if (IsEditing)
            return;
        Draft = value?.Copy();
        Device = value?.Device;
        LookupNotice = value == null ? "Nhập sê-ri và chọn Tra cứu." : "Thông tin thiết bị của phiếu đã lưu.";
        SetHistory(value?.Serial);
        NotifyState();
    }

    private void NotifyState()
    {
        EditCommand.NotifyCanExecuteChanged();
        foreach (var name in new[] { nameof(CanBrowse), nameof(CanChange), nameof(CanPrint),
            nameof(CanEditSerial), nameof(CanSave), nameof(CanInteract), nameof(IsDialogOpen), nameof(IsCancelDialog), nameof(DialogTitle),
            nameof(DialogDescription), nameof(DialogConfirmText), nameof(Summary), nameof(PageText),
            nameof(PaginationSummary), nameof(HistoryTitle), nameof(CanPrevious), nameof(CanNext) })
            OnPropertyChanged(name);
    }

    private void Filter(int? selectId = null)
    {
        var key = SearchText.Trim();
        var rows = all.Where(x => (StatusFilter == "" || x.Status == StatusFilter)
            && (key.Length == 0 || new[] { x.Code, x.Serial, x.Customer, x.Phone, x.Product }
                .Any(text => text.Contains(key, StringComparison.CurrentCultureIgnoreCase)))).ToList();
        filteredCount = rows.Count;
        if (selectId.HasValue)
        {
            var index = rows.FindIndex(x => x.Id == selectId);
            if (index >= 0)
                page = index / PageSize + 1;
        }
        page = Math.Clamp(page, 1, Math.Max(1, (rows.Count + PageSize - 1) / PageSize));
        var id = selectId ?? SelectedReceipt?.Id;
        Receipts.Clear();
        foreach (var row in rows.Skip((page - 1) * PageSize).Take(PageSize))
            Receipts.Add(row);
        SelectedReceipt = Receipts.FirstOrDefault(x => x.Id == id);
        NotifyState();
    }

    private void SetHistory(string? serial)
    {
        History.Clear();
        foreach (var row in all.Where(x => x.Serial.Equals(serial, StringComparison.OrdinalIgnoreCase)))
            History.Add(row);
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
            all = await repository.LoadAsync();
            Filter();
            Notice = "Đã tải danh sách bảo hành.";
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

    [RelayCommand]
    private void Add()
    {
        if (!CanBrowse)
            return;
        Draft = new WarrantyItem();
        Device = null;
        History.Clear();
        LookupNotice = "Nhập sê-ri và chọn Tra cứu.";
        Notice = "";
        IsAddOpen = true;
        IsEditing = true;
    }

    public IRelayCommand CloseDetailsCommand => CancelEditCommand;

    [RelayCommand]
    private void ViewDetails()
    {
        if (CanPrint)
            IsDetailOpen = true;
    }

    [RelayCommand(CanExecute = nameof(CanChange))]
    private void Edit()
    {
        if (!CanChange)
            return;
        Draft = SelectedReceipt!.Copy();
        IsDetailOpen = true;
        IsEditing = true;
        Notice = "";
    }

    [RelayCommand]
    private void CancelEdit()
    {
        if (IsBusy)
            return;
        IsAddOpen = false;
        IsDetailOpen = false;
        IsEditing = false;
        Draft = SelectedReceipt?.Copy();
        Device = SelectedReceipt?.Device;
        SetHistory(SelectedReceipt?.Serial);
        Notice = "";
    }

    [RelayCommand]
    private async Task LookupAsync()
    {
        if (!CanEditSerial || Draft == null)
            return;
        Device = null;
        History.Clear();
        if (string.IsNullOrWhiteSpace(Draft.Serial))
        {
            LookupNotice = "Hãy nhập mã sê-ri.";
            return;
        }
        IsBusy = true;
        try
        {
            Device = await repository.FindDeviceAsync(Draft.Serial);
            if (Device == null)
            {
                LookupNotice = "Không tìm thấy mã sê-ri thiết bị.";
                return;
            }
            foreach (var row in await repository.HistoryAsync(Device.Serial))
                History.Add(row);
            LookupNotice = History.Any(x => WarrantyValidation.IsActive(x.Status))
                ? "Thiết bị có phiếu chưa kết thúc. Hãy xử lý phiếu hiện tại trước." : "Đã tìm thấy thiết bị.";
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

    [RelayCommand]
    private async Task SaveAsync()
    {
        if (!CanSave || Draft == null)
            return;
        Draft.Validate();
        if (WarrantyValidation.Validate(Draft) is { } error)
        {
            Notice = error;
            return;
        }
        if (IsAddOpen && (Device == null || !Device.Serial.Equals(Draft.Serial.Trim(), StringComparison.OrdinalIgnoreCase)))
        {
            Notice = "Hãy tra cứu đúng mã sê-ri trước khi tiếp nhận.";
            return;
        }
        await PersistAsync(Draft);
    }

    [RelayCommand]
    private void CancelReceipt()
    {
        if (!CanChange)
            return;
        Draft = SelectedReceipt!.Copy();
        DialogMode = "cancel";
        Notice = "";
    }

    [RelayCommand]
    private void Handover()
    {
        if (!CanChange)
            return;
        Draft = SelectedReceipt!.Copy();
        Draft.Status = "DA_TRA";
        Draft.ReturnedDate = DateTime.Today;
        DialogMode = "handover";
        Notice = "";
    }

    [RelayCommand]
    private void CloseDialog()
    {
        if (IsBusy)
            return;
        DialogMode = "";
        Draft = SelectedReceipt?.Copy();
        Notice = "";
    }

    [RelayCommand]
    private async Task ConfirmAsync()
    {
        if (!IsDialogOpen || IsBusy || Draft == null)
            return;
        var item = Draft.Copy();
        item.Status = IsCancelDialog ? "HUY" : "DA_TRA";
        if (IsCancelDialog)
            item.ReturnedDate = null;
        if (WarrantyValidation.Validate(item) is { } error)
        {
            Notice = error;
            return;
        }
        await PersistAsync(item);
    }

    private async Task PersistAsync(WarrantyItem item)
    {
        IsBusy = true;
        try
        {
            var id = await repository.SaveAsync(item);
            IsAddOpen = false;
            var keepFilters = IsDetailOpen;
            IsDetailOpen = false;
            IsEditing = false;
            DialogMode = "";
            // Việc ghi đã thành công; lỗi tải lại không được báo là lỗi lưu.
            SelectedReceipt = null;
            Draft = null;
            Device = null;
            History.Clear();
            try
            {
                all = await repository.LoadAsync();
                if (!keepFilters)
                {
                    SearchText = "";
                    StatusFilter = "";
                }
                Filter(id);
                Notice = "Đã lưu phiếu bảo hành.";
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine(ex);
                Notice = "Đã lưu phiếu. Chưa tải lại được danh sách; hãy chọn Tải lại.";
            }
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

    private void Report(Exception ex)
    {
        System.Diagnostics.Debug.WriteLine(ex);
        Notice = ex is InvalidOperationException ? ex.Message : "Không thể truy cập dữ liệu bảo hành. Hãy kiểm tra kết nối và thử lại.";
    }
}
