using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LVTN_HoangHung.Data.Repositories;
using LVTN_HoangHung.Items;
using LVTN_HoangHung.Validation;
using System.ComponentModel.DataAnnotations;

namespace LVTN_HoangHung.ViewModels;
// Dùng chung cho RAM, dung lượng và màu sắc; kiểm tra giá trị nhập trước khi lưu.
public partial class SpecificationManagementViewModel : FormModel, IOperationFeedback, IPageFeedback
{
    public PageFeedback Notices { get; } = new("thuộc tính sản phẩm");

    public event Action<string>? OperationSucceeded;
    readonly ProductRepository repository;
    readonly Func<Task> refresh;
    readonly Action<ProductFeedbackRequest> report;
    public string Kind { get; }
    public string Title => $"Quản lý {Kind}";
    public string FieldLabel => Kind == "RAM" ? "Dung lượng RAM" : Kind == "Dung lượng" ? "Tên dung lượng" : "Tên màu";
    public bool IsNumeric => SpecificationValidation.LaKieuSo(Kind);
    public string InputHint => Kind == "RAM" ? "Ví dụ: 8 (tự thêm GB)" : Kind == "Dung lượng" ? "Ví dụ: 128 (tự thêm GB)" : "Ví dụ: Đen, Trắng, Xanh (tối đa 50 ký tự)";
    public string FormNote => IsNumeric
        ? "Chỉ cần nhập số, ví dụ 8. Đơn vị GB được thêm tự động. Thuộc tính đang được dùng không thể đổi giá trị hoặc xóa; hãy thêm giá trị mới."
        : "Mã tự sinh. Tên màu tối đa 50 ký tự. Màu đang được dùng không thể đổi sang màu khác hoặc xóa; hãy thêm màu mới.";
    public bool HasSelection => SelectedItem != null;

    [ObservableProperty]
    List<SpecificationItem> items = new();
    [ObservableProperty]
    SpecificationItem? selectedItem;
    [ObservableProperty]
    [NotifyDataErrorInfo]
    [CustomValidation(typeof(SpecificationValidation), nameof(SpecificationValidation.KiemTraHopLe))]
    [Required(ErrorMessage = "Vui lòng nhập giá trị.")]
    [MaxLength(50, ErrorMessage = "Giá trị tối đa 50 ký tự.")]
    string value = "";
    [ObservableProperty]
    string error = "";
    [ObservableProperty]
    bool isBusy;
    public bool IsIdle => !IsBusy;
    public string DuplicateError => Items.Any(x => x.Id != SelectedItem?.Id && SpecificationValidation.TuongDuong(Kind, x.Name, Value))
        ? "Giá trị đã tồn tại."
        : "";
    public string ValueError => GetErrors(nameof(Value)).FirstOrDefault()?.ErrorMessage ?? DuplicateError;
    public bool CanAdd => IsIdle && ValueError == "" && !Items.Any(x => SpecificationValidation.TuongDuong(Kind, x.Name, Value));
    public bool CanEdit => IsIdle && SelectedItem != null && ValueError == "";

    void CapNhatKetQuaKiemTra()
    {
        ValidateAllProperties();
        foreach (var n in new[]
        {
            nameof(ValueError),
            nameof(DuplicateError),
            nameof(CanAdd),
            nameof(CanEdit)
        })
            OnPropertyChanged(n);
    }

    partial void OnValueChanged(string value) => CapNhatKetQuaKiemTra();
    partial void OnItemsChanged(List<SpecificationItem> value) => CapNhatKetQuaKiemTra();

    partial void OnIsBusyChanged(bool value)
    {
        OnPropertyChanged(nameof(IsIdle));
        CapNhatKetQuaKiemTra();
    }

    partial void OnSelectedItemChanged(SpecificationItem? value)
    {
        Value = value == null ? "" : SpecificationValidation.DinhDangNhap(Kind, value.Name);
        Error = "";
        OnPropertyChanged(nameof(HasSelection));
        CapNhatKetQuaKiemTra();
    }

    public SpecificationManagementViewModel(string kind, ProductRepository repository, Func<Task> refresh, Action<ProductFeedbackRequest> report)
    {
        Kind = kind;
        this.repository = repository;
        this.refresh = refresh;
        this.report = report;
        CapNhatKetQuaKiemTra();
    }

    [RelayCommand]
    async Task ThemAsync() => await LuuAsync(0, false);

    [RelayCommand]
    async Task SuaAsync()
    {
        if (SelectedItem == null)
        {
            Error = "Chọn giá trị cần sửa.";
            return;
        }

        await LuuAsync(SelectedItem.Id, false);
    }

    [RelayCommand]
    void Xoa()
    {
        if (SelectedItem == null || IsBusy)
        {
            Error = "Chọn giá trị cần xóa.";
            return;
        }

        var item = SelectedItem;
        report(new($"Xác nhận xóa {Kind}", $"Xóa {item.Name}?", "Không thể xóa giá trị đang được biến thể sử dụng.", "Xóa", async () => await LuuAsync(item.Id, true, item.OriginalState)));
    }

    async Task LuuAsync(int id, bool delete, string? originalState = null)
    {
        if (IsBusy)
            return;
        if (!delete && (id == 0 ? !CanAdd : !CanEdit))
        {
            Error = ValueError == "" ? "Giá trị đã tồn tại hoặc chưa chọn dòng cần sửa." : ValueError;
            return;
        }

        if (!delete && (string.IsNullOrWhiteSpace(Value) || Value.Trim().Length > 50))
        {
            Error = "Nhập giá trị từ 1 đến 50 ký tự.";
            return;
        }

        IsBusy = true;
        try
        {
            await repository.LuuThongSoAsync(Kind, id, delete ? Value : SpecificationValidation.ChuanHoa(Kind, Value), delete, originalState ?? SelectedItem?.OriginalState);
            SelectedItem = null;
            Value = "";
            Error = "";
            try
            {
                await refresh();
                var action = delete ? "xóa" : id == 0 ? "thêm" : "cập nhật";
                OperationSucceeded?.Invoke($"Đã {action} giá trị {Kind}.");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine(ex);
                Error = "Đã lưu CSDL nhưng chưa tải lại được danh sách. Hãy mở lại trang để cập nhật.";
            }
        }
        catch (Exception ex)
        {
            Error = PageFeedback.MoTaLoiCoSoDuLieu(ex) ?? (ex is InvalidOperationException ? ex.Message : "Không lưu được. Giá trị có thể đã tồn tại hoặc đang được sử dụng.");
        }
        finally
        {
            IsBusy = false;
        }
    }
}
