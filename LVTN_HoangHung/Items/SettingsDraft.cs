using LVTN_HoangHung.Configuration;
using System.ComponentModel.DataAnnotations;
using CommunityToolkit.Mvvm.ComponentModel;
using LVTN_HoangHung.Services;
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
    [CustomValidation(typeof(SettingsValidation), nameof(SettingsValidation.KiemTraSoDienThoai))]
    private string phone = "";

    [ObservableProperty, NotifyDataErrorInfo]
    [Required(ErrorMessage = "Vui lòng nhập địa chỉ cửa hàng.")]
    [MaxLength(300, ErrorMessage = "Địa chỉ tối đa 300 ký tự.")]
    private string address = "";

    [ObservableProperty, NotifyDataErrorInfo]
    [CustomValidation(typeof(SettingsValidation), nameof(SettingsValidation.KiemTraEmail))]
    private string email = "";

    [ObservableProperty, NotifyPropertyChangedFor(nameof(HasBank), nameof(BankError))]
    private string bankBin = "";
    [ObservableProperty, NotifyPropertyChangedFor(nameof(BankError))]
    private string bankAccount = "";
    [ObservableProperty, NotifyPropertyChangedFor(nameof(BankError))]
    private string bankAccountName = "";

    [ObservableProperty] private bool useSePay;
    [ObservableProperty] private string newProtectedToken = "";
    private readonly StoreSettings original;
    public string TokenHint => original.SePayEnabled
        ? "Đã lưu token trên máy này. Để trống để giữ token, bỏ chọn và lưu để xóa."
        : "Nhập API Token Live từ SePay. HungShop kiểm tra tài khoản khi lưu.";

    internal async Task<StoreSettings> TaoCaiDatSePayAsync(SePayClient client, bool checkOnly = false)
    {
        var settings = checkOnly
            ? new StoreSettings { BankBin = BankBin, BankAccount = BankAccount.Trim(), BankAccountName = BankAccountName.Trim() }
            : TaoCaiDat();
        if (!UseSePay || settings.SePayEnabled) return settings;
        if (!HasBank) throw new InvalidOperationException("Chọn tài khoản nhận VietQR trước khi bật SePay.");
        if (BankError != null) throw new InvalidOperationException(BankError);
        var token = NewProtectedToken.Length > 0 ? NewProtectedToken : original.ProtectedSePayToken;
        if (string.IsNullOrEmpty(token)) throw new InvalidOperationException("Nhập API Token Live của SePay.");
        var accountId = await client.KiemTraTaiKhoanAsync(settings, token);
        return settings with { ProtectedSePayToken = token, SePayAccountId = accountId };
    }

    public bool HasBank => !string.IsNullOrEmpty(BankBin);
    public string? BankError
    {
        get
        {
            if (!HasBank && BankAccount == "" && BankAccountName == "") return null;
            if (VietQrBank.LayTenNganHang(BankBin) == "") return "Chọn ngân hàng nhận VietQR trong danh sách.";
            if (VietQrPayload.KiemTraNguoiNhan(BankBin, BankAccount.Trim()) is { } error) return error;
            if (BankAccountName.Trim().Length is < 1 or > 100 || BankAccountName.Any(char.IsControl))
                return "Nhập tên chủ tài khoản VietQR từ 1 đến 100 ký tự trên một dòng.";
            return null;
        }
    }

    partial void OnBankBinChanged(string value)
    {
        // Không dùng lại số tài khoản cũ khi chuyển sang ngân hàng khác.
        BankAccount = "";
        BankAccountName = "";
    }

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
        original = settings;
        UseSePay = settings.SePayEnabled;
        StoreName = settings.StoreName ?? "";
        Phone = settings.Phone ?? "";
        Address = settings.Address ?? "";
        Email = settings.Email ?? "";
        BankBin = settings.BankBin ?? "";
        BankAccount = settings.BankAccount ?? "";
        BankAccountName = settings.BankAccountName ?? "";
        LogoPath = settings.LogoPath ?? "";
        ThankYou = settings.ThankYou ?? "";
        InvoiceNote = settings.InvoiceNote ?? "";
        LowStockInput = settings.LowStockThreshold.ToString(System.Globalization.CultureInfo.InvariantCulture);
    }

    public StoreSettings TaoCaiDat()
    {
        StoreName = StoreName.Trim(); Phone = Phone.Trim(); Address = Address.Trim(); Email = Email.Trim();
        ThankYou = ThankYou.Trim(); InvoiceNote = InvoiceNote.Trim();
        KiemTraHopLe();
        if (HasErrors) throw new InvalidOperationException(GetErrors().First().ErrorMessage);
        if (BankError is { } error) throw new InvalidOperationException(error);
        var keep = UseSePay && HasBank && NewProtectedToken == "" && BankBin == original.BankBin
            && BankAccount.Trim() == original.BankAccount && original.SePayEnabled;
        return new StoreSettings
        {
            SePayAccountId = keep ? original.SePayAccountId : Guid.Empty,
            ProtectedSePayToken = keep ? original.ProtectedSePayToken : "",
            StoreName = StoreName, Phone = Phone, Address = Address, Email = Email, LogoPath = LogoPath,
            BankBin = BankBin, BankAccount = BankAccount.Trim(), BankAccountName = BankAccountName.Trim(),
            ThankYou = ThankYou, InvoiceNote = InvoiceNote, LowStockThreshold = int.Parse(LowStockInput)
        };
    }
}
