using LVTN_HoangHung.Items;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LVTN_HoangHung.Models;
using LVTN_HoangHung.Validation;
using LVTN_HoangHung.Data.Repositories;
using LVTN_HoangHung.Data;

namespace LVTN_HoangHung.ViewModels;
// Điều phối danh sách sản phẩm, ba tab chi tiết và các dialog.
public partial class ProductManagementViewModel : ObservableObject
{

    // Dữ liệu nguồn và trạng thái màn hình.
    readonly ProductRepository repository;
    List<ProductItem> products = new();
    List<THUONG_HIEU> brands = new();
    List<DANH_MUC> categories = new();
    [ObservableProperty]
    List<ProductItem> visibleProducts = new();
    ProductItem? selectedProduct;
    [ObservableProperty]
    ProductItem? editDraft;
    [ObservableProperty]
    ProductItem newDraft = new()
    {
        Status = "DANG_KINH_DOANH"
    };

    [ObservableProperty]
    string searchText = "";
    [ObservableProperty]
    List<ProductFilterOption> brandFilterOptions = new();
    [ObservableProperty]
    List<ProductFilterOption> categoryFilterOptions = new();
    bool updatingFilters;
    public IReadOnlyList<ProductFilterOption> StatusFilterOptions
    {
        get;
    } = new[]
    {
        new ProductFilterOption { Name = "Đang kinh doanh", Value = "DANG_KINH_DOANH" },
        new ProductFilterOption { Name = "Ngừng kinh doanh", Value = "NGUNG_KINH_DOANH" }
    };

    [ObservableProperty]
    string feedback = "";
    [ObservableProperty]
    string detailError = "";
    [ObservableProperty]
    string newError = "";
    [ObservableProperty]
    string summary = "";
    [ObservableProperty]
    bool isBusy;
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
    [ObservableProperty]
    bool isImageEditorOpen;
    List<THUONG_HIEU> editBrands = new();
    List<DANH_MUC> editCategories = new();
    [ObservableProperty]
    List<RAM> rams = new();
    [ObservableProperty]
    List<DUNG_LUONG> capacities = new();
    [ObservableProperty]
    List<MAU_SAC> colors = new();
    [ObservableProperty]
    ProductVariantItem? selectedVariant;
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(VariantCodeDisplay))]
    ProductVariantItem variantDraft = new()
    {
        Status = "DANG_KINH_DOANH"
    };

    [ObservableProperty]
    string variantError = "";
    [ObservableProperty]
    bool isVariantOpen;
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
    bool hasInitialVariant;
    [ObservableProperty]
    ProductVariantItem initialVariant = new()
    {
        Status = "DANG_KINH_DOANH"
    };

    [ObservableProperty]
    ProductImageItem initialImage = new()
    {
        PathRequired = false
    };

    [ObservableProperty]
    SpecificationManagementViewModel? activeSpecification;
    [ObservableProperty]
    bool isSpecificationOpen;
    [ObservableProperty]
    int specificationTabIndex;

    // Sự kiện dành cho View.
    public event Action<ProductFeedbackRequest>? FeedbackRequested;
    public event Action? EditRequested;
    public event Action<bool>? ChooseImageRequested;

    // Thuộc tính binding và điều kiện bật nút.
    public ProductItem? SelectedProduct
    {
        get => selectedProduct;
        set
        {
            // Update the bound tables before assigning their selected rows.
            if (!SetProperty(ref selectedProduct, value))
                return;
            UpdateProductDetails(value);
        }
    }

    public bool IsNewAccessory => ProductConfiguration.IsAccessory(categories.FirstOrDefault(x => x.ma_danh_muc == NewDraft.CategoryId)?.ten_danh_muc);
    public bool IsSelectedAccessory => ProductConfiguration.IsAccessory(SelectedProduct?.CategoryName);
    public bool HasNoInitialConfiguration => InitialVariant.IsSimple;
    public bool NeedsInitialStockItem => HasInitialVariant || HasNoInitialConfiguration;
    public bool CanChooseInitialVariant => !HasNoInitialConfiguration;
    public string StockTabTitle => SelectedProduct?.Variants.Any(v => v.IsSimple) == true ? "Giá bán và tồn kho" : "Biến thể";
    public bool CanAddVariant => HasSelection && SelectedProduct?.Variants.Any(v => v.IsSimple) != true;

    public bool IsIdle => !IsBusy;
    public bool CanSaveProduct => IsIdle && EditDraft != null && !EditDraft.HasErrors;
    public bool CanSaveNewProduct => IsIdle && !NewDraft.HasErrors && (!NeedsInitialStockItem || !InitialVariant.HasErrors) && !InitialImage.HasErrors;
    public bool CanSaveVariant => IsIdle && HasSelection && !VariantDraft.HasErrors && VariantConfigurationError == "";
    public bool CanUpdateImage => CanSaveImage && HasImageSelection;
    public bool CanSaveImage => IsIdle && HasSelection && !string.IsNullOrWhiteSpace(ImageDraft.Path) && !ImageDraft.HasErrors;
    public string VariantConfigurationError => SelectedProduct?.Variants.Any(v => v.Id != VariantDraft.Id && v.RamId == VariantDraft.RamId && v.CapacityId == VariantDraft.CapacityId && v.ColorId == VariantDraft.ColorId) == true
        ? "Đã có biến thể cùng RAM, dung lượng và màu sắc."
        : "";
    public bool HasSelection => SelectedProduct != null;
    public bool CanEnable => IsIdle && SelectedProduct?.Status == "NGUNG_KINH_DOANH";
    public bool CanDisable => SelectedProduct?.Status == "DANG_KINH_DOANH";
    public bool HasNoImages => SelectedProduct?.Images.Count == 0;
    public string VariantEditorTitle => VariantDraft.IsSimple
        ? "Giá bán và trạng thái kinh doanh"
        : $"Chỉnh sửa biến thể · BT{SelectedVariant?.Id:000}";
    public bool HasNoVariants => SelectedProduct?.Variants.Count == 0;
    public string DetailTitle => $"{(IsEditingProduct ? "Sửa sản phẩm" : "Thông tin sản phẩm")} · SP{SelectedProduct?.Id:000}";
    public IReadOnlyList<THUONG_HIEU> EditBrands => editBrands;
    public IReadOnlyList<DANH_MUC> EditCategories => editCategories;
    public IEnumerable<THUONG_HIEU> NewBrands => brands.Where(x => x.trang_thai == "DANG_SU_DUNG");
    public IEnumerable<DANH_MUC> NewCategories => categories.Where(x => x.trang_thai == "DANG_SU_DUNG");
    public string VariantPrice
    {
        get => VariantDraft.PriceInput;
        set => VariantDraft.PriceInput = value;
    }

    public string InitialPrice
    {
        get => InitialVariant.PriceInput;
        set => InitialVariant.PriceInput = value;
    }

    public SpecificationManagementViewModel RamManager
    {
        get;
    }
    public SpecificationManagementViewModel CapacityManager
    {
        get;
    }
    public SpecificationManagementViewModel ColorManager
    {
        get;
    }
    public bool HasVariantSelection => SelectedVariant != null;
    public bool CanEnableVariant => IsIdle && SelectedVariant?.Status == "NGUNG_KINH_DOANH";
    public bool CanDisableVariant => SelectedVariant?.Status == "DANG_KINH_DOANH";
    public bool HasImageSelection => SelectedImage != null;
    public bool IsNewImage => IsImageEditorOpen && !HasImageSelection;
    public bool CanSetCover => SelectedImage != null && !SelectedImage.IsCover;
    public string VariantTitle => VariantDraft.IsSimple ? "Thông tin hàng hóa" : VariantDraft.Id == 0 ? "Thêm biến thể" : $"Sửa biến thể · BT{VariantDraft.Id:000}";
    public string VariantCodeDisplay => VariantDraft.Id == 0 ? "Mặc định (Ví dụ BT001)" : $"BT{VariantDraft.Id:000}";
    public string VariantParent => $"SP{SelectedProduct?.Id:000} · {SelectedProduct?.Name}";

    // Khởi tạo.
    public ProductManagementViewModel() : this(new ProductRepository())
    {
    }

    public ProductManagementViewModel(ProductRepository repository)
    {
        this.repository = repository;
        RamManager = new("RAM", repository, ReloadSpecificationsAsync, Report);
        CapacityManager = new("Dung lượng", repository, ReloadSpecificationsAsync, Report);
        ColorManager = new("Màu sắc", repository, ReloadSpecificationsAsync, Report);
        foreach (var option in StatusFilterOptions)
            option.PropertyChanged += FilterOptionChanged;
        InitializeValidation();
    }

    // Đồng bộ dòng chọn với bản chỉnh sửa.
    void UpdateProductDetails(ProductItem? value)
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
            nameof(IsSelectedAccessory),
            nameof(CanAddVariant),
            nameof(DetailTitle)
        })
            OnPropertyChanged(name);
        Feedback = value == null ? $"Hiển thị {VisibleProducts.Count} sản phẩm" : $"Đã chọn SP{value.Id:000} · {value.Name}";
    }

    partial void OnSelectedVariantChanged(ProductVariantItem? value)
    {
        VariantDraft = value == null ? new ProductVariantItem
        {
            Status = "DANG_KINH_DOANH"
        }
        : new ProductVariantItem
        {
            IsSimple = value.IsSimple,
            OriginalState = value.OriginalState,
            Id = value.Id,
            ProductId = value.ProductId,
            RamId = value.RamId,
            CapacityId = value.CapacityId,
            ColorId = value.ColorId,
            Price = value.Price,
            Stock = value.Stock,
            Status = value.Status
        };
        VariantPrice = value?.Price.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture) ?? "";
        VariantError = "";
        OnPropertyChanged(nameof(VariantTitle));
        OnPropertyChanged(nameof(HasVariantSelection));
        OnPropertyChanged(nameof(VariantEditorTitle));
        OnPropertyChanged(nameof(CanDisableVariant));
        OnPropertyChanged(nameof(CanEnableVariant));
    }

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
        RefreshValidationState();
    }

    // Tải dữ liệu và lọc danh sách.
    partial void OnSearchTextChanged(string value)
    {
        if (!updatingFilters)
            Filter();
    }

    void FilterOptionChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (!updatingFilters && e.PropertyName == nameof(ProductFilterOption.IsSelected))
            Filter();
    }

    // Giữ lựa chọn theo mã khi tải lại; gỡ sự kiện khỏi các lựa chọn cũ.
    List<ProductFilterOption> CreateFilterOptions(List<ProductFilterOption> previous,
        IEnumerable<(int Id, string Name)> choices)
    {
        var selectedIds = previous.Where(x => x.IsSelected).Select(x => x.Id).ToHashSet();
        foreach (var option in previous)
            option.PropertyChanged -= FilterOptionChanged;
        var result = choices.OrderBy(x => x.Name).Select(x => new ProductFilterOption
        {
            Id = x.Id,
            Name = x.Name,
            IsSelected = selectedIds.Contains(x.Id)
        }).ToList();
        foreach (var option in result)
            option.PropertyChanged += FilterOptionChanged;
        return result;
    }

    [RelayCommand]
    void ClearFilters()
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
        Filter();
    }

    // Trong mỗi nhóm dùng HOẶC; giữa các nhóm dùng VÀ. Nhóm trống nghĩa là tất cả.
    void Filter()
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

    async Task RefreshAsync(int? select = null)
    {
        var lookup = await repository.GetLookupsAsync();
        var rows = await repository.LoadAsync();
        brands = lookup.Brands;
        categories = lookup.Categories;
        products = rows;
        BrandFilterOptions = CreateFilterOptions(BrandFilterOptions, brands.Select(x => (x.ma_thuong_hieu, x.ten_thuong_hieu)));
        CategoryFilterOptions = CreateFilterOptions(CategoryFilterOptions, categories.Select(x => (x.ma_danh_muc, x.ten_danh_muc)));
        await ReloadSpecificationsAsync();
        foreach (var n in new[]
        {
            nameof(NewBrands),
            nameof(NewCategories)
        })
            OnPropertyChanged(n);
        Filter();
        if (select.HasValue)
            SelectedProduct = VisibleProducts.FirstOrDefault(p => p.Id == select);
    }

    [RelayCommand]
    public async Task LoadAsync()
    {
        if (IsBusy)
            return;
        IsBusy = true;
        try
        {
            await RefreshAsync(SelectedProduct?.Id);
            Feedback = $"Hiển thị {VisibleProducts.Count} sản phẩm";
        }
        catch (Exception)
        {
            Feedback = "Không tải được sản phẩm. Kiểm tra kết nối và thử lại.";
        }
        finally
        {
            IsBusy = false;
        }
    }

    // Thao tác sản phẩm và xuất danh sách.

    [RelayCommand]
    void ViewProduct() => OpenDetail(false);

    [RelayCommand]
    void Edit() => OpenDetail(true);

    void OpenDetail(bool edit)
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
    void Cancel()
    {
        if (IsBusy || IsVariantOpen || IsSpecificationOpen)
            return;
        IsDetailOpen = false;
        IsEditingProduct = false;
        UpdateProductDetails(SelectedProduct);
    }

    [RelayCommand]
    void Add()
    {
        if (IsBusy)
            return;
        NewDraft = new ProductItem
        {
            Status = "DANG_KINH_DOANH"
        };
        NewError = "";
        HasInitialVariant = false;
        InitialVariant = new ProductVariantItem
        {
            Status = "DANG_KINH_DOANH"
        };
        InitialPrice = "";
        InitialImage = new ProductImageItem
        {
            PathRequired = false
        };
        IsAddOpen = true;
    }

    [RelayCommand]
    void CloseAdd()
    {
        if (!IsBusy)
            IsAddOpen = false;
    }

    [RelayCommand]
    async Task SaveAsync() => await SaveDraftAsync(EditDraft, false);

    [RelayCommand]
    async Task SaveNewAsync() => await SaveDraftAsync(NewDraft, true);

    async Task SaveDraftAsync(ProductItem? draft, bool create)
    {
        if (IsBusy || draft == null)
            return;
        if (create && draft.Id != 0)
        {
            Feedback = $"Sản phẩm SP{draft.Id:000} đã được lưu. Bấm Tải lại để cập nhật danh sách.";
            return;
        }
        var error = ProductValidation.Validate(draft);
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
            var issue = ProductManagementValidation.Variant(InitialVariant, InitialPrice);
            if (issue != null)
            {
                NewError = issue;
                return;
            }
        }

        var hasImage = create && (!string.IsNullOrWhiteSpace(InitialImage.Path) || !string.IsNullOrWhiteSpace(InitialImage.Description) || InitialImage.IsCover);
        if (hasImage)
        {
            var issue = ProductManagementValidation.Image(InitialImage);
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
            var id = await repository.SaveAsync(draft, create, create && NeedsInitialStockItem ? InitialVariant : null, hasImage ? InitialImage : null);
            draft.Id = id;
            if (create)
                IsAddOpen = false;
            else
                IsDetailOpen = false;
            await RefreshAfterCommitAsync(id, $"Đã lưu sản phẩm SP{id:000}.");
        }
        catch (Exception ex)
        {
            var message = ex is InvalidOperationException ? ex.Message : "Không lưu được. Kiểm tra dữ liệu và kết nối rồi thử lại.";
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

    [RelayCommand]
    void Disable()
    {
        if (!CanDisable || IsBusy)
            return;
        var id = SelectedProduct!.Id;
        var originalState = SelectedProduct.OriginalState;
        FeedbackRequested?.Invoke(new(
            "Xác nhận ngừng kinh doanh sản phẩm",
            $"Ngừng kinh doanh SP{id:000} · {SelectedProduct.Name} cho giao dịch mới?",
            "Các biến thể, số tồn và lịch sử được giữ nguyên.",
            "Ngừng kinh doanh",
            async () =>
        {
            if (IsBusy)
                return;
            IsBusy = true;
            try
            {
                await repository.DisableAsync(id, originalState);
                await RefreshAfterCommitAsync(id, "Đã ngừng kinh doanh sản phẩm.");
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
    async Task EnableAsync()
    {
        if (!CanEnable || IsBusy)
            return;
        var id = SelectedProduct!.Id;
        IsBusy = true;
        try
        {
            await repository.EnableAsync(id, SelectedProduct!.OriginalState);
            await RefreshAfterCommitAsync(id, "Đã sử dụng lại sản phẩm.");
        }
        catch (Exception ex)
        {
            Report(new(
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

    public string[] ExportRows()
    {
        static string Q(string s) => "\"" + s.Replace("\"", "\"\"") + "\"";
        return new[]
        {
            "Mã SP,Tên sản phẩm,Thương hiệu,Danh mục,Trạng thái"
        }.Concat(VisibleProducts.Select(p => $"SP{p.Id:000},{Q(p.Name)},{Q(p.BrandName)},{Q(p.CategoryName)},{(p.Status == "DANG_KINH_DOANH" ? "Đang kinh doanh" : "Ngừng kinh doanh")}"))
            .ToArray();
    }

    [RelayCommand]
    void DeleteProduct()
    {
        if (!HasSelection || IsBusy)
            return;
        var id = SelectedProduct!.Id;
        var originalState = SelectedProduct.OriginalState;
        Report(new(
            "Xác nhận xóa sản phẩm",
            $"Xóa sản phẩm SP{id:000} · {SelectedProduct.Name}? Hành động không thể hoàn tác.",
            "Ảnh của sản phẩm sẽ được xóa khỏi thư viện. Chỉ xóa khi không còn biến thể hay dữ liệu liên kết.",
            "Xóa sản phẩm",
            async () => await MutateAsync(() => repository.DeleteProductAsync(id, originalState))));
    }

    // Thao tác biến thể.

    [RelayCommand]
    async Task EnableVariantAsync()
    {
        if (!CanEnableVariant || IsBusy)
            return;
        var id = SelectedVariant!.Id;
        var originalState = SelectedVariant.OriginalState;
        await MutateAsync(() => repository.EnableVariantAsync(id, originalState));
        SelectedVariant = SelectedProduct?.Variants.FirstOrDefault(v => v.Id == id);
    }

    [RelayCommand]
    void AddVariant()
    {
        if (!HasSelection || IsBusy)
            return;
        if (!CanAddVariant)
            return;
        SelectedVariant = null;
        OnSelectedVariantChanged(null);
        VariantDraft.IsSimple = IsSelectedAccessory && HasNoVariants;
        IsVariantOpen = true;
    }

    [RelayCommand]
    void EditVariant()
    {
        if (SelectedVariant == null || IsBusy)
            return;
        OnSelectedVariantChanged(SelectedVariant);
        IsVariantOpen = true;
    }

    [RelayCommand]
    void CloseVariant()
    {
        if (!IsBusy)
            IsVariantOpen = false;
    }

    [RelayCommand]
    async Task SaveVariantAsync()
    {
        if (!HasSelection || IsBusy)
            return;
        VariantError = ProductManagementValidation.Variant(VariantDraft, VariantPrice) ?? "";
        if (VariantError != "")
            return;
        VariantDraft.ProductId = SelectedProduct!.Id;
        await MutateAsync(async () =>
        {
            await repository.SaveVariantAsync(VariantDraft);
            IsVariantOpen = false;
        }, message => VariantError = message);
    }

    [RelayCommand]
    void DisableVariant()
    {
        if (!CanDisableVariant || IsBusy)
            return;
        var id = SelectedVariant!.Id;
        var originalState = SelectedVariant.OriginalState;
        Report(new(
            "Xác nhận ngừng kinh doanh biến thể",
            $"Biến thể BT{id:000} sẽ ngừng kinh doanh.",
            "Tồn kho và lịch sử giao dịch được giữ nguyên.",
            "Ngừng kinh doanh",
            async () => await MutateAsync(() => repository.DisableVariantAsync(id, originalState))));
    }

    [RelayCommand]
    void DeleteVariant()
    {
        if (SelectedVariant == null || IsBusy)
            return;
        var id = SelectedVariant.Id;
        var originalState = SelectedVariant.OriginalState;
        Report(new(
            "Xác nhận xóa biến thể",
            $"Xóa biến thể BT{id:000}? Hành động không thể hoàn tác.",
            "Chỉ xóa khi không còn tồn kho, giao dịch hay thiết bị liên kết.",
            "Xóa biến thể",
            async () => await MutateAsync(() => repository.DeleteVariantAsync(id, originalState))));
    }

    [RelayCommand]
    void CancelVariantEdit()
    {
        SelectedVariant = null;
        OnSelectedVariantChanged(null);
    }

    static ProductVariantItem CopyVariant(ProductVariantItem value) => new()
    {
        IsSimple = value.IsSimple,
        OriginalState = value.OriginalState,
        Id = value.Id,
        ProductId = value.ProductId,
        RamId = value.RamId,
        CapacityId = value.CapacityId,
        ColorId = value.ColorId,
        Price = value.Price,
        PriceInput = value.PriceInput,
        Stock = value.Stock,
        Status = value.Status,
        RamName = value.RamName,
        CapacityName = value.CapacityName,
        ColorName = value.ColorName
    };

    // Thư viện ảnh.

    [RelayCommand]
    void NewImage()
    {
        if (IsBusy || !HasSelection)
            return;
        SelectedImage = null;
        OnSelectedImageChanged(null);
        SelectedDetailTab = 2;
        IsImageEditorOpen = true;
    }

    [RelayCommand]
    void CancelImageEdit()
    {
        SelectedImage = null;
        OnSelectedImageChanged(null);
        IsImageEditorOpen = false;
    }

    [RelayCommand]
    void ChooseImage() => ChooseImageRequested?.Invoke(false);

    [RelayCommand]
    void ChooseInitialImage() => ChooseImageRequested?.Invoke(true);

    public void SetChosenImage(string path, bool initial)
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
    async Task AddImageAsync() => await SaveImageDraftAsync(true);

    [RelayCommand]
    async Task UpdateImageAsync() => await SaveImageDraftAsync(false);

    async Task SaveImageDraftAsync(bool create)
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

        ImageError = ProductManagementValidation.Image(ImageDraft) ?? "";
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
        await MutateAsync(async () =>
        {
            await repository.SaveImageAsync(draft);
            SelectedImage = null;
            ImageDraft = new ProductImageItem { PathRequired = false };
            IsImageEditorOpen = false;
        }, message => ImageError = message);
    }

    [RelayCommand]
    async Task SetCoverAsync()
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
        await MutateAsync(async () =>
        {
            await repository.SaveImageAsync(image);
        });
    }

    [RelayCommand]
    void DeleteImage()
    {
        if (SelectedImage == null || IsBusy)
            return;
        var id = SelectedImage.Id;
        var originalState = SelectedImage.OriginalState;
        Report(new(
            "Xác nhận xóa ảnh",
            "Xóa ảnh này khỏi thư viện sản phẩm?",
            "Tệp ảnh trên máy được giữ nguyên.",
            "Xóa ảnh",
            async () => await MutateAsync(() => repository.DeleteImageAsync(id, originalState))));
    }

    // Form quản lý thuộc tính.
    async Task ReloadSpecificationsAsync()
    {
        var spec = await repository.GetSpecificationsAsync();
        // A lookup refresh can clear ComboBox selections on the current draft.
        // Keep independent copies and republish them after the options change.
        var currentVariant = CopyVariant(VariantDraft);
        var currentInitial = CopyVariant(InitialVariant);
        Rams = spec.Rams;
        Capacities = spec.Capacities;
        Colors = spec.Colors;
        VariantDraft = currentVariant;
        InitialVariant = currentInitial;
        RamManager.Items = Rams.Select(x => new SpecificationItem(x.ma_ram, x.dung_luong_ram, CatalogConcurrency.Capture(x))).ToList();
        CapacityManager.Items = Capacities.Select(x => new SpecificationItem(x.ma_dung_luong, x.ten_dung_luong, CatalogConcurrency.Capture(x))).ToList();
        ColorManager.Items = Colors.Select(x => new SpecificationItem(x.ma_mau, x.ten_mau, CatalogConcurrency.Capture(x))).ToList();
    }

    partial void OnSpecificationTabIndexChanged(int value) => SelectSpecificationManager(value);

    void SelectSpecificationManager(int index)
    {
        ActiveSpecification = index == 0 ? RamManager : index == 1 ? CapacityManager : ColorManager;
        ActiveSpecification.SelectedItem = null;
        ActiveSpecification.Value = "";
        ActiveSpecification.Error = "";
    }

    [RelayCommand]
    void FocusSpecification(string kind)
    {
        if (IsBusy)
            return;
        SpecificationTabIndex = kind == "RAM" ? 0 : kind == "Dung lượng" ? 1 : 2;
        SelectSpecificationManager(SpecificationTabIndex);
        IsSpecificationOpen = true;
    }

    [RelayCommand]
    void CloseSpecification()
    {
        if (ActiveSpecification?.IsBusy == true)
            return;
        IsSpecificationOpen = false;
    }

    // Validation và lưu dữ liệu dùng chung.
    partial void OnIsBusyChanged(bool value)
    {
        OnPropertyChanged(nameof(IsIdle));
        RefreshValidationState();
    }

    partial void OnIsImageEditorOpenChanged(bool value) => OnPropertyChanged(nameof(IsNewImage));
    void Report(ProductFeedbackRequest r) => FeedbackRequested?.Invoke(r);

    private async Task<bool> RefreshAfterCommitAsync(int? id, string success)
    {
        try
        {
            await RefreshAsync(id);
            Feedback = success;
            return true;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine(ex);
            Feedback = success + " Dữ liệu đã được ghi, nhưng chưa tải lại được danh sách. Bấm Tải lại để cập nhật.";
            Report(new("Đã lưu CSDL", Feedback, "", "Đóng"));
            return false;
        }
    }

    async Task MutateAsync(Func<Task> action, Action<string>? error = null)
    {
        if (IsBusy)
            return;
        var id = SelectedProduct?.Id;
        var draft = EditDraft;
        IsBusy = true;
        try
        {
            await action();
            var refreshed = await RefreshAfterCommitAsync(id, "Đã cập nhật dữ liệu.");
            if (refreshed && SelectedProduct?.Id == id)
                EditDraft = draft;
        }
        catch (Exception ex)
        {
            var message = ex is InvalidOperationException ? ex.Message : "Không lưu được dữ liệu. Kiểm tra dữ liệu và kết nối rồi thử lại.";
            if (error != null)
                error(message);
            else
                Report(new("Không thể thực hiện", message, "", "Đóng", null, true));
        }
        finally
        {
            IsBusy = false;
        }
    }

    void RefreshValidationState()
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

    void DraftErrorsChanged(object? sender, System.ComponentModel.DataErrorsChangedEventArgs e) => RefreshValidationState();

    void DraftPropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (ReferenceEquals(sender, NewDraft) && e.PropertyName == nameof(ProductItem.CategoryId))
        {
            InitialVariant.IsSimple = IsNewAccessory;
            OnPropertyChanged(nameof(IsNewAccessory));
        }
        if (ReferenceEquals(sender, InitialVariant) && e.PropertyName == nameof(ProductVariantItem.IsSimple))
        {
            if (InitialVariant.IsSimple)
                HasInitialVariant = false;
            OnPropertyChanged(nameof(HasNoInitialConfiguration));
            OnPropertyChanged(nameof(NeedsInitialStockItem));
            OnPropertyChanged(nameof(CanChooseInitialVariant));
        }
        if (ReferenceEquals(sender, VariantDraft) && e.PropertyName == nameof(ProductVariantItem.IsSimple))
        {
            OnPropertyChanged(nameof(VariantEditorTitle));
            OnPropertyChanged(nameof(VariantTitle));
        }
        RefreshValidationState();
    }

    void WireValidation(ObservableValidator? oldValue, ObservableValidator? newValue)
    {
        if (oldValue != null)
        {
            oldValue.ErrorsChanged -= DraftErrorsChanged;
            oldValue.PropertyChanged -= DraftPropertyChanged;
        }

        if (newValue != null)
        {
            switch (newValue)
            {
                case ProductItem p:
                    p.Validate();
                    break;
                case ProductVariantItem v:
                    v.Validate();
                    break;
                case ProductImageItem i:
                    i.Validate();
                    break;
            }

            newValue.ErrorsChanged += DraftErrorsChanged;
            newValue.PropertyChanged += DraftPropertyChanged;
        }

        RefreshValidationState();
    }

    void InitializeValidation()
    {
        WireValidation(null, NewDraft);
        WireValidation(null, VariantDraft);
        WireValidation(null, InitialVariant);
        WireValidation(null, ImageDraft);
        WireValidation(null, InitialImage);
    }

    partial void OnEditDraftChanged(ProductItem? oldValue, ProductItem? newValue) => WireValidation(oldValue, newValue);

    partial void OnNewDraftChanged(ProductItem? oldValue, ProductItem newValue)
    {
        WireValidation(oldValue, newValue);
        OnPropertyChanged(nameof(IsNewAccessory));
    }

    partial void OnVariantDraftChanged(ProductVariantItem? oldValue, ProductVariantItem newValue) => WireValidation(oldValue, newValue);

    partial void OnInitialVariantChanged(ProductVariantItem? oldValue, ProductVariantItem newValue)
    {
        WireValidation(oldValue, newValue);
        OnPropertyChanged(nameof(HasNoInitialConfiguration));
        OnPropertyChanged(nameof(NeedsInitialStockItem));
        OnPropertyChanged(nameof(CanChooseInitialVariant));
    }

    partial void OnImageDraftChanged(ProductImageItem? oldValue, ProductImageItem newValue) => WireValidation(oldValue, newValue);
    partial void OnInitialImageChanged(ProductImageItem? oldValue, ProductImageItem newValue) => WireValidation(oldValue, newValue);

    partial void OnHasInitialVariantChanged(bool value)
    {
        OnPropertyChanged(nameof(NeedsInitialStockItem));
        RefreshValidationState();
    }
}
