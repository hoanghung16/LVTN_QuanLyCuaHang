using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LVTN_HoangHung.Data.Repositories;
using LVTN_HoangHung.Items;
using LVTN_HoangHung.Validation;
using System.Collections.ObjectModel;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel;

namespace LVTN_HoangHung.ViewModels;

public partial class PurchaseManagementViewModel
{
    private readonly SupplierRepository supplierRepository = new();
    public ObservableCollection<SupplierItem> Suppliers { get; } = new();

    public ICollectionView SupplierChoices { get; }

    [ObservableProperty]
    [NotifyDataErrorInfo]
    [CustomValidation(typeof(PurchaseFieldValidation), nameof(PurchaseFieldValidation.KiemTraTruong))] private SupplierItem? selectedSupplier;
    [ObservableProperty] private SupplierItem supplierDraft = new();
    [ObservableProperty] private SupplierItem? managedSupplier;

    public string[] SupplierStatuses { get; } = { SupplierItem.Active, SupplierItem.Inactive };
    public bool CanSaveSupplier => IsIdle && !SupplierDraft.HasErrors;
    private SupplierItem? MatchingSupplier => Suppliers.FirstOrDefault(x =>
        x.Id != SupplierDraft.Id && x.Name.Trim().Equals(SupplierDraft.Name.Trim(), StringComparison.OrdinalIgnoreCase));
    public bool CanUseSupplier => MatchingSupplier?.Status == SupplierItem.Active;

    [RelayCommand]
    private void ChonNhaCungCap()
    {
        if (IsBusy || !CanUseSupplier) return;
        SelectedSupplier = MatchingSupplier;
        Dialog = "";
        Feedback = $"Đã chọn nhà cung cấp {SelectedSupplier!.Name}.";
    }

    private void XuLyThayDoiTenNhaCungCap(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(SupplierItem.Name)) OnPropertyChanged(nameof(CanUseSupplier));
    }

    partial void OnSupplierDraftChanged(SupplierItem? oldValue, SupplierItem newValue)
    {
        if (oldValue != null)
        {
            oldValue.ErrorsChanged -= XuLyLoiNhaCungCap;
            oldValue.PropertyChanged -= XuLyThayDoiTenNhaCungCap;
        }
        newValue.PropertyChanged += XuLyThayDoiTenNhaCungCap;
        OnPropertyChanged(nameof(CanUseSupplier));
        newValue.ErrorsChanged += XuLyLoiNhaCungCap;
        newValue.NameExists = name => Suppliers.Any(x => x.Id != newValue.Id && x.Name.Trim().Equals(name, StringComparison.OrdinalIgnoreCase));
        newValue.KiemTraHopLe();
        OnPropertyChanged(nameof(CanSaveSupplier));
    }

    private void XuLyLoiNhaCungCap(object? sender, System.ComponentModel.DataErrorsChangedEventArgs e) => OnPropertyChanged(nameof(CanSaveSupplier));
    partial void OnManagedSupplierChanged(SupplierItem? value) => SupplierDraft = value?.SaoChep() ?? new();

    private async Task TaiLaiNhaCungCapAsync()
    {
        var supplierId = SelectedSupplier?.Id;
        var suppliers = await supplierRepository.TaiDuLieuAsync();
        Suppliers.Clear();
        foreach (var supplier in suppliers)
            Suppliers.Add(supplier);
        SelectedSupplier = Suppliers.FirstOrDefault(x => x.Id == supplierId);
    }

    [RelayCommand]
    private void QuanLyNhaCungCap()
    {
        if (IsBusy)
            return;
        ManagedSupplier = SelectedSupplier;
        SupplierDraft = SelectedSupplier?.SaoChep() ?? new();
        Dialog = "supplier";
    }

    [RelayCommand]
    private void ThemNhaCungCap()
    {
        if (IsBusy)
            return;
        ManagedSupplier = null;
        SupplierDraft = new();
        Dialog = "supplier";
    }

    [RelayCommand]
    private void TaoBanNhapNhaCungCap()
    {
        ManagedSupplier = null;
        SupplierDraft = new();
        DialogError = "";
        Notices.PhatThongBao(NoticeKind.Info, "Đang thêm nhà cung cấp mới. Nhập tên và thông tin liên hệ.");
    }

    [RelayCommand]
    private Task LuuNhaCungCapAsync() => ThucHienAsync(async () =>
    {
        SupplierDraft.KiemTraHopLe();
        if (SupplierDraft.HasErrors)
            return;
        var id = await supplierRepository.LuuAsync(SupplierDraft);
        Dialog = "";
        SupplierDraft = new();
        Feedback = $"Đã lưu nhà cung cấp NCC{id:D3}.";
        OperationSucceeded?.Invoke(Feedback);
        try
        {
            await TaiLaiNhaCungCapAsync();
            SelectedSupplier = Suppliers.FirstOrDefault(x => x.Id == id);
        }
        catch (Exception ex)
        {
            Notices.BaoLoiTaiDuLieu(ex, TaiDuLieuAsync, saved: true);
            Feedback += " Dữ liệu đã được ghi nhưng chưa tải lại được danh sách. Bấm Tải lại để cập nhật.";
        }
    });
}
