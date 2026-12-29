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
    public static string LayTenTrangThai(string code) => Statuses.FirstOrDefault(x => x.Code == code)?.Name ?? code;
    public static bool DangXuLy(string status) => status is "TIEP_NHAN" or "DANG_XU_LY" or "DA_XU_LY";
    public static ValidationResult? KiemTraTruongNgay(object? value, ValidationContext context)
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

    public static string? LayLoiTiepNhan(WarrantyDeviceItem device, DateTime received)
    {
        if (device.Status == "TON_KHO") return "Thiết bị còn trong kho. Chỉ tiếp nhận bảo hành sau khi bán.";
        if (device.Status != "DA_BAN") return $"Không thể tiếp nhận máy có trạng thái {device.StatusText}.";
        if (!device.Confirmed) return "Thiết bị chưa có hóa đơn đã xác nhận bán.";
        if (received.Date != device.ServerDate.Date) return "Ngày tiếp nhận phải là ngày hiện tại của máy chủ.";
        if (device.SaleDate?.Date > received.Date) return "Ngày tiếp nhận trước ngày bán.";
        if (device.WarrantyMonths == 0) return "Thiết bị không có bảo hành.";
        if (device.WarrantyMonths is null or < 0 || !device.WarrantyStart.HasValue || !device.WarrantyEnd.HasValue)
            return "Chưa xác định thời hạn bảo hành.";
        if (received.Date < device.WarrantyStart.Value.Date) return "Chưa đến ngày bắt đầu bảo hành.";
        if (received.Date > device.WarrantyEnd.Value.Date) return "Thiết bị đã hết hạn bảo hành.";
        return null;
    }

    public static string? KiemTraHopLe(WarrantyItem item)
    {
        if (string.IsNullOrWhiteSpace(item.Serial) || item.Serial.Length > 100)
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
