using CommunityToolkit.Mvvm.ComponentModel;

namespace LVTN_HoangHung.Items;

public sealed partial class ProductFilterOption : ObservableObject
{
    public int Id { get; init; }
    public string Name { get; init; } = "";
    public string Value { get; init; } = "";

    [ObservableProperty]
    private bool isSelected;
}
