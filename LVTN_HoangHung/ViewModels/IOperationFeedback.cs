namespace LVTN_HoangHung.ViewModels;

// Chỉ phát sau khi hoàn tất thao tác ghi, không phát khi chọn dòng hoặc sửa bản nháp trên màn hình.
public interface IOperationFeedback
{
    event Action<string>? OperationSucceeded;
}
