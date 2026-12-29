using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LVTN_HoangHung.Items;
using LVTN_HoangHung.Validation;

namespace LVTN_HoangHung.ViewModels;

public partial class ProductManagementViewModel
{
    [ObservableProperty]
    string searchText = "";
    [ObservableProperty]
    List<ProductFilterOption> brandFilterOptions = new();
    [ObservableProperty]
    List<ProductFilterOption> categoryFilterOptions = new();
    bool updatingFilters;

    public IReadOnlyList<ProductFilterOption> StatusFilterOptions { get; } = new[]
    {
        new ProductFilterOption { Name = "Đang kinh doanh", Value = "DANG_KINH_DOANH" },
        new ProductFilterOption { Name = "Ngừng kinh doanh", Value = "NGUNG_KINH_DOANH" }
    };

    // Tải dữ liệu và lọc danh sách.
    partial void OnSearchTextChanged(string value)
    {
        if (!updatingFilters)
            LocDanhSach();
    }

    void XuLyThayDoiBoLoc(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (!updatingFilters && e.PropertyName == nameof(ProductFilterOption.IsSelected))
            LocDanhSach();
    }

    // Giữ lựa chọn theo mã khi tải lại; gỡ sự kiện khỏi các lựa chọn cũ.
    List<ProductFilterOption> TaoTuyChonLoc(List<ProductFilterOption> previous,
        IEnumerable<(int Id, string Name)> choices)
    {
        var selectedIds = previous.Where(x => x.IsSelected).Select(x => x.Id).ToHashSet();
        foreach (var option in previous)
            option.PropertyChanged -= XuLyThayDoiBoLoc;
        var result = choices.OrderBy(x => x.Name).Select(x => new ProductFilterOption
        {
            Id = x.Id,
            Name = x.Name,
            IsSelected = selectedIds.Contains(x.Id)
        }).ToList();
        foreach (var option in result)
            option.PropertyChanged += XuLyThayDoiBoLoc;
        return result;
    }

    [RelayCommand]
    void XoaBoLoc()
    {
        updatingFilters = true;
        try
        {
            SearchText = "";
            foreach (var option in BrandFilterOptions.Concat(CategoryFilterOptions).Concat(StatusFilterOptions))
                option.IsSelected = false;
        }
        finally
        {
            updatingFilters = false;
        }
        LocDanhSach();
        Notices.PhatThongBao(NoticeKind.Info, $"Đã bỏ bộ lọc. Hiển thị {VisibleProducts.Count} sản phẩm.");
    }

    // Trong mỗi nhóm dùng HOẶC; giữa các nhóm dùng VÀ. Nhóm trống nghĩa là tất cả.
    void LocDanhSach()
    {
        var selectedId = SelectedProduct?.Id;
        var keyword = SearchText.Trim();
        var brandIds = BrandFilterOptions.Where(x => x.IsSelected).Select(x => x.Id).ToHashSet();
        var categoryIds = CategoryFilterOptions.Where(x => x.IsSelected).Select(x => x.Id).ToHashSet();
        var statuses = StatusFilterOptions.Where(x => x.IsSelected).Select(x => x.Value).ToHashSet();

        VisibleProducts = products.Where(product =>
        {
            bool matchesSearch =
                product.Name.Contains(
                    keyword, StringComparison.CurrentCultureIgnoreCase)
                || product.Code.Contains(
                    keyword, StringComparison.OrdinalIgnoreCase);

            bool matchesBrand =
                brandIds.Count == 0 || brandIds.Contains(product.BrandId);

            bool matchesCategory =
                categoryIds.Count == 0 || categoryIds.Contains(product.CategoryId);

            bool matchesStatus =
                statuses.Count == 0 || statuses.Contains(product.Status);

            return matchesSearch
                && matchesBrand
                && matchesCategory
                && matchesStatus;
        }).ToList();

        SelectedProduct = VisibleProducts
            .FirstOrDefault(product => product.Id == selectedId);

        Summary = $"{VisibleProducts.Count} / {products.Count} mã hàng"
            + $" · Tổng tồn {VisibleProducts.Sum(product => product.Stock)}";
    }

    public string[] XuatCacDong()
    {
        static string BaoTrongNgoacKep(string s) => "\"" + s.Replace("\"", "\"\"") + "\"";
        return new[]
        {
            "Mã SP,Tên sản phẩm,Thương hiệu,Danh mục,Trạng thái"
        }.Concat(VisibleProducts.Select(p => $"SP{p.Id:000},{BaoTrongNgoacKep(p.Name)},{BaoTrongNgoacKep(p.BrandName)},{BaoTrongNgoacKep(p.CategoryName)},{(p.Status == "DANG_KINH_DOANH" ? "Đang kinh doanh" : "Ngừng kinh doanh")}"))
            .ToArray();
    }
}
