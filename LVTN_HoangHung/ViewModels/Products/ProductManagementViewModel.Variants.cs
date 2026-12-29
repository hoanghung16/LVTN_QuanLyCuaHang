using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LVTN_HoangHung.Items;
using LVTN_HoangHung.Models;
using LVTN_HoangHung.Validation;

namespace LVTN_HoangHung.ViewModels;

public partial class ProductManagementViewModel
{
    [ObservableProperty]
    ProductVariantItem? selectedVariant;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(VariantCodeDisplay))]
    ProductVariantItem variantDraft = new()
    {
        Status = "DANG_KINH_DOANH"
    };

    [ObservableProperty]
    string variantError = "";
    [ObservableProperty]
    bool isVariantOpen;

    [ObservableProperty]
    ProductVariantItem initialVariant = new()
    {
        IsSimple = true
    };

    public bool NeedsInitialStockItem => !NewDraft.DeferInitialVariant;
    public bool CanChooseSimple => HasNoVariants || (SelectedProduct?.Variants.Count == 1 && SelectedVariant != null);
    public string AddVariantText => HasNoVariants ? "Thiết lập giá bán" : "＋ Thêm biến thể";
    public string StockTabTitle => SelectedProduct?.Variants.Any(v => v.IsSimple) == true ? "Giá bán và tồn kho" : "Biến thể";
    public bool CanAddVariant => HasSelection && SelectedProduct?.Variants.Any(v => v.IsSimple) != true;
    public bool CanSaveVariant => IsIdle && HasSelection && !VariantDraft.HasErrors && VariantConfigurationError == "";
    public string VariantConfigurationError => SelectedProduct?.Variants.Any(v => v.Id != VariantDraft.Id && v.RamId == VariantDraft.RamId && v.CapacityId == VariantDraft.CapacityId && v.ColorId == VariantDraft.ColorId) == true
        ? "Đã có biến thể cùng RAM, dung lượng và màu sắc."
        : "";
    public string VariantEditorTitle => VariantDraft.IsSimple
        ? "Giá bán và trạng thái kinh doanh"
        : $"Chỉnh sửa biến thể · BT{SelectedVariant?.Id:000}";
    public bool HasNoVariants => SelectedProduct?.Variants.Count == 0;

    public string VariantPrice
    {
        get => VariantDraft.PriceInput;
        set => VariantDraft.PriceInput = value;
    }

    public string InitialPrice
    {
        get => InitialVariant.PriceInput;
        set => InitialVariant.PriceInput = value;
    }

    public bool HasVariantSelection => SelectedVariant != null;
    public bool CanEnableVariant => IsIdle && SelectedVariant?.Status == "NGUNG_KINH_DOANH";
    public bool CanDisableVariant => SelectedVariant?.Status == "DANG_KINH_DOANH";
    public string VariantTitle => VariantDraft.IsSimple ? "Thông tin hàng hóa" : VariantDraft.Id == 0 ? "Thêm biến thể" : $"Sửa biến thể · BT{VariantDraft.Id:000}";
    public string VariantCodeDisplay => VariantDraft.Id == 0 ? "Mặc định (Ví dụ BT001)" : $"BT{VariantDraft.Id:000}";
    public string VariantParent => $"SP{SelectedProduct?.Id:000} · {SelectedProduct?.Name}";

    partial void OnSelectedVariantChanged(ProductVariantItem? value)
    {
        VariantDraft = value == null ? new ProductVariantItem
        {
            Status = "DANG_KINH_DOANH"
        }
        : new ProductVariantItem
        {
            IsSimple = value.IsSimple,
            OriginalState = value.OriginalState,
            Id = value.Id,
            ProductId = value.ProductId,
            RamId = value.RamId,
            CapacityId = value.CapacityId,
            ColorId = value.ColorId,
            Price = value.Price,
            Stock = value.Stock,
            Status = value.Status
        };
        VariantPrice = value?.Price.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture) ?? "";
        VariantError = "";
        OnPropertyChanged(nameof(VariantTitle));
        OnPropertyChanged(nameof(HasVariantSelection));
        OnPropertyChanged(nameof(CanChooseSimple));
        OnPropertyChanged(nameof(VariantEditorTitle));
        OnPropertyChanged(nameof(CanDisableVariant));
        OnPropertyChanged(nameof(CanEnableVariant));
    }

    [RelayCommand]
    async Task KichHoatBienTheAsync()
    {
        if (!CanEnableVariant || IsBusy)
            return;
        var id = SelectedVariant!.Id;
        var originalState = SelectedVariant.OriginalState;
        await ThucHienThayDoiAsync(() => repository.KinhDoanhLaiBienTheAsync(id, originalState), $"Đã kinh doanh lại biến thể BT{id:D3}.");
        SelectedVariant = SelectedProduct?.Variants.FirstOrDefault(v => v.Id == id);
    }

    [RelayCommand]
    void ThemBienThe()
    {
        if (!HasSelection || IsBusy)
            return;
        if (!CanAddVariant)
            return;
        SelectedVariant = null;
        OnSelectedVariantChanged(null);
        VariantDraft.IsSimple = HasNoVariants;
        IsVariantOpen = true;
    }

    [RelayCommand]
    void SuaBienThe()
    {
        if (SelectedVariant == null || IsBusy)
            return;
        OnSelectedVariantChanged(SelectedVariant);
        IsVariantOpen = true;
    }

    [RelayCommand]
    void DongBienThe()
    {
        if (!IsBusy)
            IsVariantOpen = false;
    }

    [RelayCommand]
    async Task LuuBienTheAsync()
    {
        if (!HasSelection || IsBusy)
            return;
        VariantError = ProductManagementValidation.KiemTraBienThe(VariantDraft, VariantPrice) ?? "";
        if (VariantError != "")
            return;
        VariantDraft.ProductId = SelectedProduct!.Id;
        await ThucHienThayDoiAsync(async () =>
        {
            await repository.LuuBienTheAsync(VariantDraft);
            IsVariantOpen = false;
        }, VariantDraft.IsSimple ? "Đã lưu giá bán và trạng thái kinh doanh."
            : VariantDraft.Id == 0 ? "Đã thêm biến thể." : $"Đã cập nhật biến thể BT{VariantDraft.Id:D3}.", message => VariantError = message);
    }

    [RelayCommand]
    void VoHieuHoaBienThe()
    {
        if (!CanDisableVariant || IsBusy)
            return;
        var id = SelectedVariant!.Id;
        var originalState = SelectedVariant.OriginalState;
        HienThongBao(new(
            "Xác nhận ngừng kinh doanh biến thể",
            $"Ngừng kinh doanh biến thể BT{id:000}?",
            "",
            "Ngừng kinh doanh",
            async () => await ThucHienThayDoiAsync(() => repository.NgungKinhDoanhBienTheAsync(id, originalState), $"Đã ngừng kinh doanh biến thể BT{id:D3}.")));
    }

    [RelayCommand]
    void XoaBienThe()
    {
        if (SelectedVariant == null || IsBusy)
            return;
        var id = SelectedVariant.Id;
        var originalState = SelectedVariant.OriginalState;
        HienThongBao(new(
            "Xác nhận xóa biến thể",
            $"Xóa biến thể BT{id:000}?",
            "Thao tác này không thể hoàn tác.",
            "Xóa biến thể",
            async () => await ThucHienThayDoiAsync(() => repository.XoaBienTheAsync(id, originalState), $"Đã xóa biến thể BT{id:D3}.")));
    }

    [RelayCommand]
    void HuySuaBienThe()
    {
        SelectedVariant = null;
        OnSelectedVariantChanged(null);
    }

    static ProductVariantItem SaoChepBienThe(ProductVariantItem value) => new()
    {
        IsSimple = value.IsSimple,
        OriginalState = value.OriginalState,
        Id = value.Id,
        ProductId = value.ProductId,
        RamId = value.RamId,
        CapacityId = value.CapacityId,
        ColorId = value.ColorId,
        Price = value.Price,
        PriceInput = value.PriceInput,
        Stock = value.Stock,
        Status = value.Status,
        RamName = value.RamName,
        CapacityName = value.CapacityName,
        ColorName = value.ColorName
    };

    partial void OnVariantDraftChanged(ProductVariantItem? oldValue, ProductVariantItem newValue) => DangKyKiemTra(oldValue, newValue);

    partial void OnInitialVariantChanged(ProductVariantItem? oldValue, ProductVariantItem newValue) => DangKyKiemTra(oldValue, newValue);

}
