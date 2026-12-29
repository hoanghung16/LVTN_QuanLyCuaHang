using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LVTN_HoangHung.Data.Repositories;
using LVTN_HoangHung.Items;
using LVTN_HoangHung.Validation;
using System.Collections.ObjectModel;

namespace LVTN_HoangHung.ViewModels;

public partial class SaleManagementViewModel
{
    private readonly ICustomerRepository customers;
    private bool updatingCustomerSearch;
    public ObservableCollection<SaleCustomerOption> Customers { get; } = new();
    public ObservableCollection<SaleCustomerOption> CustomerMatches { get; } = new();
    [ObservableProperty] private SaleCustomerOption? selectedCustomer;
    [ObservableProperty] private SaleCustomerOption? highlightedCustomer;
    [ObservableProperty] private string customerSearchText = "";
    [ObservableProperty] private bool isCustomerSearchOpen;
    [ObservableProperty] private bool isAddOpen;
    [ObservableProperty] private CustomerItem addDraft = new();

    public CustomerPhoneLookup PhoneLookup { get; }
    public bool CanEditNew => IsAddOpen && !IsBusy && !IsDialogOpen;
    public bool CanSaveNew => CanEditNew;
    public string AddStatus => IsBusy ? "Đang lưu…" : "Chưa lưu";
    public string SelectedCustomerSummary => SelectedCustomer is { Id: > 0 }
        ? $"Đã chọn {SelectedCustomer.Display}"
        : IsEditable ? "Chọn hoặc thêm khách hàng để lưu hóa đơn." : persisted.CustomerName;
    public bool HasCustomerMatches => CustomerMatches.Count > 0;
    public string CustomerSearchSummary => HasCustomerMatches
        ? "Chọn khách hàng bên dưới · ↑ ↓ để di chuyển, Enter để chọn"
        : "Không tìm thấy khách hàng.";

    partial void OnIsAddOpenChanged(bool value)
    {
        PhoneLookup.TheoDoi(value ? AddDraft : null);
        if (value)
            IsCustomerSearchOpen = false;
        CapNhatTrangThai();
    }

    partial void OnSelectedCustomerChanged(SaleCustomerOption? value)
    {
        if (!updatingCustomerSearch)
        {
            updatingCustomerSearch = true;
            CustomerSearchText = value?.Id > 0 ? value.Display : "";
            updatingCustomerSearch = false;
            IsCustomerSearchOpen = false;
        }
        CapNhatTrangThai();
    }

    partial void OnCustomerSearchTextChanged(string value)
    {
        if (updatingCustomerSearch)
            return;
        // Chữ đang tìm không phải hồ sơ đã chọn; không gắn nhầm khách cũ vào hóa đơn.
        updatingCustomerSearch = true;
        SelectedCustomer = null;
        updatingCustomerSearch = false;
        LocKhachHang();
        IsCustomerSearchOpen = CanEdit;
        CapNhatTrangThai();
    }

    private void LocKhachHang()
    {
        var key = SaleValidation.TaoKhoaTimKiem(CustomerSearchText);
        CustomerMatches.Clear();
        foreach (var customer in Customers.Where(x => x.Id > 0 &&
            (SaleValidation.TaoKhoaTimKiem(x.Name).Contains(key) || SaleValidation.TaoKhoaTimKiem(x.Phone).Contains(key) ||
             SaleValidation.TaoKhoaTimKiem($"KH{x.Id:D3}").Contains(key) || SaleValidation.TaoKhoaTimKiem(x.Display).Contains(key)))
            .Take(20))
            CustomerMatches.Add(customer);
        HighlightedCustomer = null;
        CapNhatTrangThai();
    }

    [RelayCommand]
    private void MoTimKiemKhachHang()
    {
        if (!CanEdit)
            return;
        LocKhachHang();
        IsCustomerSearchOpen = true;
    }

    [RelayCommand]
    private void ChonKhachHang(SaleCustomerOption? customer)
    {
        if (!CanEdit || customer is not { Id: > 0 } || !Customers.Any(x => x.Id == customer.Id))
            return;
        SelectedCustomer = customer;
        IsCustomerSearchOpen = false;
    }

    [RelayCommand]
    private void DongTimKiemKhachHang() => IsCustomerSearchOpen = false;

    private void ChonKhachHangCu(SaleCustomerOption customer)
    {
        if (!CanEditNew) return;
        var old = Customers.FirstOrDefault(x => x.Id == customer.Id);
        if (old != null) Customers.Remove(old);
        Customers.Add(customer);
        SelectedCustomer = customer;
        IsAddOpen = false;
        Notice = $"Đã chọn {customer.Display}.";
    }

    [RelayCommand]
    private void ThemKhachHang()
    {
        if (!CanEdit)
            return;
        AddDraft = new();
        AddDraft.KiemTraHopLe();
        IsAddOpen = true;
    }

    [RelayCommand]
    private void HuyThem()
    {
        if (CanEditNew)
            IsAddOpen = false;
    }

    [RelayCommand]
    private async Task LuuMoiAsync()
    {
        if (!CanEditNew || PhoneLookup.HasMatch)
            return;
        AddDraft.KiemTraHopLe();
        const string title = "Không thể thêm khách hàng";
        if (CustomerValidation.KiemTraHopLe(AddDraft) is { } error)
        {
            BaoLoi(title, error);
            return;
        }
        await ThucHienAsync(title, async () =>
        {
            if (await PhoneLookup.KiemTraSoDienThoaiAsync()) return;
            var id = await customers.LuuAsync(AddDraft.SaoChep());
            var option = new SaleCustomerOption(id, AddDraft.Name.Trim(), AddDraft.Phone.Trim());
            Customers.Add(option);
            SelectedCustomer = option;
            IsAddOpen = false;
            Notice = $"Đã thêm và chọn khách hàng KH{id:D3}.";
            OperationSucceeded?.Invoke(Notice);
        });
    }
}
