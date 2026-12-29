using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LVTN_HoangHung.Items;
using LVTN_HoangHung.Validation;

namespace LVTN_HoangHung.ViewModels;

public partial class ProductManagementViewModel
{
    [ObservableProperty]
    bool isImageEditorOpen;
    [ObservableProperty]
    ProductImageItem? selectedImage;

    [ObservableProperty]
    ProductImageItem imageDraft = new()
    {
        PathRequired = false
    };

    [ObservableProperty]
    string imageError = "";

    [ObservableProperty]
    ProductImageItem initialImage = new()
    {
        PathRequired = false
    };

    public event Action<bool>? ChooseImageRequested;
    public bool CanUpdateImage => CanSaveImage && HasImageSelection;
    public bool CanSaveImage => IsIdle && HasSelection && !string.IsNullOrWhiteSpace(ImageDraft.Path) && !ImageDraft.HasErrors;
    public bool HasNoImages => SelectedProduct?.Images.Count == 0;
    public bool HasImageSelection => SelectedImage != null;
    public bool IsNewImage => IsImageEditorOpen && !HasImageSelection;
    public bool CanSetCover => SelectedImage != null && !SelectedImage.IsCover;

    partial void OnSelectedImageChanged(ProductImageItem? value)
    {
        IsImageEditorOpen = value != null;
        ImageDraft = value == null ? new ProductImageItem
        {
            PathRequired = false
        }
        : new ProductImageItem
        {
            OriginalState = value.OriginalState,
            Id = value.Id,
            ProductId = value.ProductId,
            Path = value.Path,
            Description = value.Description,
            IsCover = value.IsCover
        };
        ImageError = "";
        OnPropertyChanged(nameof(HasImageSelection));
        OnPropertyChanged(nameof(IsNewImage));
        OnPropertyChanged(nameof(CanSetCover));
        CapNhatTrangThaiKiemTra();
    }

    [RelayCommand]
    void TaoAnhMoi()
    {
        if (IsBusy || !HasSelection)
            return;
        SelectedImage = null;
        OnSelectedImageChanged(null);
        SelectedDetailTab = 2;
        IsImageEditorOpen = true;
    }

    [RelayCommand]
    void HuySuaAnh()
    {
        SelectedImage = null;
        OnSelectedImageChanged(null);
        IsImageEditorOpen = false;
    }

    [RelayCommand]
    void ChonAnh() => ChooseImageRequested?.Invoke(false);

    [RelayCommand]
    void ChonAnhBanDau() => ChooseImageRequested?.Invoke(true);

    public void DatAnhDaChon(string path, bool initial)
    {
        if (initial)
            InitialImage = new ProductImageItem
            {
                PathRequired = false,
                Path = path,
                Description = InitialImage.Description,
                IsCover = InitialImage.IsCover
            };
        else
            ImageDraft = new ProductImageItem
            {
                OriginalState = ImageDraft.OriginalState,
                PathRequired = ImageDraft.PathRequired,
                Id = ImageDraft.Id,
                ProductId = ImageDraft.ProductId,
                Path = path,
                Description = ImageDraft.Description,
                IsCover = ImageDraft.IsCover
            };
    }

    [RelayCommand]
    async Task ThemAnhAsync() => await LuuBanNhapAnhAsync(true);

    [RelayCommand]
    async Task CapNhatAnhAsync() => await LuuBanNhapAnhAsync(false);

    async Task LuuBanNhapAnhAsync(bool create)
    {
        if (!HasSelection || IsBusy)
            return;
        if (!create && SelectedImage == null)
        {
            ImageError = "Chọn ảnh cần sửa.";
            return;
        }

        if (string.IsNullOrWhiteSpace(ImageDraft.Path))
        {
            ImageError = "Chọn ảnh hoặc nhập đường dẫn trước khi lưu ảnh.";
            return;
        }

        ImageError = ProductManagementValidation.KiemTraAnh(ImageDraft) ?? "";
        if (ImageError != "")
            return;
        var draft = new ProductImageItem
        {
            OriginalState = create ? null : ImageDraft.OriginalState,
            Id = create ? 0 : SelectedImage!.Id,
            ProductId = SelectedProduct!.Id,
            Path = ImageDraft.Path,
            Description = ImageDraft.Description,
            IsCover = ImageDraft.IsCover
        };
        await ThucHienThayDoiAsync(async () =>
        {
            await repository.LuuAnhAsync(draft);
            SelectedImage = null;
            ImageDraft = new ProductImageItem { PathRequired = false };
            IsImageEditorOpen = false;
        }, create ? "Đã thêm ảnh sản phẩm." : "Đã cập nhật ảnh sản phẩm.", message => ImageError = message);
    }

    [RelayCommand]
    async Task DatAnhDaiDienAsync()
    {
        if (SelectedImage == null || IsBusy)
            return;
        var image = new ProductImageItem
        {
            OriginalState = SelectedImage.OriginalState,
            Id = SelectedImage.Id,
            ProductId = SelectedImage.ProductId,
            Path = SelectedImage.Path,
            Description = SelectedImage.Description,
            IsCover = true
        };
        await ThucHienThayDoiAsync(async () =>
        {
            await repository.LuuAnhAsync(image);
        }, "Đã đặt ảnh đại diện cho sản phẩm.");
    }

    [RelayCommand]
    void XoaAnh()
    {
        if (SelectedImage == null || IsBusy)
            return;
        var id = SelectedImage.Id;
        var originalState = SelectedImage.OriginalState;
        HienThongBao(new(
            "Xác nhận xóa ảnh",
            "Xóa ảnh này khỏi thư viện sản phẩm?",
            "Tệp ảnh trên máy được giữ nguyên.",
            "Xóa ảnh",
            async () => await ThucHienThayDoiAsync(() => repository.XoaAnhAsync(id, originalState), "Đã xóa ảnh khỏi sản phẩm.")));
    }

    partial void OnIsImageEditorOpenChanged(bool value) => OnPropertyChanged(nameof(IsNewImage));
    partial void OnImageDraftChanged(ProductImageItem? oldValue, ProductImageItem newValue) => DangKyKiemTra(oldValue, newValue);
    partial void OnInitialImageChanged(ProductImageItem? oldValue, ProductImageItem newValue) => DangKyKiemTra(oldValue, newValue);
}
