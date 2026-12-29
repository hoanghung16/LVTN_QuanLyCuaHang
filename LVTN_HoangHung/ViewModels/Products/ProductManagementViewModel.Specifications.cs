using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LVTN_HoangHung.Data;
using LVTN_HoangHung.Items;
using LVTN_HoangHung.Models;

namespace LVTN_HoangHung.ViewModels;

public partial class ProductManagementViewModel
{
    [ObservableProperty]
    List<RAM> rams = new();
    [ObservableProperty]
    List<DUNG_LUONG> capacities = new();
    [ObservableProperty]
    List<MAU_SAC> colors = new();
    [ObservableProperty]
    SpecificationManagementViewModel? activeSpecification;
    [ObservableProperty]
    bool isSpecificationOpen;
    [ObservableProperty]
    int specificationTabIndex;

    public SpecificationManagementViewModel RamManager { get; }

    public SpecificationManagementViewModel CapacityManager { get; }

    public SpecificationManagementViewModel ColorManager { get; }

    // Form quản lý thuộc tính.
    async Task TaiLaiThongSoAsync()
    {
        var spec = await repository.LayThongSoAsync();
        // A lookup refresh can clear ComboBox selections on the current draft.
        // Keep independent copies and republish them after the options change.
        var currentVariant = SaoChepBienThe(VariantDraft);
        var currentInitial = SaoChepBienThe(InitialVariant);
        Rams = spec.Rams;
        Capacities = spec.Capacities;
        Colors = spec.Colors;
        VariantDraft = currentVariant;
        InitialVariant = currentInitial;
        RamManager.Items = Rams.Select(x => new SpecificationItem(x.ma_ram, x.dung_luong_ram, CatalogConcurrency.GhiNhanTrangThai(x))).ToList();
        CapacityManager.Items = Capacities.Select(x => new SpecificationItem(x.ma_dung_luong, x.ten_dung_luong, CatalogConcurrency.GhiNhanTrangThai(x))).ToList();
        ColorManager.Items = Colors.Select(x => new SpecificationItem(x.ma_mau, x.ten_mau, CatalogConcurrency.GhiNhanTrangThai(x))).ToList();
    }

    partial void OnSpecificationTabIndexChanged(int value) => ChonNhomThongSo(value);

    void ChonNhomThongSo(int index)
    {
        ActiveSpecification = index == 0 ? RamManager : index == 1 ? CapacityManager : ColorManager;
        ActiveSpecification.SelectedItem = null;
        ActiveSpecification.Value = "";
        ActiveSpecification.Error = "";
    }

    [RelayCommand]
    void MoThongSo(string kind)
    {
        if (IsBusy)
            return;
        SpecificationTabIndex = kind == "RAM" ? 0 : kind == "Dung lượng" ? 1 : 2;
        ChonNhomThongSo(SpecificationTabIndex);
        IsSpecificationOpen = true;
    }

    [RelayCommand]
    void DongThongSo()
    {
        if (ActiveSpecification?.IsBusy == true)
            return;
        IsSpecificationOpen = false;
    }
}
