using CommunityToolkit.Mvvm.ComponentModel;
using LVTN_HoangHung.Validation;
using System.ComponentModel.DataAnnotations;

namespace LVTN_HoangHung.Items;

public partial class WarrantyItem : FormModel
{
    public int Id { get; init; }
    public string? OriginalState { get; set; }
    public WarrantyDeviceItem? Device { get; set; }
    public string Code => Id == 0 ? "Tự sinh khi lưu" : $"BH{ReceivedDate:yyMMdd}-{Id:D3}";
    public string Product => Device?.Product ?? "";
    public string Customer => Device?.Customer ?? "Chưa có thông tin khách hàng";
    public string Phone => Device?.Phone ?? "";
    public string StatusText => WarrantyValidation.LayTenTrangThai(Status);
    public bool IsClosed => Status is "DA_TRA" or "HUY";
    public string ReceivedText => ReceivedDate?.ToString("dd/MM/yyyy") ?? "";
    public string DueText => DueDate?.ToString("dd/MM/yyyy") ?? "Chưa hẹn";
    public string ReturnedText => ReturnedDate?.ToString("dd/MM/yyyy") ?? "Chưa bàn giao";

    [ObservableProperty, NotifyDataErrorInfo, Required(ErrorMessage = "Nhập mã sê-ri."), MaxLength(100, ErrorMessage = "Sê-ri tối đa 100 ký tự.")]
    private string serial = "";
    [ObservableProperty, NotifyDataErrorInfo, Required(ErrorMessage = "Chọn ngày tiếp nhận.")]
    private DateTime? receivedDate = DateTime.Today;
    [ObservableProperty, NotifyDataErrorInfo, CustomValidation(typeof(WarrantyValidation), nameof(WarrantyValidation.KiemTraTruongNgay))]
    private DateTime? dueDate;
    [ObservableProperty, NotifyDataErrorInfo, CustomValidation(typeof(WarrantyValidation), nameof(WarrantyValidation.KiemTraTruongNgay))]
    private DateTime? returnedDate;
    [ObservableProperty, NotifyDataErrorInfo, Required(ErrorMessage = "Nhập mô tả lỗi."), MaxLength(1000, ErrorMessage = "Mô tả lỗi tối đa 1000 ký tự.")]
    private string problem = "";
    [ObservableProperty, NotifyDataErrorInfo, MaxLength(1000, ErrorMessage = "Nội dung xử lý tối đa 1000 ký tự.")]
    private string resolution = "";
    [ObservableProperty, NotifyDataErrorInfo, MaxLength(500, ErrorMessage = "Ghi chú tối đa 500 ký tự.")]
    private string notes = "";
    [ObservableProperty] private string status = "TIEP_NHAN";
    partial void OnReceivedDateChanged(DateTime? value) => KiemTraHopLe();
    partial void OnStatusChanged(string value) => KiemTraHopLe();

    public WarrantyItem SaoChep() => new()
    {
        Id = Id, OriginalState = OriginalState, Device = Device, Serial = Serial,
        ReceivedDate = ReceivedDate, DueDate = DueDate, ReturnedDate = ReturnedDate,
        Problem = Problem, Resolution = Resolution, Notes = Notes, Status = Status
    };
}

public sealed class WarrantyDeviceItem
{
    public string Serial { get; init; } = "";
    public string Product { get; init; } = "";
    public string Customer { get; init; } = "Chưa có thông tin khách hàng";
    public string Phone { get; init; } = "";
    public string Invoice { get; init; } = "Không có hóa đơn";
    public string Status { get; init; } = "";
    public DateTime ServerDate { get; init; } = DateTime.Today;
    public bool Confirmed { get; init; }
    public DateTime? SaleDate { get; init; }
    public int? WarrantyMonths { get; set; }
    public string WarrantyStatus => WarrantyMonths == 0 ? "Không bảo hành"
        : WarrantyMonths == null || WarrantyStart == null || WarrantyEnd == null ? "Chưa xác định thời hạn bảo hành"
        : ServerDate.Date < WarrantyStart.Value.Date ? "Chưa đến ngày bảo hành"
        : ServerDate.Date <= WarrantyEnd.Value.Date ? "Còn hạn bảo hành" : "Hết hạn bảo hành";
    public DateTime? WarrantyStart { get; set; }
    public DateTime? WarrantyEnd { get; set; }
    public string WarrantyPeriod => WarrantyStart is { } start && WarrantyEnd is { } end
        ? $"{WarrantyStatus} · {start:dd/MM/yyyy} – {end:dd/MM/yyyy}"
        : Status == "TON_KHO" && !Confirmed ? "Chưa kích hoạt" : WarrantyStatus;
    public string Contact => string.IsNullOrWhiteSpace(Phone) ? Customer : $"{Customer} · {Phone}";
    public string StatusText => Status switch
    {
        "TON_KHO" => "Tồn kho", "DA_BAN" => "Đã bán", "DANG_BAO_HANH" => "Đang bảo hành",
        "THAT_LAC" => "Thất lạc", "HONG" => "Hỏng", "HUY" => "Hủy", _ => Status
    };
}

public sealed record WarrantyStatus(string Code, string Name);
