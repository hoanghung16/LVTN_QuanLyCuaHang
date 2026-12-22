using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LVTN_HoangHung.Data.Repositories;
using LVTN_HoangHung.Items;
using LVTN_HoangHung.Validation;
using System.Collections.ObjectModel;

namespace LVTN_HoangHung.ViewModels;

public partial class SaleManagementViewModel : ObservableObject
{
    private readonly ISaleRepository repository;
    private readonly ICustomerRepository customers;
    private List<SaleVariantItem> allVariants = new();
    private List<SaleInvoiceItem> allHistory = new();
    private SaleInvoiceItem persisted = new();
    private string? expected;
    private Func<Task>? confirmAction;
    private bool applying;
    private bool updatingCustomerSearch;
    private readonly HashSet<int> selectedPromotionIds = new();
    private bool replacingLines;

    public ObservableCollection<SaleVariantItem> Variants { get; } = new();
    public ObservableCollection<SaleLineItem> Lines { get; } = new();
    public ObservableCollection<string> PendingSerials { get; } = new();
    public ObservableCollection<SaleCustomerOption> Customers { get; } = new();
    public ObservableCollection<SaleCustomerOption> CustomerMatches { get; } = new();
    public ObservableCollection<SalePromotionOption> PromotionChoices { get; } = new();
    public ObservableCollection<SaleInvoiceItem> History { get; } = new();
    public ObservableCollection<string> Brands { get; } = new() { "Tất cả thương hiệu" };
    public ObservableCollection<string> Categories { get; } = new() { "Tất cả danh mục" };
    public string[] Statuses { get; } = { "Tất cả trạng thái", "Nháp", "Đã thanh toán", "Đã hủy" };

    [ObservableProperty] private SaleVariantItem? selectedVariant;
    [ObservableProperty] private SaleCustomerOption? selectedCustomer;
    [ObservableProperty] private SaleCustomerOption? highlightedCustomer;
    [ObservableProperty] private string customerSearchText = "";
    [ObservableProperty] private bool isCustomerSearchOpen;
    [ObservableProperty] private SaleInvoiceItem? selectedHistory;
    [ObservableProperty] private SaleInvoiceItem? viewedInvoice;
    [ObservableProperty] private string searchText = "";
    [ObservableProperty] private string selectedBrand = "Tất cả thương hiệu";
    [ObservableProperty] private string selectedCategory = "Tất cả danh mục";
    [ObservableProperty] private string serialInput = "";
    public IReadOnlyList<SaleWarrantyOption> WarrantyOptions
    {
        get;
    } = new[]
    {
        new SaleWarrantyOption(0, "Không bảo hành"), new(3, "3 tháng"), new(6, "6 tháng"), new(12, "12 tháng"), new(24, "24 tháng")
    };

    [ObservableProperty] private int? selectedWarrantyMonths = 12;
    [ObservableProperty] private string quantityText = "1";
    [ObservableProperty] private string historySearch = "";
    [ObservableProperty] private string historyStatus = "Tất cả trạng thái";
    [ObservableProperty] private DateTime? fromDate;
    [ObservableProperty] private DateTime? toDate;
    [ObservableProperty] private int selectedTab;
    [ObservableProperty] private bool isBusy;
    [ObservableProperty] private bool isDialogOpen;
    [ObservableProperty] private bool isAddOpen;
    [ObservableProperty] private bool isDetailsOpen;
    [ObservableProperty] private CustomerItem addDraft = new();
    [ObservableProperty] private string notice = "Chọn biến thể để bắt đầu bán hàng.";
    [ObservableProperty] private string error = "";
    [ObservableProperty] private string historyFilterError = "";
    [ObservableProperty] private string scanMessage = "Nhập hoặc quét sê-ri, Enter để xác nhận.";
    [ObservableProperty] private string connectionSummary = "Chưa tải dữ liệu";
    [ObservableProperty] private string dialogTitle = "";
    [ObservableProperty] private string dialogMessage = "";
    [ObservableProperty] private string confirmText = "Xác nhận";
    [ObservableProperty] private bool isDestructive;

    public SaleManagementViewModel() : this(new SaleRepository(), new CustomerRepository()) { }
    public SaleManagementViewModel(ISaleRepository repository, ICustomerRepository customers)
    {
        this.repository = repository;
        this.customers = customers;
        PendingSerials.CollectionChanged += (_, _) => NotifyState();
        Lines.CollectionChanged += (_, _) =>
        {
            if (!replacingLines)
                RefreshInvoicePromotionChoices();
            NotifyState();
        };
    }

    public bool IsIdle => !IsBusy;
    public bool IsPageEnabled => !IsBusy && !IsDialogOpen && !IsAddOpen && !IsDetailsOpen;
    public bool IsEditable => persisted.Status == "NHAP";
    public bool CanEdit => IsPageEnabled && IsEditable;
    public bool CanSave => CanEdit && SelectedCustomer != null && Lines.Count > 0 && PendingSerials.Count == 0 && string.IsNullOrWhiteSpace(SerialInput);
    public bool RequiresPromotionSelection => IsEditable && Lines.Any(x => x.NeedsPromotionSelection);
    public bool CanCheckout => CanSave && !RequiresPromotionSelection;
    public bool CanCancel => CanEdit && persisted.Id != 0;
    public bool CanPrint => IsPageEnabled && persisted.Paid;
    public bool CanEditNew => IsAddOpen && !IsBusy && !IsDialogOpen;
    public bool CanSaveNew => CanEditNew;
    public string AddStatus => IsBusy ? "Đang lưu…" : "Chưa lưu";
    public bool HasSelection => SelectedVariant != null;
    public bool NeedsSerial => SelectedVariant?.RequiresSerial == true;
    public bool NeedsQuantity => SelectedVariant is { RequiresSerial: false };
    public string InvoiceTitle => persisted.Code;
    public string InvoiceStatus => persisted.StatusText;
    public string InvoiceSubtitle => persisted.Id == 0 ? "Chưa lưu · Số hóa đơn tự sinh khi lưu" : persisted.DateText;
    public string PendingSummary => $"Đã quét: {PendingSerials.Count} thiết bị";
    public string SubtotalText => SaleInvoiceItem.Money(Lines.Sum(x => x.Quantity * x.Price));
    public string DiscountText => SaleInvoiceItem.Money(Lines.Sum(x => x.Discount));
    public string TotalText => SaleInvoiceItem.Money(Lines.Sum(x => x.Total));
    public string LineSummary => $"{Lines.Count} dòng hàng · {Lines.Sum(x => x.Quantity)} sản phẩm";
    public bool HasAvailablePromotions => PromotionChoices.Count > 0;
    public bool CanClearPromotions => CanEdit && (PromotionChoices.Any(x => x.IsSelected) ||
        Lines.Any(line => line.Discount > 0 || line.Promotions.Count > 0));
    public bool ShowApplyPromotions => RequiresPromotionSelection;
    public string PromotionPreviewText => Lines.Count == 0 ? "Thêm sản phẩm vào hóa đơn để xem khuyến mãi."
        : RequiresPromotionSelection ? "Hóa đơn đã lưu tiền giảm. Hãy tích chọn lại chương trình hoặc xác nhận không áp dụng khuyến mãi."
        : PromotionChoices.Count == 0 ? "Không có chương trình khuyến mãi phù hợp với các sản phẩm trong hóa đơn."
        : PromotionChoices.All(x => !x.IsSelected) ? "Chưa chọn khuyến mãi. Tích chọn chương trình muốn áp dụng."
        : $"Đã chọn {PromotionChoices.Count(x => x.IsSelected)} chương trình · Tổng giảm: " + DiscountText;
    public bool HasConfirmAction => confirmAction != null;
    public bool CanOpenHistory => IsPageEnabled && SelectedHistory != null;
    public string HistorySummary => $"{History.Count} hóa đơn";
    public string SelectedCustomerSummary => SelectedCustomer == null ? "Chọn một khách hàng trong kết quả tìm kiếm."
        : SelectedCustomer.Id == 0 ? "Đang chọn: Khách lẻ" : $"Đã chọn: {SelectedCustomer.Display}";
    public bool HasCustomerMatches => CustomerMatches.Count > 0;
    public string CustomerSearchSummary => HasCustomerMatches
        ? "Chọn khách hàng bên dưới · ↑ ↓ để di chuyển, Enter để chọn"
        : "Không tìm thấy khách hàng.";
    public bool HasChanges => PendingSerials.Count > 0 || !string.IsNullOrWhiteSpace(SerialInput) ||
        (persisted.Id == 0 ? Lines.Count > 0 || SelectedCustomer?.Id > 0 : Snapshot().Fingerprint != expected);

    public SaleInvoiceItem Snapshot() => new()
    {
        Id = persisted.Id,
        Date = persisted.Date,
        Status = persisted.Status,
        Paid = persisted.Paid,
        CustomerId = SelectedCustomer?.Id > 0 ? SelectedCustomer.Id : null,
        CustomerName = SelectedCustomer?.Name ?? "Khách lẻ",
        CustomerPhone = SelectedCustomer?.Phone ?? "",
        Lines = Lines.Select(x => x.Copy()).ToList()
    };

    private void NotifyState()
    {
        foreach (var name in new[] { nameof(IsIdle), nameof(IsPageEnabled), nameof(IsEditable), nameof(CanEdit), nameof(CanSave),
            nameof(RequiresPromotionSelection), nameof(CanCheckout),
            nameof(CanCancel), nameof(CanPrint), nameof(CanEditNew), nameof(CanSaveNew), nameof(AddStatus), nameof(HasSelection),
            nameof(NeedsSerial), nameof(NeedsQuantity), nameof(InvoiceTitle), nameof(InvoiceStatus), nameof(InvoiceSubtitle),
            nameof(PendingSummary), nameof(SubtotalText), nameof(DiscountText), nameof(TotalText), nameof(LineSummary),
            nameof(HasConfirmAction), nameof(CanOpenHistory), nameof(HistorySummary), nameof(HasChanges),
            nameof(SelectedCustomerSummary), nameof(HasCustomerMatches), nameof(CustomerSearchSummary),
            nameof(HasAvailablePromotions), nameof(CanClearPromotions), nameof(ShowApplyPromotions), nameof(PromotionPreviewText) })
            OnPropertyChanged(name);
        ClearPromotionsCommand.NotifyCanExecuteChanged();
    }

    partial void OnIsBusyChanged(bool value)
    {
        if (value)
            IsCustomerSearchOpen = false;
        NotifyState();
    }

    partial void OnIsDialogOpenChanged(bool value)
    {
        if (value)
            IsCustomerSearchOpen = false;
        NotifyState();
    }

    partial void OnIsAddOpenChanged(bool value)
    {
        if (value)
            IsCustomerSearchOpen = false;
        NotifyState();
    }

    partial void OnIsDetailsOpenChanged(bool value)
    {
        if (value)
            IsCustomerSearchOpen = false;
        NotifyState();
    }

    partial void OnSelectedTabChanged(int value) => IsCustomerSearchOpen = false;
    partial void OnSelectedHistoryChanged(SaleInvoiceItem? value) => NotifyState();

    partial void OnSelectedCustomerChanged(SaleCustomerOption? value)
    {
        if (!updatingCustomerSearch)
        {
            updatingCustomerSearch = true;
            CustomerSearchText = value?.Id > 0 ? value.Display : "";
            updatingCustomerSearch = false;
            IsCustomerSearchOpen = false;
        }
        NotifyState();
    }

    partial void OnCustomerSearchTextChanged(string value)
    {
        if (updatingCustomerSearch)
            return;
        // Chữ đang tìm không phải hồ sơ đã chọn; không gắn nhầm khách cũ vào hóa đơn.
        updatingCustomerSearch = true;
        SelectedCustomer = string.IsNullOrWhiteSpace(value) ? Customers.FirstOrDefault(x => x.Id == 0) : null;
        updatingCustomerSearch = false;
        FilterCustomers();
        IsCustomerSearchOpen = CanEdit;
        NotifyState();
    }

    private void FilterCustomers()
    {
        var key = SaleValidation.SearchKey(CustomerSearchText);
        CustomerMatches.Clear();
        foreach (var customer in Customers.Where(x => x.Id > 0 &&
            (SaleValidation.SearchKey(x.Name).Contains(key) || SaleValidation.SearchKey(x.Phone).Contains(key) ||
             SaleValidation.SearchKey($"KH{x.Id:D3}").Contains(key) || SaleValidation.SearchKey(x.Display).Contains(key)))
            .Take(20))
            CustomerMatches.Add(customer);
        HighlightedCustomer = CustomerMatches.FirstOrDefault();
        NotifyState();
    }

    [RelayCommand]
    private void ShowCustomerSearch()
    {
        if (!CanEdit)
            return;
        FilterCustomers();
        IsCustomerSearchOpen = true;
    }

    [RelayCommand]
    private void SelectCustomer(SaleCustomerOption? customer)
    {
        if (!CanEdit || customer == null || !Customers.Any(x => x.Id == customer.Id))
            return;
        SelectedCustomer = customer;
        IsCustomerSearchOpen = false;
    }

    [RelayCommand]
    private void CloseCustomerSearch() => IsCustomerSearchOpen = false;
    partial void OnSerialInputChanged(string value) => NotifyState();

    partial void OnSelectedVariantChanged(SaleVariantItem? oldValue, SaleVariantItem? newValue)
    {
        if (!applying && PendingSerials.Count > 0 && oldValue?.Id != newValue?.Id)
        {
            applying = true;
            SelectedVariant = oldValue;
            applying = false;
            ReportError("Không thể đổi biến thể", "Hãy thêm hoặc xóa danh sách sê-ri đã quét trước khi chọn biến thể khác.");
            return;
        }
        QuantityText = "1";
        SelectedWarrantyMonths = Lines.FirstOrDefault(x => x.VariantId == newValue?.Id)?.WarrantyMonths ?? 12;
        NotifyState();
    }

    private void RefreshInvoicePromotionChoices()
    {
        foreach (var old in PromotionChoices)
            old.PropertyChanged -= PromotionChoiceChanged;
        PromotionChoices.Clear();
        var variantIds = Lines.Select(x => x.VariantId).ToHashSet();
        var programs = allVariants.Where(x => variantIds.Contains(x.Id)).SelectMany(x => x.AvailablePromotions)
            .GroupBy(x => x.Id).Select(x => x.First()).OrderBy(x => x.SpecialType).ThenBy(x => x.Name);
        foreach (var program in programs)
        {
            var choice = program.Copy(selectedPromotionIds.Contains(program.Id));
            choice.PropertyChanged += PromotionChoiceChanged;
            PromotionChoices.Add(choice);
        }
        NotifyState();
    }

    private void PromotionChoiceChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName != nameof(SalePromotionOption.IsSelected) || sender is not SalePromotionOption choice || !CanEdit)
            return;
        if (choice.IsSelected)
            selectedPromotionIds.Add(choice.Id);
        else
            selectedPromotionIds.Remove(choice.Id);
        RepriceInvoiceLines();
    }

    private List<SaleAppliedPromotion> CurrentPromotions(SaleVariantItem variant) => SalePromotionPricing.Apply(variant.Price,
        variant.AvailablePromotions.Where(x => selectedPromotionIds.Contains(x.Id)));

    private void RepriceInvoiceLines(bool skipPromotions = false)
    {
        if (!CanEdit)
            return;
        var updated = new List<SaleLineItem>();
        foreach (var line in Lines)
        {
            if (skipPromotions)
            {
                var cleared = line.Copy();
                cleared.Discount = 0;
                cleared.Promotions.Clear();
                cleared.SkipPromotions = true;
                updated.Add(cleared);
                continue;
            }
            var variant = allVariants.FirstOrDefault(x => x.Id == line.VariantId);
            if (variant == null)
            {
                ReportError("Không thể áp dụng khuyến mãi", $"{line.Name} không còn kinh doanh. Hãy xóa dòng hàng trước khi áp dụng ưu đãi.");
                return;
            }
            var promotions = CurrentPromotions(variant);
            updated.Add(new SaleLineItem
            {
                VariantId = line.VariantId,
                Name = variant.Name,
                Description = variant.Description,
                Quantity = line.Quantity,
                Price = variant.Price,
                Discount = promotions.Sum(x => x.UnitDiscount) * line.Quantity,
                SkipPromotions = promotions.Count == 0,
                Promotions = promotions,
                RequiresSerial = line.RequiresSerial,
                Serials = line.Serials.ToList(),
                WarrantyMonths = line.WarrantyMonths
            });
        }
        replacingLines = true;
        try
        {
            for (var i = 0; i < updated.Count; i++)
                Lines[i] = updated[i];
        }
        finally
        {
            replacingLines = false;
        }
        RefreshInvoicePromotionChoices();
        Error = "";
        Notice = "Đã cập nhật các chương trình khuyến mãi được tích chọn cho hóa đơn.";
        NotifyState();
    }

    [RelayCommand]
    private void ApplyInvoicePromotions() => RepriceInvoiceLines();

    [RelayCommand(CanExecute = nameof(CanClearPromotions))]
    private void ClearPromotions()
    {
        if (!CanClearPromotions)
            return;
        var previous = selectedPromotionIds.ToArray();
        selectedPromotionIds.Clear();
        RepriceInvoiceLines(skipPromotions: true);
        if (Error.Length > 0)
        {
            foreach (var id in previous)
                selectedPromotionIds.Add(id);
            RefreshInvoicePromotionChoices();
            return;
        }
        Notice = "Đã bỏ toàn bộ khuyến mãi trên hóa đơn.";
    }

    partial void OnSearchTextChanged(string value) => FilterVariants();
    partial void OnSelectedBrandChanged(string value) => FilterVariants();
    partial void OnSelectedCategoryChanged(string value) => FilterVariants();
    partial void OnHistorySearchChanged(string value) => FilterHistory();
    partial void OnHistoryStatusChanged(string value) => FilterHistory();
    partial void OnFromDateChanged(DateTime? value) => FilterHistory();
    partial void OnToDateChanged(DateTime? value) => FilterHistory();

    private void FilterVariants()
    {
        var selectedId = SelectedVariant?.Id;
        var selected = allVariants.FirstOrDefault(x => x.Id == selectedId);
        var key = SaleValidation.SearchKey(SearchText);
        applying = true;
        Variants.Clear();
        foreach (var row in allVariants.Where(x => (SelectedBrand == "Tất cả thương hiệu" || x.Brand == SelectedBrand) &&
            (SelectedCategory == "Tất cả danh mục" || x.Category == SelectedCategory) &&
            SaleValidation.SearchKey(x.Name + x.Description).Contains(key)))
            Variants.Add(row);
        // Không để việc lọc làm mất biến thể đang có danh sách mã chưa thêm.
        if (PendingSerials.Count > 0 && selected != null && !Variants.Contains(selected))
            Variants.Insert(0, selected);
        SelectedVariant = selected != null && Variants.Contains(selected) ? selected : null;
        applying = false;
    }

    private void FilterHistory()
    {
        History.Clear();
        HistoryFilterError = FromDate > ToDate ? "Ngày bắt đầu không được sau ngày kết thúc." : "";
        if (HistoryFilterError.Length > 0)
        {
            NotifyState();
            return;
        }
        var key = SaleValidation.SearchKey(HistorySearch);
        foreach (var row in allHistory.Where(x => (FromDate == null || x.Date.Date >= FromDate.Value.Date) &&
            (ToDate == null || x.Date.Date <= ToDate.Value.Date) && (HistoryStatus == "Tất cả trạng thái" || x.StatusText == HistoryStatus) &&
            SaleValidation.SearchKey(x.Code + x.CustomerName + x.CustomerPhone + string.Join(" ", x.Lines.SelectMany(l => l.Serials))).Contains(key)))
            History.Add(row);
        NotifyState();
    }

    [RelayCommand]
    private async Task ReloadAsync()
    {
        if (!IsPageEnabled)
            return;
        await RunAsync("Không thể tải dữ liệu bán hàng", async () =>
        {
            allVariants = await repository.LoadVariantsAsync();
            var options = await repository.LoadCustomersAsync();
            var customerId = SelectedCustomer?.Id ?? 0;
            Customers.Clear();
            Customers.Add(new(0, "Khách lẻ", ""));
            foreach (var option in options)
                Customers.Add(option);
            SelectedCustomer = Customers.FirstOrDefault(x => x.Id == customerId) ?? Customers[0];
            Brands.Clear();
            Brands.Add("Tất cả thương hiệu");
            foreach (var brand in allVariants.Select(x => x.Brand).Distinct().OrderBy(x => x))
                Brands.Add(brand);
            Categories.Clear();
            Categories.Add("Tất cả danh mục");
            foreach (var category in allVariants.Select(x => x.Category).Distinct().OrderBy(x => x))
                Categories.Add(category);
            SelectedBrand = Brands.Contains(SelectedBrand) ? SelectedBrand : Brands[0];
            SelectedCategory = Categories.Contains(SelectedCategory) ? SelectedCategory : Categories[0];
            FilterVariants();
            RefreshInvoicePromotionChoices();
            allHistory = await repository.LoadHistoryAsync();
            FilterHistory();
            ConnectionSummary = $"Đã tải dữ liệu · {DateTime.Now:HH:mm dd/MM/yyyy}";
        });
    }

    public Task LoadAsync() => ReloadAsync();

    [RelayCommand]
    private async Task ScanAsync()
    {
        if (!CanEdit || SelectedVariant is not { RequiresSerial: true } variant)
            return;
        var tokens = SerialInput.Split(new[] { '\r', '\n', '\t' }, StringSplitOptions.RemoveEmptyEntries)
            .Select(SaleValidation.NormalizeSerial).ToArray();
        const string title = "Không thể nhận sê-ri";
        if (tokens.Length == 0)
        {
            ReportError(title, "Hãy nhập hoặc quét sê-ri.");
            return;
        }
        await RunAsync(title, async () =>
        {
            foreach (var serial in tokens)
            {
                if (SaleValidation.Serial(serial) is { } error)
                    throw new InvalidOperationException(error);
                if (PendingSerials.Contains(serial, StringComparer.OrdinalIgnoreCase) || Lines.Any(x => x.Serials.Contains(serial, StringComparer.OrdinalIgnoreCase)))
                    throw new InvalidOperationException($"Sê-ri {serial} đã có trong danh sách hoặc hóa đơn.");
                if (Lines.Where(x => x.VariantId == variant.Id).Sum(x => x.Quantity) + PendingSerials.Count >= variant.Stock)
                    throw new InvalidOperationException($"Chỉ còn {variant.Stock} sản phẩm; không thể quét thêm.");
                await repository.CheckSerialAsync(serial, variant.Id, persisted.Id);
                PendingSerials.Add(serial);
                ScanMessage = $"Đã nhận {serial}. Có thể quét mã tiếp theo.";
            }
            SerialInput = "";
        });
    }

    [RelayCommand]
    private void RemoveSerial(string? serial)
    {
        if (CanEdit && serial != null)
            PendingSerials.Remove(serial);
    }

    [RelayCommand]
    private void ClearSerials()
    {
        if (CanEdit)
        {
            PendingSerials.Clear();
            SerialInput = "";
        }
    }

    [RelayCommand]
    private void AddLine()
    {
        if (!CanEdit || SelectedVariant is not { } variant)
            return;
        const string title = "Không thể thêm vào hóa đơn";
        if (!string.IsNullOrWhiteSpace(SerialInput))
        {
            ReportError(title, "Nhấn Enter hoặc Kiểm tra để nhận mã đang nhập trước.");
            return;
        }
        int quantity;
        if (variant.RequiresSerial)
            quantity = PendingSerials.Count;
        else if (!int.TryParse(QuantityText, out quantity))
        {
            ReportError(title, "Số lượng phải là số nguyên từ 1 đến 1.000.000.");
            return;
        }
        if (quantity is < 1 or > 1000000)
        {
            ReportError(title, variant.RequiresSerial ? "Hãy quét ít nhất một sê-ri." : "Số lượng phải từ 1 đến 1.000.000.");
            return;
        }
        var existing = Lines.FirstOrDefault(x => x.VariantId == variant.Id);
        if ((long)quantity + (existing?.Quantity ?? 0) > variant.Stock)
        {
            ReportError(title, $"Tổng số lượng vượt tồn kho ({variant.Stock}).");
            return;
        }
        if (SelectedWarrantyMonths is not (0 or 3 or 6 or 12 or 24))
        {
            ReportError(title, "Hãy chọn thời hạn bảo hành.");
            return;
        }
        if (existing != null && existing.WarrantyMonths != SelectedWarrantyMonths)
        {
            ReportError(title, "Sản phẩm đã có trong hóa đơn với thời hạn bảo hành khác. Hãy sửa dòng hàng để đổi thời hạn cho toàn bộ số lượng.");
            return;
        }
        var combined = quantity + (existing?.Quantity ?? 0);
        var promotions = CurrentPromotions(variant);
        var line = new SaleLineItem
        {
            VariantId = variant.Id,
            Name = variant.Name,
            Description = variant.Description,
            RequiresSerial = variant.RequiresSerial,
            SkipPromotions = promotions.Count == 0,
            Quantity = combined,
            Price = variant.Price,
            Discount = promotions.Sum(x => x.UnitDiscount) * combined,
            Promotions = promotions,
            WarrantyMonths = SelectedWarrantyMonths,
            Serials = (existing?.Serials ?? new()).Concat(PendingSerials).ToList()
        };
        if (existing == null)
            Lines.Add(line);
        else
            Lines[Lines.IndexOf(existing)] = line;
        PendingSerials.Clear();
        QuantityText = "1";
        Notice = $"Đã thêm {quantity} {variant.Name} vào hóa đơn.";
    }

    [RelayCommand]
    private void RemoveLine(SaleLineItem? line)
    {
        if (CanEdit && line != null)
            Lines.Remove(line);
    }

    [RelayCommand]
    private void EditLine(SaleLineItem? line)
    {
        if (!CanEdit || line == null)
            return;
        if (PendingSerials.Count > 0 || !string.IsNullOrWhiteSpace(SerialInput))
        {
            ReportError("Không thể sửa dòng hàng", "Hãy thêm hoặc xóa danh sách sê-ri đang nhập trước khi sửa dòng hàng.");
            return;
        }
        var variant = allVariants.FirstOrDefault(x => x.Id == line.VariantId);
        if (variant == null)
        {
            ReportError("Không thể sửa dòng hàng", "Biến thể đã ngừng kinh doanh. Hãy xóa dòng hàng này.");
            return;
        }
        SelectedVariant = variant;
        QuantityText = line.Quantity.ToString();
        SelectedWarrantyMonths = line.WarrantyMonths;
        foreach (var serial in line.Serials)
            PendingSerials.Add(serial);
        Lines.Remove(line);
        Notice = "Đang sửa dòng hàng. Điều chỉnh số lượng hoặc danh sách sê-ri rồi bấm Thêm vào hóa đơn.";
    }

    [RelayCommand]
    private void RetailCustomer()
    {
        if (!CanEdit)
            return;
        SelectedCustomer = Customers.FirstOrDefault(x => x.Id == 0);
        updatingCustomerSearch = true;
        CustomerSearchText = "";
        updatingCustomerSearch = false;
        IsCustomerSearchOpen = false;
    }

    private void Apply(SaleInvoiceItem invoice)
    {
        persisted = invoice;
        expected = invoice.Id == 0 ? null : invoice.Fingerprint;
        replacingLines = true;
        try
        {
            Lines.Clear();
            foreach (var line in invoice.Lines)
                Lines.Add(line.Copy());
        }
        finally
        {
            replacingLines = false;
        }
        selectedPromotionIds.Clear();
        foreach (var program in invoice.Lines.SelectMany(x => x.Promotions))
            selectedPromotionIds.Add(program.Id);
        RefreshInvoicePromotionChoices();
        SelectedCustomer = Customers.FirstOrDefault(x => x.Id == (invoice.CustomerId ?? 0));
        IsCustomerSearchOpen = false;
        PendingSerials.Clear();
        SerialInput = "";
        NotifyState();
    }

    [RelayCommand]
    private void NewInvoice()
    {
        if (!IsPageEnabled)
            return;
        Task Reset()
        {
            Apply(new());
            SelectedTab = 0;
            Error = "";
            Notice = "Đã tạo hóa đơn mới.";
            return Task.CompletedTask;
        }
        if (HasChanges && IsEditable)
            Ask("Tạo hóa đơn mới", "Bỏ các thay đổi chưa lưu và tạo hóa đơn mới?", "Bỏ thay đổi", Reset, true);
        else
            _ = Reset();
    }

    private async Task<bool> SaveDraftCoreAsync()
    {
        var saved = await repository.SaveAsync(Snapshot(), expected, "NHAP");
        Apply(saved);
        UpsertHistory(saved);
        Notice = RequiresPromotionSelection
            ? "Đã lưu nháp và giữ nguyên tiền giảm cũ. Hãy chọn lại ưu đãi ở khung hóa đơn trước khi thanh toán."
            : "Đã lưu nháp và cập nhật giá, các khuyến mãi đã chọn. Tồn kho chưa bị trừ.";
        return true;
    }

    private void UpsertHistory(SaleInvoiceItem invoice)
    {
        allHistory.RemoveAll(x => x.Id == invoice.Id);
        allHistory.Insert(0, invoice);
        FilterHistory();
    }

    [RelayCommand]
    private async Task SaveDraftAsync()
    {
        if (!CanSave)
            return;
        await RunAsync("Không thể lưu hóa đơn nháp", async () => await SaveDraftCoreAsync(), writesInvoice: true);
    }

    [RelayCommand]
    private async Task CheckoutAsync()
    {
        if (!CanSave)
            return;
        if (RequiresPromotionSelection)
        {
            ReportError("Chưa thể thanh toán", "Hãy tích chọn lại khuyến mãi hoặc xác nhận không áp dụng khuyến mãi ở khung hóa đơn trước khi thanh toán.");
            return;
        }
        await RunAsync("Không thể lưu nháp để thanh toán", async () =>
        {
            // Lưu trước để mọi lần xác nhận đều dựa trên một mã hóa đơn bền vững.
            await SaveDraftCoreAsync();
            Ask(
                "Xác nhận thanh toán",
                $"{InvoiceTitle}\nKhách hàng: {SelectedCustomer?.Display ?? "Khách lẻ"}\n{LineSummary}\nTiền hàng: {SubtotalText}\nGiảm giá: {DiscountText}\nKhách cần trả: {TotalText}\n\nXác nhận đã nhận đủ tiền và hoàn tất bán hàng?",
                "Xác nhận thanh toán",
                async () =>
            {
                await RunAsync("Không thể hoàn tất thanh toán", async () =>
                {
                    var result = await repository.SaveAsync(Snapshot(), expected, "DA_XAC_NHAN");
                    Apply(result);
                    UpsertHistory(result);
                    Notice = "Đã thanh toán thành công. Có thể in hóa đơn hoặc tạo hóa đơn mới.";
                    // Làm mới số tồn hiển thị; lỗi đọc không đảo ngược kết quả bán đã ghi.
                    try
                    {
                        allVariants = await repository.LoadVariantsAsync();
                        FilterVariants();
                    }
                    catch (Exception ex)
                    {
                        System.Diagnostics.Debug.WriteLine(ex);
                        ReportError("Không thể tải lại tồn kho", "Hóa đơn đã thanh toán thành công. Hãy bấm Tải lại để cập nhật số lượng tồn kho.");
                    }
                }, writesInvoice: true);
            });
        }, writesInvoice: true);
    }

    [RelayCommand]
    private void CancelInvoice()
    {
        if (!CanCancel)
            return;
        Ask(
            "Xác nhận hủy hóa đơn nháp",
            $"Hủy {InvoiceTitle}? Hóa đơn sẽ không thể tiếp tục chỉnh sửa. Tồn kho không thay đổi. Các thay đổi chưa lưu sẽ được bỏ.",
            "Hủy hóa đơn",
            async () =>
        {
            await RunAsync("Không thể hủy hóa đơn", async () =>
            {
                var result = await repository.SaveAsync(persisted, expected, "DA_HUY");
                Apply(result);
                UpsertHistory(result);
                Notice = "Đã hủy hóa đơn nháp.";
            }, writesInvoice: true);
        }, true);
    }

    [RelayCommand]
    private async Task OpenHistoryAsync()
    {
        if (!CanOpenHistory || SelectedHistory is not { } selected)
            return;
        async Task Open() => await RunAsync("Không thể mở hóa đơn", async () =>
        {
            var invoice = await repository.LoadAsync(selected.Id);
            Apply(invoice);
            SelectedTab = 0;
            Notice = RequiresPromotionSelection
                ? "Đã mở nháp và giữ nguyên tiền giảm. Hãy tích chọn lại khuyến mãi ở khung hóa đơn."
                : invoice.Status == "NHAP" ? "Đã mở hóa đơn nháp. Lưu nháp để cập nhật giá và khuyến mãi."
                : "Hóa đơn chỉ đọc. Chỉ lưu số tiền giảm, không lưu tên chương trình.";
        });
        if (HasChanges && IsEditable)
            Ask("Mở hóa đơn", "Bỏ các thay đổi chưa lưu để mở hóa đơn đã chọn?", "Bỏ thay đổi", Open, true);
        else
            await Open();
    }

    public async Task OpenDashboardHistoryAsync(int? invoiceId)
    {
        SelectedTab = 1;
        HistorySearch = "";
        HistoryStatus = Statuses[0];
        FromDate = null;
        ToDate = null;
        if (invoiceId == null)
            return;
        SelectedHistory = History.FirstOrDefault(x => x.Id == invoiceId);
        if (SelectedHistory == null)
        {
            ReportError("Không tìm thấy hóa đơn", "Hãy tải lại lịch sử hóa đơn rồi thử lại.");
            return;
        }
        await ViewDetailsCommand.ExecuteAsync(null);
    }

    [RelayCommand]
    private async Task ViewDetailsAsync()
    {
        if (!CanOpenHistory || SelectedHistory == null)
            return;
        await RunAsync("Không thể xem chi tiết hóa đơn", async () => { ViewedInvoice = await repository.LoadAsync(SelectedHistory.Id); IsDetailsOpen = true; });
    }

    [RelayCommand]
    private void CloseDetails()
    {
        if (!IsBusy)
            IsDetailsOpen = false;
    }

    [RelayCommand]
    private void AddCustomer()
    {
        if (!CanEdit)
            return;
        AddDraft = new();
        AddDraft.Validate();
        IsAddOpen = true;
    }

    [RelayCommand]
    private void CancelAdd()
    {
        if (CanEditNew)
            IsAddOpen = false;
    }

    [RelayCommand]
    private async Task SaveNewAsync()
    {
        if (!CanEditNew)
            return;
        AddDraft.Validate();
        const string title = "Không thể thêm khách hàng";
        if (CustomerValidation.Validate(AddDraft) is { } error)
        {
            ReportError(title, error);
            return;
        }
        await RunAsync(title, async () =>
        {
            var phone = new string(AddDraft.Phone.Where(char.IsDigit).ToArray());
            var existingOptions = await repository.LoadCustomersAsync();
            var existing = phone.Length == 0 ? null : existingOptions.FirstOrDefault(x => new string(x.Phone.Where(char.IsDigit).ToArray()) == phone);
            if (existing != null)
            {
                if (!Customers.Any(x => x.Id == existing.Id))
                    Customers.Add(existing);
                SelectedCustomer = Customers.First(x => x.Id == existing.Id);
                IsAddOpen = false;
                Notice = "Số điện thoại đã có. Đã chọn khách hàng tương ứng.";
                return;
            }
            var id = await customers.SaveAsync(AddDraft.Copy());
            var option = new SaleCustomerOption(id, AddDraft.Name.Trim(), AddDraft.Phone.Trim());
            Customers.Add(option);
            SelectedCustomer = option;
            IsAddOpen = false;
            Notice = "Đã thêm và chọn khách hàng mới.";
        });
    }

    private void Ask(string title, string message, string confirm, Func<Task> action, bool destructive = false)
    {
        DialogTitle = title;
        DialogMessage = message;
        ConfirmText = confirm;
        confirmAction = action;
        IsDestructive = destructive;
        IsDialogOpen = true;
    }

    internal void ReportError(string title, string message)
    {
        Error = message;
        DialogTitle = title;
        DialogMessage = message;
        ConfirmText = "Đóng";
        confirmAction = null;
        IsDestructive = false;
        IsDialogOpen = true;
    }

    [RelayCommand]
    private void CloseDialog()
    {
        if (IsBusy)
            return;
        confirmAction = null;
        IsDialogOpen = false;
    }

    [RelayCommand]
    private async Task ConfirmAsync()
    {
        if (IsBusy || !IsDialogOpen)
            return;
        var action = confirmAction;
        CloseDialog();
        if (action != null)
            await action();
    }

    private async Task RunAsync(string errorTitle, Func<Task> action, bool writesInvoice = false)
    {
        if (IsBusy)
            return;
        IsBusy = true;
        Error = "";
        try
        {
            await action();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine(ex);
            var message = ex is InvalidOperationException ? ex.Message
                : writesInvoice ? "Hãy kiểm tra kết nối và tra cứu lịch sử hóa đơn trước khi thử lại."
                : "Hãy kiểm tra kết nối cơ sở dữ liệu rồi thử lại.";
            ReportError(errorTitle, message);
        }
        finally
        {
            IsBusy = false;
            NotifyState();
        }
    }
}
