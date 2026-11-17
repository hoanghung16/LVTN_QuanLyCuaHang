using LVTN_HoangHung.Models;

namespace LVTN_HoangHung.Validation;

public static class ProductEditValidation
{
    public static bool ConfigurationChanged(BIEN_THE_SAN_PHAM current, BIEN_THE_SAN_PHAM draft) =>
        current.ma_ram != draft.ma_ram || current.ma_dung_luong != draft.ma_dung_luong || current.ma_mau != draft.ma_mau;

    public static void EnsureConfigurationEditable(BIEN_THE_SAN_PHAM current, BIEN_THE_SAN_PHAM draft, bool hasTransactions)
    {
        if (ConfigurationChanged(current, draft) && (current.so_luong_ton != 0 || hasTransactions))
            throw new InvalidOperationException("Không thể đổi RAM, dung lượng hoặc màu của biến thể còn tồn kho hoặc đã có giao dịch/thiết bị. Hãy tạo biến thể mới; vẫn có thể sửa giá bán và trạng thái.");
    }

    public static void EnsureSpecificationEditable(string kind, string current, string value, bool inUse)
    {
        if (inUse && !SpecificationValidation.Equivalent(kind, current, value))
            throw new InvalidOperationException($"{kind} đang được biến thể sử dụng, không thể đổi giá trị. Hãy thêm giá trị mới để giữ đúng tồn kho và lịch sử.");
    }
}
