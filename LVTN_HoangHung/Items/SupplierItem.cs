using CommunityToolkit.Mvvm.ComponentModel;
using System.Globalization;
using System.ComponentModel.DataAnnotations;
using LVTN_HoangHung.Validation;

namespace LVTN_HoangHung.Items;

public partial class SupplierItem : FormModel
{
    public string? OriginalState { get; set; }
    public const string Active = "Đang sử dụng";
    public const string Inactive = "Ngừng sử dụng";
    public int Id
    {
        get; init;
    }
    public string Code => Id == 0 ? "Tự sinh khi lưu" : $"NCC{Id:D3}";
    [ObservableProperty]
    [NotifyDataErrorInfo]
    [CustomValidation(typeof(SupplierValidation), nameof(SupplierValidation.Field))]
    private string name = "";

    [ObservableProperty]
    [NotifyDataErrorInfo]
    [CustomValidation(typeof(SupplierValidation), nameof(SupplierValidation.Field))]
    private string phone = "";

    [ObservableProperty]
    [NotifyDataErrorInfo]
    [CustomValidation(typeof(SupplierValidation), nameof(SupplierValidation.Field))]
    private string email = "";

    [ObservableProperty]
    [NotifyDataErrorInfo]
    [CustomValidation(typeof(SupplierValidation), nameof(SupplierValidation.Field))]
    private string address = "";

    [ObservableProperty]
    [NotifyDataErrorInfo]
    [CustomValidation(typeof(SupplierValidation), nameof(SupplierValidation.Field))]
    private string notes = "";

    [ObservableProperty]
    [NotifyDataErrorInfo]
    [CustomValidation(typeof(SupplierValidation), nameof(SupplierValidation.Field))]
    private string status = Active;

    // ViewModel cung cấp phép kiểm tra trùng trên danh sách đang tải.
    public Func<string, bool>? NameExists { get; set; }
    public List<SupplierReceiptItem> Receipts { get; init; } = new();
    public int ReceiptCount => Receipts.Count;
    public string ReceiptSummary => ReceiptCount == 0 ? "Chưa có phiếu nhập" : $"{ReceiptCount} phiếu nhập";
    public SupplierReceiptItem? LatestReceipt => Receipts.FirstOrDefault();
    public SupplierItem Copy() => new() { Id = Id, OriginalState = OriginalState, Name = Name, Phone = Phone, Email = Email, Address = Address, Notes = Notes, Status = Status, Receipts = Receipts };
}

public sealed class SupplierReceiptItem
{
    public int Id
    {
        get; init;
    }
    public DateOnly Date
    {
        get; init;
    }
    public string Code => $"PN{Date:yyMMdd}-{Id:D3}";
    public string DateText => Date.ToString("dd/MM/yyyy");
    public string Status { get; init; } = "";
    public bool Paid { get; init; }
    public string PaidText => Paid ? "Đã thanh toán" : "Chưa thanh toán";
    public long Quantity
    {
        get; init;
    }
    public string QuantityText => $"{Quantity} sản phẩm";
    public decimal Total
    {
        get; init;
    }
    public string TotalText => Total.ToString("N0", CultureInfo.GetCultureInfo("vi-VN")) + " đ";
    public string Notes { get; init; } = "";
}

public sealed record SupplierReceiptLine(string Product, string Variant, int Quantity, decimal Price, decimal Total)
{
    public string PriceText => Price.ToString("N0", CultureInfo.GetCultureInfo("vi-VN")) + " đ";
    public string TotalText => Total.ToString("N0", CultureInfo.GetCultureInfo("vi-VN")) + " đ";
}
