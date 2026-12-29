using CommunityToolkit.Mvvm.ComponentModel;
using System.Globalization;

namespace LVTN_HoangHung.Items;

public partial class SalePromotionOption : ObservableObject
{
    public int Id { get; init; }
    public string Name { get; init; } = "";
    public string DiscountType { get; init; } = "";
    public decimal Value { get; init; }
    public string Conditions { get; init; } = "";
    public string SpecialType { get; init; } = "";
    public bool IsSpecial => !string.IsNullOrWhiteSpace(SpecialType);
    [ObservableProperty] private bool isSelected;
    public string Display => (IsSpecial ? SpecialType + " · " : "") + $"KM{Id:D3} · {Name} · " + (DiscountType == "PHAN_TRAM"
        ? Value.ToString("0.##", CultureInfo.GetCultureInfo("vi-VN")) + "%"
        : SaleInvoiceItem.DinhDangTien(Value));
    public SalePromotionOption SaoChep(bool selected = false) => new()
    {
        Id = Id, Name = Name, DiscountType = DiscountType, Value = Value, Conditions = Conditions, SpecialType = SpecialType, IsSelected = selected
    };
}

// Lựa chọn trong phiên đang bán; CSDL chỉ lưu tổng tiền giảm của dòng hàng.
public sealed record SaleAppliedPromotion(int Id, string Name, string DiscountType, decimal Value, decimal UnitDiscount, string SpecialType = "");
