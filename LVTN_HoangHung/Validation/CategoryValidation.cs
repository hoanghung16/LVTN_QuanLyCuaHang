namespace LVTN_HoangHung.Validation;
// Quy tắc nhập liệu danh mục dùng chung cho form và ViewModel.
public static class CategoryValidation
{
    public static string KiemTraTen(string? name, bool duplicate) => string.IsNullOrWhiteSpace(name) ? "Vui lòng nhập tên danh mục." : name.Trim().Length > 100 ? "Tên tối đa 100 ký tự." : duplicate ? "Tên danh mục đã tồn tại." : "";
    public static string KiemTraMoTa(string? description) => (description?.Length ?? 0) > 500 ? "Mô tả tối đa 500 ký tự." : "";
    public static string KiemTraTrangThai(string? status) => status is "Đang sử dụng" or "Ngừng sử dụng" ? "" : "Vui lòng chọn trạng thái.";
}
