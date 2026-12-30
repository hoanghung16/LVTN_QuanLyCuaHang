using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LVTN_HoangHung.Items;
using LVTN_HoangHung.Validation;
using System.ComponentModel.DataAnnotations;

namespace LVTN_HoangHung.ViewModels;

public partial class PurchaseManagementViewModel
{
    private PurchaseReceiptItem saved = new() { Date = DateTime.Today };
    private string cleanFingerprint = "";
    private PurchaseReceiptItem? paymentReceipt;
    private bool returnToPreview;
    [ObservableProperty]
    [NotifyDataErrorInfo]
    [CustomValidation(typeof(PurchaseFieldValidation), nameof(PurchaseFieldValidation.KiemTraTruong))] private DateTime? receiptDate = DateTime.Today;
    [ObservableProperty] private bool paid;
    [ObservableProperty]
    [NotifyDataErrorInfo]
    [CustomValidation(typeof(PurchaseFieldValidation), nameof(PurchaseFieldValidation.KiemTraTruong))] private string notes = "";
    [ObservableProperty]
    [NotifyDataErrorInfo]
    [MaxLength(500, ErrorMessage = "Lý do tối đa 500 ký tự.")]
    private string cancelReason = "";
    public bool CanSaveReceipt => CanEdit && SelectedSupplier != null && ReceiptDate.HasValue && ReceiptDate.Value.Date <= DateTime.Today
        && !GetErrors(nameof(Notes)).Any() && !GetErrors(nameof(QuantityInput)).Any() && !GetErrors(nameof(PriceInput)).Any()
        && LayLoiDongDangNhap() == null;
    public bool CanConfirmReceipt => CanSaveReceipt && Lines.Count > 0;
    public bool CanCancel => CanEdit && saved.Id != 0;
    public bool CanChangePayment => IsEditorOpen && IsIdle && PurchaseValidation.CoTheDoiTrangThaiThanhToan(saved);
    public bool CanEditInitialPayment => CanEdit && saved.Id == 0;
    public string PaymentActionText => saved.Paid ? "Đánh dấu chưa thanh toán" : "Xác nhận đã thanh toán";
    public string PaymentMessage => paymentReceipt == null ? "" :
        $"{paymentReceipt.Code} · {paymentReceipt.SupplierName}\nTổng tiền nhập {paymentReceipt.TotalText}\n\nChuyển từ {paymentReceipt.PaidText} sang {PaymentTargetText}?";
    public string PaymentTargetText => paymentReceipt?.Paid == true ? "Chưa thanh toán" : "Đã thanh toán";
    public string PaymentConfirmText => paymentReceipt?.Paid == true ? "Xác nhận chưa thanh toán" : "Xác nhận đã thanh toán";
    public bool CanPayPreview => IsPreview && ViewedReceipt?.CanConfirmPayment == true;
    public string StockText => saved.Status is "DA_XAC_NHAN" or "XAC_NHAN" ? "Đã cập nhật (1 lần)" : "Chưa cập nhật";
    public string StockHint => saved.Status != "NHAP" ? $"{saved.StatusText}. Phiếu đã khóa chỉnh sửa."
        : SelectedSupplier == null ? "Chọn nhà cung cấp để lưu phiếu."
        : !ReceiptDate.HasValue || ReceiptDate.Value.Date > DateTime.Today ? "Chọn ngày nhập không sau hôm nay."
        : Lines.Count == 0 ? "Thêm mặt hàng để xác nhận nhập. Lưu nháp chưa làm thay đổi tồn."
        : "Nháp chưa đổi tồn. Kiểm tra số lượng, đơn giá và mã máy trước khi xác nhận nhập.";

    partial void OnSelectedSupplierChanged(SupplierItem? value) => CapNhatTongCong();
    partial void OnReceiptDateChanged(DateTime? value) => CapNhatTongCong();

    public string Code => saved.Code;
    public string StatusText => saved.StatusText;
    public bool HasChanges => IsEditorOpen && (HasPendingCodes || LayDuLieuPhieuNhap().Fingerprint != cleanFingerprint ||
        Lines.Any(line => pendingLineInputs.TryGetValue(line.VariantId, out var input) && input != LayDuLieuDongHang(line)));

    private PurchaseReceiptItem LayDuLieuPhieuNhap() => new()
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

    private void NapPhieuNhap(PurchaseReceiptItem item)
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
        cleanFingerprint = LayDuLieuPhieuNhap().Fingerprint;
        CapNhatTongCong();
    }

    [RelayCommand]
    private void TaoPhieuNhapMoi()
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
        KhoiTaoPhieuNhap();
    }

    private int? pendingOpenId;
    private bool pendingHistory;

    private void KhoiTaoPhieuNhap()
    {
        NapPhieuNhap(new PurchaseReceiptItem { Date = DateTime.Today });
        SelectedVariant = null;
        VariantSearch = "";
        BoChonBienThe();
        QuantityInput = "1";
        PriceInput = "0";
        IsEditorOpen = true;
        base.KiemTraHopLe();
        Feedback = "Đang lập phiếu nhập mới. Phiếu chỉ được ghi nhận khi lưu.";
    }

    [RelayCommand]
    private void XoaNoiDungPhieuNhap()
    {
        if (!CanEdit || HasDialog)
            return;
        if (HasChanges)
        {
            TaoPhieuNhapMoi();
            return;
        }
        pendingOpenId = null;
        pendingHistory = false;
        KhoiTaoPhieuNhap();
        Feedback = "Đã xóa dữ liệu đang nhập. Các phiếu đã lưu được giữ nguyên.";
    }

    [RelayCommand]
    private async Task BoThayDoiAsync()
    {
        if (IsBusy || !IsDiscard)
            return;
        if (pendingRemoval is { } line)
        {
            pendingRemoval = null;
            Dialog = "";
            XoaDongHang(line);
            return;
        }
        var openId = pendingOpenId;
        var showHistory = pendingHistory;
        pendingOpenId = null;
        pendingHistory = false;
        Dialog = "";
        if (showHistory)
            QuayLaiLichSuNhapHang();
        else if (openId is { } id)
            await MoPhieuTheoMaAsync(id);
        else
            KhoiTaoPhieuNhap();
    }

    [RelayCommand]
    private void MoCapNhatThanhToan()
    {
        if (!CanChangePayment || HasDialog)
            return;
        if (HasChanges)
        {
            Feedback = "Hãy lưu hoặc bỏ các thay đổi đang nhập trước khi cập nhật thanh toán.";
            return;
        }
        HoiThanhToan(saved);
    }

    [RelayCommand]
    private void MoThanhToanTuLichSu(PurchaseReceiptItem? receipt)
    {
        if (!IsIdle || receipt?.CanConfirmPayment != true) return;
        if (IsPreview ? receipt != ViewedReceipt : IsEditorOpen || HasDialog || !History.Contains(receipt)) return;
        HoiThanhToan(receipt, IsPreview);
    }

    public async Task MoThanhToanTuDoiTacAsync(int receiptId, int supplierId)
    {
        if (!IsIdle || (HasDialog && !IsPreview))
        {
            Notices.PhatThongBao(NoticeKind.Warning, "Hãy hoàn tất thao tác nhập hàng đang mở trước khi chuyển sang thanh toán.");
            return;
        }
        if (HasChanges && saved.Id == receiptId)
        {
            Notices.PhatThongBao(NoticeKind.Warning, "Hãy lưu thay đổi trên phiếu đang nhập trước khi xác nhận thanh toán.");
            return;
        }

        if (IsPreview) Dialog = "";
        // Giữ nguyên phiếu khác đang soạn, kể cả mã sê-ri chưa lưu.
        if (IsEditorOpen && !HasChanges) QuayLaiLichSuNhapHang();
        await TaiDuLieuNhapHangAsync(giuPhieuDangNhap: IsEditorOpen);
        if (Notices.LoadError != null) return;

        var receipt = History.FirstOrDefault(r => r.Id == receiptId && r.SupplierId == supplierId);
        if (receipt == null)
        {
            Notices.PhatThongBao(NoticeKind.Warning, "Không tìm thấy phiếu nhập của nhà cung cấp này. Hãy tải lại danh sách đối tác.");
            return;
        }
        ViewedReceipt = receipt;
        if (receipt.CanConfirmPayment)
            HoiThanhToan(receipt, true);
        else
        {
            Dialog = "preview";
            DialogError = receipt.Paid ? "Phiếu này đã thanh toán." : "Phiếu này không còn cho phép thanh toán.";
        }
    }

    private void HoiThanhToan(PurchaseReceiptItem receipt, bool veChiTiet = false)
    {
        paymentReceipt = receipt;
        returnToPreview = veChiTiet;
        OnPropertyChanged(nameof(PaymentMessage));
        OnPropertyChanged(nameof(PaymentTargetText));
        OnPropertyChanged(nameof(PaymentConfirmText));
        Dialog = "payment";
    }

    [RelayCommand]
    private Task XacNhanThanhToanAsync() => ThucHienAsync(async () =>
    {
        if (!IsPayment || paymentReceipt == null)
            return;
        var result = await repository.CapNhatThanhToanAsync(paymentReceipt.Id, !paymentReceipt.Paid, paymentReceipt.Fingerprint);
        if (IsEditorOpen && saved.Id == result.Id) NapPhieuNhap(result);
        if (returnToPreview) ViewedReceipt = result;
        var previous = History.FirstOrDefault(x => x.Id == result.Id);
        if (previous != null)
            History[History.IndexOf(previous)] = result;
        else
            History.Insert(0, result);
        HistoryView.Refresh();
        Dialog = returnToPreview ? "preview" : "";
        Feedback = $"Đã cập nhật {result.Code}: {result.PaidText}.";
        OperationSucceeded?.Invoke(Feedback);
        UpdatedText = $"Dữ liệu cập nhật {DateTime.Now:HH:mm · dd/MM/yyyy}";
        ConnectionText = "Đã kết nối cơ sở dữ liệu";
    });

    private bool KiemTraHopLe(bool confirm)
    {
        if (!ApDungTatCaDongHang())
            return false;
        base.KiemTraHopLe();
        var error = ReceiptDate is null ? "Vui lòng chọn ngày nhập." : PurchaseValidation.KiemTraPhieuNhap(LayDuLieuPhieuNhap(), confirm);
        if (error is not null)
        {
            Feedback = error;
            if (HasDialog) DialogError = error;
            Notices.PhatThongBao(NoticeKind.Warning, error);
            return false;
        }
        return true;
    }

    [RelayCommand]
    private async Task LuuBanNhapPhieuNhapAsync()
    {
        if (CanEdit && KiemTraHopLe(false))
            await GhiPhieuNhapAsync("NHAP");
    }

    [RelayCommand]
    private void MoXacNhanNhapHang()
    {
        if (!CanEdit || !KiemTraHopLe(true)) return;
        try
        {
            PurchaseValidation.KiemTraMaThietBi(Lines);
            OnPropertyChanged(nameof(PriceWarning));
            Dialog = "confirm";
        }
        catch (InvalidOperationException ex)
        {
            Feedback = ex.Message;
            Notices.PhatThongBao(NoticeKind.Warning, Feedback);
        }
    }

    [RelayCommand]
    private void MoXacNhanHuyPhieu()
    {
        if (CanCancel)
        {
            CancelReason = "";
            Dialog = "cancel";
        }
    }

    [RelayCommand]
    private async Task XacNhanAsync()
    {
        if (IsConfirm && CanEdit && KiemTraHopLe(true))
            await GhiPhieuNhapAsync("DA_XAC_NHAN");
    }

    [RelayCommand]
    private async Task HuyPhieuNhapAsync()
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
        await GhiPhieuNhapAsync("DA_HUY", cancel);
    }

    private Task GhiPhieuNhapAsync(string action, PurchaseReceiptItem? cancel = null) => ThucHienAsync(async () =>
    {
        if (action == "DA_XAC_NHAN" && saved.Id == 0)
        {
            var draft = await repository.LuuAsync(LayDuLieuPhieuNhap(), null, "NHAP");
            NapPhieuNhap(draft);
            History.Insert(0, draft);
            Feedback = $"Đã lưu nháp {draft.Code}. Đang xác nhận.";
        }
        var result = await repository.LuuAsync(cancel ?? LayDuLieuPhieuNhap(), saved.Id == 0 ? null : saved.Fingerprint, action);
        NapPhieuNhap(result);
        Dialog = "";
        Feedback = action switch
        {
            "NHAP" => $"Đã lưu nháp {result.Code}. Tồn chưa đổi." + (HasPendingCodes ? " Mã quét chỉ giữ trong phiên này." : ""),
            "DA_XAC_NHAN" => $"Đã xác nhận {result.Code} và cập nhật tồn kho.",
            _ => $"Đã hủy phiếu nhập {result.Code}. Tồn kho không thay đổi."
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
        OperationSucceeded?.Invoke(Feedback);
        try
        {
            await TaiLaiNhaCungCapAsync();
        }
        catch (Exception ex)
        {
            Notices.BaoLoiTaiDuLieu(ex, TaiDuLieuAsync, saved: true);
            Feedback += " Chưa tải lại được danh sách nhà cung cấp.";
        }
    });
}
