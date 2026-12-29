using System.ComponentModel;
using Microsoft.Data.SqlClient;

namespace LVTN_HoangHung.ViewModels;

public interface IPageFeedback : INotifyPropertyChanged
{
    bool IsBusy { get; }
    PageFeedback Notices { get; }
}

public enum NoticeKind { Success, Error, Warning, Info }

public sealed record PageNotice(NoticeKind Kind, string Text, Action? Undo = null);

// Trạng thái thuộc về trang. Chỉ thao tác đọc mới cung cấp nút thử lại.
public sealed class PageFeedback(string subject) : CommunityToolkit.Mvvm.ComponentModel.ObservableObject
{
    private bool loaded;
    public event Action<PageNotice>? Published;
    private string? loadError;
    public string? LoadError { get => loadError; private set => SetProperty(ref loadError, value); }
    public Func<Task>? RetryLoad { get; private set; }
    private string? activity;
    public string? Activity { get => activity; set => SetProperty(ref activity, value); }

    public void PhatThongBao(NoticeKind kind, string text, Action? undo = null) =>
        Published?.Invoke(new(kind, text, undo));

    public void BaoTaiThanhCong()
    {
        var announce = loaded || LoadError != null;
        XoaLoiTai();
        loaded = true;
        if (announce) PhatThongBao(NoticeKind.Info, $"Đã cập nhật {subject}.");
    }

    public void XoaLoiTai()
    {
        LoadError = null;
        RetryLoad = null;
    }

    public void BaoLoiTaiDuLieu(Exception error, Func<Task> reload, bool saved = false)
    {
        var reason = MoTaLoiCoSoDuLieu(error) ?? "Kiểm tra kết nối và cấu hình cơ sở dữ liệu.";
        LoadError = (saved ? "Đã lưu. " : "") + $"Chưa tải được {subject}. {reason}";
        RetryLoad = reload;
        PhatThongBao(saved ? NoticeKind.Warning : NoticeKind.Error, LoadError);
    }

    public static string? MoTaLoiCoSoDuLieu(Exception error)
    {
        for (Exception? current = error; current != null; current = current.InnerException)
        {
            if (current is not SqlException sql) continue;
            return sql.Number switch
            {
                229 or 230 or 916 => "Tài khoản không có quyền truy cập. Liên hệ quản trị viên để được cấp quyền.",
                18456 => "Đăng nhập SQL Server thất bại. Kiểm tra tài khoản trong Cài đặt.",
                18487 or 18488 => "Mật khẩu SQL Server cần được đổi. Liên hệ quản trị viên rồi cập nhật Cài đặt.",
                4060 => "Không mở được cơ sở dữ liệu. Kiểm tra tên và quyền truy cập trong Cài đặt.",
                -2 => "Máy chủ phản hồi quá chậm. Kiểm tra kết nối rồi thử tải lại.",
                2 or 20 or 26 or 40 or 53 or 64 or 233 or 10053 or 10054 or 10060 or 10061 or 11001 =>
                    "Mất kết nối SQL Server. Kiểm tra mạng và dịch vụ máy chủ.",
                _ => null
            };
        }
        return null;
    }
}
