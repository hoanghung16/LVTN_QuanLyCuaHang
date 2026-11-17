using System.Globalization;
using System.Text.Json;
using CommunityToolkit.Mvvm.ComponentModel;

namespace LVTN_HoangHung.Items;

public sealed partial class PurchaseVariantItem : ObservableObject
{
    [ObservableProperty] private bool isSelected;
    public int Id
    {
        get; init;
    }
    public string Name { get; init; } = "";
    public string Description { get; init; } = "";
    public bool IsActive
    {
        get; init;
    }
    public int Stock
    {
        get; init;
    }
    public string StatusText => IsActive ? "Đang kinh doanh" : "Ngừng kinh doanh";
    public string SearchText => $"{Name} {Description}";
}

public sealed class PurchaseLineItem
{
    public int VariantId
    {
        get; init;
    }
    public string Name { get; init; } = "";
    public string Description { get; init; } = "";
    public int Quantity
    {
        get; init;
    }
    public decimal Price
    {
        get; init;
    }
    public decimal Total => Quantity * Price;
    public string PriceText => Money(Price);
    public string TotalText => Money(Total);
    public static string Money(decimal value) => value.ToString(value == decimal.Truncate(value) ? "N0" : "N2", CultureInfo.GetCultureInfo("vi-VN")) + " ₫";
}

public sealed class PurchaseReceiptItem
{
    public int Id
    {
        get; init;
    }
    public int SupplierId
    {
        get; init;
    }
    public string SupplierName { get; init; } = "";
    public string SupplierPhone { get; init; } = "";
    public string SupplierEmail { get; init; } = "";
    public string SupplierAddress { get; init; } = "";
    public DateTime Date
    {
        get; init;
    }
    public bool Paid
    {
        get; init;
    }
    public string Status { get; init; } = "NHAP";
    public string Notes { get; init; } = "";
    public List<PurchaseLineItem> Lines { get; init; } = new();
    public string Code => Id == 0 ? "Mới · mã tự sinh khi lưu" : $"PN{Date:yyMMdd}-{Id:D3}";
    public string StatusText => Status switch { "NHAP" => "Nháp", "DA_XAC_NHAN" or "XAC_NHAN" => "Đã xác nhận", "DA_HUY" or "HUY" => "Đã hủy", _ => Status };
    public string SupplierCode => $"NCC{SupplierId:D3}";
    public string PaidText => Paid ? "Đã thanh toán" : "Chưa thanh toán";
    public string NotesText => string.IsNullOrWhiteSpace(Notes) ? "Không có ghi chú." : Notes;
    public string LinesSummary => $"{Lines.Count} mã hàng · {Quantity} sản phẩm";
    public string DateText => Date.ToString("dd/MM/yyyy");
    public long Quantity => Lines.Sum(x => (long)x.Quantity);
    public string QuantityText => $"{Quantity} sản phẩm";
    public decimal Total => Lines.Sum(x => x.Total);
    public string TotalText => PurchaseLineItem.Money(Total);
    // Compare persisted fields to reject stale edits from another workstation.
    public string Fingerprint => JsonSerializer.Serialize(new
    {
        SupplierId,
        Date = Date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
        Paid,
        Status,
        Notes,
        Lines = Lines.OrderBy(x => x.VariantId)
            .Select(x => new { x.VariantId, x.Quantity, Price = x.Price.ToString("G29", CultureInfo.InvariantCulture) })
    });
}
