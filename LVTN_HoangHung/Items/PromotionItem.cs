using CommunityToolkit.Mvvm.ComponentModel;
using LVTN_HoangHung.Validation;
using System.Collections.ObjectModel;
using System.ComponentModel.DataAnnotations;
using System.Globalization;

namespace LVTN_HoangHung.Items;

public sealed record PromotionProduct(int Id, string Name, bool Active = true)
{
    public string Code => $"SP{Id:D3}";
    public string Display => $"{Code} · {Name}";
}

public partial class PromotionItem : FormModel
{
    public int Id { get; init; }
    public string? OriginalState { get; set; }
    public string Code => Id == 0 ? "Tự sinh khi lưu" : $"KM{Id:D3}";
    [ObservableProperty, NotifyDataErrorInfo, CustomValidation(typeof(PromotionValidation), nameof(PromotionValidation.Field))]
    private string name = "";
    [ObservableProperty, NotifyDataErrorInfo, CustomValidation(typeof(PromotionValidation), nameof(PromotionValidation.Field))]
    private string discountType = "";
    [ObservableProperty, NotifyDataErrorInfo, CustomValidation(typeof(PromotionValidation), nameof(PromotionValidation.Field))]
    private string promotionKind = "";
    [ObservableProperty, NotifyDataErrorInfo, CustomValidation(typeof(PromotionValidation), nameof(PromotionValidation.Field))]
    private string specialType = "";
    [ObservableProperty] private bool applyToAllProducts;
    [ObservableProperty, NotifyDataErrorInfo, CustomValidation(typeof(PromotionValidation), nameof(PromotionValidation.Field))]
    private string valueText = "";
    [ObservableProperty, NotifyDataErrorInfo, CustomValidation(typeof(PromotionValidation), nameof(PromotionValidation.Field))]
    private DateTime? startDate;
    [ObservableProperty, NotifyDataErrorInfo, CustomValidation(typeof(PromotionValidation), nameof(PromotionValidation.Field))]
    private DateTime? endDate;
    [ObservableProperty, NotifyDataErrorInfo, CustomValidation(typeof(PromotionValidation), nameof(PromotionValidation.Field))]
    private string description = "";
    [ObservableProperty, NotifyDataErrorInfo, CustomValidation(typeof(PromotionValidation), nameof(PromotionValidation.Field))]
    private string notes = "";
    public ObservableCollection<PromotionProduct> Products { get; } = new();
    public decimal Value => PromotionValidation.TryValue(ValueText, out var amount) ? amount : 0;
    public bool IsSpecial => PromotionKind == "DAC_BIET";
    public string Audience => !IsSpecial ? "" : string.IsNullOrWhiteSpace(SpecialType) ? "Ưu đãi đặc biệt" : SpecialType.Trim();
    public string DiscountText => (IsSpecial ? "Ưu đãi đặc biệt · " : "") +
        (DiscountType == "PHAN_TRAM" ? $"{Value:0.##}%" : Value.ToString("N0", CultureInfo.GetCultureInfo("vi-VN")) + " đ");
    public string Status => StartDate?.Date > DateTime.Today ? "Sắp diễn ra" : EndDate?.Date < DateTime.Today ? "Đã kết thúc" : "Đang áp dụng";
    public string StatusBackground => Status == "Đang áp dụng" ? "#E8F6EF" : Status == "Sắp diễn ra" ? "#E9EDFF" : "#F4F6FA";
    public string StatusForeground => Status == "Đang áp dụng" ? "#00885D" : Status == "Sắp diễn ra" ? "#3458FF" : "#708098";
    public string ProductSummary => Code + " · " + (ApplyToAllProducts ? "Tất cả sản phẩm đang kinh doanh"
        : Products.Count == 0 ? "Chưa có sản phẩm" : string.Join(", ", Products.Select(x => x.Name)));
    public string Period => $"{StartDate:dd/MM/yyyy}\nđến {EndDate:dd/MM/yyyy}";
    partial void OnStartDateChanged(DateTime? value) => Validate();
    partial void OnEndDateChanged(DateTime? value) => Validate();
    partial void OnDiscountTypeChanged(string value)
    {
        if (!IsSpecial) PromotionKind = value;
        OnPropertyChanged(nameof(DiscountText));
        Validate();
    }
    partial void OnPromotionKindChanged(string value)
    {
        if (value is "PHAN_TRAM" or "SO_TIEN") DiscountType = value;
        else if (value == "DAC_BIET" && DiscountType is not ("PHAN_TRAM" or "SO_TIEN")) DiscountType = "PHAN_TRAM";
        OnPropertyChanged(nameof(IsSpecial));
        OnPropertyChanged(nameof(DiscountText));
        Validate();
    }
    partial void OnSpecialTypeChanged(string value) { OnPropertyChanged(nameof(DiscountText)); Validate(); }
    partial void OnApplyToAllProductsChanged(bool value) { OnPropertyChanged(nameof(ProductSummary)); Validate(); }
    public PromotionItem Copy()
    {
        var copy = new PromotionItem { Id = Id, OriginalState = OriginalState, Name = Name, DiscountType = DiscountType,
            PromotionKind = PromotionKind, SpecialType = SpecialType, ApplyToAllProducts = ApplyToAllProducts,
            ValueText = ValueText, StartDate = StartDate, EndDate = EndDate, Description = Description, Notes = Notes };
        foreach (var product in Products) copy.Products.Add(product);
        return copy;
    }
}
