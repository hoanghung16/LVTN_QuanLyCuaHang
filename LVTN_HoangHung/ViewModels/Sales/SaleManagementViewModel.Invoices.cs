using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LVTN_HoangHung.Items;

namespace LVTN_HoangHung.ViewModels;

public partial class SaleManagementViewModel
{
    private SaleInvoiceItem persisted = new();
    [ObservableProperty] private SalePaymentForm? checkoutForm;
    private (string Fingerprint, SalePaymentForm Form)? interruptedPayment;

    private SalePaymentForm? LayLaiThanhToan(SaleInvoiceItem invoice)
    {
        var saved = interruptedPayment;
        interruptedPayment = null;
        return saved is { } previous && previous.Fingerprint == invoice.Fingerprint &&
            previous.Form.Recipient == settings.Current ? previous.Form : null;
    }

    private string? expected;
    public bool IsEditable => persisted.Status == "NHAP";
    public bool CanSave => CanEdit && !HasPendingLine && SelectedCustomer is { Id: > 0 } && Lines.Count > 0;
    public string SaveHint => !IsEditable ? $"Hóa đơn {InvoiceStatus.ToLowerInvariant()}. Không thể sửa."
        : IsEditingLine ? "Cập nhật hoặc hủy sửa dòng hàng trước khi lưu."
        : SelectedCustomer is not { Id: > 0 } ? "Chọn hoặc thêm khách hàng để lưu hóa đơn."
        : Lines.Count == 0 ? "Thêm sản phẩm vào hóa đơn."
        : PendingSerials.Count > 0 || !string.IsNullOrWhiteSpace(SerialInput) ? "Hoàn tất dòng có mã đang quét trước khi lưu."
        : RequiresPromotionSelection ? "Chọn lại hoặc bỏ khuyến mãi trước khi thanh toán."
        : interruptedPayment is { } saved && saved.Fingerprint == expected && !HasChanges &&
          saved.Form.Recipient == settings.Current ? "Bấm Thanh toán để mở lại mã QR vừa đóng."
        : "Lưu nháp giữ mã thiết bị. Tồn kho chỉ giảm khi thanh toán.";
    public bool CanCheckout => CanSave && !RequiresPromotionSelection;
    public bool CanCancel => CanEdit && persisted.Id != 0;
    public bool CanPrint => IsPageEnabled && persisted.CanPrint;
    public bool HasPendingTransfer => persisted.Status == "CHO_THANH_TOAN" &&
        persisted.Payments.Any(p => p.IsBank && p.Pending);
    public string InvoiceTitle => persisted.Code;
    public string InvoiceCustomer => string.IsNullOrWhiteSpace(persisted.CustomerPhone)
        ? persisted.CustomerName : $"{persisted.CustomerName} · {persisted.CustomerPhone}";
    public string InvoiceStatus => persisted.StatusText;
    public string InvoiceSubtitle => persisted.Id == 0 ? "Chưa lưu · Số hóa đơn tự sinh khi lưu" : persisted.DateText;
    public bool HasChanges => HasPendingLine ||
        (persisted.Id == 0 ? Lines.Count > 0 || SelectedCustomer?.Id > 0 : LayDuLieuHoaDon().Fingerprint != expected);

    public SaleInvoiceItem LayDuLieuHoaDon() => new()
    {
        Id = persisted.Id,
        Date = persisted.Date, ConfirmedAt = persisted.ConfirmedAt,
        SellerId = persisted.SellerId, SellerName = persisted.SellerName,
        Status = persisted.Status,
        Payments = persisted.Payments.ToList(),
        CustomerId = SelectedCustomer?.Id > 0 ? SelectedCustomer.Id : null,
        CustomerName = SelectedCustomer?.Name ?? "Chưa có thông tin khách hàng",
        CustomerPhone = SelectedCustomer?.Phone ?? "",
        Lines = Lines.Select(x => x.SaoChep()).ToList()
    };

    private void NapHoaDon(SaleInvoiceItem invoice)
    {
        persisted = invoice;
        OnPropertyChanged(nameof(InvoiceCustomer));
        expected = invoice.Id == 0 ? null : invoice.Fingerprint;
        replacingLines = true;
        try
        {
            Lines.Clear();
            foreach (var line in invoice.Lines)
                Lines.Add(line.SaoChep());
        }
        finally
        {
            replacingLines = false;
        }
        selectedPromotionIds.Clear();
        foreach (var program in invoice.Lines.SelectMany(x => x.Promotions))
            selectedPromotionIds.Add(program.Id);
        CapNhatDanhSachKhuyenMai();
        SelectedCustomer = Customers.FirstOrDefault(x => x.Id == invoice.CustomerId);
        CustomerSearchText = SelectedCustomer?.Display ?? "";
        IsCustomerSearchOpen = false;
        DatLaiBieuMauDongHang();
    }

    [RelayCommand]
    private void TaoHoaDonMoi()
    {
        if (!IsPageEnabled)
            return;
        Task KhoiTaoHoaDonAsync()
        {
            NapHoaDon(new());
            SelectedTab = 0;
            Error = "";
            Notice = "Hóa đơn mới chưa được lưu. Chọn khách hàng và thêm sản phẩm để bắt đầu.";
            return Task.CompletedTask;
        }
        if (HasChanges && IsEditable)
            HoiXacNhan("Tạo hóa đơn mới", "Bỏ các thay đổi chưa lưu và tạo hóa đơn mới?", "Bỏ thay đổi", KhoiTaoHoaDonAsync, true);
        else
            _ = KhoiTaoHoaDonAsync();
    }

    private async Task GhiHoaDonNhapAsync()
    {
        var creating = persisted.Id == 0;
        var saved = await repository.LuuAsync(LayDuLieuHoaDon(), expected, "NHAP");
        NapHoaDon(saved);
        CapNhatLichSuHoaDon(saved);
        var result = creating ? $"Đã thêm hóa đơn nháp {saved.Code} thành công." : $"Đã cập nhật hóa đơn nháp {saved.Code}.";
        Notice = result + (RequiresPromotionSelection
            ? " Đã giữ nguyên tiền giảm cũ. Hãy chọn lại ưu đãi trước khi thanh toán."
            : " Tồn kho chưa bị trừ.");
    }

    [RelayCommand]
    private async Task LuuHoaDonNhapAsync()
    {
        if (!CanSave)
            return;
        await ThucHienAsync("Không thể lưu hóa đơn nháp", async () =>
        {
            await GhiHoaDonNhapAsync();
            OperationSucceeded?.Invoke(Notice);
        }, writesInvoice: true);
    }

    [RelayCommand]
    private async Task ThanhToanAsync()
    {
        if (!CanSave)
            return;
        if (RequiresPromotionSelection)
        {
            BaoLoi("Chưa thể thanh toán", "Hãy tích chọn lại khuyến mãi hoặc xác nhận không áp dụng khuyến mãi ở khung hóa đơn trước khi thanh toán.");
            return;
        }
        await ThucHienAsync("Không thể lưu nháp để thanh toán", async () =>
        {
            // Lưu trước để mọi lần xác nhận đều dựa trên một mã hóa đơn bền vững.
            await GhiHoaDonNhapAsync();
            SalePaymentForm form;
            try
            {
                form = LayLaiThanhToan(persisted) ??
                    new(persisted.Total, await new Data.Repositories.FinanceCompanyRepository().TaiDuLieuAsync(true),
                        invoiceCode: persisted.Code, recipient: settings.Current);
            }
            catch (Exception ex)
            {
                var reason = PageFeedback.MoTaLoiCoSoDuLieu(ex) ?? "Kiểm tra kết nối cơ sở dữ liệu.";
                BaoLoi("Đã lưu nháp, chưa thanh toán", $"Đã lưu {persisted.Code} nhưng chưa tải được đối tác. {reason} Mở lại thanh toán trên chính hóa đơn này.");
                return;
            }
            CheckoutForm = form;
            HoiXacNhan(
                "Xác nhận thanh toán",
                $"{InvoiceTitle} · {SelectedCustomer?.Name}\n{LineSummary} · Giảm {DiscountText}",
                "Lưu thanh toán",
                async () =>
            {
                await ThucHienAsync("Không thể hoàn tất thanh toán", async () =>
                {
                    var draft = LayDuLieuHoaDon();
                    draft.Payments = form.Rows;
                    var result = await repository.LuuAsync(draft, expected, "DA_XAC_NHAN");
                    NapHoaDon(result);
                    CapNhatLichSuHoaDon(result);
                    var completed = result.Paid ? $"Đã thanh toán {result.Code} · {result.TotalText}"
                        : $"{result.Code} · {result.StatusText} · {(result.CanPrint ? "Có thể giao hàng" : "Chưa giao hàng")} · {result.PaymentSummary}";
                    Notice = completed;
                    // Làm mới số tồn hiển thị; lỗi đọc không đảo ngược kết quả bán đã ghi.
                    try
                    {
                        allVariants = await repository.TaiBienTheAsync();
                        LocBienThe();
                        OperationSucceeded?.Invoke(completed);
                    }
                    catch (Exception ex)
                    {
                        System.Diagnostics.Debug.WriteLine(ex);
                        Notice = $"{completed} Hãy bấm Tải lại để cập nhật tồn kho.";
                        Notices.BaoLoiTaiDuLieu(ex, TaiDuLieuAsync, saved: true);
                    }
                }, writesInvoice: true);
            });
        }, writesInvoice: true);
    }

    [RelayCommand]
    private void HuyHoaDon()
    {
        if (!CanCancel)
            return;
        HoiXacNhan(
            "Xác nhận hủy hóa đơn nháp",
            $"Hủy {InvoiceTitle}? Hóa đơn sẽ không thể tiếp tục chỉnh sửa. Tồn kho không thay đổi. Các thay đổi chưa lưu sẽ được bỏ.",
            "Hủy hóa đơn",
            async () =>
        {
            await ThucHienAsync("Không thể hủy hóa đơn", async () =>
            {
                var result = await repository.LuuAsync(persisted, expected, "DA_HUY");
                NapHoaDon(result);
                CapNhatLichSuHoaDon(result);
                Notice = $"Đã hủy hóa đơn nháp {result.Code}. Tồn kho không thay đổi.";
                OperationSucceeded?.Invoke(Notice);
            }, writesInvoice: true);
        }, true);
    }

    [ObservableProperty, NotifyPropertyChangedFor(nameof(NeedsReview))]
    private int pendingId;
    public bool NeedsReview => PendingId > 0;

    [RelayCommand]
    private async Task KiemTraKetQuaAsync()
    {
        if (IsBusy || !NeedsReview) return;
        IsBusy = true;
        try { await DoiChieuHoaDonChoXuLyAsync(); }
        finally { IsBusy = false; }
    }

    private async Task DoiChieuHoaDonChoXuLyAsync()
    {
        try
        {
            allHistory = await repository.TaiLichSuAsync();
            LocLichSuHoaDon();
            var row = allHistory.FirstOrDefault(x => x.Id == PendingId);
            if (row != null && (!reviewingSettlement || persisted.Id == row.Id) && (row.Status != "NHAP" || row.Fingerprint != expected))
                NapHoaDon(row);
            Notice = row == null ? $"Chưa thấy hóa đơn số {PendingId}. Giỏ hàng vẫn được giữ."
                : $"Đã đối chiếu {row.Code} · {row.StatusText}. Hãy kiểm tra trước khi tiếp tục.";
            PendingId = 0;
            reviewingSettlement = false;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine(ex);
            Notice = $"Chưa rõ kết quả hóa đơn số {PendingId}. Kết nối lại và bấm Kiểm tra kết quả.";
        }
    }
}
