using CommunityToolkit.Mvvm.ComponentModel;
using LVTN_HoangHung.Services;
using LVTN_HoangHung.Validation;

namespace LVTN_HoangHung.ViewModels;

public partial class AccountManagementViewModel : ObservableObject, IPageFeedback
{
    private readonly UserSession manager;
    private List<StaffAccount> all = [];
    public PageFeedback Notices { get; } = new("danh sách nhân viên");
    public string[] Filters { get; } = ["Tất cả trạng thái", "Hoạt động", "Đã khóa"];
    [ObservableProperty] private string search = "";
    [ObservableProperty] private int filter;
    [ObservableProperty, NotifyPropertyChangedFor(nameof(IsIdle))]
    private bool isBusy;
    public bool IsIdle => !IsBusy;
    public List<StaffAccount> Rows { get; private set; } = [];
    public string Summary => $"{Rows.Count} / {all.Count} nhân viên";
    public string EmptyMessage => IsBusy || Notices.LoadError != null || Rows.Count > 0 ? "" :
        all.Count == 0 ? "Chưa có nhân viên. Chọn “Thêm nhân viên” để tạo tài khoản." : "Không tìm thấy nhân viên phù hợp.";

    public AccountManagementViewModel(UserSession manager)
    {
        if (!manager.IsManager) throw new UnauthorizedAccessException();
        this.manager = manager;
    }

    partial void OnSearchChanged(string value) => LocDanhSach();
    partial void OnFilterChanged(int value) => LocDanhSach();
    partial void OnIsBusyChanged(bool value) => OnPropertyChanged(nameof(EmptyMessage));

    internal void NapDanhSach(List<StaffAccount> accounts)
    {
        all = accounts;
        LocDanhSach();
    }

    private void LocDanhSach()
    {
        var key = SaleValidation.TaoKhoaTimKiem(Search);
        Rows = all.Where(x => (Filter == 0 || x.Active == (Filter == 1)) &&
            (SaleValidation.TaoKhoaTimKiem(x.FullName).Contains(key) ||
             SaleValidation.TaoKhoaTimKiem(x.Username).Contains(key) ||
             x.Code.Contains(key, StringComparison.OrdinalIgnoreCase))).ToList();
        OnPropertyChanged(nameof(Rows));
        OnPropertyChanged(nameof(Summary));
        OnPropertyChanged(nameof(EmptyMessage));
    }

    public async Task TaiAsync(string? success = null)
    {
        if (IsBusy) return;
        IsBusy = true;
        try
        {
            NapDanhSach(await AuthenticationService.TaiNhanVienAsync(manager));
            if (success == null) Notices.BaoTaiThanhCong();
            else
            {
                Notices.XoaLoiTai();
                Notices.PhatThongBao(NoticeKind.Success, success);
            }
        }
        catch (Exception ex)
        {
            NapDanhSach([]);
            Notices.BaoLoiTaiDuLieu(ex, () => TaiAsync(), success != null);
        }
        finally { IsBusy = false; }
    }

    public async Task DoiTrangThaiAsync(StaffAccount row)
    {
        if (IsBusy) return;
        IsBusy = true;
        try
        {
            if (await AuthenticationService.DoiTrangThaiAsync(manager, row) is { } error)
            {
                Notices.PhatThongBao(NoticeKind.Warning, error);
                return;
            }
        }
        catch (Exception ex)
        {
            Notices.PhatThongBao(NoticeKind.Error, PageFeedback.MoTaLoiCoSoDuLieu(ex)
                ?? "Chưa xác nhận được trạng thái tài khoản. Hãy tải lại danh sách.");
            return;
        }
        finally { IsBusy = false; }
        await TaiAsync($"Đã {(row.Active ? "khóa" : "mở khóa")} tài khoản {row.Username}.");
    }
}
