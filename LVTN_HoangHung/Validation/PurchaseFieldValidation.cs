using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Text.RegularExpressions;
using LVTN_HoangHung.ViewModels;
using LVTN_HoangHung.Items;

namespace LVTN_HoangHung.Validation;

public static class PurchaseFieldValidation
{
    public static bool ThuDocSoLuong(string text, out int quantity) =>
        int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out quantity) && quantity > 0;

    public static string? LayLoiSoLuong(string? text)
    {
        if (string.IsNullOrWhiteSpace(text) || !Regex.IsMatch(text, @"^[0-9]+$"))
            return "Số lượng phải là số nguyên từ 1 đến 2.147.483.647.";
        if (!int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out var quantity))
            return "Số lượng quá lớn. Tối đa 2.147.483.647 sản phẩm cho một dòng.";
        return quantity > 0 ? null : "Số lượng phải lớn hơn 0.";
    }

    public static bool ThuDocGia(string text, out decimal price)
    {
        price = 0;
        return Regex.IsMatch(text.Trim(), @"^(?:\d+|\d{1,3}(?:\.\d{3})+)(?:,\d{1,2})?$") &&
            decimal.TryParse(text, NumberStyles.Number, CultureInfo.GetCultureInfo("vi-VN"), out price) &&
            price >= 0 && price <= PurchaseValidation.MaxMoney;
    }

    public static ValidationResult? KiemTraTruong(object? value, ValidationContext context)
    {
        var vm = (PurchaseManagementViewModel)context.ObjectInstance;
        var error = context.MemberName switch
        {
            nameof(vm.SelectedSupplier) => value is not SupplierItem ? "Vui lòng chọn nhà cung cấp." : "",
            nameof(vm.ReceiptDate) => value is not DateTime date ? "Vui lòng chọn ngày nhập." :
                date.Date > DateTime.Today ? "Ngày nhập không được ở tương lai." : "",
            nameof(vm.Notes) => (value as string)?.Length > 500 ? "Ghi chú tối đa 500 ký tự." : "",
            nameof(vm.QuantityInput) => LayLoiSoLuong(value as string) ?? "",
            nameof(vm.PriceInput) => !ThuDocGia(value as string ?? "", out var price) ? "Đơn giá không hợp lệ. VD: 22.000.000 hoặc 22000000,50." :
                ThuDocSoLuong(vm.QuantityInput, out var quantity) && quantity * price > PurchaseValidation.MaxMoney ? "Thành tiền vượt giới hạn lưu trữ." : "",
            nameof(vm.FromDate) or nameof(vm.ToDate) => vm.FromDate > vm.ToDate ? "Ngày bắt đầu phải trước hoặc bằng ngày kết thúc." : "",
            _ => ""
        };
        return error.Length == 0 ? ValidationResult.Success : new ValidationResult(error);
    }
}
