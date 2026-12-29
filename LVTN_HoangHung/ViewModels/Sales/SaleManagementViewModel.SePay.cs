using CommunityToolkit.Mvvm.ComponentModel;
using LVTN_HoangHung.Configuration;
using LVTN_HoangHung.Items;
using LVTN_HoangHung.Services;

namespace LVTN_HoangHung.ViewModels;

public partial class SaleManagementViewModel
{
    [ObservableProperty] private string sePayMessage = "";
    private int nextPayment;

    internal async Task DoiChieuSePayAsync(SePayClient client, StoreSettings settings, CancellationToken ct)
    {
        if (!settings.SePayEnabled) { SePayMessage = ""; return; }
        if (IsBusy || NeedsReview || IsAddOpen || Notices.LoadError != null || ct.IsCancellationRequested) return;
        var form = CheckoutForm;
        if (IsDialogOpen)
        {
            if (form?.SePayAmount is not decimal amount || form.Recipient != settings) return;
            var code = form.TransferDescription;
            try
            {
                var result = await client.TimGiaoDichAsync(settings, code, amount, ct);
                if (ct.IsCancellationRequested || CheckoutForm != form || form.TransferDescription != code ||
                    form.SePayAmount != amount) return;
                if (result != null) form.NhanKetQuaSePay(code, amount, result);
                else form.SePayStatus = form.IsFinance ? "SePay chưa báo có khoản trả trước."
                    : "SePay chưa báo có. Để trống mã để tiếp tục đối chiếu sau khi lưu.";
            }
            catch (InvalidOperationException ex)
            {
                if (form.TransferDescription == code && form.SePayAmount == amount) form.SePayStatus = ex.Message;
            }
            return;
        }

        // Luân phiên các khoản đã lưu, kể cả sau khi mở lại trang hoặc khởi động lại ứng dụng.
        var pending = allHistory.Where(x => x.Status == "CHO_THANH_TOAN")
            .SelectMany(invoice => invoice.Payments.Where(p => SePayClient.LaKhoanCho(settings, invoice.Id, p)),
                (invoice, payment) => (invoice, payment)).ToList();
        if (pending.Count == 0) { SePayMessage = ""; return; }
        nextPayment %= pending.Count;
        var (invoice, payment) = pending[nextPayment++];
        SePayReceipt? receipt;
        try
        {
            receipt = await client.TimGiaoDichAsync(settings, payment.Reference!, payment.Amount, ct);
        }
        catch (InvalidOperationException ex)
        {
            SePayMessage = $"{invoice.Code} · {ex.Message}";
            return;
        }
        if (ct.IsCancellationRequested || IsBusy || IsDialogOpen || IsAddOpen || NeedsReview ||
            !allHistory.Contains(invoice)) return;
        if (receipt == null)
        {
            SePayMessage = $"SePay · Đang chờ {pending.Count} khoản";
            return;
        }

        // Chỉ khóa giao diện lúc ghi. SQL kiểm tra lại phiên bản hóa đơn và mã ngân hàng.
        IsBusy = true;
        try
        {
            var updated = await repository.CapNhatThanhToanAsync(invoice.Id, invoice.Fingerprint, payment.Id,
                PaymentItem.Success, receipt.Reference, receipt.ReceivedAt);
            if (persisted.Id == updated.Id && !IsEditable) NapHoaDon(updated);
            if (ViewedInvoice?.Id == updated.Id) ViewedInvoice = updated;
            CapNhatLichSuHoaDon(updated);
            SePayMessage = "";
            Notice = $"SePay · {updated.Code} · {updated.StatusText} · {updated.PaymentSummary}";
            OperationSucceeded?.Invoke(Notice);
            try { allVariants = await repository.TaiBienTheAsync(); LocBienThe(); }
            catch (Exception ex) { Notices.BaoLoiTaiDuLieu(ex, TaiDuLieuAsync, saved: true); }
        }
        catch (Data.Repositories.CommitUnknownException ex)
        {
            reviewingSettlement = true;
            PendingId = ex.Id;
            await DoiChieuHoaDonChoXuLyAsync();
        }
        catch (Exception)
        {
            SePayMessage = $"SePay · Chưa xác nhận {invoice.Code}. Tải lại để kiểm tra hóa đơn và mã giao dịch.";
        }
        finally { IsBusy = false; }
    }
}
