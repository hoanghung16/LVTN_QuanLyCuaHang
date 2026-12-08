namespace LVTN_HoangHung.ViewModels;
public sealed record ProductFeedbackRequest(string Title, string Message, string Detail, string Confirm, Action? Action = null, bool Blocked = false);
