using LVTN_HoangHung.Items;
using LVTN_HoangHung.Validation;
using LVTN_HoangHung.Data.Repositories;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using CommunityToolkit.Mvvm.Input;
using LVTN_HoangHung.Models;
using System.Windows.Data;

namespace LVTN_HoangHung.ViewModels;

public class BrandManagementViewModel : INotifyPropertyChanged
{
    private const string ActiveStatus = "Đang sử dụng";
    private const string InactiveStatus = "Ngừng sử dụng";
    public ObservableCollection<BrandItem> Brands { get; } = new();
    public ICollectionView BrandsView
    {
        get;
    }
    public BrandItem? EditDraft
    {
        get; private set;
    }

    private BrandItem? _selectedBrand;
    private string _selectedFilter = "Tất cả trạng thái";
    public BrandItem? SelectedBrand
    {
        get => _selectedBrand;
        set
        {
            if (ReferenceEquals(_selectedBrand, value))
                return;
            if (_selectedBrand is not null)
                _selectedBrand.PropertyChanged -= SelectedBrand_PropertyChanged;
            _selectedBrand = value;
            if (_selectedBrand is not null)
                _selectedBrand.PropertyChanged += SelectedBrand_PropertyChanged;
            ResetDraft();
            OnPropertyChanged();
            RaiseSelectionState();
        }
    }

    public bool HasSelection => SelectedBrand is not null;
    public bool CanDisable => SelectedBrand?.Status == ActiveStatus;
    public bool CanEnable => SelectedBrand?.Status == InactiveStatus;
    public bool CanDelete => SelectedBrand is { ProductCount: 0 };
    public string BrandSummary => $"{Brands.Count} thương hiệu · {Brands.Sum(b => b.ProductCount)} sản phẩm liên kết";
    public string ActiveSummary => $"{Brands.Count(b => b.Status == ActiveStatus)} đang sử dụng";
    public string SelectionSummary => SelectedBrand is null ? "Chưa chọn thương hiệu" : $"Đã chọn: {SelectedBrand.Code} · {SelectedBrand.Name}";
    public string PaginationSummary => $"Hiển thị {BrandsView?.Cast<object>().Count() ?? Brands.Count} trên {Brands.Count} bản ghi";
    public string LastUpdatedSummary
    {
        get; private set;
    }
    public string VersionSummary
    {
        get;
    }

    public event PropertyChangedEventHandler? PropertyChanged;
    public event Action<BrandFeedbackRequest>? FeedbackRequested;
    public event Action? AddRequested;

    public bool IsDetailOpen
    {
        get; private set;
    }
    public bool IsEditing
    {
        get; private set;
    }
    public IRelayCommand ViewDetailsCommand
    {
        get;
    }
    public IRelayCommand CloseDetailsCommand => CancelCommand;
    public IRelayCommand AddCommand
    {
        get;
    }
    public IRelayCommand EditCommand
    {
        get;
    }
    public IRelayCommand SaveCommand
    {
        get;
    }
    public IRelayCommand CancelCommand
    {
        get;
    }
    public IRelayCommand DisableCommand
    {
        get;
    }
    public IRelayCommand EnableCommand
    {
        get;
    }
    public IRelayCommand DeleteCommand
    {
        get;
    }
    public string[] StatusFilters
    {
        get;
    } =
    {
        "Tất cả trạng thái",
        ActiveStatus,
        InactiveStatus
    };

    private string _searchText = "";
    public string SearchText
    {
        get => _searchText;
        set
        {
            _searchText = value;
            OnPropertyChanged();
            RefreshView();
        }
    }

    public string SelectedFilter
    {
        get => _selectedFilter;
        set
        {
            _selectedFilter = value;
            OnPropertyChanged();
            RefreshView();
        }
    }

    public BrandManagementViewModel()
    {
        LastUpdatedSummary = $"Dữ liệu cập nhật {DateTime.Now:HH:mm • dd/MM/yyyy}";
        VersionSummary = $"Phiên bản {typeof(BrandManagementViewModel).Assembly.GetName().Version?.ToString(3) ?? "1.0.0"}";
        BrandsView = CollectionViewSource.GetDefaultView(Brands);
        BrandsView.Filter = FilterBrand;
        AddCommand = new RelayCommand(() => AddRequested?.Invoke());
        ViewDetailsCommand = new RelayCommand(() => OpenDetails(false));
        EditCommand = new RelayCommand(() => OpenDetails(true));
        SaveCommand = new AsyncRelayCommand(SaveBrandAsync, () => CanSave);
        CancelCommand = new RelayCommand(CloseDetails);
        DisableCommand = new RelayCommand(DisableBrand);
        EnableCommand = new RelayCommand(EnableBrand);
        DeleteCommand = new RelayCommand(DeleteBrand);
    }

    private readonly BrandRepository _repository = new();
    private bool _isBusy;
    public bool IsBusy
    {
        get => _isBusy;
        private set
        {
            _isBusy = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(IsIdle));
            UpdateValidation();
        }
    }

    public bool IsIdle => !IsBusy;

    private void OpenDetails(bool edit)
    {
        if (!HasSelection || IsBusy)
            return;
        IsEditing = edit;
        IsDetailOpen = true;
        OnPropertyChanged(nameof(IsEditing));
        OnPropertyChanged(nameof(IsDetailOpen));
    }

    private void CloseDetails()
    {
        if (!IsDetailOpen)
            return;
        IsDetailOpen = false;
        IsEditing = false;
        OnPropertyChanged(nameof(IsDetailOpen));
        OnPropertyChanged(nameof(IsEditing));
        ResetDraft();
    }
    public string ConnectionSummary { get; private set; } = "Chưa tải dữ liệu CSDL";

    private static int Id(BrandItem brand) => int.Parse(brand.Code[2..]);

    public async Task LoadAsync()
    {
        if (IsBusy)
            return;
        IsBusy = true;
        try
        {
            await ReloadAsync();
        }
        catch (Exception ex)
        {
            ReportError(ex);
        }
        finally
        {
            IsBusy = false;
        }
    }

    // Đọc lại CSDL và giữ dòng được chọn.
    private async Task ReloadAsync(int? selectedId = null)
    {
        var rows = await _repository.LoadAsync();
        SelectedBrand = null;
        Brands.Clear();
        foreach (var row in rows)
            Brands.Add(row);
        SelectedBrand = selectedId.HasValue ? rows.FirstOrDefault(b => Id(b) == selectedId.Value) : null;
        ConnectionSummary = "Đã kết nối cơ sở dữ liệu";
        LastUpdatedSummary = $"Dữ liệu cập nhật {DateTime.Now:HH:mm • dd/MM/yyyy}";
        OnPropertyChanged(nameof(ConnectionSummary));
        OnPropertyChanged(nameof(LastUpdatedSummary));
        RefreshView();
    }

    private void ReportError(Exception ex)
    {
        ConnectionSummary = "Thao tác CSDL chưa thành công";
        OnPropertyChanged(nameof(ConnectionSummary));
        var message = ex is InvalidOperationException ? ex.Message : ex is DbUpdateException ? "Không thể ghi dữ liệu. Kiểm tra tên trùng hoặc sản phẩm liên kết rồi tải lại." : "Không thể truy cập CSDL. Kiểm tra SQL Server và cấu hình DefaultConnection.";
        System.Diagnostics.Debug.WriteLine(ex);
        ShowFeedback("Không thể hoàn tất", message, "Dữ liệu trên màn hình chỉ được cập nhật sau khi ghi CSDL thành công.", "Đóng", null);
    }

    // Chỉ thông báo thành công sau khi ghi CSDL.
    private async Task PersistAsync(Func<Task> write, int? selectedId, string success)
    {
        if (IsBusy)
            return;
        IsBusy = true;
        try
        {
            await write();
            CloseDetails();
            try
            {
                await ReloadAsync(selectedId);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine(ex);
                ShowFeedback(
                    "Đã lưu CSDL",
                    "Dữ liệu đã được ghi nhưng chưa tải lại được danh sách.",
                    "Mở lại trang để cập nhật dữ liệu.",
                    "Đóng",
                    null);
                return;
            }

            ShowFeedback("Thành công", success, "", "Đóng", null);
        }
        catch (Exception ex)
        {
            ReportError(ex);
        }
        finally
        {
            IsBusy = false;
        }
    }

    // Tìm kiếm, lọc và đồng bộ lựa chọn.
    private bool FilterBrand(object item)
    {
        if (item is not BrandItem brand)
            return false;
        var search = SearchText.Trim();
        var matchesSearch = string.IsNullOrWhiteSpace(search) || brand.Code.Contains(search, StringComparison.OrdinalIgnoreCase) || brand.Name.Contains(search, StringComparison.OrdinalIgnoreCase);
        var matchesStatus = _selectedFilter == "Tất cả trạng thái" || brand.Status == _selectedFilter;
        return matchesSearch && matchesStatus;
    }

    private void RaiseSelectionState()
    {
        OnPropertyChanged(nameof(SelectionSummary));
        OnPropertyChanged(nameof(HasSelection));
        OnPropertyChanged(nameof(CanDisable));
        OnPropertyChanged(nameof(CanEnable));
        OnPropertyChanged(nameof(CanDelete));
    }

    private void RefreshView()
    {
        BrandsView.Refresh();
        OnPropertyChanged(nameof(BrandSummary));
        OnPropertyChanged(nameof(ActiveSummary));
        OnPropertyChanged(nameof(PaginationSummary));
        RaiseSelectionState();
    }

    // Đồng bộ bản chỉnh sửa sau khi trạng thái đã thay đổi.
    private void SelectedBrand_PropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(BrandItem.Status))
        {
            ResetDraft();
            RefreshView();
        }
    }

    public async Task<string?> AddBrandAsync(string name, string description, string status)
    {
        if (IsBusy)
            return "Đang xử lý, vui lòng chờ.";
        name = name.Trim();
        var error = Validate(name, description, status);
        if (error is not null)
            return error;
        IsBusy = true;
        try
        {
            var id = await _repository.SaveAsync(null, name, description.Trim(), status);
            try
            {
                await ReloadAsync(id);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine(ex);
                ShowFeedback(
                    "Đã thêm thương hiệu",
                    "CSDL đã lưu nhưng chưa tải lại được danh sách.",
                    "Mở lại trang để cập nhật dữ liệu.",
                    "Đóng",
                    null);
                return null;
            }

            ShowFeedback("Thêm thương hiệu thành công", $"Đã thêm {name} vào CSDL.", "", "Đóng", null);
            return null;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine(ex);
            return ex is InvalidOperationException ? ex.Message : "Không thể thêm thương hiệu. Kiểm tra kết nối hoặc tên trùng trong CSDL.";
        }
        finally
        {
            IsBusy = false;
        }
    }

    private string? Validate(string name, string description, string status, BrandItem? except = null)
    {
        if (string.IsNullOrWhiteSpace(name) || name.Length > 100)
            return "Tên thương hiệu bắt buộc, tối đa 100 ký tự.";
        if (description.Length > 500)
            return "Mô tả tối đa 500 ký tự.";
        if (status != ActiveStatus && status != InactiveStatus)
            return "Vui lòng chọn trạng thái hợp lệ.";
        if (Brands.Any(b => b != except && string.Equals(b.Name, name, StringComparison.OrdinalIgnoreCase)))
            return "Tên thương hiệu đã tồn tại.";
        return null;
    }

    private async Task SaveBrandAsync()
    {
        if (SelectedBrand is null || EditDraft is null || IsBusy)
            return;
        var brand = SelectedBrand;
        var name = (EditDraft.Name ?? "").Trim();
        var description = (EditDraft.Description ?? "").Trim();
        var status = EditDraft.Status;
        var error = Validate(name, description, status, brand);
        if (error is not null)
        {
            ShowFeedback("Không thể lưu", error, "", "Đóng", null);
            return;
        }

        await PersistAsync(async () =>
        {
            await _repository.SaveAsync(Id(brand), name, description, status, brand.OriginalState);
        }, Id(brand), "Đã lưu thay đổi vào CSDL.");
    }

    public string NameError => EditDraft is null
        ? ""
        : BrandValidation.Name(EditDraft.Name, Brands.Any(b => b != SelectedBrand && string.Equals(b.Name, (EditDraft.Name ?? "").Trim(), StringComparison.OrdinalIgnoreCase)));
    public string DescriptionError => EditDraft is null ? "" : BrandValidation.Description(EditDraft.Description);
    public string StatusError => EditDraft is null ? "" : BrandValidation.Status(EditDraft.Status);
    public bool CanSave => !IsBusy && EditDraft is not null && NameError == "" && DescriptionError == "" && StatusError == "";

    private void UpdateValidation()
    {
        OnPropertyChanged(nameof(NameError));
        OnPropertyChanged(nameof(DescriptionError));
        OnPropertyChanged(nameof(StatusError));
        OnPropertyChanged(nameof(CanSave));
        SaveCommand?.NotifyCanExecuteChanged();
    }

    // Bản chỉnh sửa độc lập với dữ liệu danh sách.
    private void ResetDraft()
    {
        if (EditDraft is not null)
            EditDraft.PropertyChanged -= EditDraft_PropertyChanged;
        EditDraft = SelectedBrand is { } b ? new BrandItem(b.Code, b.Name, b.Description, b.ProductCount, b.StockCount, b.Status) { OriginalState = b.OriginalState } : null;
        if (EditDraft is not null)
            EditDraft.PropertyChanged += EditDraft_PropertyChanged;
        if (EditDraft is not null)
        {
            // Callback giữ mã của bản nhập, không đọc EditDraft sau khi Hủy.
            var draftCode = EditDraft.Code;
            EditDraft.NameExists = name => Brands.Any(x => x.Code != draftCode && string.Equals(x.Name?.Trim(), name, StringComparison.OrdinalIgnoreCase));
            EditDraft.Validate();
        }
        _draftStatus = EditDraft?.Status;
        OnPropertyChanged(nameof(EditDraft));
        UpdateValidation();
    }

    private string? _draftStatus;

    // Kiểm tra tức thời và xác nhận khi đổi trạng thái.
    private void EditDraft_PropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        UpdateValidation();
        if (e.PropertyName != nameof(BrandItem.Status) || sender is not BrandItem draft)
            return;
        var previous = _draftStatus ?? ActiveStatus;
        var next = draft.Status;
        if (previous == next)
            return;
        _draftStatus = next;
        ShowFeedback(
            next == InactiveStatus ? "Xác nhận ngừng sử dụng" : "Xác nhận sử dụng lại",
            $"Chuyển thương hiệu {draft.Name} sang trạng thái {next}?",
            next == InactiveStatus ? "Thương hiệu ngừng sử dụng không áp dụng cho sản phẩm mới. Thay đổi có hiệu lực sau khi lưu; dữ liệu liên kết được giữ nguyên." : "Thương hiệu có thể áp dụng cho sản phẩm mới sau khi lưu.",
            "Xác nhận",
            () =>
        {
        }, cancel: () =>
        {
            draft.PropertyChanged -= EditDraft_PropertyChanged;
            draft.Status = previous;
            _draftStatus = previous;
            draft.PropertyChanged += EditDraft_PropertyChanged;
        });
    }

    // Các thao tác đổi trạng thái và xóa.
    private void DisableBrand()
    {
        if (SelectedBrand is null)
            return;
        var brand = SelectedBrand;
        ShowFeedback(
            "Xác nhận ngừng sử dụng",
            "Thương hiệu sẽ được chuyển sang trạng thái Ngừng sử dụng.",
            "Dữ liệu lịch sử và sản phẩm đã liên kết được giữ nguyên, nhưng không thể chọn cho sản phẩm mới.",
            "Ngừng sử dụng",
            () => _ = PersistAsync(() => _repository.SetStatusAsync(Id(brand), InactiveStatus, brand.OriginalState), Id(brand), "Đã ngừng sử dụng thương hiệu."));
    }

    private void EnableBrand()
    {
        if (SelectedBrand is null)
            return;
        var brand = SelectedBrand;
        _ = PersistAsync(() => _repository.SetStatusAsync(Id(brand), ActiveStatus, brand.OriginalState), Id(brand), "Đã sử dụng lại thương hiệu.");
    }

    private void DeleteBrand()
    {
        if (SelectedBrand is null)
            return;
        if (SelectedBrand.ProductCount > 0)
        {
            ShowFeedback(
                "Không thể xóa thương hiệu",
                $"Thương hiệu {SelectedBrand.Name} ({SelectedBrand.Code}) không thể xóa vì hiện còn {SelectedBrand.ProductCount} sản phẩm liên kết.",
                "Bạn có thể chuyển sang trạng thái Ngừng sử dụng để ngăn chọn cho sản phẩm mới, đồng thời giữ nguyên dữ liệu và lịch sử.",
                "Đóng",
                null,
                true);
            return;
        }

        var brand = SelectedBrand;
        ShowFeedback(
            "Xác nhận xóa thương hiệu",
            $"Bạn có chắc muốn xóa thương hiệu {brand.Name} ({brand.Code})? Hành động này không thể hoàn tác.",
            "Thương hiệu không còn sản phẩm liên kết và đủ điều kiện xóa vĩnh viễn khỏi hệ thống.",
            "Xóa thương hiệu",
            () =>
        {
            _ = PersistAsync(() => _repository.DeleteAsync(Id(brand), brand.OriginalState), null, "Đã xóa thương hiệu khỏi CSDL.");
        });
    }

    private void ShowFeedback(string title, string message, string detail, string confirm, Action? action, bool blocked = false, Action? cancel = null) => FeedbackRequested?.Invoke(new BrandFeedbackRequest(title, message, detail, confirm, action, blocked, cancel));
    private void OnPropertyChanged([CallerMemberName] string? propertyName = null) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
}
