using System.Globalization;
using System.Text.Json;

namespace LVTN_HoangHung.Items;

public sealed class SaleVariantItem
{
    public int Id { get; init; }
    public int ProductId { get; init; }
    public string Name { get; init; } = "";
    public string Description { get; init; } = "";
    public string Brand { get; init; } = "";
    public string Category { get; init; } = "";
    public int Stock { get; init; }
    public decimal Price { get; init; }
    public bool RequiresSerial { get; init; }
    public List<SalePromotionOption> AvailablePromotions { get; init; } = new();
    public string PriceText => SaleInvoiceItem.Money(Price);
    public string SerialRule => RequiresSerial ? "Bắt buộc sê-ri · Số lượng theo số mã quét" : "Không yêu cầu sê-ri · Nhập số lượng";
}

public sealed class SaleLineItem
{
    public int VariantId { get; init; }
    public string Name { get; init; } = "";
    public string Description { get; init; } = "";
    public int? WarrantyMonths { get; set; } = 12;
    public string WarrantyText => WarrantyMonths switch { null => "Bảo hành: Chưa xác định", 0 => "Không bảo hành", _ => $"Bảo hành: {WarrantyMonths} tháng" };
    public int Quantity { get; set; }
    public decimal Price { get; set; }
    public decimal Discount { get; set; }
    // Session choice; persisted zero discount preserves the choice when reopening.
    public bool SkipPromotions { get; set; }
    public List<SaleAppliedPromotion> Promotions { get; init; } = new();
    public bool NeedsPromotionSelection => Discount > 0 && Promotions.Count == 0;
    public string Promotion => string.Join(" + ", Promotions.Select(x => x.Name));
    public bool RequiresSerial { get; init; }
    public List<string> Serials { get; init; } = new();
    public decimal Total => Quantity * Price - Discount;
    public string PriceText => SaleInvoiceItem.Money(Price);
    public string DiscountText => SaleInvoiceItem.Money(Discount);
    public string TotalText => SaleInvoiceItem.Money(Total);
    public string SerialText => Serials.Count == 0 ? "" : "Sê-ri: " + string.Join(", ", Serials);
    public string PromotionText => Promotions.Count > 0 ? $"{Promotion} · Giảm {DiscountText}"
        : Discount == 0 ? "Không giảm giá" : $"Đã lưu giảm {DiscountText} · Không lưu tên chương trình";
    public SaleLineItem Copy(bool includePromotionDetails = true) => new()
    {
        VariantId = VariantId, Name = Name, Description = Description, Quantity = Quantity,
        Price = Price, Discount = Discount, SkipPromotions = includePromotionDetails ? SkipPromotions : Discount == 0,
        Promotions = includePromotionDetails ? Promotions.ToList() : new(),
        RequiresSerial = RequiresSerial, Serials = Serials.ToList(), WarrantyMonths = WarrantyMonths
    };
}

public sealed class SaleInvoiceItem
{
    public int Id { get; init; }
    public DateTime Date { get; init; } = DateTime.Now;
    public int? CustomerId { get; init; }
    public string CustomerName { get; init; } = "Khách lẻ";
    public string CustomerPhone { get; init; } = "";
    public string Status { get; init; } = "NHAP";
    public bool Paid { get; init; }
    public List<SaleLineItem> Lines { get; init; } = new();
    public decimal Subtotal => Lines.Sum(x => x.Quantity * x.Price);
    public decimal Discount => Lines.Sum(x => x.Discount);
    public decimal Total => Subtotal - Discount;
    public string Code => Id == 0 ? "Hóa đơn mới" : $"HD{Date:yyMMdd}-{Id:D3}";
    public string DateText => Date.ToString("dd/MM/yyyy HH:mm");
    public string StatusText => Status switch { "NHAP" => "Nháp", "DA_HUY" or "HUY" => "Đã hủy", _ => Paid ? "Đã thanh toán" : "Chưa thanh toán" };
    public string TotalText => Money(Total);
    public string Fingerprint => JsonSerializer.Serialize(new
    {
        Id, Date, CustomerId, Status, Paid,
        Lines = Lines.OrderBy(x => x.VariantId).Select(x => new
        {
            x.VariantId, x.Quantity, x.WarrantyMonths,
            Price = x.Price.ToString("G29", CultureInfo.InvariantCulture),
            Discount = x.Discount.ToString("G29", CultureInfo.InvariantCulture),
            Serials = x.Serials.OrderBy(s => s, StringComparer.OrdinalIgnoreCase).ToArray()
        }).ToArray()
    });
    public static string Money(decimal value) => value.ToString("N0", CultureInfo.GetCultureInfo("vi-VN")) + " ₫";
}

public sealed record SaleWarrantyOption(int Months, string Name);

public sealed record SaleCustomerOption(int Id, string Name, string Phone)
{
    public string Display => string.IsNullOrEmpty(Phone) ? Name : $"{Name} · {Phone}";
}
