using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.ComponentModel;
using LVTN_HoangHung.Items;
using LVTN_HoangHung.Validation;
using System.Collections.ObjectModel;

namespace LVTN_HoangHung.ViewModels;

public partial class SaleManagementViewModel
{
    private bool applying;
    private readonly HashSet<int> selectedPromotionIds = new();
    public ObservableCollection<SalePromotionOption> PromotionChoices { get; } = new();
    public bool RequiresPromotionSelection => IsEditable && Lines.Any(x => x.NeedsPromotionSelection);
    public bool HasAvailablePromotions => PromotionChoices.Count > 0;
    public bool CanClearPromotions => CanChangeLines && (PromotionChoices.Any(x => x.IsSelected) ||
        Lines.Any(line => line.Discount > 0 || line.Promotions.Count > 0));
    [ObservableProperty] private bool offersExpanded;
    public string OfferSummary => RequiresPromotionSelection ? "Cần chọn lại"
        : !HasAvailablePromotions ? "Không có ưu đãi"
        : PromotionChoices.Any(x => x.IsSelected) ? $"Đã chọn {PromotionChoices.Count(x => x.IsSelected)}/{PromotionChoices.Count}"
        : $"{PromotionChoices.Count} chương trình";
    public string PromotionPreviewText => Lines.Count == 0 ? "Thêm sản phẩm vào hóa đơn để xem khuyến mãi."
        : RequiresPromotionSelection ? "Hóa đơn đã lưu tiền giảm. Hãy tích chọn lại chương trình hoặc xác nhận không áp dụng khuyến mãi."
        : PromotionChoices.Count == 0 ? "Không có chương trình khuyến mãi phù hợp với các sản phẩm trong hóa đơn."
        : PromotionChoices.All(x => !x.IsSelected) ? "Chưa chọn khuyến mãi. Tích chọn chương trình muốn áp dụng."
        : $"Đã chọn {PromotionChoices.Count(x => x.IsSelected)} chương trình · Tổng giảm: " + DiscountText;

    private void CapNhatDanhSachKhuyenMai()
    {
        foreach (var old in PromotionChoices)
            old.PropertyChanged -= XuLyThayDoiKhuyenMai;
        PromotionChoices.Clear();
        var variantIds = Lines.Select(x => x.VariantId).ToHashSet();
        var programs = allVariants.Where(x => variantIds.Contains(x.Id)).SelectMany(x => x.AvailablePromotions)
            .GroupBy(x => x.Id).Select(x => x.First()).OrderBy(x => x.SpecialType).ThenBy(x => x.Name);
        foreach (var program in programs)
        {
            var choice = program.SaoChep(selectedPromotionIds.Contains(program.Id));
            choice.PropertyChanged += XuLyThayDoiKhuyenMai;
            PromotionChoices.Add(choice);
        }
        if (!HasAvailablePromotions || RequiresPromotionSelection)
            OffersExpanded = HasAvailablePromotions;
        CapNhatTrangThai();
    }

    private void XuLyThayDoiKhuyenMai(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName != nameof(SalePromotionOption.IsSelected) || sender is not SalePromotionOption choice || !CanChangeLines)
            return;
        if (choice.IsSelected)
            selectedPromotionIds.Add(choice.Id);
        else
            selectedPromotionIds.Remove(choice.Id);
        TinhLaiGiaDongHang();
    }

    private List<SaleAppliedPromotion> LayKhuyenMaiHienTai(SaleVariantItem variant) => SalePromotionPricing.ApDungKhuyenMai(variant.Price,
        variant.AvailablePromotions.Where(x => selectedPromotionIds.Contains(x.Id)));

    private void TinhLaiGiaDongHang(bool skipPromotions = false)
    {
        if (!CanChangeLines)
            return;
        var updated = new List<SaleLineItem>();
        foreach (var line in Lines)
        {
            if (skipPromotions)
            {
                var cleared = line.SaoChep();
                cleared.Discount = 0;
                cleared.Promotions.Clear();
                cleared.SkipPromotions = true;
                updated.Add(cleared);
                continue;
            }
            var variant = allVariants.FirstOrDefault(x => x.Id == line.VariantId);
            if (variant == null)
            {
                BaoLoi("Không thể áp dụng khuyến mãi", $"{line.Name} không còn kinh doanh. Hãy xóa dòng hàng trước khi áp dụng ưu đãi.");
                return;
            }
            var promotions = LayKhuyenMaiHienTai(variant);
            updated.Add(new SaleLineItem
            {
                VariantId = line.VariantId,
                Name = variant.Name,
                Description = variant.Description,
                Quantity = line.Quantity,
                Price = variant.Price,
                Discount = promotions.Sum(x => x.UnitDiscount) * line.Quantity,
                SkipPromotions = promotions.Count == 0,
                Promotions = promotions,
                RequiresSerial = line.RequiresSerial,
                Serials = line.Serials.ToList(),
                WarrantyMonths = line.WarrantyMonths
            });
        }
        replacingLines = true;
        try
        {
            for (var i = 0; i < updated.Count; i++)
                Lines[i] = updated[i];
        }
        finally
        {
            replacingLines = false;
        }
        CapNhatDanhSachKhuyenMai();
        Error = "";
        Notice = "Đã cập nhật các chương trình khuyến mãi được tích chọn cho hóa đơn.";
        CapNhatTrangThai();
    }

    [RelayCommand]
    private void ApDungKhuyenMaiHoaDon() => TinhLaiGiaDongHang();

    [RelayCommand(CanExecute = nameof(CanClearPromotions))]
    private void BoKhuyenMai()
    {
        if (!CanClearPromotions)
            return;
        var previous = selectedPromotionIds.ToArray();
        selectedPromotionIds.Clear();
        TinhLaiGiaDongHang(skipPromotions: true);
        if (Error.Length > 0)
        {
            foreach (var id in previous)
                selectedPromotionIds.Add(id);
            CapNhatDanhSachKhuyenMai();
            return;
        }
        Notice = "Đã bỏ toàn bộ khuyến mãi trên hóa đơn.";
    }
}
