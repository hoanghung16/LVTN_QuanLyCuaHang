namespace LVTN_HoangHung.ViewModels;
public sealed record CategoryFeedbackRequest(string Title, string Message, string Detail, string Confirm, System.Action? Action, bool Blocked, System.Action? Cancel);
