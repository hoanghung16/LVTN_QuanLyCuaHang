using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LVTN_HoangHung.Data.Repositories;
using LVTN_HoangHung.Items;
using LVTN_HoangHung.Validation;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using System.Windows.Data;

namespace LVTN_HoangHung.ViewModels;

public partial class PurchaseManagementViewModel : FormModel, IOperationFeedback, IPageFeedback
{
    public PageFeedback Notices { get; } = new("dữ liệu nhập hàng");

    public event Action<string>? OperationSucceeded;

    private readonly PurchaseRepository repository = new();
    [ObservableProperty] private bool isEditorOpen;
    [ObservableProperty] private bool isBusy;
    [ObservableProperty] private string feedback = "";
    [ObservableProperty] private string connectionText = "Chưa tải dữ liệu";
    [ObservableProperty] private string updatedText = "";
    [ObservableProperty] private string dialog = "";
    [ObservableProperty] private string dialogError = "";

    public bool IsIdle => !NeedsReview && !IsBusy;
    public bool CanBrowse => IsIdle && !HasDialog;
    public string PageTitle => IsEditorOpen ? (saved.Id == 0 ? "Thêm phiếu nhập" : "Chi tiết phiếu nhập") : "Lịch sử nhập hàng";
    public string PageDescription => IsEditorOpen
        ? "Ghi nhận nhà cung cấp, số lượng và đơn giá nhập hàng hóa."
        : "Tra cứu phiếu nhập đã lưu hoặc thêm một phiếu nhập mới.";
    public bool CanEdit => IsEditorOpen && saved.Status == "NHAP" && IsIdle;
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
    public PurchaseManagementViewModel() : this(null) { }

    public PurchaseManagementViewModel(Func<Task<List<PurchaseVariantItem>>>? loadVariants)
    {
        this.loadVariants = loadVariants ?? repository.TaiBienTheAsync;
        LinesView = CollectionViewSource.GetDefaultView(Lines);
        LinesView.Filter = x => x is PurchaseLineItem l && KhopTuKhoaSanPham(l.Name + " " + l.Description, LineSearch);
        VariantsView = CollectionViewSource.GetDefaultView(Variants);
        VariantsView.Filter = x => x is PurchaseVariantItem v && v.IsActive && KhopTuKhoaSanPham(v.SearchText, VariantSearch);
        HistoryView = CollectionViewSource.GetDefaultView(History);
        HistoryView.Filter = x => x is PurchaseReceiptItem r && (!FromDate.HasValue || r.Date >= FromDate.Value.Date)
            && (!ToDate.HasValue || r.Date <= ToDate.Value.Date) && (HistoryStatus == StatusFilters[0] || r.StatusText == HistoryStatus)
            && (HistoryPaymentFilter == PaymentFilters[0] || r.Paid == (HistoryPaymentFilter == PaymentFilters[1]))
            && KhopTuKhoa($"{r.Code} {r.SupplierCode} {r.SupplierName}", HistorySearch);
        SupplierChoices = new ListCollectionView(Suppliers);
        SupplierChoices.Filter = x => x is SupplierItem s && (s.Status == SupplierItem.Active || s.Id == saved.SupplierId);
        cleanFingerprint = LayDuLieuPhieuNhap().Fingerprint;
        ErrorsChanged += (_, _) => CapNhatTongCong();
        Variants.CollectionChanged += (_, e) =>
        {
            if (e.OldItems != null)
                foreach (PurchaseVariantItem item in e.OldItems)
                    item.PropertyChanged -= XuLyThayDoiBienTheDaChon;
            if (e.NewItems != null)
                foreach (PurchaseVariantItem item in e.NewItems)
                    item.PropertyChanged += XuLyThayDoiBienTheDaChon;
            CapNhatLuaChonBienThe();
        };
    }

    private static bool KhopTuKhoa(string value, string search) => value.Contains(search.Trim(), StringComparison.CurrentCultureIgnoreCase);

    partial void OnDialogChanged(string value)
    {
        if (!IsPayment)
        {
            paymentReceipt = null;
            returnToPreview = false;
        }
        foreach (var name in new[]
        {
            nameof(HasDialog), nameof(CanBrowse), nameof(IsPicker), nameof(IsConfirm), nameof(IsCancel),
            nameof(IsSupplier), nameof(IsDiscard), nameof(IsPayment), nameof(IsPreview), nameof(CanPayPreview), nameof(DialogWidth),
            nameof(DialogBodyMaxHeight), nameof(DialogCancelText), nameof(DialogTitle)
        })
            OnPropertyChanged(name);
        DialogError = "";
    }

    partial void OnIsBusyChanged(bool value) => CapNhatTongCong();

    partial void OnIsEditorOpenChanged(bool value)
    {
        OnPropertyChanged(nameof(IsHistoryVisible));
        CapNhatTongCong();
    }

    private void CapNhatTongCong()
    {
        OnPropertyChanged(nameof(CanChangePayment));
        OnPropertyChanged(nameof(CanEditInitialPayment));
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

    [ObservableProperty, NotifyPropertyChangedFor(nameof(NeedsReview))]
    private int pendingId;
    public bool NeedsReview => PendingId > 0;

    [RelayCommand]
    private async Task KiemTraKetQuaAsync()
    {
        if (IsBusy || !NeedsReview) return;
        IsBusy = true;
        try { await DoiChieuPhieuNhapChoXuLyAsync(); }
        finally { IsBusy = false; }
    }

    private async Task DoiChieuPhieuNhapChoXuLyAsync()
    {
        try
        {
            await TaiLaiLichSuNhapHangAsync();
            var row = History.FirstOrDefault(x => x.Id == PendingId);
            if (IsEditorOpen && row != null && (saved.Id == row.Id || saved.Id == 0 && !reviewingPayment)
                && (row.Status != "NHAP" || row.Fingerprint != saved.Fingerprint))
            {
                if (row.Status == "NHAP")
                    foreach (var line in row.Lines)
                        line.CodeInput = Lines.FirstOrDefault(x => x.VariantId == line.VariantId)?.CodeInput ?? "";
                NapPhieuNhap(row);
            }
            Feedback = row == null ? $"Chưa thấy phiếu nhập số {PendingId}. Nội dung vẫn được giữ."
                : $"Đã đối chiếu {row.Code} · {row.StatusText} · {row.PaidText}.";
            PendingId = 0;
            reviewingPayment = false;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine(ex);
            Feedback = $"Chưa rõ kết quả phiếu nhập số {PendingId}. Kết nối lại và bấm Kiểm tra kết quả.";
        }
    }

    private bool reviewingPayment;
    private async Task ThucHienAsync(Func<Task> work, bool loading = false)
    {
        if (IsBusy || NeedsReview)
            return;
        IsBusy = true;
        try
        {
            await work();
        }
        catch (CommitUnknownException ex)
        {
            reviewingPayment = IsPayment;
            PendingId = ex.Id;
            Dialog = "";
            await DoiChieuPhieuNhapChoXuLyAsync();
        }
        catch (Exception ex)
        {
            if (loading) Notices.BaoLoiTaiDuLieu(ex, TaiDuLieuAsync);
            var message = ex is InvalidOperationException && ex is not DbUpdateException ? ex.Message
                : ex.GetBaseException() is SqlException { Number: 1205 } ? "Có giao dịch đồng thời. Dữ liệu chưa được lưu, hãy thử lại."
                : "Không thể truy cập cơ sở dữ liệu. Kiểm tra kết nối SQL Server và thử lại.";
            Feedback = loading ? Notices.LoadError! : PageFeedback.MoTaLoiCoSoDuLieu(ex) ?? message;
            if (!loading) Notices.PhatThongBao(NoticeKind.Error, Feedback);
            DialogError = Feedback;
            if (ex is not InvalidOperationException)
                ConnectionText = "Thao tác CSDL chưa thành công";
        }
        finally
        {
            IsBusy = false;
        }
    }

    public Task TaiDuLieuAsync() => TaiDuLieuNhapHangAsync(giuPhieuDangNhap: false);

    private Task TaiDuLieuNhapHangAsync(bool giuPhieuDangNhap) => ThucHienAsync(async () =>
    {
        if (!giuPhieuDangNhap) await TaiLaiNhaCungCapAsync();
        await TaiLaiLichSuNhapHangAsync();
        ConnectionText = "Đã kết nối cơ sở dữ liệu";
        UpdatedText = $"Dữ liệu cập nhật {DateTime.Now:HH:mm · dd/MM/yyyy}";
        if (Feedback == Notices.LoadError) Feedback = "";
        Notices.BaoTaiThanhCong();
    }, loading: true);

    [RelayCommand]
    private void DongHopThoai()
    {
        pendingRemoval = null;
        if (!IsBusy)
            Dialog = IsPayment && returnToPreview ? "preview" : "";
    }

    [RelayCommand]
    private Task LamMoiAsync() => TaiDuLieuAsync();
}
