using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LVTN_HoangHung.Data.Repositories;
using LVTN_HoangHung.Items;
using LVTN_HoangHung.Validation;
using System.Collections.ObjectModel;

namespace LVTN_HoangHung.ViewModels;

public partial class WarrantyManagementViewModel : ObservableObject, IOperationFeedback, IPageFeedback
{
    public PageFeedback Notices { get; } = new("danh sách bảo hành");

    public event Action<string>? OperationSucceeded;

    private readonly IWarrantyRepository repository;
    private List<WarrantyItem> all = new();
    private int page = 1;
    private int filteredCount;
    private const int PageSize = 8;
    public ObservableCollection<WarrantyItem> Receipts { get; } = new();
    public ObservableCollection<WarrantyItem> History { get; } = new();
    public IReadOnlyList<WarrantyStatus> Statuses => WarrantyValidation.Statuses;
    public IReadOnlyList<WarrantyStatus> Filters { get; } = new[] { new WarrantyStatus("", "Tất cả trạng thái") }.Concat(WarrantyValidation.Statuses).ToList();

    [ObservableProperty] private string deviceSearch = "";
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
    [ObservableProperty] private bool noticeIsSuccess;
    partial void OnNoticeChanged(string value) => NoticeIsSuccess = false;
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
        LocDanhSach();
    }

    partial void OnDeviceSearchChanged(string value)
    {
        if (!CanBrowse) return;
        SelectedReceipt = null;
        Device = null;
        History.Clear();
        LookupNotice = "Nhập mã sê-ri rồi nhấn Enter để tra cứu.";
    }

    partial void OnStatusFilterChanged(string value)
    {
        page = 1;
        LocDanhSach();
    }

    partial void OnIsBusyChanged(bool value) => CapNhatTrangThai();
    partial void OnIsEditingChanged(bool value) => CapNhatTrangThai();
    partial void OnIsAddOpenChanged(bool value) => CapNhatTrangThai();
    partial void OnDialogModeChanged(string value) => CapNhatTrangThai();
    partial void OnDraftChanged(WarrantyItem? value) => CapNhatTrangThai();
    partial void OnDeviceChanged(WarrantyDeviceItem? value) => CapNhatTrangThai();

    partial void OnSelectedReceiptChanged(WarrantyItem? value)
    {
        if (IsEditing)
            return;
        Draft = value?.SaoChep();
        Device = value?.Device;
        LookupNotice = value == null ? "Nhập sê-ri và chọn Tra cứu." : "Thông tin thiết bị của phiếu đã lưu.";
        CapNhatLichSu(value?.Serial);
        CapNhatTrangThai();
    }

    private void CapNhatTrangThai()
    {
        SuaCommand.NotifyCanExecuteChanged();
        foreach (var name in new[] { nameof(CanBrowse), nameof(CanChange), nameof(CanPrint),
            nameof(CanEditSerial), nameof(CanSave), nameof(CanInteract), nameof(IsDialogOpen), nameof(IsCancelDialog), nameof(DialogTitle),
            nameof(DialogDescription), nameof(DialogConfirmText), nameof(Summary), nameof(PageText),
            nameof(PaginationSummary), nameof(HistoryTitle), nameof(CanPrevious), nameof(CanNext) })
            OnPropertyChanged(name);
    }

    private void LocDanhSach(int? selectId = null)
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
        CapNhatTrangThai();
    }

    private void CapNhatLichSu(string? serial)
    {
        History.Clear();
        foreach (var row in all.Where(x => x.Serial.Equals(serial, StringComparison.OrdinalIgnoreCase)))
            History.Add(row);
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
            all = await repository.TaiDuLieuAsync();
            LocDanhSach();
            Notice = "Đã tải danh sách bảo hành.";
            NoticeIsSuccess = true;
            Notices.BaoTaiThanhCong();
        }
        catch (Exception ex)
        {
            Notices.BaoLoiTaiDuLieu(ex, TaiDuLieuAsync);
            NoticeIsSuccess = false;
            Notice = Notices.LoadError!;
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private void Them()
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

    public IRelayCommand DongChiTietCommand => HuySuaCommand;

    [RelayCommand]
    private void XemChiTiet()
    {
        if (CanPrint)
            IsDetailOpen = true;
    }

    [RelayCommand(CanExecute = nameof(CanChange))]
    private void Sua()
    {
        if (!CanChange)
            return;
        Draft = SelectedReceipt!.SaoChep();
        IsDetailOpen = true;
        IsEditing = true;
        Notice = "";
    }

    [RelayCommand]
    private void HuySua()
    {
        if (IsBusy)
            return;
        IsAddOpen = false;
        IsDetailOpen = false;
        IsEditing = false;
        Draft = SelectedReceipt?.SaoChep();
        Device = SelectedReceipt?.Device;
        CapNhatLichSu(SelectedReceipt?.Serial);
        Notice = "";
    }

    [RelayCommand]
    private async Task TimKiemThietBiAsync()
    {
        if (!CanBrowse) return;
        SelectedReceipt = null;
        await TimThietBiAsync(DeviceSearch);
    }

    [RelayCommand]
    private async Task TraCuuAsync()
    {
        if (!CanEditSerial || Draft == null)
            return;
        await TimThietBiAsync(Draft.Serial);
    }

    private async Task TimThietBiAsync(string serial)
    {
        Device = null;
        History.Clear();
        if (string.IsNullOrWhiteSpace(serial) || serial.Length > 100)
        {
            LookupNotice = "Nhập mã thiết bị từ 1 đến 100 ký tự.";
            return;
        }
        IsBusy = true;
        try
        {
            Device = await repository.TimThietBiAsync(serial);
            if (Device == null)
            {
                LookupNotice = "Không tìm thấy mã sê-ri thiết bị.";
                return;
            }
            foreach (var row in await repository.TaiLichSuAsync(Device.Serial))
                History.Add(row);
            if (History.FirstOrDefault(x => !x.IsClosed) is { } open)
            {
                var id = open.Id;
                all = await repository.TaiDuLieuAsync();
                IsEditing = IsAddOpen = false;
                SearchText = StatusFilter = "";
                LocDanhSach(id);
                IsDetailOpen = SelectedReceipt?.Id == id;
                Notice = LookupNotice = $"Thiết bị đã có phiếu {open.Code}.";
                return;
            }
            if (IsAddOpen && Draft != null) Draft.ReceivedDate = Device.ServerDate.Date;
            LookupNotice = WarrantyValidation.LayLoiTiepNhan(Device, Device.ServerDate) ?? "Thiết bị đủ điều kiện tiếp nhận.";
        }
        catch (Exception ex)
        {
            Device = null;
            BaoLoi(ex);
            LookupNotice = Notice;
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task LuuAsync()
    {
        if (!CanSave || Draft == null)
            return;
        Draft.KiemTraHopLe();
        if (WarrantyValidation.KiemTraHopLe(Draft) is { } error)
        {
            Notice = error;
            return;
        }
        if (IsAddOpen && (Device == null || !Device.Serial.Equals(Draft.Serial.Trim(), StringComparison.OrdinalIgnoreCase)))
        {
            Notice = "Hãy tra cứu đúng mã sê-ri trước khi tiếp nhận.";
            return;
        }
        if (IsAddOpen && WarrantyValidation.LayLoiTiepNhan(Device!, Draft.ReceivedDate!.Value) is { } invalid)
        {
            Notice = invalid;
            return;
        }
        await GhiDuLieuAsync(Draft);
    }

    [RelayCommand]
    private void HuyTiepNhan()
    {
        if (!CanChange)
            return;
        Draft = SelectedReceipt!.SaoChep();
        DialogMode = "cancel";
        Notice = "";
    }

    [RelayCommand]
    private void BanGiao()
    {
        if (!CanChange)
            return;
        Draft = SelectedReceipt!.SaoChep();
        Draft.Status = "DA_TRA";
        Draft.ReturnedDate = DateTime.Today;
        DialogMode = "handover";
        Notice = "";
    }

    [RelayCommand]
    private void DongHopThoai()
    {
        if (IsBusy)
            return;
        DialogMode = "";
        Draft = SelectedReceipt?.SaoChep();
        Notice = "";
    }

    [RelayCommand]
    private async Task XacNhanAsync()
    {
        if (!IsDialogOpen || IsBusy || Draft == null)
            return;
        var item = Draft.SaoChep();
        item.Status = IsCancelDialog ? "HUY" : "DA_TRA";
        if (IsCancelDialog)
            item.ReturnedDate = null;
        if (WarrantyValidation.KiemTraHopLe(item) is { } error)
        {
            Notice = error;
            return;
        }
        await GhiDuLieuAsync(item);
    }

    private async Task GhiDuLieuAsync(WarrantyItem item)
    {
        IsBusy = true;
        try
        {
            var id = await repository.LuuAsync(item);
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
                all = await repository.TaiDuLieuAsync();
                if (!keepFilters)
                {
                    SearchText = "";
                    StatusFilter = "";
                }
                LocDanhSach(id);
                var code = $"BH{item.ReceivedDate:yyMMdd}-{id:D3}";
                Notice = item.Status switch
                {
                    "HUY" => $"Đã hủy phiếu bảo hành {code}.",
                    "DA_TRA" => $"Đã trả thiết bị cho khách theo phiếu bảo hành {code}.",
                    _ when item.Id == 0 => $"Đã thêm phiếu bảo hành {code}.",
                    _ => $"Đã cập nhật phiếu bảo hành {code} · {item.StatusText}."
                };
                Notices.XoaLoiTai();
                OperationSucceeded?.Invoke(Notice);
                NoticeIsSuccess = true;
            }
            catch (Exception ex)
            {
                Notices.BaoLoiTaiDuLieu(ex, TaiDuLieuAsync, saved: true);
                Notice = "Đã lưu phiếu. Chưa tải lại được danh sách; hãy chọn Tải lại.";
            }
        }
        catch (Exception ex)
        {
            BaoLoi(ex);
        }
        finally
        {
            IsBusy = false;
        }
    }

    private void BaoLoi(Exception ex)
    {
        System.Diagnostics.Debug.WriteLine(ex);
        Notice = PageFeedback.MoTaLoiCoSoDuLieu(ex) ?? (ex is InvalidOperationException ? ex.Message : "Không thể truy cập dữ liệu bảo hành. Hãy kiểm tra kết nối và thử lại.");
    }
}
