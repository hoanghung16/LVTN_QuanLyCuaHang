using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LVTN_HoangHung.Data.Repositories;
using LVTN_HoangHung.Items;
using LVTN_HoangHung.Validation;
using System.ComponentModel;

namespace LVTN_HoangHung.ViewModels;

public partial class CustomerPhoneLookup(ICustomerRepository repository, Action<SaleCustomerOption> useCustomer,
    IEnumerable<SaleCustomerOption>? customers = null) : ObservableObject
{
    private CustomerItem? draft;
    private int version;

    [ObservableProperty, NotifyPropertyChangedFor(nameof(HasMatch))]
    private SaleCustomerOption? match;

    [ObservableProperty, NotifyPropertyChangedFor(nameof(HasNameMatches))]
    private List<SaleCustomerOption> nameMatches = [];

    [ObservableProperty] private string lookupMessage = "";

    public bool HasMatch => Match != null;
    public bool HasNameMatches => NameMatches.Count > 0;

    public void TheoDoi(CustomerItem? item)
    {
        if (draft != null) draft.PropertyChanged -= XuLyThayDoiBanNhap;
        draft = item;
        if (draft != null) draft.PropertyChanged += XuLyThayDoiBanNhap;
        Match = null;
        NameMatches = [];
        LookupMessage = "";
        version++;
    }

    private async void XuLyThayDoiBanNhap(object? sender, PropertyChangedEventArgs e)
    {
        if (draft == null || e.PropertyName is not (nameof(CustomerItem.Phone) or nameof(CustomerItem.Name))) return;

        // Trùng tên chỉ gợi ý. Số điện thoại hợp lệ được kiểm tra riêng trên máy chủ.
        var validPhone = CustomerValidation.CoTheTraCuu(draft.Phone);
        var key = SaleValidation.TaoKhoaTimKiem(draft.Name);
        NameMatches = !validPhone && key.Length > 0 && customers != null
            ? customers.Where(c => c.Id > 0 && SaleValidation.TaoKhoaTimKiem(c.Name) == key).ToList()
            : [];

        if (e.PropertyName != nameof(CustomerItem.Phone)) return;
        var request = ++version;
        Match = null;
        LookupMessage = "";
        if (!validPhone) return;

        await Task.Delay(500);
        if (request != version) return;
        try { await KiemTraSoDienThoaiAsync(); }
        catch (Exception ex) { System.Diagnostics.Debug.WriteLine(ex); }
    }

    public async Task<bool> KiemTraSoDienThoaiAsync()
    {
        if (draft == null || !CustomerValidation.CoTheTraCuu(draft.Phone)) return false;
        var request = ++version;
        LookupMessage = "Đang kiểm tra số điện thoại…";
        try
        {
            var found = await repository.TimTheoSoDienThoaiAsync(draft.Phone, draft.Id);
            if (request != version) return true;
            Match = found;
            LookupMessage = "";
            return Match != null;
        }
        catch
        {
            if (request == version) LookupMessage = "Chưa tra cứu được số điện thoại. Hãy kiểm tra kết nối rồi thử lưu lại.";
            throw;
        }
    }

    [RelayCommand]
    private void DungKhachHangCu()
    {
        if (Match != null) useCustomer(Match);
    }

    [RelayCommand]
    private void ChonKhachHangTheoTen(SaleCustomerOption? customer)
    {
        if (customer != null && NameMatches.Contains(customer)) useCustomer(customer);
    }

    [RelayCommand]
    private void NhapLaiSoDienThoai()
    {
        if (draft != null) draft.Phone = "";
    }
}
