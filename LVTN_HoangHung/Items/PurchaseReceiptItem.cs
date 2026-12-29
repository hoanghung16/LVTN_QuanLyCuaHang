using System.Globalization;
using System.Text.Json;
using CommunityToolkit.Mvvm.ComponentModel;
using LVTN_HoangHung.Validation;

namespace LVTN_HoangHung.Items;

public sealed partial class PurchaseVariantItem : ObservableObject
{
    [ObservableProperty] private bool isSelected;
    public bool RequiresSerial { get; init; }
    public string TrackingLabel => RequiresSerial ? "Theo sê-ri" : "Theo số lượng";
    public PurchaseLineItem TaoDongNhap() => new()
    {
        VariantId = Id, Name = Name, Category = Category, Description = Description,
        NeedsCodes = RequiresSerial, Quantity = 1
    };
    public int Id
    {
        get; init;
    }
    public string Name { get; init; } = "";
    public string Category { get; init; } = "";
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

public sealed partial class PurchaseLineItem : ObservableObject
{
    public bool NeedsCodes { get; init; }

    // Không đưa mã quét vào Fingerprint vì phiếu nháp chỉ lưu số lượng và giá.
    [ObservableProperty, NotifyPropertyChangedFor(nameof(CodeCount), nameof(CodeError))]
    private string codeInput = "";

    public string? CodeError => !NeedsCodes || CodeInput.Length == 0 ? null
        : DeviceCodes.LayLoiDanhSachMa(CodeInput, DeviceKind.Serial);
    public int CodeCount => CodeInput.Split(['\r', '\n', '\t'],
        StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries).Length;

    public PurchaseLineItem SaoChepVoiSoLuongVaGia(int quantity, decimal price) => new()
    {
        VariantId = VariantId, Name = Name, Description = Description, Category = Category,
        Quantity = quantity, Price = price, CodeInput = CodeInput, NeedsCodes = NeedsCodes
    };

    public int VariantId
    {
        get; init;
    }
    public string Name { get; init; } = "";
    public string Category { get; init; } = "";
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
    public string PriceText => DinhDangTien(Price);
    public string TotalText => DinhDangTien(Total);
    public static string DinhDangTien(decimal value) => value.ToString(value == decimal.Truncate(value) ? "N0" : "N2", CultureInfo.GetCultureInfo("vi-VN")) + " ₫";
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
    public bool CanConfirmPayment => !Paid && PurchaseValidation.CoTheDoiTrangThaiThanhToan(this);
    public string NotesText => string.IsNullOrWhiteSpace(Notes) ? "Không có ghi chú." : Notes;
    public string LinesSummary => $"{Lines.Count} mã hàng · {Quantity} sản phẩm";
    public string DateText => Date.ToString("dd/MM/yyyy");
    public long Quantity => Lines.Sum(x => (long)x.Quantity);
    public string QuantityText => $"{Quantity} sản phẩm";
    public decimal Total => Lines.Sum(x => x.Total);
    public string TotalText => PurchaseLineItem.DinhDangTien(Total);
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
