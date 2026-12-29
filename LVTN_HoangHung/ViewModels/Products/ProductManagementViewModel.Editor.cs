using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LVTN_HoangHung.Data.Repositories;
using LVTN_HoangHung.Items;
using LVTN_HoangHung.Models;
using LVTN_HoangHung.Validation;

namespace LVTN_HoangHung.ViewModels;

public partial class ProductManagementViewModel
{
    [ObservableProperty]
    ProductItem? editDraft;

    [ObservableProperty]
    ProductItem newDraft = new()
    {
        Status = "DANG_KINH_DOANH"
    };

    [ObservableProperty]
    string detailError = "";
    [ObservableProperty]
    string newError = "";
    [ObservableProperty]
    bool isAddOpen;
    [ObservableProperty]
    bool isDetailOpen;
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsViewingProduct))]
    [NotifyPropertyChangedFor(nameof(DetailTitle))]
    bool isEditingProduct;
    public bool IsViewingProduct => !IsEditingProduct;
    [ObservableProperty]
    int selectedDetailTab;
    List<THUONG_HIEU> editBrands = new();
    List<DANH_MUC> editCategories = new();
    public event Action? EditRequested;
    public bool CanSaveProduct => IsIdle && EditDraft != null && !EditDraft.HasErrors;
    public bool CanSaveNewProduct => IsIdle && !NewDraft.HasErrors && (!NeedsInitialStockItem || !InitialVariant.HasErrors) && !InitialImage.HasErrors;
    public bool CanEnable => IsIdle && SelectedProduct?.Status == "NGUNG_KINH_DOANH";
    public bool CanDisable => SelectedProduct?.Status == "DANG_KINH_DOANH";
    public string DetailTitle => $"{(IsEditingProduct ? "Sửa sản phẩm" : "Thông tin sản phẩm")} · SP{SelectedProduct?.Id:000}";
    public IReadOnlyList<THUONG_HIEU> EditBrands => editBrands;
    public IReadOnlyList<DANH_MUC> EditCategories => editCategories;
    public IEnumerable<THUONG_HIEU> NewBrands => brands.Where(x => x.trang_thai == "DANG_SU_DUNG");
    public IEnumerable<DANH_MUC> NewCategories => categories.Where(x => x.trang_thai == "DANG_SU_DUNG");

    [RelayCommand]
    void XemSanPham() => MoChiTiet(false);

    [RelayCommand]
    void Sua() => MoChiTiet(true);

    void MoChiTiet(bool edit)
    {
        if (IsBusy || !HasSelection)
            return;
        IsEditingProduct = edit;
        SelectedDetailTab = 0;
        IsDetailOpen = true;
        if (edit)
            EditRequested?.Invoke();
    }

    [RelayCommand]
    void Huy()
    {
        if (IsBusy || IsVariantOpen || IsSpecificationOpen)
            return;
        IsDetailOpen = false;
        IsEditingProduct = false;
        CapNhatChiTietSanPham(SelectedProduct);
    }

    [RelayCommand]
    void Them()
    {
        if (IsBusy)
            return;
        NewDraft = new ProductItem
        {
            Status = "DANG_KINH_DOANH"
        };
        NewError = "";
        InitialVariant = new ProductVariantItem
        {
            IsSimple = true
        };
        InitialPrice = "";
        InitialImage = new ProductImageItem
        {
            PathRequired = false
        };
        IsAddOpen = true;
    }

    [RelayCommand]
    void DongCuaSoThem()
    {
        if (!IsBusy)
            IsAddOpen = false;
    }

    [RelayCommand]
    async Task LuuAsync() => await LuuBanNhapAsync(EditDraft, false);

    [RelayCommand]
    async Task LuuMoiAsync() => await LuuBanNhapAsync(NewDraft, true);

    async Task LuuBanNhapAsync(ProductItem? draft, bool create)
    {
        if (IsBusy || draft == null)
            return;
        if (create && draft.Id != 0)
        {
            Feedback = $"Sản phẩm SP{draft.Id:000} đã được lưu. Bấm Tải lại để cập nhật danh sách.";
            return;
        }
        var error = ProductValidation.KiemTraHopLe(draft);
        if (error != null)
        {
            if (create)
                NewError = error;
            else
                DetailError = error;
            return;
        }

        if (create && NeedsInitialStockItem)
        {
            var issue = ProductManagementValidation.KiemTraBienThe(InitialVariant, InitialPrice);
            if (issue != null)
            {
                NewError = issue;
                return;
            }
        }

        var hasImage = create && (!string.IsNullOrWhiteSpace(InitialImage.Path) || !string.IsNullOrWhiteSpace(InitialImage.Description) || InitialImage.IsCover);
        if (hasImage)
        {
            var issue = ProductManagementValidation.KiemTraAnh(InitialImage);
            if (issue != null)
            {
                NewError = issue;
                return;
            }
        }

        if (create)
            NewError = "";
        else
            DetailError = "";
        IsBusy = true;
        try
        {
            var id = await repository.LuuAsync(draft, create, create && NeedsInitialStockItem ? InitialVariant : null, hasImage ? InitialImage : null);
            draft.Id = id;
            if (create)
                IsAddOpen = false;
            else
            {
                IsDetailOpen = false;
                IsEditingProduct = false;
            }
            await LamMoiSauKhiLuuAsync(id, create ? $"Đã thêm sản phẩm SP{id:000}." : $"Đã lưu sản phẩm SP{id:000}.");
        }
        catch (DuplicateProductException duplicate)
        {
            HienThongBao(new("Sản phẩm đã tồn tại", duplicate.Message,
                "Mở để xem, thêm biến thể hoặc sử dụng lại. Bản đang nhập sẽ được đóng.", "Xem sản phẩm",
                async () => await HienSanPhamDaCoAsync(duplicate.ProductId)));
        }
        catch (Exception ex)
        {
            var message = PageFeedback.MoTaLoiCoSoDuLieu(ex) ?? (ex is InvalidOperationException ? ex.Message : "Không lưu được. Kiểm tra dữ liệu và kết nối rồi thử lại.");
            if (create)
                NewError = message;
            else
                DetailError = message;
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task HienSanPhamDaCoAsync(int id)
    {
        IsBusy = true;
        try
        {
            XoaBoLoc();
            await LamMoiAsync(id);
            if (SelectedProduct == null) throw new InvalidOperationException();
            IsAddOpen = false;
        }
        catch (Exception)
        {
            HienThongBao(new("Không mở được sản phẩm", $"Hãy tải lại và tìm SP{id:D3}.", "", "Đóng"));
            return;
        }
        finally { IsBusy = false; }
        MoChiTiet(false);
    }

    [RelayCommand]
    void VoHieuHoa()
    {
        if (!CanDisable || IsBusy)
            return;
        var id = SelectedProduct!.Id;
        var originalState = SelectedProduct.OriginalState;
        FeedbackRequested?.Invoke(new(
            "Xác nhận ngừng kinh doanh sản phẩm",
            $"Ngừng kinh doanh SP{id:000} · {SelectedProduct.Name} cho giao dịch mới?",
            "",
            "Ngừng kinh doanh",
            async () =>
        {
            if (IsBusy)
                return;
            IsBusy = true;
            try
            {
                await repository.NgungKinhDoanhAsync(id, originalState);
                await LamMoiSauKhiLuuAsync(id, $"Đã ngừng kinh doanh sản phẩm SP{id:000}.");
            }
            catch (Exception ex)
            {
                FeedbackRequested?.Invoke(new(
                    "Không lưu được trạng thái",
                    ex is InvalidOperationException ? ex.Message : "Vui lòng kiểm tra kết nối và thử lại.",
                    "",
                    "Đóng"));
            }
            finally
            {
                IsBusy = false;
            }
        }));
    }

    [RelayCommand]
    async Task KichHoatAsync()
    {
        if (!CanEnable || IsBusy)
            return;
        var id = SelectedProduct!.Id;
        IsBusy = true;
        try
        {
            await repository.KinhDoanhLaiAsync(id, SelectedProduct!.OriginalState);
            await LamMoiSauKhiLuuAsync(id, $"Đã kinh doanh lại sản phẩm SP{id:000}.");
        }
        catch (Exception ex)
        {
            HienThongBao(new(
                "Không thể sử dụng lại sản phẩm",
                ex is InvalidOperationException ? ex.Message : "Kiểm tra kết nối và thử lại.",
                "",
                "Đóng"));
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    void XoaSanPham()
    {
        if (!HasSelection || IsBusy)
            return;
        var id = SelectedProduct!.Id;
        var originalState = SelectedProduct.OriginalState;
        HienThongBao(new(
            "Xác nhận xóa sản phẩm",
            $"Xóa sản phẩm SP{id:000} · {SelectedProduct.Name}? Hành động không thể hoàn tác.",
            $"Sẽ xóa {SelectedProduct.Variants.Count} biến thể, {SelectedProduct.Images.Count} ảnh và gỡ sản phẩm khỏi các khuyến mãi.",
            "Xóa sản phẩm",
            async () => await ThucHienThayDoiAsync(
                () => repository.XoaSanPhamAsync(id, originalState),
                $"Đã xóa sản phẩm SP{id:000}.",
                message => HienThongBao(new($"Không thể xóa sản phẩm SP{id:000}", message, "", "Đóng")))));
    }

    // Thao tác biến thể.

    partial void OnEditDraftChanged(ProductItem? oldValue, ProductItem? newValue) => DangKyKiemTra(oldValue, newValue);

    partial void OnNewDraftChanged(ProductItem? oldValue, ProductItem newValue)
    {
        DangKyKiemTra(oldValue, newValue);
        OnPropertyChanged(nameof(NeedsInitialStockItem));
    }
}
