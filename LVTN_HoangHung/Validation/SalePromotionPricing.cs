using LVTN_HoangHung.Items;

namespace LVTN_HoangHung.Validation;

public static class SalePromotionPricing
{
    public static List<SaleAppliedPromotion> LayKhuyenMaiChoDong(SaleVariantItem variant, SaleLineItem line)
    {
        if (line.SkipPromotions) return new();
        var selectedIds = line.Promotions.Select(p => p.Id).ToHashSet();
        if (selectedIds.Any(id => !variant.AvailablePromotions.Any(p => p.Id == id)))
            throw new InvalidOperationException($"Khuyến mãi của {line.Name} đã hết hạn hoặc không còn áp dụng. Hãy tải lại và chọn lại ở khung hóa đơn.");
        return ApDungKhuyenMai(variant.Price, variant.AvailablePromotions.Where(p => selectedIds.Contains(p.Id)));
    }

    // Mỗi ưu đãi tính trên giá gốc. Phân bổ theo mã để tổng giảm không vượt giá bán.
    public static List<SaleAppliedPromotion> ApDungKhuyenMai(decimal price, IEnumerable<SalePromotionOption> programs)
    {
        if (price < 0) throw new InvalidOperationException("Giá bán không hợp lệ.");
        var selected = programs.OrderBy(x => x.Id).ToList();
        if (selected.Select(x => x.Id).Distinct().Count() != selected.Count)
            throw new InvalidOperationException("Một chương trình không được áp dụng hai lần trên cùng dòng hàng.");
        var result = new List<SaleAppliedPromotion>();
        decimal remaining = price;
        foreach (var program in selected)
        {
            if (program.Id <= 0 || program.DiscountType is not ("PHAN_TRAM" or "SO_TIEN") || program.Value <= 0 ||
                (program.DiscountType == "PHAN_TRAM" && program.Value > 100))
                throw new InvalidOperationException("Chương trình khuyến mãi không hợp lệ.");
            var amount = Math.Min(remaining, SaleValidation.TinhGiamGiaDonVi(price, program.DiscountType, program.Value));
            result.Add(new(program.Id, program.Name, program.DiscountType, program.Value, amount, program.SpecialType));
            remaining -= amount;
        }
        return result;
    }
}
