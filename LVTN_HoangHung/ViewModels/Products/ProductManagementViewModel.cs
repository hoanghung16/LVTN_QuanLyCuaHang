using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LVTN_HoangHung.Data.Repositories;
using LVTN_HoangHung.Items;
using LVTN_HoangHung.Models;
using LVTN_HoangHung.Validation;

namespace LVTN_HoangHung.ViewModels;
// Điều phối danh sách sản phẩm, ba tab chi tiết và các dialog.
public partial class ProductManagementViewModel : ObservableObject, IOperationFeedback, IPageFeedback
{
    public PageFeedback Notices { get; } = new("danh sách sản phẩm");

    public event Action<string>? OperationSucceeded;

    // Dữ liệu nguồn và trạng thái màn hình.
    readonly ProductRepository repository;
    List<ProductItem> products = new();
    List<THUONG_HIEU> brands = new();
    List<DANH_MUC> categories = new();
    [ObservableProperty]
    List<ProductItem> visibleProducts = new();
    ProductItem? selectedProduct;
    [ObservableProperty]
    string feedback = "";
    [ObservableProperty]
    string summary = "";
    [ObservableProperty]
    bool isBusy;
    // Sự kiện dành cho View.
    public event Action<ProductFeedbackRequest>? FeedbackRequested;

    // Thuộc tính binding và điều kiện bật nút.
    public ProductItem? SelectedProduct
    {
        get => selectedProduct;
        set
        {
            // Update the bound tables before assigning their selected rows.
            if (!SetProperty(ref selectedProduct, value))
                return;
            CapNhatChiTietSanPham(value);
        }
    }

    public bool IsIdle => !IsBusy;
    public bool HasSelection => SelectedProduct != null;

    // Khởi tạo.
    public ProductManagementViewModel() : this(new ProductRepository())
    {
    }

    public ProductManagementViewModel(ProductRepository repository)
    {
        this.repository = repository;
        RamManager = new("RAM", repository, TaiLaiThongSoAsync, HienThongBao);
        CapacityManager = new("Dung lượng", repository, TaiLaiThongSoAsync, HienThongBao);
        ColorManager = new("Màu sắc", repository, TaiLaiThongSoAsync, HienThongBao);
        foreach (var manager in new[] { RamManager, CapacityManager, ColorManager })
            manager.OperationSucceeded += BaoThanhCong;
        foreach (var option in StatusFilterOptions)
            option.PropertyChanged += XuLyThayDoiBoLoc;
        KhoiTaoKiemTra();
    }

    // Đồng bộ dòng chọn với bản chỉnh sửa.
    void CapNhatChiTietSanPham(ProductItem? value)
    {
        // Publish lookup options first. Otherwise a ComboBox can clear a new
        // draft's ID while it still contains options from the previous row.
        editBrands = brands.Where(x => x.trang_thai == "DANG_SU_DUNG" || x.ma_thuong_hieu == value?.BrandId).ToList();
        editCategories = categories.Where(x => x.trang_thai == "DANG_SU_DUNG" || x.ma_danh_muc == value?.CategoryId).ToList();
        OnPropertyChanged(nameof(EditBrands));
        OnPropertyChanged(nameof(EditCategories));
        EditDraft = value == null ? null : new ProductItem
        {
            OriginalState = value.OriginalState,
            Id = value.Id,
            Name = value.Name,
            Description = value.Description,
            BrandId = value.BrandId,
            CategoryId = value.CategoryId,
            RequiresSerial = value.RequiresSerial,
            Status = value.Status
        };
        DetailError = "";
        var variant = value?.Variants.OrderBy(v => v.Id).FirstOrDefault();
        if (ReferenceEquals(SelectedVariant, variant))
            OnSelectedVariantChanged(variant);
        else
            SelectedVariant = variant;
        ProductImageItem? image = null;
        if (ReferenceEquals(SelectedImage, image))
            OnSelectedImageChanged(image);
        else
            SelectedImage = image;
        OnPropertyChanged(nameof(VariantParent));
        foreach (var name in new[]
        {
            nameof(HasSelection),
            nameof(CanDisable),
            nameof(CanEnable),
            nameof(HasNoVariants),
            nameof(HasNoImages),
            nameof(StockTabTitle),
            nameof(CanChooseSimple),
            nameof(AddVariantText),
            nameof(CanAddVariant),
            nameof(DetailTitle)
        })
            OnPropertyChanged(name);
        Feedback = value == null ? $"Hiển thị {VisibleProducts.Count} sản phẩm" : $"Đã chọn SP{value.Id:000} · {value.Name}";
    }

    async Task LamMoiAsync(int? select = null)
    {
        var lookup = await repository.LayThuongHieuVaDanhMucAsync();
        var rows = await repository.TaiDuLieuAsync();
        brands = lookup.Brands;
        categories = lookup.Categories;
        products = rows;
        BrandFilterOptions = TaoTuyChonLoc(BrandFilterOptions, brands.Select(x => (x.ma_thuong_hieu, x.ten_thuong_hieu)));
        CategoryFilterOptions = TaoTuyChonLoc(CategoryFilterOptions, categories.Select(x => (x.ma_danh_muc, x.ten_danh_muc)));
        await TaiLaiThongSoAsync();
        foreach (var n in new[]
        {
            nameof(NewBrands),
            nameof(NewCategories)
        })
            OnPropertyChanged(n);
        LocDanhSach();
        if (select.HasValue)
            SelectedProduct = VisibleProducts.FirstOrDefault(p => p.Id == select);
    }

    [RelayCommand]
    public async Task TaiDuLieuAsync()
    {
        if (IsBusy)
            return;
        IsBusy = true;
        try
        {
            await LamMoiAsync(SelectedProduct?.Id);
            Feedback = $"Hiển thị {VisibleProducts.Count} sản phẩm";
            Notices.BaoTaiThanhCong();
        }
        catch (Exception ex)
        {
            Notices.BaoLoiTaiDuLieu(ex, TaiDuLieuAsync);
            Feedback = Notices.LoadError!;
        }
        finally
        {
            IsBusy = false;
        }
    }

    // Thao tác sản phẩm và xuất danh sách.

    // Validation và lưu dữ liệu dùng chung.
    partial void OnIsBusyChanged(bool value)
    {
        OnPropertyChanged(nameof(IsIdle));
        CapNhatTrangThaiKiemTra();
    }

    void HienThongBao(ProductFeedbackRequest r) => FeedbackRequested?.Invoke(r);

    internal void BaoThanhCong(string message)
    {
        Feedback = message;
        OperationSucceeded?.Invoke(message);
    }

    private async Task<bool> LamMoiSauKhiLuuAsync(int? id, string success)
    {
        try
        {
            await LamMoiAsync(id);
            Notices.XoaLoiTai();
            BaoThanhCong(success);
            return true;
        }
        catch (Exception ex)
        {
            Notices.BaoLoiTaiDuLieu(ex, TaiDuLieuAsync, saved: true);
            Feedback = success + " Đã lưu vào cơ sở dữ liệu nhưng chưa tải lại được danh sách. Bấm Làm mới để cập nhật.";
            HienThongBao(new("Đã lưu CSDL", Feedback, "", "Đóng"));
            return false;
        }
    }

    async Task ThucHienThayDoiAsync(Func<Task> action, string success, Action<string>? error = null)
    {
        if (IsBusy)
            return;
        var id = SelectedProduct?.Id;
        var draft = EditDraft;
        IsBusy = true;
        try
        {
            await action();
            var refreshed = await LamMoiSauKhiLuuAsync(id, success);
            if (refreshed && SelectedProduct?.Id == id)
                EditDraft = draft;
        }
        catch (Exception ex)
        {
            var message = PageFeedback.MoTaLoiCoSoDuLieu(ex) ?? (ex is InvalidOperationException ? ex.Message : "Không lưu được dữ liệu. Kiểm tra dữ liệu và kết nối rồi thử lại.");
            if (error != null)
                error(message);
            else
                HienThongBao(new("Không thể thực hiện", message, "", "Đóng"));
        }
        finally
        {
            IsBusy = false;
        }
    }

    void CapNhatTrangThaiKiemTra()
    {
        foreach (var name in new[]
        {
            nameof(CanSaveProduct),
            nameof(CanSaveNewProduct),
            nameof(CanSaveVariant),
            nameof(CanSaveImage),
            nameof(CanUpdateImage),
            nameof(VariantConfigurationError),
            nameof(CanEnable),
            nameof(CanEnableVariant)
        })
            OnPropertyChanged(name);
    }

    void XuLyThayDoiLoiBanNhap(object? sender, System.ComponentModel.DataErrorsChangedEventArgs e) => CapNhatTrangThaiKiemTra();

    void XuLyThayDoiBanNhap(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (ReferenceEquals(sender, InitialVariant) && e.PropertyName == nameof(ProductVariantItem.IsSimple) && InitialVariant.IsSimple)
            NewDraft.DeferInitialVariant = false;
        if (ReferenceEquals(sender, NewDraft) && e.PropertyName == nameof(ProductItem.DeferInitialVariant))
            OnPropertyChanged(nameof(NeedsInitialStockItem));
        if (ReferenceEquals(sender, VariantDraft) && e.PropertyName == nameof(ProductVariantItem.IsSimple))
        {
            OnPropertyChanged(nameof(VariantEditorTitle));
            OnPropertyChanged(nameof(VariantTitle));
        }
        CapNhatTrangThaiKiemTra();
    }

    void DangKyKiemTra(ObservableValidator? oldValue, ObservableValidator? newValue)
    {
        if (oldValue != null)
        {
            oldValue.ErrorsChanged -= XuLyThayDoiLoiBanNhap;
            oldValue.PropertyChanged -= XuLyThayDoiBanNhap;
        }

        if (newValue != null)
        {
            switch (newValue)
            {
                case ProductItem p:
                    p.KiemTraHopLe();
                    break;
                case ProductVariantItem v:
                    v.KiemTraHopLe();
                    break;
                case ProductImageItem i:
                    i.KiemTraHopLe();
                    break;
            }

            newValue.ErrorsChanged += XuLyThayDoiLoiBanNhap;
            newValue.PropertyChanged += XuLyThayDoiBanNhap;
        }

        CapNhatTrangThaiKiemTra();
    }

    void KhoiTaoKiemTra()
    {
        DangKyKiemTra(null, NewDraft);
        DangKyKiemTra(null, VariantDraft);
        DangKyKiemTra(null, InitialVariant);
        DangKyKiemTra(null, ImageDraft);
        DangKyKiemTra(null, InitialImage);
    }
}
