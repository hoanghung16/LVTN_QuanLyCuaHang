using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LVTN_HoangHung.Data.Repositories;
using LVTN_HoangHung.Items;
using LVTN_HoangHung.Validation;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Text;

namespace LVTN_HoangHung.ViewModels;

public partial class PromotionManagementViewModel : ObservableObject
{
    private readonly IPromotionRepository repository;
    private List<PromotionItem> all = new();
    private List<PromotionProduct> products = new();
    private int page = 1, filteredCount;
    private const int PageSize = 5;
    private Func<Task>? confirmAction;
    private bool syncingProducts;
    public ObservableCollection<PromotionItem> Promotions { get; } = new();
    public ObservableCollection<PromotionProduct> AvailableProducts { get; } = new();
    [ObservableProperty] private PromotionItem? selectedPromotion;
    [ObservableProperty] private PromotionItem? draft;
    [ObservableProperty] private PromotionProduct? selectedProduct;
    [ObservableProperty] private bool isEditing;
    [ObservableProperty] private bool isDetailOpen;
    [ObservableProperty] private bool isAddOpen;
    [ObservableProperty] private bool isPeriodOpen;
    [ObservableProperty] private bool isDialogOpen;
    [ObservableProperty] private bool isBusy;
    [ObservableProperty] private string searchText = "";
    [ObservableProperty] private string productSearch = "";
    [ObservableProperty] private string productSelectionMessage = "";
    [ObservableProperty] private string statusFilter = "Tất cả trạng thái";
    [ObservableProperty] private string error = "";
    [ObservableProperty] private string notice = "Thông tin chương trình khuyến mãi.";
    [ObservableProperty] private string connectionSummary = "Chưa tải dữ liệu CSDL";
    [ObservableProperty] private string lastUpdated = "";
    [ObservableProperty] private string dialogTitle = "";
    [ObservableProperty] private string dialogMessage = "";
    [ObservableProperty] private string dialogDetail = "";
    [ObservableProperty] private string confirmText = "Đóng";
    [ObservableProperty] private bool isDestructive;
    public string[] StatusOptions { get; } = ["Tất cả trạng thái", "Đang áp dụng", "Sắp diễn ra", "Đã kết thúc"];

    public PromotionManagementViewModel() : this(new PromotionRepository()) { }
    public PromotionManagementViewModel(IPromotionRepository repository) => this.repository = repository;
    public bool IsIdle => !IsBusy;
    public bool IsPageEnabled => !IsBusy && !IsAddOpen && !IsPeriodOpen && !IsDialogOpen;
    public bool CanSave => IsEditing && IsPageEnabled;
    public bool CanBrowse => IsPageEnabled && !IsEditing;
    public bool HasDetails => SelectedPromotion != null && !IsAddOpen;
    public bool CanEdit => CanBrowse && SelectedPromotion != null;
    public bool IsFormReadOnly => !IsEditing || IsBusy;
    public bool CanChangeProductScope => IsEditing && !IsBusy && !IsPeriodOpen && !IsDialogOpen;
    public bool CanChangeProducts => CanChangeProductScope && Draft?.ApplyToAllProducts != true;
    public bool CanAddProduct => CanChangeProducts && SelectedProduct != null;
    public string ProductSelectionSummary => Draft == null ? "" : Draft.ApplyToAllProducts
        ? $"Áp dụng cho tất cả sản phẩm đang kinh doanh ({Draft.Products.Count} sản phẩm hiện tại), bao gồm sản phẩm thêm mới sau này."
        : $"Đã chọn {Draft.Products.Count} sản phẩm · Còn {AvailableProducts.Count} sản phẩm phù hợp để thêm.";
    public bool HasConfirmAction => confirmAction != null;
    public bool CanPrevious => CanBrowse && page > 1;
    public bool CanNext => CanBrowse && page * PageSize < filteredCount;
    public string Summary => $"{all.Count} chương trình · {all.Count(x => x.Status == "Đang áp dụng")} đang áp dụng";
    public string SelectionSummary => SelectedPromotion == null ? "Chưa chọn chương trình" : $"Đã chọn: {SelectedPromotion.Code}";
    public string PageText => page.ToString();
    public string PaginationSummary => filteredCount == 0
        ? "Không có chương trình phù hợp"
        : $"Hiển thị {(page - 1) * PageSize + 1}–{Math.Min(page * PageSize, filteredCount)} trên {filteredCount} bản ghi";

    partial void OnSelectedPromotionChanged(PromotionItem? value)
    {
        Draft = value?.Copy();
        Error = "";
        NotifyState();
    }

    partial void OnDraftChanged(PromotionItem? oldValue, PromotionItem? newValue)
    {
        if (oldValue != null)
        {
            oldValue.PropertyChanged -= DraftChanged;
            oldValue.Products.CollectionChanged -= ProductsChanged;
        }
        if (newValue != null)
        {
            newValue.PropertyChanged += DraftChanged;
            newValue.Products.CollectionChanged += ProductsChanged;
        }
        ProductSelectionMessage = "";
        SyncAllProducts();
        FilterProducts();
        NotifyState();
    }

    private void DraftChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName != nameof(PromotionItem.ApplyToAllProducts))
            return;
        SyncAllProducts();
        FilterProducts();
        ProductSelectionMessage = Draft?.ApplyToAllProducts == true ? "Đã chọn phạm vi tất cả sản phẩm."
            : "Có thể thêm hoặc bỏ từng sản phẩm trong danh sách riêng.";
        NotifyState();
    }

    private void ProductsChanged(object? sender, System.Collections.Specialized.NotifyCollectionChangedEventArgs e)
    {
        if (!syncingProducts)
            FilterProducts();
        NotifyState();
    }

    private void SyncAllProducts()
    {
        if (Draft?.ApplyToAllProducts != true)
            return;
        syncingProducts = true;
        try
        {
            Draft.Products.Clear();
            foreach (var product in products.Where(x => x.Active))
                Draft.Products.Add(product);
        }
        finally
        {
            syncingProducts = false;
        }
    }

    partial void OnSelectedProductChanged(PromotionProduct? value) => NotifyState();
    partial void OnIsEditingChanged(bool value) => NotifyState();
    partial void OnIsAddOpenChanged(bool value) => NotifyState();
    partial void OnIsPeriodOpenChanged(bool value) => NotifyState();
    partial void OnIsDialogOpenChanged(bool value) => NotifyState();
    partial void OnIsBusyChanged(bool value) => NotifyState();

    partial void OnSearchTextChanged(string value)
    {
        page = 1;
        Filter();
    }

    partial void OnStatusFilterChanged(string value)
    {
        page = 1;
        Filter();
    }

    partial void OnProductSearchChanged(string value) => FilterProducts();

    private void NotifyState()
    {
        foreach (var name in new[]
        {
            nameof(IsIdle), nameof(IsPageEnabled), nameof(CanSave), nameof(CanBrowse), nameof(HasDetails), nameof(CanEdit),
            nameof(IsFormReadOnly), nameof(CanChangeProducts), nameof(CanChangeProductScope),
            nameof(CanAddProduct), nameof(ProductSelectionSummary), nameof(HasConfirmAction),
            nameof(CanPrevious), nameof(CanNext), nameof(Summary), nameof(SelectionSummary), nameof(PageText),
            nameof(PaginationSummary)
        })
            OnPropertyChanged(name);
    }

    private static string Key(string value) => new(value.Normalize(NormalizationForm.FormD)
        .Where(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
        .Select(c => char.ToLowerInvariant(c == 'đ' ? 'd' : c))
        .ToArray());

    private void Filter(int? id = null)
    {
        var key = Key(SearchText.Trim());
        var rows = all.Where(x => (key.Length == 0 || Key(x.Name + " " + x.Code + " " + x.SpecialType).Contains(key)) && (StatusFilter == StatusOptions[0] || x.Status == StatusFilter)).ToList();
        filteredCount = rows.Count;
        if (id.HasValue)
        {
            var index = rows.FindIndex(x => x.Id == id);
            if (index >= 0)
                page = index / PageSize + 1;
        }
        page = Math.Clamp(page, 1, Math.Max(1, (filteredCount + PageSize - 1) / PageSize));
        var selectedId = id ?? SelectedPromotion?.Id;
        Promotions.Clear();
        foreach (var row in rows.Skip((page - 1) * PageSize).Take(PageSize))
            Promotions.Add(row);
        SelectedPromotion = Promotions.FirstOrDefault(x => x.Id == selectedId);
        NotifyState();
    }

    private void FilterProducts()
    {
        var key = Key(ProductSearch.Trim());
        var rows = products.Where(x => x.Active && !(Draft?.Products.Any(p => p.Id == x.Id) ?? false) && Key(x.Display).Contains(key)).ToList();
        var selectedId = SelectedProduct?.Id;
        if (!AvailableProducts.SequenceEqual(rows))
        {
            AvailableProducts.Clear();
            foreach (var product in rows)
                AvailableProducts.Add(product);
        }
        SelectedProduct = AvailableProducts.FirstOrDefault(x => x.Id == selectedId);
        NotifyState();
    }

    public async Task LoadAsync()
    {
        if (!CanBrowse)
            return;
        IsBusy = true;
        try
        {
            await ReloadDataAsync();
        }
        catch (Exception ex)
        {
            Report(ex);
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task ReloadDataAsync(int? id = null)
    {
        var loaded = await repository.LoadAsync();
        var catalog = await repository.LoadProductsAsync();
        all = loaded;
        products = catalog;
        Filter(id);
        FilterProducts();
        ConnectionSummary = "Đã kết nối cơ sở dữ liệu";
        LastUpdated = $"Dữ liệu cập nhật {DateTime.Now:HH:mm · dd/MM/yyyy}";
    }

    [RelayCommand]
    private Task Reload() => LoadAsync();

    [RelayCommand]
    private void Previous()
    {
        if (CanPrevious)
        {
            page--;
            Filter();
        }
    }

    [RelayCommand]
    private void Next()
    {
        if (CanNext)
        {
            page++;
            Filter();
        }
    }

    [RelayCommand]
    private void Add()
    {
        if (!CanBrowse)
            return;
        SelectedPromotion = null;
        Draft = new PromotionItem();
        Draft.Validate();
        IsEditing = true;
        IsAddOpen = true;
        Error = "";
        ProductSearch = "";
        FilterProducts();
    }

    public IRelayCommand CloseDetailsCommand => CancelCommand;

    [RelayCommand]
    private void ViewDetails()
    {
        if (CanEdit)
            IsDetailOpen = true;
    }

    [RelayCommand]
    private void Edit()
    {
        if (!CanEdit)
            return;
        Draft = SelectedPromotion!.Copy();
        IsDetailOpen = true;
        IsEditing = true;
        Error = "";
        ProductSearch = "";
        FilterProducts();
    }

    [RelayCommand]
    private void Cancel()
    {
        if (IsBusy)
            return;
        IsDetailOpen = false;
        IsEditing = false;
        IsAddOpen = false;
        IsPeriodOpen = false;
        Draft = SelectedPromotion?.Copy();
        Error = "";
    }

    [RelayCommand]
    private void AddProduct(PromotionProduct? product)
    {
        if (!CanChangeProducts || Draft == null)
            return;
        var candidate = product ?? SelectedProduct;
        if (candidate == null)
        {
            ProductSelectionMessage = "Hãy chọn sản phẩm trong danh sách trước khi thêm.";
            return;
        }
        var existing = products.FirstOrDefault(x => x.Id == candidate.Id && x.Active);
        if (existing == null)
        {
            ProductSelectionMessage = "Sản phẩm đã ngừng kinh doanh hoặc không còn tồn tại. Hãy tải lại.";
            return;
        }
        if (Draft.Products.Any(x => x.Id == existing.Id))
        {
            ProductSelectionMessage = "Sản phẩm đã có trong chương trình.";
            FilterProducts();
            return;
        }
        // Chụp lựa chọn trước khi cập nhật collection: lọc lại sẽ xóa SelectedItem của ComboBox.
        Draft.Products.Add(existing);
        ProductSelectionMessage = $"Đã thêm {existing.Display}.";
    }

    [RelayCommand]
    private void RemoveProduct(PromotionProduct? product)
    {
        if (!CanChangeProducts || product == null || Draft == null)
            return;
        Draft.Products.Remove(product);
        ProductSelectionMessage = $"Đã bỏ {product.Display} khỏi danh sách áp dụng.";
    }

    [RelayCommand]
    private void AdjustPeriod()
    {
        if (!CanEdit)
            return;
        Draft = SelectedPromotion!.Copy();
        IsPeriodOpen = true;
        IsEditing = true;
        Error = "";
    }

    [RelayCommand]
    private async Task SaveAsync()
    {
        if (!IsEditing || IsBusy || IsDialogOpen || Draft == null)
            return;
        Draft.Validate();
        Error = PromotionValidation.Validate(Draft) ?? "";
        if (Error.Length > 0 || Draft.HasErrors)
            return;
        var snapshot = Draft.Copy();
        await PersistAsync(async () => await repository.SaveAsync(snapshot), "Đã lưu chương trình khuyến mãi.");
    }

    private async Task PersistAsync(Func<Task<int?>> write, string message)
    {
        IsBusy = true;
        try
        {
            var id = await write();
            var keepFilters = IsDetailOpen;
            IsDetailOpen = false;
            IsEditing = false;
            IsAddOpen = false;
            IsPeriodOpen = false;
            Error = "";
            if (!keepFilters)
            {
                SearchText = "";
                StatusFilter = StatusOptions[0];
            }
            try
            {
                await ReloadDataAsync(id);
                Notice = message;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine(ex);
                all.Clear();
                Promotions.Clear();
                SelectedPromotion = null;
                Draft = null;
                filteredCount = 0;
                ConnectionSummary = "Đã ghi dữ liệu, chưa tải lại được";
                ShowDialog("Đã ghi dữ liệu", "Thao tác đã lưu thành công. Bấm Tải lại để cập nhật danh sách, không cần lưu lần nữa.");
            }
        }
        catch (Exception ex)
        {
            Report(ex);
        }
        finally
        {
            IsBusy = false;
            NotifyState();
        }
    }

    [RelayCommand]
    private void Delete()
    {
        if (!CanEdit)
            return;
        var item = SelectedPromotion!.Copy();
        if (item.Products.Count > 0)
        {
            var productCodes = string.Join(", ", item.Products.Select(x => x.Code));
            ShowDialog(
                "Không thể xóa chương trình",
                $"{item.Code} còn {item.Products.Count} sản phẩm áp dụng: {productCodes}. " +
                "Hãy bỏ sản phẩm và lưu trước khi xóa, hoặc điều chỉnh thời hạn để thay đổi hiệu lực.",
                item.Code + " · " + item.Name);
            return;
        }
        ShowDialog(
            "Xóa chương trình",
            $"Xóa {item.Code} · {item.Name}? Chỉ xóa khi không còn sản phẩm liên kết. Không xóa kèm dữ liệu liên quan. Hành động này không thể hoàn tác.",
            "Chỉ áp dụng cho chương trình đủ điều kiện xóa",
            "Xóa",
            async () => await PersistAsync(async () => { await repository.DeleteAsync(item); return null; }, "Đã xóa chương trình."));
    }

    [RelayCommand]
    private void CloseDialog()
    {
        if (!IsBusy)
        {
            IsDialogOpen = false;
            confirmAction = null;
        }
    }

    [RelayCommand]
    private async Task ConfirmAsync()
    {
        if (IsBusy)
            return;
        var action = confirmAction;
        confirmAction = null;
        IsDialogOpen = false;
        if (action != null)
            await action();
    }

    private void ShowDialog(string title, string message, string detail = "", string confirm = "Đóng", Func<Task>? action = null)
    {
        DialogTitle = title;
        DialogMessage = message;
        DialogDetail = detail;
        ConfirmText = confirm;
        confirmAction = action;
        IsDestructive = action != null;
        IsDialogOpen = true;
    }

    private void Report(Exception ex)
    {
        System.Diagnostics.Debug.WriteLine(ex);
        Error = ex is InvalidOperationException ? ex.Message : "Không thể truy cập CSDL. Kiểm tra SQL Server và kết nối rồi thử lại.";
        ConnectionSummary = "Thao tác CSDL chưa thành công";
        ShowDialog("Không thể hoàn tất", Error);
    }
}
