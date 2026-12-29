using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LVTN_HoangHung.Items;
using LVTN_HoangHung.Validation;
using System.Collections.ObjectModel;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel;
using System.Globalization;

namespace LVTN_HoangHung.ViewModels;

public partial class PurchaseManagementViewModel
{
    private sealed record LineInput(string Quantity, string Price);
    private readonly Dictionary<int, LineInput> pendingLineInputs = new();
    private bool loadingLineInput;
    public ObservableCollection<PurchaseLineItem> Lines { get; } = new();

    public ICollectionView LinesView { get; }

    [ObservableProperty] private string lineSearch = "";
    [ObservableProperty] private PurchaseLineItem? selectedLine;
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(RequiredCodeCount))]
    [NotifyDataErrorInfo]
    [CustomValidation(typeof(PurchaseFieldValidation), nameof(PurchaseFieldValidation.KiemTraTruong))] private string quantityInput = "1";
    [ObservableProperty]
    [NotifyDataErrorInfo]
    [CustomValidation(typeof(PurchaseFieldValidation), nameof(PurchaseFieldValidation.KiemTraTruong))] private string priceInput = "0";
    public bool CanUpdateLine => CanEdit && SelectedLine is not null;
    public string RequiredCodeCount => PurchaseFieldValidation.ThuDocSoLuong(QuantityInput, out var count)
        ? count.ToString(CultureInfo.InvariantCulture) : "—";
    public long TotalQuantity => Lines.Sum(x => (long)x.Quantity);
    public string QuantityText => $"{TotalQuantity} sản phẩm";
    public string LinesSummary => $"{Lines.Count} mã hàng · {TotalQuantity} sản phẩm";
    public string TotalText => PurchaseLineItem.DinhDangTien(Lines.Sum(x => x.Total));
    public string PriceWarning => Lines.Any(x => x.Price == 0) ? "Có dòng đơn giá 0 đ. Hãy kiểm tra trước khi xác nhận." : "";
    public bool HasPendingCodes => saved.Status == "NHAP" && Lines.Any(l => !string.IsNullOrWhiteSpace(l.CodeInput));
    partial void OnLineSearchChanged(string value) => LinesView.Refresh();

    partial void OnSelectedLineChanged(PurchaseLineItem? value)
    {
        var input = value != null && pendingLineInputs.TryGetValue(value.VariantId, out var pending)
            ? pending : value == null ? new LineInput("1", "0") : LayDuLieuDongHang(value);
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
        if (LayLoiDongDangNhap() is { } error)
            Feedback = error;
        CapNhatTongCong();
    }

    partial void OnQuantityInputChanged(string value)
    {
        ValidateProperty(PriceInput, nameof(PriceInput));
        GhiNhoDuLieuDongHang();
    }

    partial void OnPriceInputChanged(string value) => GhiNhoDuLieuDongHang();
    private static LineInput LayDuLieuDongHang(PurchaseLineItem line) => new(
        line.Quantity.ToString(CultureInfo.InvariantCulture), line.Price.ToString("0.##", CultureInfo.GetCultureInfo("vi-VN")));

    private void GhiNhoDuLieuDongHang()
    {
        if (loadingLineInput || SelectedLine == null)
            return;
        pendingLineInputs[SelectedLine.VariantId] = new LineInput(QuantityInput, PriceInput);
        CapNhatTongCong();
        OnPropertyChanged(nameof(HasChanges));
    }

    private static string? DocDuLieuDongHang(LineInput input, out int quantity, out decimal price)
    {
        quantity = 0;
        price = 0;
        if (PurchaseFieldValidation.LayLoiSoLuong(input.Quantity) is { } error)
            return error;
        PurchaseFieldValidation.ThuDocSoLuong(input.Quantity, out quantity);
        if (!PurchaseFieldValidation.ThuDocGia(input.Price, out price))
            return "Đơn giá không hợp lệ. Ví dụ: 22.000.000 hoặc 22000000,50.";
        return PurchaseValidation.KiemTraDongNhap(quantity, price);
    }

    private string? LayLoiDongDangNhap()
    {
        foreach (var line in Lines)
            if (pendingLineInputs.TryGetValue(line.VariantId, out var input) && DocDuLieuDongHang(input, out _, out _) is { } error)
                return $"Dòng BT{line.VariantId:D3}: {error}";
        return null;
    }

    private PurchaseLineItem? pendingRemoval;

    [RelayCommand]
    private void BoDongHang(PurchaseLineItem? line)
    {
        if (!CanEdit || line is null)
            return;
        if (!string.IsNullOrWhiteSpace(line.CodeInput))
        {
            pendingRemoval = line;
            Dialog = "discard";
            return;
        }
        XoaDongHang(line);
    }

    private void XoaDongHang(PurchaseLineItem line)
    {
        if (SelectedLine == line)
            SelectedLine = null;
        var index = Lines.IndexOf(line);
        if (index < 0) return;
        var receipt = saved;
        pendingLineInputs.Remove(line.VariantId, out var input);
        Lines.RemoveAt(index);
        Feedback = $"Đã bỏ BT{line.VariantId:D3} khỏi phiếu nhập. Thay đổi chưa được lưu.";
        Notices.PhatThongBao(NoticeKind.Info, Feedback, () =>
        {
            if (!CanEdit || HasDialog || receipt != saved || Lines.Any(x => x.VariantId == line.VariantId))
            {
                Notices.PhatThongBao(NoticeKind.Warning, "Phiếu nhập đã thay đổi. Kiểm tra các dòng trước khi thêm lại.");
                return;
            }
            if (input != null) pendingLineInputs[line.VariantId] = input;
            LineSearch = "";
            Lines.Insert(Math.Min(index, Lines.Count), line);
            SelectedLine = line;
            CapNhatTongCong();
            Feedback = $"Đã khôi phục dòng BT{line.VariantId:D3} trên phiếu nháp.";
            Notices.PhatThongBao(NoticeKind.Info, Feedback);
        });
        CapNhatTongCong();
    }

    [RelayCommand]
    private void CapNhatDongHang()
    {
        if (ApDungDuLieuDongHang())
        {
            Feedback = "Đã cập nhật dòng. Phiếu chưa được lưu.";
            Notices.PhatThongBao(NoticeKind.Info, Feedback);
        }
    }

    private bool ApDungDuLieuDongHang()
    {
        if (!CanUpdateLine || SelectedLine is null)
            return false;
        if (DocDuLieuDongHang(new LineInput(QuantityInput, PriceInput), out var quantity, out var price) is { } error)
        {
            Feedback = error;
            Notices.PhatThongBao(NoticeKind.Warning, error);
            return false;
        }
        var line = SelectedLine.SaoChepVoiSoLuongVaGia(quantity, price);
        pendingLineInputs.Remove(line.VariantId);
        Lines[Lines.IndexOf(SelectedLine)] = line;
        SelectedLine = line;
        CapNhatTongCong();
        return true;
    }

    // Kiểm tra toàn bộ trước khi áp dụng, kể cả dòng đã bị ẩn bởi tìm kiếm.
    private bool ApDungTatCaDongHang()
    {
        var replacements = new List<(int Index, PurchaseLineItem Line)>();
        for (var index = 0; index < Lines.Count; index++)
        {
            var line = Lines[index];
            if (!pendingLineInputs.TryGetValue(line.VariantId, out var input))
                continue;
            if (DocDuLieuDongHang(input, out var quantity, out var price) is { } error)
            {
                LineSearch = "";
                SelectedLine = line;
                Feedback = $"Dòng BT{line.VariantId:D3}: {error}";
                Notices.PhatThongBao(NoticeKind.Warning, Feedback);
                return false;
            }
            replacements.Add((index, line.SaoChepVoiSoLuongVaGia(quantity, price)));
        }
        var selectedId = SelectedLine?.VariantId;
        pendingLineInputs.Clear();
        foreach (var (index, line) in replacements)
            Lines[index] = line;
        SelectedLine = Lines.FirstOrDefault(x => x.VariantId == selectedId);
        CapNhatTongCong();
        return true;
    }
}
