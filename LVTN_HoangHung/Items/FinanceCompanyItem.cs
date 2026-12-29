using CommunityToolkit.Mvvm.ComponentModel;

namespace LVTN_HoangHung.Items;

public sealed partial class FinanceCompanyItem : PartnerContact
{
    public const string Cooperating = "Đang hợp tác";
    public const string Inactive = "Ngừng hợp tác";
    public string Code => Id == 0 ? "Tự sinh khi lưu" : $"CTTC{Id:D3}";
    public int PaymentCount { get; init; }

    [ObservableProperty, NotifyPropertyChangedFor(nameof(Status))]
    private bool active = true;
    public string Status
    {
        get => Active ? Cooperating : Inactive;
        set => Active = value == Cooperating;
    }

    public FinanceCompanyItem SaoChep() => new()
    {
        Id = Id, Name = Name, Phone = Phone, Email = Email, Address = Address,
        Notes = Notes, Active = Active, PaymentCount = PaymentCount
    };
}
