using LVTN_HoangHung.Items;
using System.ComponentModel.DataAnnotations;

namespace LVTN_HoangHung.Validation;

public static class WarrantyValidation
{
    public static IReadOnlyList<WarrantyStatus> Statuses { get; } = new[]
    {
        new WarrantyStatus("TIEP_NHAN", "Tiếp nhận"), new("DANG_XU_LY", "Đang xử lý"),
        new("DA_XU_LY", "Đã xử lý"), new("DA_TRA", "Đã trả"), new("HUY", "Hủy")
    };
    public static string StatusText(string code) => Statuses.FirstOrDefault(x => x.Code == code)?.Name ?? code;
    public static bool IsActive(string status) => status is "TIEP_NHAN" or "DANG_XU_LY" or "DA_XU_LY";
    public static ValidationResult? DateField(object? value, ValidationContext context)
    {
        var item = (WarrantyItem)context.ObjectInstance;
        if (value is DateTime date && date.Date < item.ReceivedDate?.Date)
            return new ValidationResult("Ngày trả / hẹn trả không được trước ngày tiếp nhận.");
        if (context.MemberName == nameof(item.ReturnedDate))
        {
            if (item.Status == "DA_TRA" && value == null) return new ValidationResult("Chọn ngày trả thực tế.");
            if (item.Status != "DA_TRA" && value != null) return new ValidationResult("Ngày trả chỉ dành cho phiếu Đã trả.");
        }
        return ValidationResult.Success;
    }

    public static string? Validate(WarrantyItem item)
    {
        if (string.IsNullOrWhiteSpace(item.Serial) || item.Serial.Trim().Length > 100)
            return "Nhập mã sê-ri tối đa 100 ký tự.";
        if (item.ReceivedDate == null) return "Chọn ngày tiếp nhận.";
        if (string.IsNullOrWhiteSpace(item.Problem) || item.Problem.Trim().Length > 1000)
            return "Nhập mô tả lỗi từ 1 đến 1000 ký tự.";
        if (item.Resolution.Length > 1000) return "Nội dung xử lý tối đa 1000 ký tự.";
        if (item.Notes.Length > 500) return "Ghi chú tối đa 500 ký tự.";
        if (!Statuses.Any(x => x.Code == item.Status)) return "Chọn trạng thái phiếu hợp lệ.";
        if (item.DueDate?.Date < item.ReceivedDate.Value.Date) return "Ngày hẹn trả không được trước ngày tiếp nhận.";
        if (item.ReturnedDate?.Date < item.ReceivedDate.Value.Date) return "Ngày trả không được trước ngày tiếp nhận.";
        if (item.Status == "DA_TRA" && item.ReturnedDate == null) return "Chọn ngày trả thực tế khi bàn giao thiết bị.";
        if (item.Status != "DA_TRA" && item.ReturnedDate != null) return "Chỉ nhập ngày trả thực tế khi phiếu ở trạng thái Đã trả.";
        return null;
    }
}
