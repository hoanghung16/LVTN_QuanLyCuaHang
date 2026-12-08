using LVTN_HoangHung.Configuration;
using System.ComponentModel.DataAnnotations;
using CommunityToolkit.Mvvm.ComponentModel;
using LVTN_HoangHung.Validation;

namespace LVTN_HoangHung.Items;

public sealed partial class SettingsDraft : FormModel
{
    [ObservableProperty, NotifyDataErrorInfo]
    [Required(ErrorMessage = "Vui lòng nhập tên cửa hàng.")]
    [MaxLength(100, ErrorMessage = "Tên cửa hàng tối đa 100 ký tự.")]
    private string storeName = "";

    [ObservableProperty, NotifyDataErrorInfo]
    [Required(ErrorMessage = "Vui lòng nhập số điện thoại.")]
    [CustomValidation(typeof(SettingsValidation), nameof(SettingsValidation.Phone))]
    private string phone = "";

    [ObservableProperty, NotifyDataErrorInfo]
    [Required(ErrorMessage = "Vui lòng nhập địa chỉ cửa hàng.")]
    [MaxLength(300, ErrorMessage = "Địa chỉ tối đa 300 ký tự.")]
    private string address = "";

    [ObservableProperty, NotifyDataErrorInfo]
    [CustomValidation(typeof(SettingsValidation), nameof(SettingsValidation.Email))]
    private string email = "";

    [ObservableProperty] private string logoPath = "";

    [ObservableProperty, NotifyDataErrorInfo]
    [MaxLength(300, ErrorMessage = "Lời cảm ơn tối đa 300 ký tự.")]
    private string thankYou = "";

    [ObservableProperty, NotifyDataErrorInfo]
    [MaxLength(500, ErrorMessage = "Ghi chú hóa đơn tối đa 500 ký tự.")]
    private string invoiceNote = "";

    [ObservableProperty, NotifyDataErrorInfo]
    [RegularExpression(@"^(0|[1-9][0-9]{0,5})$", ErrorMessage = "Ngưỡng tồn kho phải là số nguyên từ 0 đến 999999.")]
    [Required(ErrorMessage = "Vui lòng nhập ngưỡng tồn kho.")]
    private string lowStockInput = "5";

    public SettingsDraft(StoreSettings settings)
    {
        StoreName = settings.StoreName ?? "";
        Phone = settings.Phone ?? "";
        Address = settings.Address ?? "";
        Email = settings.Email ?? "";
        LogoPath = settings.LogoPath ?? "";
        ThankYou = settings.ThankYou ?? "";
        InvoiceNote = settings.InvoiceNote ?? "";
        LowStockInput = settings.LowStockThreshold.ToString(System.Globalization.CultureInfo.InvariantCulture);
    }

    public StoreSettings ToSettings()
    {
        StoreName = StoreName.Trim(); Phone = Phone.Trim(); Address = Address.Trim(); Email = Email.Trim();
        ThankYou = ThankYou.Trim(); InvoiceNote = InvoiceNote.Trim();
        Validate();
        if (HasErrors) throw new InvalidOperationException(GetErrors().First().ErrorMessage);
        return new StoreSettings
        {
            StoreName = StoreName, Phone = Phone, Address = Address, Email = Email, LogoPath = LogoPath,
            ThankYou = ThankYou, InvoiceNote = InvoiceNote, LowStockThreshold = int.Parse(LowStockInput)
        };
    }
}
