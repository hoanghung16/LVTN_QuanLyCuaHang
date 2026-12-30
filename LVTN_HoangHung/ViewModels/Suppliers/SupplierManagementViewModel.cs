using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LVTN_HoangHung.Data.Repositories;
using LVTN_HoangHung.Items;
using LVTN_HoangHung.Validation;
using System.Collections.ObjectModel;

namespace LVTN_HoangHung.ViewModels;

public partial class SupplierManagementViewModel : ObservableObject, IOperationFeedback, IPageFeedback
{
    public PageFeedback Notices { get; } = new("danh sách nhà cung cấp");

    public event Action<string>? OperationSucceeded;
    public event Action<int, int>? PaymentRequested;

    public FinanceCompanyViewModel Finance { get; } = new();
    public SupplierManagementViewModel()
    {
        Finance.OperationSucceeded += message => OperationSucceeded?.Invoke(message);
    }

    private readonly SupplierRepository repository = new();
    private readonly PurchaseRepository purchaseRepository = new();
    private List<SupplierItem> all = new();
    private const int PageSize = 8;
    private int page = 1;
    private int filteredCount;
    private Func<Task>? confirmAction;
    public ObservableCollection<SupplierItem> Suppliers { get; } = new();
    public ObservableCollection<SupplierReceiptItem> Receipts { get; } = new();
    [ObservableProperty] private PurchaseReceiptItem? viewedReceipt;
    [ObservableProperty] private bool isReceiptOpen;
    public string[] StatusOptions { get; } = { SupplierItem.Active, SupplierItem.Inactive };
    public string[] StatusFilters { get; } = { "Tất cả trạng thái", SupplierItem.Active, SupplierItem.Inactive };
    public string[] ReceiptStatuses { get; } = { "Tất cả trạng thái", "Nháp", "Đã xác nhận", "Đã hủy" };
    public string[] PaymentFilters { get; } = { "Tất cả thanh toán", "Đã thanh toán", "Chưa thanh toán" };
    [ObservableProperty] private SupplierItem? selectedSupplier;
    [ObservableProperty] private SupplierItem? draft;
    [ObservableProperty] private SupplierItem addDraft = new();
    [ObservableProperty] private string addError = "";
    [ObservableProperty] private bool isAddOpen;
    [ObservableProperty] private string searchText = "";
    [ObservableProperty] private string selectedFilter = "Tất cả trạng thái";
    [ObservableProperty] private string receiptSearch = "";
    [ObservableProperty] private string receiptFilter = "Tất cả trạng thái";
    [ObservableProperty] private string receiptPaymentFilter = "Tất cả thanh toán";
    [ObservableProperty] private bool isEditing;
    [ObservableProperty, NotifyPropertyChangedFor(nameof(CanSwitchPartnerTab))] private bool isDetailOpen;
    [ObservableProperty] private bool isBusy;
    [ObservableProperty] private bool isDialogOpen;
    [ObservableProperty] private bool isReasonVisible;
    [ObservableProperty] private bool isDestructive;
    [ObservableProperty] private string dialogTitle = "";
    [ObservableProperty] private string dialogMessage = "";
    [ObservableProperty] private string dialogDetail = "";
    [ObservableProperty] private string confirmText = "Đóng";
    [ObservableProperty] private string reason = "";
    [ObservableProperty] private string error = "";
    [ObservableProperty] private string connectionSummary = "Chưa tải dữ liệu CSDL";
    [ObservableProperty] private string lastUpdated = "";
    public bool IsIdle => !IsBusy;
    public bool CanBrowse => !IsBusy && !IsEditing && !IsAddOpen && !IsReceiptOpen && !IsDialogOpen;
    public bool CanSwitchPartnerTab => CanBrowse && !IsDetailOpen;
    public bool CanEditNew => IsAddOpen && !IsBusy;
    public bool CanSaveNew => CanEditNew && !AddDraft.HasErrors;
    public bool IsFormReadOnly => !IsEditing || IsBusy;
    public bool CanEdit => CanBrowse && SelectedSupplier != null;
    public bool CanDisable => CanEdit && SelectedSupplier?.Status == SupplierItem.Active;
    public bool CanEnable => CanEdit && SelectedSupplier?.Status == SupplierItem.Inactive;
    public bool CanEditDraft => IsEditing && !IsBusy;
    public bool CanSave => CanEditDraft && Draft is { HasErrors: false };
    public bool CanPrevious => CanBrowse && page > 1;
    public bool CanNext => CanBrowse && page * PageSize < filteredCount;
    public bool HasConfirmAction => confirmAction != null;
    public string PageText => page.ToString();
    public string Summary => $"{all.Count} nhà cung cấp · {all.Sum(x => x.ReceiptCount)} phiếu nhập liên kết";
    public string ActiveSummary => $"{all.Count(x => x.Status == SupplierItem.Active)} đang sử dụng";
    public string SelectionSummary => SelectedSupplier == null
        ? "Chưa chọn nhà cung cấp"
        : $"Đã chọn: {SelectedSupplier.Code} · {SelectedSupplier.Name}";
    public string PaginationSummary => filteredCount == 0
        ? "Không có nhà cung cấp phù hợp"
        : $"Hiển thị {(page - 1) * PageSize + 1}–{Math.Min(page * PageSize, filteredCount)} trên {filteredCount} bản ghi";
    public string ReceiptTitle => SelectedSupplier == null ? "Phiếu nhập liên kết" : $"Phiếu nhập liên kết · {SelectedSupplier.Code}";
    public string ReceiptSummary => $"{Receipts.Count} / {SelectedSupplier?.ReceiptCount ?? 0} phiếu";

    partial void OnSelectedSupplierChanged(SupplierItem? value)
    {
        Draft = value?.SaoChep();
        Error = "";
        ReceiptSearch = "";
        ReceiptFilter = ReceiptStatuses[0];
        ReceiptPaymentFilter = PaymentFilters[0];
        LocPhieuNhap();
        CapNhatTrangThai();
    }

    partial void OnDraftChanged(SupplierItem? value)
    {
        CauHinhKiemTra(value);
    }

    partial void OnAddDraftChanged(SupplierItem value) => CauHinhKiemTra(value);

    private void CauHinhKiemTra(SupplierItem? item)
    {
        if (item != null)
        {
            item.NameExists = name => all.Any(x => x.Id != item.Id && x.Name.Trim().Equals(name, StringComparison.OrdinalIgnoreCase));
            item.PropertyChanged -= XuLyThayDoiBanNhap;
            item.PropertyChanged += XuLyThayDoiBanNhap;
            item.ErrorsChanged -= XuLyThayDoiLoiBanNhap;
            item.ErrorsChanged += XuLyThayDoiLoiBanNhap;
            item.KiemTraHopLe();
        }
    }

    private void XuLyThayDoiLoiBanNhap(object? sender, System.ComponentModel.DataErrorsChangedEventArgs e) => CapNhatTrangThai();

    private void XuLyThayDoiBanNhap(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName is not (nameof(SupplierItem.Name) or nameof(SupplierItem.Phone) or nameof(SupplierItem.Email)
            or nameof(SupplierItem.Address) or nameof(SupplierItem.Notes) or nameof(SupplierItem.Status)))
            return;
        if (ReferenceEquals(sender, AddDraft))
            AddError = "";
        if (ReferenceEquals(sender, Draft))
            Error = "";
    }

    partial void OnIsEditingChanged(bool value) => CapNhatTrangThai();
    partial void OnIsAddOpenChanged(bool value) => CapNhatTrangThai();
    partial void OnIsDialogOpenChanged(bool value) => CapNhatTrangThai();
    partial void OnIsReceiptOpenChanged(bool value) => CapNhatTrangThai();
    partial void OnIsBusyChanged(bool value) => CapNhatTrangThai();

    partial void OnSearchTextChanged(string value)
    {
        page = 1;
        LocDanhSach();
    }

    partial void OnSelectedFilterChanged(string value)
    {
        page = 1;
        LocDanhSach();
    }

    partial void OnReceiptSearchChanged(string value) => LocPhieuNhap();
    partial void OnReceiptFilterChanged(string value) => LocPhieuNhap();
    partial void OnReceiptPaymentFilterChanged(string value) => LocPhieuNhap();

    private void CapNhatTrangThai()
    {
        foreach (var name in new[]
        {
            nameof(IsIdle), nameof(CanBrowse), nameof(CanSwitchPartnerTab), nameof(CanSaveNew), nameof(CanEditNew), nameof(CanEditDraft),
            nameof(IsFormReadOnly), nameof(CanEdit), nameof(CanDisable), nameof(CanEnable), nameof(CanSave),
            nameof(CanPrevious), nameof(CanNext), nameof(SelectionSummary), nameof(ReceiptTitle)
        })
            OnPropertyChanged(name);
    }

    [RelayCommand]
    private void TimKiem()
    {
        page = 1;
        LocDanhSach();
        Notices.PhatThongBao(NoticeKind.Info, $"Tìm thấy {filteredCount} nhà cung cấp.");
    }

    [RelayCommand]
    private void TimPhieuNhap()
    {
        LocPhieuNhap();
        Notices.PhatThongBao(NoticeKind.Info, $"Tìm thấy {Receipts.Count} phiếu nhập.");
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

    private void LocDanhSach(int? selectId = null)
    {
        var query = SearchText.Trim();
        var rows = all.Where(x => (SelectedFilter == StatusFilters[0] || x.Status == SelectedFilter) &&
            (query.Length == 0 || x.Code.Contains(query, StringComparison.OrdinalIgnoreCase) || x.Name.Contains(query, StringComparison.OrdinalIgnoreCase) || x.Phone.Contains(query, StringComparison.OrdinalIgnoreCase)))
            .ToList();
        filteredCount = rows.Count;
        if (selectId.HasValue)
        {
            var index = rows.FindIndex(x => x.Id == selectId);
            if (index >= 0)
                page = index / PageSize + 1;
        }
        page = Math.Clamp(page, 1, Math.Max(1, (rows.Count + PageSize - 1) / PageSize));
        var oldId = selectId ?? SelectedSupplier?.Id;
        Suppliers.Clear();
        foreach (var item in rows.Skip((page - 1) * PageSize).Take(PageSize))
            Suppliers.Add(item);
        SelectedSupplier = Suppliers.FirstOrDefault(x => x.Id == oldId) ?? Suppliers.FirstOrDefault();
        foreach (var name in new[] { nameof(Summary), nameof(ActiveSummary), nameof(PageText), nameof(PaginationSummary) })
            OnPropertyChanged(name);
        CapNhatTrangThai();
    }

    private void LocPhieuNhap()
    {
        Receipts.Clear();
        foreach (var item in SelectedSupplier?.Receipts ?? new())
            if ((ReceiptFilter == ReceiptStatuses[0] || item.Status == ReceiptFilter)
                && (ReceiptPaymentFilter == PaymentFilters[0] || item.Paid == (ReceiptPaymentFilter == PaymentFilters[1]))
                && item.Code.Contains(ReceiptSearch.Trim(), StringComparison.OrdinalIgnoreCase))
                Receipts.Add(item);
        OnPropertyChanged(nameof(ReceiptSummary));
    }

    [RelayCommand]
    private Task TaiLai() => TaiDuLieuAsync();

    public async Task TaiDuLieuAsync()
    {
        if (IsBusy || IsEditing || IsAddOpen)
            return;
        IsBusy = true;
        try
        {
            await TaiLaiAsync();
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

    private async Task TaiLaiAsync(int? id = null)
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
        AddDraft = new SupplierItem();
        AddError = "";
        IsAddOpen = true;
    }

    [RelayCommand]
    private void HuyThem()
    {
        if (IsBusy)
            return;
        IsAddOpen = false;
        AddDraft = new SupplierItem();
        AddError = "";
    }

    [RelayCommand]
    private async Task LuuMoiAsync()
    {
        if (!CanSaveNew)
            return;
        AddDraft.KiemTraHopLe();
        AddError = SupplierValidation.KiemTraHopLe(AddDraft) ?? "";
        if (AddError.Length > 0)
            return;
        if (all.Any(x => x.Name.Trim().Equals(AddDraft.Name.Trim(), StringComparison.OrdinalIgnoreCase)))
        {
            AddError = "Tên nhà cung cấp đã tồn tại.";
            return;
        }
        var snapshot = AddDraft.SaoChep();
        await GhiDuLieuAsync(async () => await repository.LuuAsync(snapshot), "Đã thêm nhà cung cấp.");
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
        if (CanEdit)
        {
            Draft = SelectedSupplier!.SaoChep();
            IsDetailOpen = true;
            IsEditing = true;
            Error = "";
        }
    }

    [RelayCommand]
    private void Huy()
    {
        if (IsBusy)
            return;
        Draft = SelectedSupplier?.SaoChep();
        IsDetailOpen = false;
        IsEditing = false;
        Error = "";
    }

    [RelayCommand]
    private async Task LuuAsync()
    {
        if (!CanSave || Draft == null)
            return;
        Draft.KiemTraHopLe();
        Error = SupplierValidation.KiemTraHopLe(Draft) ?? "";
        if (Error.Length > 0)
            return;
        if (all.Any(x => x.Id != Draft.Id && x.Name.Trim().Equals(Draft.Name.Trim(), StringComparison.OrdinalIgnoreCase)))
        {
            Error = "Tên nhà cung cấp đã tồn tại.";
            return;
        }
        var snapshot = Draft.SaoChep();
        if (SelectedSupplier != null && snapshot.Id == SelectedSupplier.Id && snapshot.Status != SelectedSupplier.Status)
        {
            HienHopThoai("Xác nhận thay đổi trạng thái", $"Chuyển {snapshot.Code} · {snapshot.Name} sang {snapshot.Status}?",
                "", "Lưu thay đổi", () => GhiDuLieuAsync(async () => await repository.LuuAsync(snapshot), "Đã lưu nhà cung cấp."));
            return;
        }
        await GhiDuLieuAsync(async () => await repository.LuuAsync(snapshot), "Đã lưu nhà cung cấp.");
    }

    private async Task GhiDuLieuAsync(Func<Task<int?>> write, string message)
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
            Error = "";
            if (!keepFilters)
            {
                SearchText = "";
                SelectedFilter = StatusFilters[0];
            }
            try
            {
                await TaiLaiAsync(id);
                Notices.XoaLoiTai();
                OperationSucceeded?.Invoke(message);
            }
            catch (Exception ex)
            {
                Notices.BaoLoiTaiDuLieu(ex, TaiDuLieuAsync, saved: true);
                SelectedSupplier = null;
                Draft = null;
                Suppliers.Clear();
                Receipts.Clear();
                ConnectionSummary = "Đã ghi dữ liệu, chưa tải lại được";
                HienHopThoai("Đã lưu CSDL", "Thao tác đã được ghi nhưng chưa tải lại được danh sách. Bấm Tải lại để cập nhật.");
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

    [RelayCommand]
    private void VoHieuHoa()
    {
        if (!CanDisable)
            return;
        var item = SelectedSupplier!;
        HienHopThoai(
            "Xác nhận ngừng sử dụng",
            $"Ngừng sử dụng {item.Code} · {item.Name}?",
            "Nhà cung cấp sẽ không xuất hiện khi lập phiếu nhập mới.",
            "Ngừng sử dụng",
            () => GhiDuLieuAsync(async () =>
            {
                await repository.CapNhatTrangThaiAsync(item.Id, false, Reason, item.OriginalState);
                return item.Id;
            }, "Đã ngừng sử dụng nhà cung cấp."), reason: true);
    }

    [RelayCommand]
    private void KichHoat()
    {
        if (!CanEnable)
            return;
        var item = SelectedSupplier!;
        HienHopThoai(
            "Xác nhận sử dụng lại",
            $"Sử dụng lại {item.Code} · {item.Name}?",
            "Nhà cung cấp có thể được chọn cho phiếu nhập mới.",
            "Sử dụng lại",
            () => GhiDuLieuAsync(async () =>
            {
                await repository.CapNhatTrangThaiAsync(item.Id, true, "", item.OriginalState);
                return item.Id;
            }, "Đã sử dụng lại nhà cung cấp."));
    }

    [RelayCommand]
    private void Xoa()
    {
        if (!CanEdit)
            return;
        var item = SelectedSupplier!;
        if (item.ReceiptCount > 0)
        {
            HienHopThoai(
                "Không thể xóa nhà cung cấp",
                $"{item.Code} · {item.Name} có {item.ReceiptCount} phiếu nhập.");
            return;
        }
        HienHopThoai(
            "Xác nhận xóa nhà cung cấp",
            $"Xóa {item.Code} · {item.Name}?",
            "Thao tác này không thể hoàn tác.",
            "Xóa",
            () => GhiDuLieuAsync(async () =>
            {
                await repository.XoaAsync(item.Id, item.OriginalState);
                return null;
            }, "Đã xóa nhà cung cấp."), destructive: true);
    }

    [RelayCommand]
    private void DenThanhToanPhieuNhap(SupplierReceiptItem? receipt)
    {
        if (IsBusy || IsEditing || IsAddOpen || IsDialogOpen) return;
        if (IsReceiptOpen)
        {
            if (ViewedReceipt is { CanConfirmPayment: true } current)
                PaymentRequested?.Invoke(current.Id, current.SupplierId);
            return;
        }
        if (receipt is { CanConfirmPayment: true } && SelectedSupplier is { } supplier && Receipts.Contains(receipt))
            PaymentRequested?.Invoke(receipt.Id, supplier.Id);
    }

    [RelayCommand]
    private async Task XemPhieuNhapAsync(SupplierReceiptItem? receipt)
    {
        if (receipt == null || !CanBrowse)
            return;
        IsBusy = true;
        try
        {
            ViewedReceipt = await purchaseRepository.TaiDuLieuAsync(receipt.Id);
            IsReceiptOpen = true;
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

    [RelayCommand]
    private void DongPhieuNhap()
    {
        if (!IsBusy)
            IsReceiptOpen = false;
    }

    [RelayCommand]
    private void DongHopThoai()
    {
        if (!IsBusy)
            IsDialogOpen = false;
    }

    [RelayCommand]
    private async Task XacNhanAsync()
    {
        if (IsBusy)
            return;
        var action = confirmAction;
        IsDialogOpen = false;
        if (action != null)
            await action();
    }

    private void HienHopThoai(string title, string message, string detail = "", string confirm = "Đóng", Func<Task>? action = null, bool reason = false, bool destructive = false)
    {
        DialogTitle = title;
        DialogMessage = message;
        DialogDetail = detail;
        ConfirmText = confirm;
        confirmAction = action;
        OnPropertyChanged(nameof(HasConfirmAction));
        Reason = "";
        IsReasonVisible = reason;
        IsDestructive = destructive;
        IsDialogOpen = true;
    }

    private void BaoLoi(Exception ex)
    {
        System.Diagnostics.Debug.WriteLine(ex);
        var message = ex is InvalidOperationException ? ex.Message : ex is Microsoft.EntityFrameworkCore.DbUpdateException
            ? "Không thể ghi dữ liệu. Nhà cung cấp có thể đang được sử dụng hoặc dữ liệu đã thay đổi. Hãy tải lại để kiểm tra."
            : "Không thể truy cập cơ sở dữ liệu. Kiểm tra SQL Server và cấu hình kết nối, rồi bấm Tải lại.";
        ConnectionSummary = "Thao tác CSDL chưa thành công";
        HienHopThoai("Không thể hoàn tất", PageFeedback.MoTaLoiCoSoDuLieu(ex) ?? message);
    }
}
