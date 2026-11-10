namespace LVTN_HoangHung.ViewModels;
// Dữ liệu yêu cầu hiển thị hộp thông báo/xác nhận của trang.
public sealed record CategoryFeedbackRequest(string Title, string Message, string Detail, string Confirm, System.Action? Action, bool Blocked, System.Action? Cancel);
