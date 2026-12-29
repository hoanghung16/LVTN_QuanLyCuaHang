using CommunityToolkit.Mvvm.ComponentModel;
using System.ComponentModel.DataAnnotations;
using LVTN_HoangHung.Validation;

namespace LVTN_HoangHung.Items;

public abstract partial class PartnerContact : FormModel
{
    public int Id { get; init; }
    [ObservableProperty]
    [NotifyDataErrorInfo]
    [CustomValidation(typeof(SupplierValidation), nameof(SupplierValidation.KiemTraTruong))]
    private string name = "";

    [ObservableProperty]
    [NotifyDataErrorInfo]
    [CustomValidation(typeof(SupplierValidation), nameof(SupplierValidation.KiemTraTruong))]
    private string phone = "";

    [ObservableProperty]
    [NotifyDataErrorInfo]
    [CustomValidation(typeof(SupplierValidation), nameof(SupplierValidation.KiemTraTruong))]
    private string email = "";

    [ObservableProperty]
    [NotifyDataErrorInfo]
    [CustomValidation(typeof(SupplierValidation), nameof(SupplierValidation.KiemTraTruong))]
    private string address = "";

    [ObservableProperty]
    [NotifyDataErrorInfo]
    [CustomValidation(typeof(SupplierValidation), nameof(SupplierValidation.KiemTraTruong))]
    private string notes = "";

    // ViewModel cung cấp phép kiểm tra trùng trên danh sách đang tải.
    public Func<string, bool>? NameExists { get; set; }
}
