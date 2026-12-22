using CommunityToolkit.Mvvm.ComponentModel;
using System.ComponentModel.DataAnnotations;
using CommunityToolkit.Mvvm.Input;
using LVTN_HoangHung.Data.Repositories;
using LVTN_HoangHung.Items;
using LVTN_HoangHung.Validation;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.Windows.Data;

namespace LVTN_HoangHung.ViewModels;

public partial class PurchaseManagementViewModel : FormModel
{
    private readonly PurchaseRepository repository = new();
    private readonly SupplierRepository supplierRepository = new();
    private PurchaseReceiptItem saved = new() { Date = DateTime.Today };
    private string cleanFingerprint = "";
    private sealed record LineInput(string Quantity, string Price);
    private readonly Dictionary<int, LineInput> pendingLineInputs = new();
    private bool loadingLineInput;
    [ObservableProperty] private bool isEditorOpen;
    [ObservableProperty] private PurchaseReceiptItem? viewedReceipt;
    private PurchaseReceiptItem? paymentReceipt;
    private bool targetPaid;
    public ObservableCollection<PurchaseLineItem> Lines { get; } = new();
    public ObservableCollection<SupplierItem> Suppliers { get; } = new();
    public ObservableCollection<PurchaseVariantItem> Variants { get; } = new();
    public ObservableCollection<PurchaseReceiptItem> History { get; } = new();
    public ICollectionView LinesView
    {
        get;
    }
    public ICollectionView VariantsView
    {
        get;
    }
    public ICollectionView HistoryView
    {
        get;
    }
    public ICollectionView SupplierChoices
    {
        get;
    }
    [ObservableProperty]
    [NotifyDataErrorInfo]
    [CustomValidation(typeof(PurchaseFieldValidation), nameof(PurchaseFieldValidation.Field))] private SupplierItem? selectedSupplier;
    [ObservableProperty]
    [NotifyDataErrorInfo]
    [CustomValidation(typeof(PurchaseFieldValidation), nameof(PurchaseFieldValidation.Field))] private DateTime? receiptDate = DateTime.Today;
    [ObservableProperty] private bool paid;
    [ObservableProperty]
    [NotifyDataErrorInfo]
    [CustomValidation(typeof(PurchaseFieldValidation), nameof(PurchaseFieldValidation.Field))] private string notes = "";
    [ObservableProperty] private string lineSearch = "";
    [ObservableProperty] private string variantSearch = "";
    [ObservableProperty] private string historySearch = "";
    [ObservableProperty] private string historyStatus = "Tất cả trạng thái";
    [ObservableProperty] private string historyPaymentFilter = "Tất cả thanh toán";
    [ObservableProperty]
    [NotifyDataErrorInfo]
    [CustomValidation(typeof(PurchaseFieldValidation), nameof(PurchaseFieldValidation.Field))] private DateTime? fromDate;
    [ObservableProperty]
    [NotifyDataErrorInfo]
    [CustomValidation(typeof(PurchaseFieldValidation), nameof(PurchaseFieldValidation.Field))] private DateTime? toDate;
    [ObservableProperty] private PurchaseLineItem? selectedLine;
    [ObservableProperty] private PurchaseVariantItem? selectedVariant;
    [ObservableProperty]
    [NotifyDataErrorInfo]
    [CustomValidation(typeof(PurchaseFieldValidation), nameof(PurchaseFieldValidation.Field))] private string quantityInput = "1";
    [ObservableProperty]
    [NotifyDataErrorInfo]
    [CustomValidation(typeof(PurchaseFieldValidation), nameof(PurchaseFieldValidation.Field))] private string priceInput = "0";
    [ObservableProperty] private bool isBusy;
    [ObservableProperty] private string feedback = "";
    [ObservableProperty] private string connectionText = "Chưa tải dữ liệu";
    [ObservableProperty] private string updatedText = "";
    [ObservableProperty] private string dialog = "";
    [ObservableProperty]
    [NotifyDataErrorInfo]
    [MaxLength(500, ErrorMessage = "Lý do tối đa 500 ký tự.")]
    private string cancelReason = "";
    [ObservableProperty] private string dialogError = "";
    [ObservableProperty] private SupplierItem supplierDraft = new();
    [ObservableProperty] private SupplierItem? managedSupplier;
    public string[] StatusFilters { get; } = { "Tất cả trạng thái", "Nháp", "Đã xác nhận", "Đã hủy" };
    public string[] PaymentFilters { get; } = { "Tất cả thanh toán", "Đã thanh toán", "Chưa thanh toán" };
    public string[] SupplierStatuses { get; } = { SupplierItem.Active, SupplierItem.Inactive };
    public bool IsIdle => !IsBusy;
    public bool CanBrowse => IsIdle && !HasDialog;
    public bool IsHistoryVisible => !IsEditorOpen;
    public string PageTitle => IsEditorOpen ? (saved.Id == 0 ? "Thêm phiếu nhập" : "Chi tiết phiếu nhập") : "Lịch sử nhập hàng";
    public string PageDescription => IsEditorOpen
        ? "Ghi nhận nhà cung cấp, số lượng và đơn giá nhập hàng hóa."
        : "Tra cứu phiếu nhập đã lưu hoặc thêm một phiếu nhập mới.";
    public bool CanEdit => IsEditorOpen && saved.Status == "NHAP" && !IsBusy;
    public bool CanSaveSupplier => IsIdle && !SupplierDraft.HasErrors;
    public bool CanSaveReceipt => CanEdit && SelectedSupplier != null && ReceiptDate.HasValue && ReceiptDate.Value.Date <= DateTime.Today
        && !GetErrors(nameof(Notes)).Any() && !GetErrors(nameof(QuantityInput)).Any() && !GetErrors(nameof(PriceInput)).Any()
        && PendingLineError() == null;
    public bool CanConfirmReceipt => CanSaveReceipt && Lines.Count > 0;
    public bool CanCancel => CanEdit && saved.Id != 0;
    public bool CanUpdateLine => CanEdit && SelectedLine is not null;
    public bool CanChangePayment => IsEditorOpen && IsIdle && PurchaseValidation.CanChangePayment(saved);
    public bool CanEditInitialPayment => CanEdit && saved.Id == 0;
    public string PaymentStatusText => saved.Paid ? "Đã thanh toán" : "Chưa thanh toán";
    public string PaymentActionText => saved.Paid ? "Đánh dấu chưa thanh toán" : "Đánh dấu đã thanh toán";
    public string PaymentMessage => paymentReceipt == null ? "" : $"Chuyển {paymentReceipt.Code} từ {paymentReceipt.PaidText} sang {(targetPaid ? "Đã thanh toán" : "Chưa thanh toán")}?";
    public string PaymentTargetText => targetPaid ? "Đã thanh toán" : "Chưa thanh toán";
    public int VariantSelectionCount => Variants.Count(x => x.IsActive && x.IsSelected);
    public string VariantSelectionText => $"Đã chọn {VariantSelectionCount} sản phẩm / biến thể";
    public string AddSelectedText => $"Thêm {VariantSelectionCount} sản phẩm vào phiếu";
    public bool CanAddSelected => CanEdit && VariantSelectionCount > 0;
    public string Code => saved.Code;
    public string StatusText => saved.StatusText;
    public long TotalQuantity => Lines.Sum(x => (long)x.Quantity);
    public string QuantityText => $"{TotalQuantity} sản phẩm";
    public string LinesSummary => $"{Lines.Count} mã hàng · {TotalQuantity} sản phẩm";
    public string TotalText => PurchaseLineItem.Money(Lines.Sum(x => x.Total));
    public string StockText => saved.Status is "DA_XAC_NHAN" or "XAC_NHAN" ? "Đã cập nhật (1 lần)" : "Chưa cập nhật";
    public string StockHint => saved.Status == "NHAP" ? "Nháp chưa đổi tồn kho. Xác nhận nhập để cập nhật tồn đúng một lần. Không xác nhận phiếu rỗng hoặc biến thể ngừng kinh doanh."
        : saved.StatusText + ". Phiếu đã khóa chỉnh sửa.";
    public bool HasDialog => Dialog.Length > 0;
    public bool IsPicker => Dialog == "picker";
    public bool IsConfirm => Dialog == "confirm";
    public bool IsCancel => Dialog == "cancel";
    public bool IsSupplier => Dialog == "supplier";
    public bool IsDiscard => Dialog == "discard";
    public bool IsPayment => Dialog == "payment";
    public bool IsPreview => Dialog == "preview";
    public double DialogWidth => IsPreview ? 1000 : IsPicker ? 900 : 640;
    public double DialogBodyMaxHeight => IsPreview ? 600 : 470;
    public string DialogCancelText => IsPreview ? "Đóng" : "Hủy";
    public string DialogTitle => Dialog switch { "picker" => "Chọn sản phẩm / biến thể", "confirm" => "Xác nhận nhập", "cancel" => "Xác nhận hủy phiếu nhập", "supplier" => "Nhà cung cấp", "payment" => "Cập nhật trạng thái thanh toán", "preview" => "Chi tiết phiếu nhập", _ => "Bỏ thay đổi chưa lưu?" };
    public bool HasChanges => IsEditorOpen && (Snapshot().Fingerprint != cleanFingerprint ||
        Lines.Any(line => pendingLineInputs.TryGetValue(line.VariantId, out var input) && input != InputFor(line)));

    public PurchaseManagementViewModel()
    {
        LinesView = CollectionViewSource.GetDefaultView(Lines);
        LinesView.Filter = x => x is PurchaseLineItem l && Match(l.Name + " " + l.Description, LineSearch);
        VariantsView = CollectionViewSource.GetDefaultView(Variants);
        VariantsView.Filter = x => x is PurchaseVariantItem v && v.IsActive && Match(v.SearchText, VariantSearch);
        HistoryView = CollectionViewSource.GetDefaultView(History);
        HistoryView.Filter = x => x is PurchaseReceiptItem r && (!FromDate.HasValue || r.Date >= FromDate.Value.Date)
            && (!ToDate.HasValue || r.Date <= ToDate.Value.Date) && (HistoryStatus == StatusFilters[0] || r.StatusText == HistoryStatus)
            && (HistoryPaymentFilter == PaymentFilters[0] || r.Paid == (HistoryPaymentFilter == PaymentFilters[1]))
            && Match($"{r.Code} {r.SupplierCode} {r.SupplierName}", HistorySearch);
        SupplierChoices = new ListCollectionView(Suppliers);
        SupplierChoices.Filter = x => x is SupplierItem s && (s.Status == SupplierItem.Active || s.Id == saved.SupplierId);
        cleanFingerprint = Snapshot().Fingerprint;
        ErrorsChanged += (_, _) => NotifyTotals();
        Variants.CollectionChanged += (_, e) =>
        {
            if (e.OldItems != null)
                foreach (PurchaseVariantItem item in e.OldItems)
                    item.PropertyChanged -= VariantSelectionChanged;
            if (e.NewItems != null)
                foreach (PurchaseVariantItem item in e.NewItems)
                    item.PropertyChanged += VariantSelectionChanged;
            NotifyVariantSelection();
        };
    }

    private static bool Match(string value, string search) => value.Contains(search.Trim(), StringComparison.CurrentCultureIgnoreCase);
    partial void OnLineSearchChanged(string value) => LinesView.Refresh();
    partial void OnVariantSearchChanged(string value) => VariantsView.Refresh();
    partial void OnHistorySearchChanged(string value) => RefreshHistory();
    partial void OnHistoryStatusChanged(string value) => RefreshHistory();
    partial void OnHistoryPaymentFilterChanged(string value) => RefreshHistory();
    partial void OnFromDateChanged(DateTime? value) => RefreshHistory();
    partial void OnToDateChanged(DateTime? value) => RefreshHistory();

    private void RefreshHistory()
    {
        HistoryView.Refresh();
        ValidateProperty(FromDate, nameof(FromDate));
        ValidateProperty(ToDate, nameof(ToDate));
        if (FromDate > ToDate)
            Feedback = "Ngày bắt đầu phải nhỏ hơn hoặc bằng ngày kết thúc.";
        else if (Feedback == "Ngày bắt đầu phải nhỏ hơn hoặc bằng ngày kết thúc.")
            Feedback = "";
    }

    partial void OnSelectedLineChanged(PurchaseLineItem? value)
    {
        var input = value != null && pendingLineInputs.TryGetValue(value.VariantId, out var pending)
            ? pending : value == null ? new LineInput("1", "0") : InputFor(value);
        loadingLineInput = true;
        try
        {
            QuantityInput = input.Quantity;
            PriceInput = input.Price;
        }
        finally
        {
            loadingLineInput = false;
        }
        if (PendingLineError() is { } error)
            Feedback = error;
        NotifyTotals();
    }

    partial void OnQuantityInputChanged(string value)
    {
        ValidateProperty(PriceInput, nameof(PriceInput));
        RememberLineInput();
    }

    partial void OnPriceInputChanged(string value) => RememberLineInput();

    private static LineInput InputFor(PurchaseLineItem line) => new(
        line.Quantity.ToString(CultureInfo.InvariantCulture), line.Price.ToString("0.##", CultureInfo.GetCultureInfo("vi-VN")));

    private void RememberLineInput()
    {
        if (loadingLineInput || SelectedLine == null)
            return;
        pendingLineInputs[SelectedLine.VariantId] = new LineInput(QuantityInput, PriceInput);
        NotifyTotals();
        OnPropertyChanged(nameof(HasChanges));
    }

    private static string? ParseLineInput(LineInput input, out int quantity, out decimal price)
    {
        quantity = 0;
        price = 0;
        if (PurchaseFieldValidation.QuantityError(input.Quantity) is { } error)
            return error;
        PurchaseFieldValidation.TryQuantity(input.Quantity, out quantity);
        if (!PurchaseFieldValidation.TryPrice(input.Price, out price))
            return "Đơn giá không hợp lệ. Ví dụ: 22.000.000 hoặc 22000000,50.";
        return PurchaseValidation.Line(quantity, price);
    }

    private string? PendingLineError()
    {
        foreach (var line in Lines)
            if (pendingLineInputs.TryGetValue(line.VariantId, out var input) && ParseLineInput(input, out _, out _) is { } error)
                return $"Dòng BT{line.VariantId:D3}: {error}";
        return null;
    }

    partial void OnSupplierDraftChanged(SupplierItem? oldValue, SupplierItem newValue)
    {
        if (oldValue != null)
            oldValue.ErrorsChanged -= SupplierErrorsChanged;
        newValue.ErrorsChanged += SupplierErrorsChanged;
        newValue.NameExists = name => Suppliers.Any(x => x.Id != newValue.Id && x.Name.Trim().Equals(name, StringComparison.OrdinalIgnoreCase));
        newValue.Validate();
        OnPropertyChanged(nameof(CanSaveSupplier));
    }

    private void SupplierErrorsChanged(object? sender, System.ComponentModel.DataErrorsChangedEventArgs e) => OnPropertyChanged(nameof(CanSaveSupplier));
    partial void OnManagedSupplierChanged(SupplierItem? value) => SupplierDraft = value?.Copy() ?? new();

    partial void OnDialogChanged(string value)
    {
        foreach (var name in new[]
        {
            nameof(HasDialog), nameof(CanBrowse), nameof(IsPicker), nameof(IsConfirm), nameof(IsCancel),
            nameof(IsSupplier), nameof(IsDiscard), nameof(IsPayment), nameof(IsPreview), nameof(DialogWidth),
            nameof(DialogBodyMaxHeight), nameof(DialogCancelText), nameof(DialogTitle)
        })
            OnPropertyChanged(name);
        DialogError = "";
    }

    partial void OnIsBusyChanged(bool value) => NotifyTotals();

    partial void OnIsEditorOpenChanged(bool value)
    {
        OnPropertyChanged(nameof(IsHistoryVisible));
        NotifyTotals();
    }

    private void NotifyTotals()
    {
        OnPropertyChanged(nameof(CanChangePayment));
        OnPropertyChanged(nameof(CanEditInitialPayment));
        OnPropertyChanged(nameof(PaymentStatusText));
        OnPropertyChanged(nameof(PaymentActionText));
        OnPropertyChanged(nameof(CanAddSelected));
        foreach (var name in new[]
        {
            nameof(IsIdle), nameof(CanBrowse), nameof(CanEdit), nameof(CanCancel), nameof(CanSaveSupplier),
            nameof(CanSaveReceipt), nameof(CanConfirmReceipt), nameof(CanUpdateLine), nameof(Code),
            nameof(StatusText), nameof(TotalQuantity), nameof(QuantityText), nameof(LinesSummary),
            nameof(TotalText), nameof(StockText), nameof(StockHint), nameof(PageTitle),
            nameof(PageDescription)
        })
            OnPropertyChanged(name);
    }

    private PurchaseReceiptItem Snapshot() => new()
    {
        Id = saved.Id,
        SupplierId = SelectedSupplier?.Id ?? 0,
        SupplierName = SelectedSupplier?.Name ?? "",
        Date = ReceiptDate?.Date ?? DateTime.MinValue,
        Paid = Paid,
        Notes = Notes,
        Status = saved.Status,
        Lines = Lines.ToList()
    };

    private void Apply(PurchaseReceiptItem item)
    {
        pendingLineInputs.Clear();
        saved = item;
        SupplierChoices.Refresh();
        SelectedSupplier = Suppliers.FirstOrDefault(x => x.Id == item.SupplierId);
        ReceiptDate = item.Date;
        Paid = item.Paid;
        Notes = item.Notes;
        SelectedLine = null;
        Lines.Clear();
        foreach (var line in item.Lines)
            Lines.Add(line);
        LineSearch = "";
        cleanFingerprint = Snapshot().Fingerprint;
        NotifyTotals();
    }

    private async Task Guard(Func<Task> work)
    {
        if (IsBusy)
            return;
        IsBusy = true;
        try
        {
            await work();
        }
        catch (Exception ex)
        {
            var message = ex is InvalidOperationException && ex is not DbUpdateException ? ex.Message
                : ex.GetBaseException() is SqlException { Number: 1205 } ? "Có giao dịch đồng thời. Dữ liệu chưa được lưu, hãy thử lại."
                : "Không thể truy cập cơ sở dữ liệu. Kiểm tra kết nối SQL Server và thử lại.";
            Feedback = message;
            DialogError = message;
            if (ex is not InvalidOperationException)
                ConnectionText = "Thao tác CSDL chưa thành công";
        }
        finally
        {
            IsBusy = false;
        }
    }

    public Task LoadAsync() => Guard(async () =>
    {
        await ReloadLookups();
        await ReloadHistory();
        ConnectionText = "Đã kết nối cơ sở dữ liệu";
        UpdatedText = $"Dữ liệu cập nhật {DateTime.Now:HH:mm · dd/MM/yyyy}";
    });

    private async Task ReloadLookups()
    {
        var supplierId = SelectedSupplier?.Id;
        var suppliers = await supplierRepository.LoadAsync();
        var variants = await repository.LoadVariantsAsync();
        Suppliers.Clear();
        foreach (var supplier in suppliers)
            Suppliers.Add(supplier);
        SelectedSupplier = Suppliers.FirstOrDefault(x => x.Id == supplierId);
        Variants.Clear();
        foreach (var variant in variants)
            Variants.Add(variant);
    }

    private async Task ReloadHistory()
    {
        var rows = await repository.LoadHistoryAsync();
        History.Clear();
        foreach (var row in rows)
            History.Add(row);
    }

    [RelayCommand]
    private void NewReceipt()
    {
        if (IsBusy)
            return;
        if (HasChanges)
        {
            pendingOpenId = null;
            pendingHistory = false;
            Dialog = "discard";
            return;
        }
        BeginNewReceipt();
    }

    private int? pendingOpenId;
    private bool pendingHistory;

    private void BeginNewReceipt()
    {
        Apply(new PurchaseReceiptItem { Date = DateTime.Today });
        IsEditorOpen = true;
        base.Validate();
        Feedback = "Đang lập phiếu nhập mới. Phiếu chỉ được ghi nhận khi lưu.";
    }

    [RelayCommand]
    private void ClearReceipt()
    {
        if (!CanEdit || HasDialog)
            return;
        // Bỏ bản nhập ở màn hình; không gửi lệnh xóa/hủy đến Repository.
        pendingOpenId = null;
        pendingHistory = false;
        BeginNewReceipt();
        SelectedVariant = null;
        VariantSearch = "";
        ClearVariantSelection();
        QuantityInput = "1";
        PriceInput = "0";
        Feedback = "Đã xóa dữ liệu đang nhập. Các phiếu đã lưu được giữ nguyên.";
    }

    [RelayCommand]
    private void ShowHistory()
    {
        if (IsBusy || !IsEditorOpen)
            return;
        if (HasChanges)
        {
            pendingOpenId = null;
            pendingHistory = true;
            Dialog = "discard";
            return;
        }
        ReturnToHistory();
    }

    private void ReturnToHistory()
    {
        Apply(new PurchaseReceiptItem { Date = DateTime.Today });
        IsEditorOpen = false;
        Feedback = "";
    }

    [RelayCommand]
    private async Task OpenReceiptAsync(PurchaseReceiptItem? item)
    {
        if (item is null || IsBusy)
            return;
        if (HasChanges)
        {
            pendingOpenId = item.Id;
            pendingHistory = false;
            Dialog = "discard";
            return;
        }
        await OpenById(item.Id);
    }

    private Task OpenById(int id) => Guard(async () =>
    {
        await ReloadLookups();
        Apply(await repository.LoadAsync(id));
        IsEditorOpen = true;
        Feedback = "Đã mở " + Code;
    });

    [RelayCommand]
    private async Task DiscardAsync()
    {
        if (IsBusy || !IsDiscard)
            return;
        var openId = pendingOpenId;
        var showHistory = pendingHistory;
        pendingOpenId = null;
        pendingHistory = false;
        Dialog = "";
        if (showHistory)
            ReturnToHistory();
        else if (openId is { } id)
            await OpenById(id);
        else
            BeginNewReceipt();
    }

    [RelayCommand]
    private void ShowPicker()
    {
        if (CanEdit)
        {
            if (!ApplyAllLineInputs())
                return;
            VariantSearch = "";
            SelectedVariant = null;
            foreach (var variant in Variants)
                variant.IsSelected = false;
            Dialog = "picker";
        }
    }

    [RelayCommand]
    private void CloseDialog()
    {
        if (!IsBusy)
            Dialog = "";
    }

    [RelayCommand]
    private void AddVariant()
    {
        if (!CanEdit || SelectedVariant is not { IsActive: true } variant)
        {
            DialogError = "Chọn một biến thể đang kinh doanh.";
            return;
        }
        var existing = Lines.FirstOrDefault(x => x.VariantId == variant.Id);
        if (existing is null)
        {
            existing = new PurchaseLineItem { VariantId = variant.Id, Name = variant.Name, Description = variant.Description, Quantity = 1, Price = 0 };
            Lines.Add(existing);
        }
        SelectedLine = existing;
        Dialog = "";
        NotifyTotals();
    }

    private void VariantSelectionChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(PurchaseVariantItem.IsSelected))
            NotifyVariantSelection();
    }

    private void NotifyVariantSelection()
    {
        OnPropertyChanged(nameof(VariantSelectionCount));
        OnPropertyChanged(nameof(VariantSelectionText));
        OnPropertyChanged(nameof(AddSelectedText));
        OnPropertyChanged(nameof(CanAddSelected));
    }

    [RelayCommand]
    private void SelectVisibleVariants()
    {
        foreach (PurchaseVariantItem variant in VariantsView)
            variant.IsSelected = true;
    }

    [RelayCommand]
    private void ClearVariantSelection()
    {
        foreach (var variant in Variants)
            variant.IsSelected = false;
    }

    [RelayCommand]
    private void AddSelectedVariants()
    {
        if (!CanAddSelected)
            return;
        var selected = Variants.Where(x => x.IsActive && x.IsSelected).DistinctBy(x => x.Id).ToList();
        foreach (var variant in selected)
        {
            var line = Lines.FirstOrDefault(x => x.VariantId == variant.Id);
            if (line == null)
            {
                line = new PurchaseLineItem { VariantId = variant.Id, Name = variant.Name, Description = variant.Description, Quantity = 1, Price = 0 };
                Lines.Add(line);
            }
            SelectedLine = line;
        }
        ClearVariantSelection();
        Dialog = "";
        Feedback = $"Đã chọn {selected.Count} sản phẩm / biến thể. Các dòng đã có được giữ nguyên số lượng và đơn giá.";
        NotifyTotals();
    }

    [RelayCommand]
    private void ShowPayment()
    {
        if (!CanChangePayment)
            return;
        if (HasChanges)
        {
            Feedback = "Hãy lưu hoặc bỏ các thay đổi đang nhập trước khi cập nhật thanh toán.";
            return;
        }
        paymentReceipt = saved;
        targetPaid = !saved.Paid;
        OnPropertyChanged(nameof(PaymentMessage));
        OnPropertyChanged(nameof(PaymentTargetText));
        Dialog = "payment";
    }

    [RelayCommand]
    private Task ConfirmPaymentAsync() => Guard(async () =>
    {
        if (!IsPayment || paymentReceipt == null)
            return;
        var result = await repository.SetPaymentAsync(paymentReceipt.Id, targetPaid, paymentReceipt.Fingerprint);
        Apply(result);
        var previous = History.FirstOrDefault(x => x.Id == result.Id);
        if (previous != null)
            History.Remove(previous);
        History.Insert(0, result);
        HistoryView.Refresh();
        Dialog = "";
        Feedback = $"Đã cập nhật {result.Code}: {result.PaidText}.";
        UpdatedText = $"Dữ liệu cập nhật {DateTime.Now:HH:mm · dd/MM/yyyy}";
        ConnectionText = "Đã kết nối cơ sở dữ liệu";
    });

    [RelayCommand]
    private Task ViewReceiptDetailsAsync(PurchaseReceiptItem? receipt) => Guard(async () =>
    {
        if (receipt == null)
            return;
        ViewedReceipt = await repository.LoadAsync(receipt.Id);
        Dialog = "preview";
    });

    [RelayCommand]
    private void RemoveLine(PurchaseLineItem? line)
    {
        if (!CanEdit || line is null)
            return;
        if (SelectedLine == line)
            SelectedLine = null;
        pendingLineInputs.Remove(line.VariantId);
        Lines.Remove(line);
        NotifyTotals();
    }

    [RelayCommand]
    private void UpdateLine()
    {
        if (ApplyLineInput())
            Feedback = "Đã cập nhật dòng. Phiếu chưa được lưu.";
    }

    private bool ApplyLineInput()
    {
        if (!CanUpdateLine || SelectedLine is null)
            return false;
        if (ParseLineInput(new LineInput(QuantityInput, PriceInput), out var quantity, out var price) is { } error)
        {
            Feedback = error;
            return false;
        }
        var line = new PurchaseLineItem { VariantId = SelectedLine.VariantId, Name = SelectedLine.Name, Description = SelectedLine.Description, Quantity = quantity, Price = price };
        pendingLineInputs.Remove(line.VariantId);
        Lines[Lines.IndexOf(SelectedLine)] = line;
        SelectedLine = line;
        NotifyTotals();
        return true;
    }

    // Kiểm tra toàn bộ trước khi áp dụng, kể cả dòng đã bị ẩn bởi tìm kiếm.
    private bool ApplyAllLineInputs()
    {
        var replacements = new List<(int Index, PurchaseLineItem Line)>();
        for (var index = 0; index < Lines.Count; index++)
        {
            var line = Lines[index];
            if (!pendingLineInputs.TryGetValue(line.VariantId, out var input))
                continue;
            if (ParseLineInput(input, out var quantity, out var price) is { } error)
            {
                LineSearch = "";
                SelectedLine = line;
                Feedback = $"Dòng BT{line.VariantId:D3}: {error}";
                return false;
            }
            replacements.Add((index, new PurchaseLineItem { VariantId = line.VariantId, Name = line.Name, Description = line.Description, Quantity = quantity, Price = price }));
        }
        var selectedId = SelectedLine?.VariantId;
        pendingLineInputs.Clear();
        foreach (var (index, line) in replacements)
            Lines[index] = line;
        SelectedLine = Lines.FirstOrDefault(x => x.VariantId == selectedId);
        NotifyTotals();
        return true;
    }

    private bool Validate(bool confirm)
    {
        if (!ApplyAllLineInputs())
            return false;
        base.Validate();
        var error = ReceiptDate is null ? "Vui lòng chọn ngày nhập." : PurchaseValidation.Receipt(Snapshot(), confirm);
        if (error is not null)
        {
            Feedback = error;
            return false;
        }
        return true;
    }

    [RelayCommand]
    private async Task SaveDraftAsync()
    {
        if (CanEdit && Validate(false))
            await Persist("NHAP");
    }

    [RelayCommand]
    private void ShowConfirm()
    {
        if (CanEdit && Validate(true))
            Dialog = "confirm";
    }

    [RelayCommand]
    private void ShowCancel()
    {
        if (CanCancel)
        {
            CancelReason = "";
            Dialog = "cancel";
        }
    }

    [RelayCommand]
    private async Task ConfirmAsync()
    {
        if (CanEdit && Validate(true))
            await Persist("DA_XAC_NHAN");
    }

    [RelayCommand]
    private async Task CancelReceiptAsync()
    {
        if (!CanCancel)
            return;
        var notes = saved.Notes + (string.IsNullOrWhiteSpace(CancelReason) ? "" : (saved.Notes.Length > 0 ? Environment.NewLine : "") + "Lý do hủy: " + CancelReason.Trim());
        if (notes.Length > 500)
        {
            DialogError = "Ghi chú hiện tại và lý do hủy vượt 500 ký tự. Hãy rút ngắn lý do.";
            return;
        }
        var cancel = new PurchaseReceiptItem { Id = saved.Id, Notes = notes };
        await Persist("DA_HUY", cancel);
    }

    private Task Persist(string action, PurchaseReceiptItem? cancel = null) => Guard(async () =>
    {
        var result = await repository.SaveAsync(cancel ?? Snapshot(), saved.Id == 0 ? null : saved.Fingerprint, action);
        Apply(result);
        Dialog = "";
        Feedback = action switch
        {
            "NHAP" => "Đã lưu nháp. Tồn kho chưa thay đổi.",
            "DA_XAC_NHAN" => "Đã xác nhận nhập và cập nhật tồn kho đúng một lần.",
            _ => "Đã hủy phiếu. Giữ lịch sử và chi tiết; tồn kho không thay đổi."
        };
        var old = History.FirstOrDefault(x => x.Id == result.Id);
        if (old is not null)
            History.Remove(old);
        History.Insert(0, result);
        HistoryView.Refresh();
        ValidateProperty(FromDate, nameof(FromDate));
        ValidateProperty(ToDate, nameof(ToDate));
        UpdatedText = $"Dữ liệu cập nhật {DateTime.Now:HH:mm · dd/MM/yyyy}";
        ConnectionText = "Đã kết nối cơ sở dữ liệu";
        // Saving is already committed. A failed refresh must never encourage resubmitting it.
        try
        {
            await ReloadLookups();
        }
        catch
        {
            Feedback += " Chưa tải lại được danh sách sản phẩm/nhà cung cấp.";
        }
    });

    [RelayCommand]
    private void ManageSuppliers()
    {
        if (IsBusy)
            return;
        ManagedSupplier = SelectedSupplier;
        SupplierDraft = SelectedSupplier?.Copy() ?? new();
        Dialog = "supplier";
    }

    [RelayCommand]
    private void AddSupplier()
    {
        if (IsBusy)
            return;
        ManagedSupplier = null;
        SupplierDraft = new();
        Dialog = "supplier";
    }

    [RelayCommand]
    private void NewSupplierDraft()
    {
        ManagedSupplier = null;
        SupplierDraft = new();
    }

    [RelayCommand]
    private Task SaveSupplierAsync() => Guard(async () =>
    {
        SupplierDraft.Validate();
        if (SupplierDraft.HasErrors)
            return;
        var id = await supplierRepository.SaveAsync(SupplierDraft);
        Dialog = "";
        SupplierDraft = new();
        Feedback = "Đã lưu nhà cung cấp.";
        try
        {
            await ReloadLookups();
            SelectedSupplier = Suppliers.FirstOrDefault(x => x.Id == id);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine(ex);
            Feedback += " Dữ liệu đã được ghi nhưng chưa tải lại được danh sách. Bấm Tải lại để cập nhật.";
        }
    });

    [RelayCommand]
    private Task RefreshAsync() => LoadAsync();
}
