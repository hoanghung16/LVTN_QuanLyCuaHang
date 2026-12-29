using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LVTN_HoangHung.Items;
using LVTN_HoangHung.Validation;
using System.Collections.ObjectModel;
using System.ComponentModel;

namespace LVTN_HoangHung.ViewModels;

public partial class PurchaseManagementViewModel
{
    private readonly Func<Task<List<PurchaseVariantItem>>> loadVariants;
    public ObservableCollection<PurchaseVariantItem> Variants { get; } = new();

    public ICollectionView VariantsView { get; }

    [ObservableProperty] private string variantSearch = "";
    [ObservableProperty] private PurchaseVariantItem? selectedVariant;

    public int VariantSelectionCount => Variants.Count(x => x.IsActive && x.IsSelected);
    public string VariantSelectionText => $"Đã chọn {VariantSelectionCount} sản phẩm / biến thể";
    public string AddSelectedText => $"Thêm {VariantSelectionCount} sản phẩm vào phiếu";
    public bool CanAddSelected => CanEdit && VariantSelectionCount > 0;
    private static bool KhopTuKhoaSanPham(string value, string search) =>
        KhopTuKhoa(value, search) || SaleValidation.TaoKhoaTimKiem(search) is { Length: > 0 } key && SaleValidation.TaoKhoaTimKiem(value).Contains(key);
    partial void OnVariantSearchChanged(string value)
    {
        if (IsPicker) DialogError = "";
        VariantsView.Refresh();
    }

    [RelayCommand]
    private async Task MoDanhSachChonSanPhamAsync()
    {
        if (!CanEdit || HasDialog || !ApDungTatCaDongHang())
            return;

        // Trang nhập hàng được giữ lại khi chuyển mục. Đọc lại danh mục mà không tải lại phiếu đang nhập.
        await ThucHienAsync(async () =>
        {
            var variants = await loadVariants();
            SelectedVariant = null;
            // Clear() chỉ phát Reset, không cung cấp OldItems để bỏ đăng ký.
            foreach (var previous in Variants)
                previous.PropertyChanged -= XuLyThayDoiBienTheDaChon;
            Variants.Clear();
            VariantSearch = "";
            foreach (var variant in variants)
            {
                variant.IsSelected = false;
                Variants.Add(variant);
            }
            Dialog = "picker";
        });
    }

    [RelayCommand]
    private void ThemBienThe()
    {
        if (!CanEdit || SelectedVariant is not { IsActive: true } variant)
        {
            DialogError = "Chọn một biến thể đang kinh doanh.";
            return;
        }
        LineSearch = "";
        var existing = Lines.FirstOrDefault(x => x.VariantId == variant.Id);
        if (existing is null)
        {
            existing = variant.TaoDongNhap();
            Lines.Add(existing);
        }
        SelectedLine = existing;
        Dialog = "";
        CapNhatTongCong();
    }

    private void XuLyThayDoiBienTheDaChon(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(PurchaseVariantItem.IsSelected))
        {
            if (IsPicker) DialogError = "";
            CapNhatLuaChonBienThe();
        }
    }

    private void CapNhatLuaChonBienThe()
    {
        OnPropertyChanged(nameof(VariantSelectionCount));
        OnPropertyChanged(nameof(VariantSelectionText));
        OnPropertyChanged(nameof(AddSelectedText));
        OnPropertyChanged(nameof(CanAddSelected));
    }

    [RelayCommand]
    private void ChonBienTheDangHienThi()
    {
        foreach (PurchaseVariantItem variant in VariantsView)
            variant.IsSelected = true;
        DialogError = VariantsView.IsEmpty ? "Không có kết quả. Hãy đổi từ khóa tìm kiếm." : "";
    }

    [RelayCommand]
    private void BoChonBienThe()
    {
        DialogError = IsPicker && VariantSelectionCount == 0 ? "Chưa chọn sản phẩm nào." : "";
        foreach (var variant in Variants)
            variant.IsSelected = false;
    }

    [RelayCommand]
    private void ThemBienTheDaChon()
    {
        if (!CanAddSelected)
            return;
        var selected = Variants.Where(x => x.IsActive && x.IsSelected).DistinctBy(x => x.Id).ToList();
        LineSearch = "";
        foreach (var variant in selected)
        {
            var line = Lines.FirstOrDefault(x => x.VariantId == variant.Id);
            if (line == null)
            {
                line = variant.TaoDongNhap();
                Lines.Add(line);
            }
            SelectedLine = line;
        }
        BoChonBienThe();
        Dialog = "";
        Feedback = $"Đã chọn {selected.Count} sản phẩm / biến thể. Các dòng đã có được giữ nguyên số lượng và đơn giá.";
        CapNhatTongCong();
    }
}
