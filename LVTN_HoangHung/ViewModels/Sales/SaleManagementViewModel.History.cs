using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LVTN_HoangHung.Items;
using LVTN_HoangHung.Validation;
using System.Collections.ObjectModel;

namespace LVTN_HoangHung.ViewModels;

public partial class SaleManagementViewModel
{
    private List<SaleInvoiceItem> allHistory = new();
    public ObservableCollection<SaleInvoiceItem> History { get; } = new();
    public string[] Statuses { get; } = { "Tất cả trạng thái", "Nháp", "Đã thanh toán", "Đã hủy", "Chờ đối tác", "Chờ thanh toán" };
    [ObservableProperty] private SaleInvoiceItem? selectedHistory;
    [ObservableProperty] private SaleInvoiceItem? viewedInvoice;
    [ObservableProperty] private string historySearch = "";
    [ObservableProperty] private string historyStatus = "Tất cả trạng thái";
    [ObservableProperty] private DateTime? fromDate;
    [ObservableProperty] private DateTime? toDate;
    [ObservableProperty] private bool isDetailsOpen;
    [ObservableProperty, NotifyPropertyChangedFor(nameof(IsQrOpen))] private PendingTransferQr? transferQr;
    public bool IsQrOpen => TransferQr != null;
    partial void OnViewedInvoiceChanged(SaleInvoiceItem? value) => TransferQr = null;
    [ObservableProperty] private string historyFilterError = "";

    public bool CanOpenHistory => IsPageEnabled && SelectedHistory != null;
    public string HistorySummary => $"{History.Count} hóa đơn";

    partial void OnIsDetailsOpenChanged(bool value)
    {
        if (value)
            IsCustomerSearchOpen = false;
        else
            TransferQr = null;
        CapNhatTrangThai();
    }

    partial void OnSelectedHistoryChanged(SaleInvoiceItem? value) => CapNhatTrangThai();
    partial void OnHistorySearchChanged(string value) => LocLichSuHoaDon();
    partial void OnHistoryStatusChanged(string value) => LocLichSuHoaDon();
    partial void OnFromDateChanged(DateTime? value) => LocLichSuHoaDon();
    partial void OnToDateChanged(DateTime? value) => LocLichSuHoaDon();

    private void LocLichSuHoaDon()
    {
        History.Clear();
        HistoryFilterError = FromDate > ToDate ? "Ngày bắt đầu không được sau ngày kết thúc." : "";
        if (HistoryFilterError.Length > 0)
        {
            CapNhatTrangThai();
            return;
        }
        var key = SaleValidation.TaoKhoaTimKiem(HistorySearch);
        foreach (var row in allHistory.Where(x => (FromDate == null || x.Date.Date >= FromDate.Value.Date) &&
            (ToDate == null || x.Date.Date <= ToDate.Value.Date) && (HistoryStatus == "Tất cả trạng thái" || x.StatusText == HistoryStatus) &&
            SaleValidation.TaoKhoaTimKiem(x.Code + x.CustomerName + x.CustomerPhone + x.SellerName + x.MethodText + x.PaymentDetails + string.Join(" ", x.Lines.SelectMany(l => l.Serials))).Contains(key)))
            History.Add(row);
        CapNhatTrangThai();
    }

    private void CapNhatLichSuHoaDon(SaleInvoiceItem invoice)
    {
        allHistory.RemoveAll(x => x.Id == invoice.Id);
        allHistory.Insert(0, invoice);
        LocLichSuHoaDon();
    }

    [RelayCommand]
    private async Task MoLichSuHoaDonAsync()
    {
        if (!CanOpenHistory || SelectedHistory is not { } selected)
            return;
        async Task MoHoaDonDaChonAsync() => await ThucHienAsync("Không thể mở hóa đơn", async () =>
        {
            var invoice = await repository.TaiDuLieuAsync(selected.Id);
            NapHoaDon(invoice);
            SelectedTab = 0;
            Notice = RequiresPromotionSelection
                ? "Đã mở nháp và giữ nguyên tiền giảm. Hãy tích chọn lại khuyến mãi ở khung hóa đơn."
                : invoice.Status == "NHAP" ? "Đã mở hóa đơn nháp. Lưu nháp để cập nhật giá và khuyến mãi."
                : "Hóa đơn chỉ đọc. Chỉ lưu số tiền giảm, không lưu tên chương trình.";
        });
        if (HasChanges && IsEditable)
            HoiXacNhan("Mở hóa đơn", "Bỏ các thay đổi chưa lưu để mở hóa đơn đã chọn?", "Bỏ thay đổi", MoHoaDonDaChonAsync, true);
        else
            await MoHoaDonDaChonAsync();
    }

    public async Task MoLichSuTuTongQuanAsync(int? invoiceId)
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
            BaoLoi("Không tìm thấy hóa đơn", "Hãy tải lại lịch sử hóa đơn rồi thử lại.");
            return;
        }
        await XemChiTietCommand.ExecuteAsync(null);
    }

    [RelayCommand]
    private async Task XemChiTietAsync()
    {
        if (!CanOpenHistory || SelectedHistory == null)
            return;
        await ThucHienAsync("Không thể xem chi tiết hóa đơn", async () => { ViewedInvoice = await repository.TaiDuLieuAsync(SelectedHistory.Id); IsDetailsOpen = true; });
    }

    [RelayCommand]
    private async Task XemQrHoaDonAsync()
    {
        if (!IsPageEnabled || !HasPendingTransfer) return;
        await MoMaChuyenKhoanAsync(persisted.Id, null);
    }

    [RelayCommand]
    private async Task XemLaiQrAsync(PaymentItem item)
    {
        if (!IsDetailsOpen || IsDialogOpen || IsQrOpen || ViewedInvoice is not { } invoice ||
            !item.IsBank || !item.Pending || !invoice.Payments.Contains(item)) return;
        await MoMaChuyenKhoanAsync(invoice.Id, item.Id);
    }

    private Task MoMaChuyenKhoanAsync(int invoiceId, int? paymentId) =>
        ThucHienAsync("Không thể xem lại mã QR", async () =>
        {
            // Đọc lại để không đưa mã của khoản đã thu hoặc đã hủy trên máy khác.
            var invoice = await repository.TaiDuLieuAsync(invoiceId);
            if (persisted.Id == invoice.Id && !IsEditable) NapHoaDon(invoice);
            CapNhatLichSuHoaDon(invoice);
            ViewedInvoice = invoice;
            IsDetailsOpen = true;
            var pending = invoice.Payments.Where(p => p.IsBank && p.Pending).ToList();
            if (paymentId == null && pending.Count > 1) return;
            var selected = pending.SingleOrDefault(p => paymentId == null || p.Id == paymentId)
                ?? throw new InvalidOperationException("Khoản chuyển này không còn chờ thanh toán.");
            TransferQr = PendingTransferQr.Tao(invoice, selected, settings.Current);
        });

    [ObservableProperty, NotifyPropertyChangedFor(nameof(ValidConfirmationCode), nameof(ConfirmationError))]
    private string? confirmationCode;
    public bool ValidConfirmationCode => ConfirmationCode == null || PaymentItem.MaHopLe(ConfirmationCode.Trim(), 80);
    public string ConfirmationError => ValidConfirmationCode ? "" : "Nhập mã từ 1 đến 80 ký tự, không có khoảng trắng.";

    [RelayCommand]
    private void XacNhanDaNhanTien(PaymentItem item) => DoiSoatGiaoDich(item, PaymentItem.Success);
    [RelayCommand]
    private void BaoGiaoDichThatBai(PaymentItem item) => DoiSoatGiaoDich(item, PaymentItem.Failed);
    [RelayCommand]
    private void HuyGiaoDich(PaymentItem item) => DoiSoatGiaoDich(item, PaymentItem.Cancelled);

    private void DoiSoatGiaoDich(PaymentItem item, string state)
    {
        if (IsBusy || IsDialogOpen || !IsDetailsOpen || ViewedInvoice is not { } invoice || !item.Pending) return;
        var receive = state == PaymentItem.Success;
        var action = receive ? "Đã nhận đủ tiền" : state == PaymentItem.Failed ? "Báo thất bại" : "Hủy giao dịch";
        ConfirmationCode = receive && item.IsBank ? "" : null;
        HoiXacNhan(action, $"{invoice.Code} · {item.Title}\n" + (receive ? "Chỉ xác nhận sau khi đã đối chiếu tiền về." :
            "Giữ lịch sử giao dịch và cho phép thu bù phần thiếu."), action,
            () => LuuKhoanThuAsync(() => repository.CapNhatThanhToanAsync(invoice.Id, invoice.Fingerprint, item.Id,
                state, ConfirmationCode?.Trim())), !receive);
    }

    [RelayCommand]
    private void HuyHoaDonChuaThuTien()
    {
        if (IsBusy || IsDialogOpen || !IsDetailsOpen || ViewedInvoice is not { CanVoid: true } invoice) return;
        HoiXacNhan("Hủy hóa đơn chưa thu tiền", $"{invoice.Code} · Trả lại sê-ri đang giữ và giữ lịch sử các lần thu?",
            "Hủy hóa đơn", () => LuuKhoanThuAsync(() => repository.LuuAsync(invoice, invoice.Fingerprint, "DA_HUY")), true);
    }

    [RelayCommand]
    private void ThuBu()
    {
        if (IsBusy || IsDialogOpen || !IsDetailsOpen || ViewedInvoice is not { CanCollect: true } invoice) return;
        var form = LayLaiThanhToan(invoice) ??
            new SalePaymentForm(invoice.Unallocated, allowFinance: false, invoiceCode: invoice.Code, recipient: settings.Current);
        CheckoutForm = form;
        HoiXacNhan("Thu bù phần thiếu", invoice.Code, "Lưu khoản thu",
            () => LuuKhoanThuAsync(() => repository.ThuBuAsync(invoice.Id, invoice.Fingerprint, form.Rows)));
    }

    private async Task LuuKhoanThuAsync(Func<Task<SaleInvoiceItem>> save)
    {
        IsDetailsOpen = false;
        await ThucHienAsync("Không thể cập nhật giao dịch", async () =>
        {
            var updated = await save();
            if (persisted.Id == updated.Id) NapHoaDon(updated);
            CapNhatLichSuHoaDon(updated);
            ViewedInvoice = updated;
            Notice = $"{updated.Code} · {updated.StatusText} · {updated.PaymentSummary}";
            IsDetailsOpen = true;
            OperationSucceeded?.Invoke(Notice);
            try { allVariants = await repository.TaiBienTheAsync(); LocBienThe(); }
            catch (Exception ex) { Notices.BaoLoiTaiDuLieu(ex, TaiDuLieuAsync, saved: true); Notice += " Tải lại để cập nhật tồn kho."; }
        }, writesInvoice: true, settlement: true);
    }

    [RelayCommand]
    private void DongChiTiet()
    {
        if (IsQrOpen)
            TransferQr = null;
        else if (!IsBusy)
            IsDetailsOpen = false;
    }
}
