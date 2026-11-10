namespace LVTN_HoangHung.ViewModels;
// Dữ liệu yêu cầu hiển thị hộp thông báo/xác nhận của trang.
public sealed record ProductFeedbackRequest(string Title, string Message, string Detail, string Confirm, Action? Action = null, bool Blocked = false);
