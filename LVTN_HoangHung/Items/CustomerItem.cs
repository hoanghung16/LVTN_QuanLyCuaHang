using CommunityToolkit.Mvvm.ComponentModel;
using LVTN_HoangHung.Validation;
using System.ComponentModel.DataAnnotations;
using System.Globalization;

namespace LVTN_HoangHung.Items;

public partial class CustomerItem : FormModel
{
    public int Id { get; init; }
    public string? OriginalState { get; set; }
    public string Code => Id == 0 ? "Tự sinh khi lưu" : $"KH{Id:D3}";

    [ObservableProperty, NotifyDataErrorInfo]
    [CustomValidation(typeof(CustomerValidation), nameof(CustomerValidation.Field))]
    private string name = "";
    [ObservableProperty, NotifyDataErrorInfo]
    [CustomValidation(typeof(CustomerValidation), nameof(CustomerValidation.Field))]
    private string phone = "";
    [ObservableProperty, NotifyDataErrorInfo]
    [CustomValidation(typeof(CustomerValidation), nameof(CustomerValidation.Field))]
    private string email = "";
    [ObservableProperty, NotifyDataErrorInfo]
    [CustomValidation(typeof(CustomerValidation), nameof(CustomerValidation.Field))]
    private string address = "";
    [ObservableProperty, NotifyDataErrorInfo]
    [CustomValidation(typeof(CustomerValidation), nameof(CustomerValidation.Field))]
    private string notes = "";

    public List<CustomerInvoiceItem> Invoices { get; init; } = new();
    public int OrderCount => Invoices.Count(x => x.CountsTowardSpending);
    public decimal TotalSpent => Invoices.Where(x => x.CountsTowardSpending).Sum(x => x.Total);
    public string TotalSpentText => CustomerInvoiceItem.Money(TotalSpent);
    public string LatestPurchaseText => Invoices.Where(x => x.CountsTowardSpending)
        .OrderByDescending(x => x.Date).FirstOrDefault()?.DateText ?? "—";
    public CustomerItem Copy() => new()
    {
        Id = Id, OriginalState = OriginalState, Name = Name, Phone = Phone,
        Email = Email, Address = Address, Notes = Notes, Invoices = Invoices
    };
}

public sealed class CustomerInvoiceItem
{
    public int Id { get; init; }
    public DateTime Date { get; init; }
    public decimal Total { get; init; }
    public bool Paid { get; init; }
    public string Status { get; init; } = "";
    // Hóa đơn nháp/hủy không đóng góp vào doanh số, kể cả khi cờ thanh toán còn bật.
    public bool CountsTowardSpending => Paid && Status is not ("NHAP" or "DA_HUY" or "HUY");
    public string Code => $"HD{Date:yyMMdd}-{Id:D3}";
    public string DateText => Date.ToString("dd/MM/yyyy");
    public string TotalText => Money(Total);
    public string StatusText => Status switch
    {
        "NHAP" => "Nháp", "DA_HUY" or "HUY" => "Đã hủy",
        "DA_XAC_NHAN" or "XAC_NHAN" => Paid ? "Đã thanh toán" : "Chưa thanh toán",
        _ => Status
    };
    public List<CustomerInvoiceLine> Lines { get; init; } = new();
    public string Products => string.Join(", ", Lines.Select(x => x.Product));
    public static string Money(decimal value) => value.ToString("N0", CultureInfo.GetCultureInfo("vi-VN")) + " ₫";
}

public sealed record CustomerInvoiceLine(string Product, string Variant, int Quantity, decimal Price, decimal Discount, decimal Total)
{
    public string PriceText => CustomerInvoiceItem.Money(Price);
    public string TotalText => CustomerInvoiceItem.Money(Total);
}
