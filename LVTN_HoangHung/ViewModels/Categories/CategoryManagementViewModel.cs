using LVTN_HoangHung.Items;
using LVTN_HoangHung.Validation;
using LVTN_HoangHung.Data.Repositories;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Windows;
using CommunityToolkit.Mvvm.Input;
using System.Windows.Data;

namespace LVTN_HoangHung.ViewModels;
// Trạng thái trang danh mục, dữ liệu thống kê và các lệnh thao tác.
public class CategoryManagementViewModel : IPageFeedback, IOperationFeedback
{
    public PageFeedback Notices { get; } = new("danh sách danh mục");

    public event Action<string>? OperationSucceeded;
    private const string ActiveStatus = "Đang sử dụng";
    private const string InactiveStatus = "Ngừng sử dụng";
    public ObservableCollection<CategoryItem> Categories { get; } = new();
    public ICollectionView CategoriesView
    {
        get;
    }
    public CategoryItem? EditDraft
    {
        get; private set;
    }

    private CategoryItem? _selectedCategory;
    private string _selectedFilter = "Tất cả trạng thái";
    public CategoryItem? SelectedCategory
    {
        get => _selectedCategory;
        set
        {
            if (ReferenceEquals(_selectedCategory, value))
                return;
            if (_selectedCategory is not null)
                _selectedCategory.PropertyChanged -= XuLyThayDoiDanhMuc;
            _selectedCategory = value;
            if (_selectedCategory is not null)
                _selectedCategory.PropertyChanged += XuLyThayDoiDanhMuc;
            DatLaiBanNhap();
            OnPropertyChanged();
            CapNhatTrangThaiChon();
        }
    }

    // Điều kiện thao tác theo trạng thái và số sản phẩm liên kết.
    public bool HasSelection => SelectedCategory is not null;
    public bool CanDisable => SelectedCategory?.Status == ActiveStatus;
    public bool CanEnable => SelectedCategory?.Status == InactiveStatus;
    public string DeleteHint => SelectedCategory is { ProductCount: > 0 } row
        ? $"Có {row.ProductCount} sản phẩm liên kết."
        : "Xóa danh mục";

    public bool CanDelete => SelectedCategory is { ProductCount: 0 };
    public string CategorySummary => $"{Categories.Count} danh mục · {Categories.Sum(b => b.ProductCount)} sản phẩm liên kết";
    public string ActiveSummary => $"{Categories.Count(b => b.Status == ActiveStatus)} đang sử dụng";
    public string SelectionSummary => SelectedCategory is null ? "Chưa chọn danh mục" : $"Đã chọn: {SelectedCategory.Code} · {SelectedCategory.Name}";
    public string PaginationSummary => $"Hiển thị {CategoriesView?.Cast<object>().Count() ?? Categories.Count} trên {Categories.Count} bản ghi";
    public string LastUpdatedSummary
    {
        get; private set;
    }
    public string VersionSummary
    {
        get;
    }

    public event PropertyChangedEventHandler? PropertyChanged;
    public event Action<CategoryFeedbackRequest>? FeedbackRequested;
    public event Action? AddRequested;

    public bool IsDetailOpen
    {
        get; private set;
    }
    public bool IsEditing
    {
        get; private set;
    }
    public IRelayCommand XemChiTietCommand
    {
        get;
    }
    public IRelayCommand DongChiTietCommand => HuyCommand;
    public IRelayCommand ThemCommand
    {
        get;
    }
    public IRelayCommand SuaCommand
    {
        get;
    }
    public IRelayCommand LuuCommand
    {
        get;
    }
    public IRelayCommand HuyCommand
    {
        get;
    }
    public IRelayCommand VoHieuHoaCommand
    {
        get;
    }
    public IRelayCommand KichHoatCommand
    {
        get;
    }
    public IRelayCommand XoaCommand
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
            LamMoiHienThi();
        }
    }

    public string SelectedFilter
    {
        get => _selectedFilter;
        set
        {
            _selectedFilter = value;
            OnPropertyChanged();
            LamMoiHienThi();
        }
    }

    public CategoryManagementViewModel()
    {
        LastUpdatedSummary = "Chưa cập nhật";
        VersionSummary = $"Phiên bản {typeof(CategoryManagementViewModel).Assembly.GetName().Version?.ToString(3) ?? "1.0.0"}";
        CategoriesView = CollectionViewSource.GetDefaultView(Categories);
        CategoriesView.Filter = LocDanhMuc;
        TaiLaiCommand = new AsyncRelayCommand(TaiDuLieuAsync);
        ThemCommand = new RelayCommand(() => AddRequested?.Invoke());
        XemChiTietCommand = new RelayCommand(() => MoChiTiet(false));
        SuaCommand = new RelayCommand(() => MoChiTiet(true));
        LuuCommand = new AsyncRelayCommand(LuuDanhMucAsync, () => CanSave);
        HuyCommand = new RelayCommand(DongChiTiet);
        VoHieuHoaCommand = new RelayCommand(VoHieuHoaDanhMuc);
        KichHoatCommand = new RelayCommand(KichHoatDanhMuc);
        XoaCommand = new RelayCommand(XoaDanhMuc);
    }

    private readonly CategoryRepository _repository = new();
    private bool _isBusy;
    public bool IsBusy
    {
        get => _isBusy;
        private set
        {
            _isBusy = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(IsIdle));
            CapNhatKetQuaKiemTra();
        }
    }

    public bool IsIdle => !IsBusy;

    private void MoChiTiet(bool edit)
    {
        if (!HasSelection || IsBusy)
            return;
        IsEditing = edit;
        IsDetailOpen = true;
        OnPropertyChanged(nameof(IsEditing));
        OnPropertyChanged(nameof(IsDetailOpen));
    }

    private void DongChiTiet()
    {
        if (!IsDetailOpen)
            return;
        IsDetailOpen = false;
        IsEditing = false;
        OnPropertyChanged(nameof(IsDetailOpen));
        OnPropertyChanged(nameof(IsEditing));
        DatLaiBanNhap();
    }
    public string ConnectionSummary { get; private set; } = "Chưa tải dữ liệu CSDL";

    private static int LayMa(CategoryItem brand) => int.Parse(brand.Code[2..]);

    public IAsyncRelayCommand TaiLaiCommand { get; }

    public async Task TaiDuLieuAsync()
    {
        if (IsBusy)
            return;
        IsBusy = true;
        try
        {
            await TaiLaiAsync();
            Notices.BaoTaiThanhCong();
        }
        catch (Exception ex)
        {
            Notices.BaoLoiTaiDuLieu(ex, TaiDuLieuAsync);
            ConnectionSummary = "Chưa tải được dữ liệu";
            OnPropertyChanged(nameof(ConnectionSummary));
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task TaiLaiAsync(int? selectedId = null)
    {
        var rows = await _repository.TaiDuLieuAsync();
        SelectedCategory = null;
        Categories.Clear();
        foreach (var row in rows)
            Categories.Add(row);
        SelectedCategory = rows.FirstOrDefault(b => selectedId.HasValue && LayMa(b) == selectedId.Value);
        ConnectionSummary = "Đã kết nối cơ sở dữ liệu";
        LastUpdatedSummary = $"Dữ liệu cập nhật {DateTime.Now:HH:mm • dd/MM/yyyy}";
        OnPropertyChanged(nameof(ConnectionSummary));
        OnPropertyChanged(nameof(LastUpdatedSummary));
        LamMoiHienThi();
    }

    private void BaoLoi(Exception ex)
    {
        ConnectionSummary = "Thao tác CSDL chưa thành công";
        OnPropertyChanged(nameof(ConnectionSummary));
        var message = ex is InvalidOperationException ? ex.Message : ex is DbUpdateException ? "Không thể ghi dữ liệu. Kiểm tra tên trùng hoặc sản phẩm liên kết rồi tải lại." : "Không thể truy cập cơ sở dữ liệu.";
        System.Diagnostics.Debug.WriteLine(ex);
        HienThongBao("Không thể hoàn tất", PageFeedback.MoTaLoiCoSoDuLieu(ex) ?? message, "", "Đóng", null);
    }

    private async Task GhiDuLieuAsync(Func<Task> write, int? selectedId, string success)
    {
        if (IsBusy)
            return;
        IsBusy = true;
        try
        {
            await write();
            DongChiTiet();
            try
            {
                await TaiLaiAsync(selectedId);
            }
            catch (Exception ex)
            {
                Notices.BaoLoiTaiDuLieu(ex, TaiDuLieuAsync, saved: true);
                HienThongBao(
                    "Đã lưu CSDL",
                    "Dữ liệu đã được ghi nhưng chưa tải lại được danh sách.",
                    "Bấm Tải lại để cập nhật dữ liệu.",
                    "Đóng",
                    null);
                return;
            }

            Notices.XoaLoiTai();
            OperationSucceeded?.Invoke(success);
        }
        catch (Exception ex)
        {
            BaoLoi(ex);
        }
        finally
        {
            IsBusy = false;
        }
    }

    // Tìm kiếm, lọc và đồng bộ lựa chọn.
    private bool LocDanhMuc(object item)
    {
        if (item is not CategoryItem brand)
            return false;
        var search = SearchText.Trim();
        var matchesSearch = string.IsNullOrWhiteSpace(search) || brand.Code.Contains(search, StringComparison.OrdinalIgnoreCase) || brand.Name.Contains(search, StringComparison.OrdinalIgnoreCase);
        var matchesStatus = _selectedFilter == "Tất cả trạng thái" || brand.Status == _selectedFilter;
        return matchesSearch && matchesStatus;
    }

    private void CapNhatTrangThaiChon()
    {
        OnPropertyChanged(nameof(SelectionSummary));
        OnPropertyChanged(nameof(HasSelection));
        OnPropertyChanged(nameof(CanDisable));
        OnPropertyChanged(nameof(CanEnable));
        OnPropertyChanged(nameof(CanDelete));
        OnPropertyChanged(nameof(DeleteHint));
    }

    private void LamMoiHienThi()
    {
        CategoriesView.Refresh();
        OnPropertyChanged(nameof(CategorySummary));
        OnPropertyChanged(nameof(ActiveSummary));
        OnPropertyChanged(nameof(PaginationSummary));
        CapNhatTrangThaiChon();
    }

    // Đổi trạng thái từ nút hoặc từ ComboBox "Trạng thái" bên phải đều cập nhật badge, bộ đếm, nút bấm
    private void XuLyThayDoiDanhMuc(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(CategoryItem.Status))
        {
            DatLaiBanNhap();
            LamMoiHienThi();
        }
    }

    public async Task<string?> ThemDanhMucAsync(string name, string description, string status)
    {
        if (IsBusy)
            return "Đang xử lý, vui lòng chờ.";
        name = name.Trim();
        var error = KiemTraHopLe(name, description, status);
        if (error is not null)
            return error;
        IsBusy = true;
        try
        {
            var id = await _repository.LuuAsync(null, name, description.Trim(), status);
            try
            {
                await TaiLaiAsync(id);
            }
            catch (Exception ex)
            {
                Notices.BaoLoiTaiDuLieu(ex, TaiDuLieuAsync, saved: true);
                HienThongBao(
                    "Đã thêm danh mục",
                    "CSDL đã lưu nhưng chưa tải lại được danh sách.",
                    "Bấm Tải lại để cập nhật dữ liệu.",
                    "Đóng",
                    null);
                return null;
            }

            Notices.XoaLoiTai();
            OperationSucceeded?.Invoke($"Đã thêm danh mục {name}.");
            return null;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine(ex);
            return PageFeedback.MoTaLoiCoSoDuLieu(ex) ?? (ex is InvalidOperationException ? ex.Message : "Không thể thêm danh mục. Kiểm tra kết nối hoặc tên trùng trong CSDL.");
        }
        finally
        {
            IsBusy = false;
        }
    }

    private string? KiemTraHopLe(string name, string description, string status, CategoryItem? except = null)
    {
        if (string.IsNullOrWhiteSpace(name) || name.Length > 100)
            return "Tên danh mục bắt buộc, tối đa 100 ký tự.";
        if (description.Length > 500)
            return "Mô tả tối đa 500 ký tự.";
        if (status != ActiveStatus && status != InactiveStatus)
            return "Vui lòng chọn trạng thái hợp lệ.";
        if (Categories.Any(b => b != except && string.Equals(b.Name, name, StringComparison.OrdinalIgnoreCase)))
            return "Tên danh mục đã tồn tại.";
        return null;
    }

    private async Task LuuDanhMucAsync()
    {
        if (SelectedCategory is null || EditDraft is null || IsBusy)
            return;
        var brand = SelectedCategory;
        var name = (EditDraft.Name ?? "").Trim();
        var description = (EditDraft.Description ?? "").Trim();
        var status = EditDraft.Status;
        var error = KiemTraHopLe(name, description, status, brand);
        if (error is not null)
        {
            HienThongBao("Không thể lưu", error, "", "Đóng", null);
            return;
        }

        await GhiDuLieuAsync(async () =>
        {
            await _repository.LuuAsync(LayMa(brand), name, description, status, brand.OriginalState);
        }, LayMa(brand), "Đã lưu thay đổi vào CSDL.");
    }

    public string NameError => EditDraft is null
        ? ""
        : CategoryValidation.KiemTraTen(EditDraft.Name, Categories.Any(b => b != SelectedCategory && string.Equals(b.Name, (EditDraft.Name ?? "").Trim(), StringComparison.OrdinalIgnoreCase)));
    public string DescriptionError => EditDraft is null ? "" : CategoryValidation.KiemTraMoTa(EditDraft.Description);
    public string StatusError => EditDraft is null ? "" : CategoryValidation.KiemTraTrangThai(EditDraft.Status);
    public bool CanSave => !IsBusy && EditDraft is not null && NameError == "" && DescriptionError == "" && StatusError == "";

    private void CapNhatKetQuaKiemTra()
    {
        OnPropertyChanged(nameof(NameError));
        OnPropertyChanged(nameof(DescriptionError));
        OnPropertyChanged(nameof(StatusError));
        OnPropertyChanged(nameof(CanSave));
        LuuCommand?.NotifyCanExecuteChanged();
    }

    // Bản chỉnh sửa độc lập với dữ liệu danh sách.
    private void DatLaiBanNhap()
    {
        if (EditDraft is not null)
            EditDraft.PropertyChanged -= XuLyThayDoiBanNhap;
        EditDraft = SelectedCategory is { } b ? new CategoryItem(b.Code, b.Name, b.Description, b.ProductCount, b.StockCount, b.Status) { OriginalState = b.OriginalState } : null;
        if (EditDraft is not null)
            EditDraft.PropertyChanged += XuLyThayDoiBanNhap;
        if (EditDraft is not null)
        {
            // Binding của bản cũ có thể còn validate khi UI đang bỏ lựa chọn.
            var draftCode = EditDraft.Code;
            EditDraft.NameExists = name => Categories.Any(x => x.Code != draftCode && string.Equals(x.Name?.Trim(), name, StringComparison.OrdinalIgnoreCase));
            EditDraft.KiemTraHopLe();
        }
        _draftStatus = EditDraft?.Status;
        OnPropertyChanged(nameof(EditDraft));
        CapNhatKetQuaKiemTra();
    }

    private string? _draftStatus;

    private void XuLyThayDoiBanNhap(object? sender, PropertyChangedEventArgs e)
    {
        CapNhatKetQuaKiemTra();
        if (e.PropertyName != nameof(CategoryItem.Status) || sender is not CategoryItem draft)
            return;
        var previous = _draftStatus ?? ActiveStatus;
        var next = draft.Status;
        if (previous == next)
            return;
        _draftStatus = next;
        HienThongBao(
            next == InactiveStatus ? "Xác nhận ngừng sử dụng" : "Xác nhận sử dụng lại",
            $"Chuyển danh mục {draft.Name} sang trạng thái {next}?",
            "Thay đổi có hiệu lực sau khi lưu.",
            "Xác nhận",
            () =>
        {
        }, cancel: () =>
        {
            draft.PropertyChanged -= XuLyThayDoiBanNhap;
            draft.Status = previous;
            _draftStatus = previous;
            draft.PropertyChanged += XuLyThayDoiBanNhap;
        });
    }

    // Các thao tác đổi trạng thái và xóa.
    private void VoHieuHoaDanhMuc()
    {
        if (SelectedCategory is null)
            return;
        var brand = SelectedCategory;
        HienThongBao(
            "Xác nhận ngừng sử dụng",
            $"Ngừng sử dụng danh mục {brand.Name} ({brand.Code})?",
            "Không thể chọn danh mục này cho sản phẩm mới.",
            "Ngừng sử dụng",
            () => _ = GhiDuLieuAsync(() => _repository.CapNhatTrangThaiAsync(LayMa(brand), InactiveStatus, brand.OriginalState), LayMa(brand), "Đã ngừng sử dụng danh mục."));
    }

    private void KichHoatDanhMuc()
    {
        if (SelectedCategory is null)
            return;
        var brand = SelectedCategory;
        _ = GhiDuLieuAsync(() => _repository.CapNhatTrangThaiAsync(LayMa(brand), ActiveStatus, brand.OriginalState), LayMa(brand), "Đã sử dụng lại danh mục.");
    }

    private void XoaDanhMuc()
    {
        if (SelectedCategory is null)
            return;
        if (SelectedCategory.ProductCount > 0)
        {
            HienThongBao(
                "Không thể xóa danh mục",
                $"{SelectedCategory.Code} · {SelectedCategory.Name}",
                $"Có {SelectedCategory.ProductCount} sản phẩm liên kết.",
                "Đóng",
                null,
                true);
            return;
        }

        var brand = SelectedCategory;
        HienThongBao(
            "Xác nhận xóa danh mục",
            $"Xóa danh mục {brand.Name} ({brand.Code})?",
            "Thao tác này không thể hoàn tác.",
            "Xóa danh mục",
            () =>
        {
            _ = GhiDuLieuAsync(() => _repository.XoaAsync(LayMa(brand), brand.OriginalState), null, "Đã xóa danh mục khỏi CSDL.");
        });
    }

    private void HienThongBao(string title, string message, string detail, string confirm, Action? action, bool blocked = false, Action? cancel = null) => FeedbackRequested?.Invoke(new CategoryFeedbackRequest(title, message, detail, confirm, action, blocked, cancel));
    private void OnPropertyChanged([CallerMemberName] string? propertyName = null) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
}
