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
    [CustomValidation(typeof(CustomerValidation), nameof(CustomerValidation.KiemTraTruong))]
    private string name = "";
    [ObservableProperty, NotifyDataErrorInfo, NotifyPropertyChangedFor(nameof(PhoneDisplay))]
    [CustomValidation(typeof(CustomerValidation), nameof(CustomerValidation.KiemTraTruong))]
    private string phone = "";
    public string PhoneDisplay => string.IsNullOrWhiteSpace(Phone) ? "—"
        : CustomerValidation.CoTheTraCuu(Phone) ? Phone : $"{Phone} · Cần kiểm tra";

    [ObservableProperty, NotifyDataErrorInfo]
    [CustomValidation(typeof(CustomerValidation), nameof(CustomerValidation.KiemTraTruong))]
    private string email = "";
    [ObservableProperty, NotifyDataErrorInfo]
    [CustomValidation(typeof(CustomerValidation), nameof(CustomerValidation.KiemTraTruong))]
    private string address = "";
    [ObservableProperty, NotifyDataErrorInfo]
    [CustomValidation(typeof(CustomerValidation), nameof(CustomerValidation.KiemTraTruong))]
    private string notes = "";

    public List<CustomerInvoiceItem> Invoices { get; init; } = new();
    public int OrderCount => Invoices.Count(x => x.CountsTowardSpending);
    public decimal TotalSpent => Invoices.Where(x => x.CountsTowardSpending).Sum(x => x.Total);
    public string TotalSpentText => CustomerInvoiceItem.DinhDangTien(TotalSpent);
    public string LatestPurchaseText => Invoices.Where(x => x.CountsTowardSpending)
        .OrderByDescending(x => x.Date).FirstOrDefault()?.DateText ?? "—";
    public CustomerItem SaoChep() => new()
    {
        Id = Id, OriginalState = OriginalState, Name = Name, Phone = Phone,
        Email = Email, Address = Address, Notes = Notes, Invoices = Invoices
    };
}

public sealed class CustomerInvoiceItem
{
    public string SellerDisplay { get; init; } = "Chưa ghi nhận";
    public int Id { get; init; }
    public DateTime Date { get; init; }
    public decimal Total { get; init; }
    public bool Paid => Status == "DA_XAC_NHAN" && Payments.Where(x => x.State == PaymentItem.Success).Sum(x => x.Amount) == Total;
    public List<PaymentItem> Payments { get; init; } = [];
    public string PaymentDetails => Payments.Count > 0
        ? string.Join("\n", Payments.Select(x => x.Detail).Prepend(PaymentItem.TomTatThanhToan(Payments, Total)))
        : (Paid ? "Chưa ghi nhận phương thức thanh toán" : "");
    public string Status { get; init; } = "";
    public bool CountsTowardSpending => Status == "DA_XAC_NHAN" && (Paid || Payments.Count > 0);
    public string Code => $"HD{Date:yyMMdd}-{Id:D3}";
    public string DateText => Date.ToString("dd/MM/yyyy");
    public string TotalText => DinhDangTien(Total);
    public string StatusText => Status == "CHO_THANH_TOAN" ? "Chờ thanh toán" : Payments.Any(x => x.Pending && x.Method == SalePayment.Finance) ? "Chờ đối tác" : Status switch
    {
        "NHAP" => "Nháp", "DA_HUY" or "HUY" => "Đã hủy",
        "DA_XAC_NHAN" or "XAC_NHAN" => Paid ? "Đã thanh toán" : "Chưa thanh toán",
        _ => Status
    };
    public List<CustomerInvoiceLine> Lines { get; init; } = new();
    public string Products => string.Join(", ", Lines.Select(x => x.Product));
    public static string DinhDangTien(decimal value) => value.ToString("N0", CultureInfo.GetCultureInfo("vi-VN")) + " ₫";
}

public sealed record CustomerInvoiceLine(string Product, string Variant, int Quantity, decimal Price, decimal Discount, decimal Total)
{
    public string PriceText => CustomerInvoiceItem.DinhDangTien(Price);
    public string TotalText => CustomerInvoiceItem.DinhDangTien(Total);
}
