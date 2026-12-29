using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LVTN_HoangHung.Items;
using LVTN_HoangHung.Validation;
using System.Collections.ObjectModel;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel;

namespace LVTN_HoangHung.ViewModels;

public partial class PurchaseManagementViewModel
{
    [ObservableProperty] private PurchaseReceiptItem? viewedReceipt;

    public ObservableCollection<PurchaseReceiptItem> History { get; } = new();

    public ICollectionView HistoryView { get; }

    [ObservableProperty] private string historySearch = "";
    [ObservableProperty] private string historyStatus = "Tất cả trạng thái";
    [ObservableProperty] private string historyPaymentFilter = "Tất cả thanh toán";
    [ObservableProperty]
    [NotifyDataErrorInfo]
    [CustomValidation(typeof(PurchaseFieldValidation), nameof(PurchaseFieldValidation.KiemTraTruong))] private DateTime? fromDate;
    [ObservableProperty]
    [NotifyDataErrorInfo]
    [CustomValidation(typeof(PurchaseFieldValidation), nameof(PurchaseFieldValidation.KiemTraTruong))] private DateTime? toDate;
    public string[] StatusFilters { get; } = { "Tất cả trạng thái", "Nháp", "Đã xác nhận", "Đã hủy" };
    public string[] PaymentFilters { get; } = { "Tất cả thanh toán", "Đã thanh toán", "Chưa thanh toán" };
    public bool IsHistoryVisible => !IsEditorOpen;
    partial void OnHistorySearchChanged(string value) => LocLichSuNhapHang();
    partial void OnHistoryStatusChanged(string value) => LocLichSuNhapHang();
    partial void OnHistoryPaymentFilterChanged(string value) => LocLichSuNhapHang();
    partial void OnFromDateChanged(DateTime? value) => LocLichSuNhapHang();
    partial void OnToDateChanged(DateTime? value) => LocLichSuNhapHang();

    private void LocLichSuNhapHang()
    {
        HistoryView.Refresh();
        ValidateProperty(FromDate, nameof(FromDate));
        ValidateProperty(ToDate, nameof(ToDate));
        if (FromDate > ToDate)
            Feedback = "Ngày bắt đầu phải nhỏ hơn hoặc bằng ngày kết thúc.";
        else if (Feedback == "Ngày bắt đầu phải nhỏ hơn hoặc bằng ngày kết thúc.")
            Feedback = "";
    }

    private async Task TaiLaiLichSuNhapHangAsync()
    {
        var rows = await repository.TaiLichSuAsync();
        History.Clear();
        foreach (var row in rows)
            History.Add(row);
    }

    [RelayCommand]
    private void HienLichSuNhapHang()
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
        QuayLaiLichSuNhapHang();
    }

    private void QuayLaiLichSuNhapHang()
    {
        NapPhieuNhap(new PurchaseReceiptItem { Date = DateTime.Today });
        IsEditorOpen = false;
        Feedback = "";
    }

    [RelayCommand]
    private async Task MoPhieuNhapAsync(PurchaseReceiptItem? item)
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
        await MoPhieuTheoMaAsync(item.Id);
    }

    private Task MoPhieuTheoMaAsync(int id) => ThucHienAsync(async () =>
    {
        await TaiLaiNhaCungCapAsync();
        NapPhieuNhap(await repository.TaiDuLieuAsync(id));
        IsEditorOpen = true;
        Feedback = "Đã mở " + Code;
    });

    [RelayCommand]
    private Task XemChiTietPhieuNhapAsync(PurchaseReceiptItem? receipt) => ThucHienAsync(async () =>
    {
        if (receipt == null)
            return;
        ViewedReceipt = await repository.TaiDuLieuAsync(receipt.Id);
        Dialog = "preview";
    });
}
