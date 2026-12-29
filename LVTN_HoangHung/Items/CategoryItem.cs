using System.ComponentModel.DataAnnotations;
using LVTN_HoangHung.Validation;

namespace LVTN_HoangHung.Items;

public sealed class CategoryItem : FormModel
{
    public string? OriginalState { get; set; }
    public string Code { get; }
    public int ProductCount { get; }
    public long StockCount { get; }
    public string ProductSummary => $"{ProductCount} sản phẩm";
    public Func<string, bool>? NameExists { get; set; }

    private string name;
    [CustomValidation(typeof(CatalogFieldValidation), nameof(CatalogFieldValidation.KiemTraTruong))]
    public string Name
    {
        get => name;
        set => SetProperty(ref name, value ?? "", true);
    }

    private string description;
    [CustomValidation(typeof(CatalogFieldValidation), nameof(CatalogFieldValidation.KiemTraTruong))]
    public string Description
    {
        get => description;
        set => SetProperty(ref description, value ?? "", true);
    }

    private string status;
    [CustomValidation(typeof(CatalogFieldValidation), nameof(CatalogFieldValidation.KiemTraTruong))]
    public string Status
    {
        get => status;
        set => SetProperty(ref status, value ?? "", true);
    }

    public CategoryItem(string code, string name, string description, int productCount, long stockCount, string status)
    {
        Code = code;
        this.name = name;
        this.description = description;
        this.status = status;
        ProductCount = productCount;
        StockCount = stockCount;
    }
}
