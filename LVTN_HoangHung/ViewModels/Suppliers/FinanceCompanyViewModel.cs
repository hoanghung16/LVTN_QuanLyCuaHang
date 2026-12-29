using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LVTN_HoangHung.Data.Repositories;
using LVTN_HoangHung.Items;
using LVTN_HoangHung.Validation;
using Microsoft.EntityFrameworkCore;

namespace LVTN_HoangHung.ViewModels;

public sealed partial class FinanceCompanyViewModel : ObservableObject, IOperationFeedback, IPageFeedback
{
    public PageFeedback Notices { get; } = new("danh sách công ty tài chính");

    private readonly FinanceCompanyRepository repository = new();
    private const int PageSize = 8;
    private List<FinanceCompanyItem> companies = [];
    private int page = 1;
    private int filteredCount;
    private Func<Task>? confirmAction;
    public event Action<string>? OperationSucceeded;

    public string[] StatusOptions { get; } = [FinanceCompanyItem.Cooperating, FinanceCompanyItem.Inactive];
    public string[] StatusFilters { get; } = ["Tất cả trạng thái", FinanceCompanyItem.Cooperating, FinanceCompanyItem.Inactive];
    [ObservableProperty] private string selectedFilter = "Tất cả trạng thái";
    [ObservableProperty] private string query = "";
    [ObservableProperty] private List<FinanceCompanyItem> rows = [];
    [ObservableProperty] private FinanceCompanyItem? selected;
    [ObservableProperty] private FinanceCompanyItem? draft;
    [ObservableProperty] private bool isDetailOpen;
    [ObservableProperty] private bool isBusy;
    [ObservableProperty] private string connectionSummary = "Chưa tải dữ liệu CSDL";
    [ObservableProperty] private string lastUpdated = "";
    [ObservableProperty] private bool isDialogOpen;
    [ObservableProperty] private bool isDestructive;
    [ObservableProperty] private string dialogTitle = "";
    [ObservableProperty] private string dialogMessage = "";
    [ObservableProperty] private string dialogDetail = "";
    [ObservableProperty] private string confirmText = "Đóng";
    public bool IsReasonVisible => false;
    public string Reason { get; set; } = "";
    public bool HasConfirmAction => confirmAction != null;
    public bool IsEditing => Draft != null;
    public bool IsAdding => Draft?.Id == 0;
    public bool IsIdle => !IsBusy;
    public bool CanBrowse => IsIdle && !IsDetailOpen && !IsDialogOpen;
    public bool CanSave => IsIdle && !IsDialogOpen && Draft is { HasErrors: false };
    public bool CanDisable => CanBrowse && Selected?.Active == true;
    public bool CanEnable => CanBrowse && Selected?.Active == false;
    public bool CanPrevious => CanBrowse && page > 1;
    public bool CanNext => CanBrowse && page * PageSize < filteredCount;
    public string PageText => page.ToString();
    public string Summary => $"{companies.Count} công ty · {companies.Sum(x => x.PaymentCount)} giao dịch liên kết";
    public string ActiveSummary => $"{companies.Count(x => x.Active)} đang hợp tác";
    public string SelectionSummary => Selected == null ? "Chưa chọn công ty tài chính" : $"Đã chọn: {Selected.Code} · {Selected.Name}";
    public string PaginationSummary => filteredCount == 0 ? "Không có công ty phù hợp"
        : $"Hiển thị {(page - 1) * PageSize + 1}–{Math.Min(page * PageSize, filteredCount)} trên {filteredCount} bản ghi";

    partial void OnIsBusyChanged(bool value) => CapNhatTrangThai();
    partial void OnIsDetailOpenChanged(bool value) => CapNhatTrangThai();
    partial void OnIsDialogOpenChanged(bool value) => CapNhatTrangThai();
    partial void OnSelectedChanged(FinanceCompanyItem? value) => CapNhatTrangThai();
    partial void OnQueryChanged(string value) => VeTrangDau();
    partial void OnSelectedFilterChanged(string value) => VeTrangDau();

    private void CapNhatTrangThai()
    {
        foreach (var name in new[] { nameof(IsIdle), nameof(CanBrowse), nameof(CanSave), nameof(CanDisable),
            nameof(CanEnable), nameof(CanPrevious), nameof(CanNext), nameof(SelectionSummary) })
            OnPropertyChanged(name);
    }

    [RelayCommand]
    private void TimKiem()
    {
        VeTrangDau();
        Notices.PhatThongBao(NoticeKind.Info, $"Tìm thấy {filteredCount} công ty tài chính.");
    }

    private void VeTrangDau() { page = 1; LocDanhSach(); }
    [RelayCommand]
    private void TrangTruoc() { if (CanPrevious) { page--; LocDanhSach(); } }
    [RelayCommand]
    private void TrangSau() { if (CanNext) { page++; LocDanhSach(); } }

    private void LocDanhSach(int? selectId = null)
    {
        var key = SaleValidation.TaoKhoaTimKiem(Query);
        var matches = companies.Where(x => (SelectedFilter == StatusFilters[0] || x.Status == SelectedFilter) &&
            (key.Length == 0 || SaleValidation.TaoKhoaTimKiem($"{x.Code} {x.Name} {x.Phone} {x.Email} {x.Address} {x.Status}").Contains(key))).ToList();
        filteredCount = matches.Count;
        var index = selectId.HasValue ? matches.FindIndex(x => x.Id == selectId) : -1;
        if (index >= 0)
            page = index / PageSize + 1;
        page = Math.Clamp(page, 1, Math.Max(1, (filteredCount + PageSize - 1) / PageSize));
        var id = selectId ?? Selected?.Id;
        Rows = matches.Skip((page - 1) * PageSize).Take(PageSize).ToList();
        Selected = Rows.FirstOrDefault(x => x.Id == id) ?? Rows.FirstOrDefault();
        OnPropertyChanged(nameof(PageText));
        OnPropertyChanged(nameof(PaginationSummary));
        CapNhatTrangThai();
    }

    [RelayCommand]
    private void XemChiTiet()
    {
        if (CanBrowse && Selected != null) IsDetailOpen = true;
    }

    [RelayCommand]
    private void Them()
    {
        if (CanBrowse) MoTrinhChinhSua(new());
    }

    [RelayCommand]
    private void Sua()
    {
        if (IsIdle && !IsDialogOpen && !IsEditing && Selected != null) MoTrinhChinhSua(Selected.SaoChep());
    }

    private void MoTrinhChinhSua(FinanceCompanyItem item)
    {
        item.NameExists = name => companies.Any(x => x.Id != item.Id && x.Name.Trim().Equals(name, StringComparison.OrdinalIgnoreCase));
        item.ErrorsChanged += (_, _) => OnPropertyChanged(nameof(CanSave));
        item.KiemTraHopLe();
        Draft = item;
        IsDetailOpen = true;
    }

    partial void OnDraftChanged(FinanceCompanyItem? value)
    {
        OnPropertyChanged(nameof(IsEditing));
        OnPropertyChanged(nameof(IsAdding));
        OnPropertyChanged(nameof(CanSave));
    }

    [RelayCommand]
    private void DongChiTiet()
    {
        if (IsBusy || IsDialogOpen) return;
        IsDetailOpen = false;
        Draft = null;
    }

    [RelayCommand]
    private Task LuuAsync()
    {
        if (!CanSave || Draft == null) return Task.CompletedTask;
        var snapshot = Draft.SaoChep();
        var original = IsAdding ? null : Selected;
        if (original != null && original.Active != snapshot.Active)
        {
            XacNhanDoiTrangThai(snapshot, original, "Lưu thay đổi");
            return Task.CompletedTask;
        }
        return GhiDuLieuAsync(snapshot, original, IsAdding ? "Đã thêm công ty tài chính." : "Đã lưu công ty tài chính.");
    }

    [RelayCommand]
    private void VoHieuHoa() { if (CanDisable) DoiTrangThai(false); }
    [RelayCommand]
    private void KichHoat() { if (CanEnable) DoiTrangThai(true); }

    private void DoiTrangThai(bool active)
    {
        var original = Selected!;
        var snapshot = original.SaoChep();
        snapshot.Active = active;
        XacNhanDoiTrangThai(snapshot, original, active ? "Hợp tác lại" : "Ngừng hợp tác");
    }

    private void XacNhanDoiTrangThai(FinanceCompanyItem snapshot, FinanceCompanyItem original, string action)
    {
        HienHopThoai("Xác nhận thay đổi trạng thái", $"Chuyển {snapshot.Code} · {snapshot.Name} sang {snapshot.Status}?",
            snapshot.Active ? "Có thể chọn công ty khi bán trả góp."
                : "Công ty sẽ không xuất hiện khi bán trả góp.",
            action, () => GhiDuLieuAsync(snapshot, original, "Đã cập nhật công ty tài chính."));
    }

    [RelayCommand]
    private void Xoa()
    {
        if (!CanBrowse || Selected is not { } item) return;
        if (item.PaymentCount > 0)
        {
            HienHopThoai("Không thể xóa công ty tài chính", $"{item.Code} · {item.Name} đã có {item.PaymentCount} giao dịch.");
            return;
        }
        HienHopThoai("Xác nhận xóa công ty tài chính", $"Xóa {item.Code} · {item.Name}?",
            "Thao tác này không thể hoàn tác.", "Xóa", () => GhiDuLieuAsync(null, item, "Đã xóa công ty tài chính."), true);
    }

    private Task GhiDuLieuAsync(FinanceCompanyItem? snapshot, FinanceCompanyItem? original, string message) => ThucHienAsync(async () =>
    {
        int? id = null;
        if (snapshot == null) await repository.XoaAsync(original!);
        else id = await repository.LuuAsync(snapshot, original);
        IsDetailOpen = false;
        Draft = null;
        if (original == null)
        {
            Query = "";
            SelectedFilter = StatusFilters[0];
        }
        try { await LamMoiAsync(id); }
        catch (Exception ex)
        {
            Notices.BaoLoiTaiDuLieu(ex, TaiLaiAsync, saved: true);
            companies = [];
            LocDanhSach();
            OnPropertyChanged(nameof(Summary));
            OnPropertyChanged(nameof(ActiveSummary));
            LastUpdated = "";
            ConnectionSummary = "Đã ghi dữ liệu, chưa tải lại được";
            HienHopThoai("Đã lưu dữ liệu", "Bấm Tải lại để cập nhật danh sách công ty.");
            return;
        }
        Notices.XoaLoiTai();
        OperationSucceeded?.Invoke(message);
    });

    [RelayCommand]
    private Task TaiLaiAsync() => CanBrowse ? ThucHienAsync(() => LamMoiAsync(Selected?.Id), loading: true) : Task.CompletedTask;

    private async Task LamMoiAsync(int? id)
    {
        companies = await repository.TaiDuLieuAsync();
        LocDanhSach(id);
        OnPropertyChanged(nameof(Summary));
        OnPropertyChanged(nameof(ActiveSummary));
        ConnectionSummary = "Đã kết nối cơ sở dữ liệu";
        LastUpdated = $"Dữ liệu cập nhật {DateTime.Now:HH:mm · dd/MM/yyyy}";
    }

    private async Task ThucHienAsync(Func<Task> operation, bool loading = false)
    {
        if (IsBusy) return;
        IsBusy = true;
        try
        {
            await operation();
            if (loading) Notices.BaoTaiThanhCong();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine(ex);
            ConnectionSummary = "Thao tác CSDL chưa thành công";
            if (loading) { Notices.BaoLoiTaiDuLieu(ex, TaiLaiAsync); return; }
            HienHopThoai("Không thể hoàn tất", PageFeedback.MoTaLoiCoSoDuLieu(ex) ?? (ex switch
            {
                InvalidOperationException => ex.Message,
                DbUpdateConcurrencyException => "Dữ liệu đã thay đổi. Hãy tải lại danh sách công ty.",
                _ => "Kiểm tra kết nối và tải lại danh sách công ty."
            }));
        }
        finally { IsBusy = false; }
    }

    private void HienHopThoai(string title, string message, string detail = "", string confirm = "Đóng",
        Func<Task>? action = null, bool destructive = false)
    {
        DialogTitle = title;
        DialogMessage = message;
        DialogDetail = detail;
        ConfirmText = confirm;
        IsDestructive = destructive;
        confirmAction = action;
        OnPropertyChanged(nameof(HasConfirmAction));
        IsDialogOpen = true;
    }

    [RelayCommand]
    private void DongHopThoai()
    {
        if (IsBusy) return;
        IsDialogOpen = false;
        confirmAction = null;
        OnPropertyChanged(nameof(HasConfirmAction));
    }

    [RelayCommand]
    private async Task XacNhanAsync()
    {
        if (IsBusy || !IsDialogOpen) return;
        var action = confirmAction;
        DongHopThoai();
        if (action != null) await action();
    }
}
