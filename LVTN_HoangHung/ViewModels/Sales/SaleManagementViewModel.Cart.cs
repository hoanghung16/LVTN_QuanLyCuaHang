using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LVTN_HoangHung.Items;
using LVTN_HoangHung.Validation;
using System.Collections.ObjectModel;

namespace LVTN_HoangHung.ViewModels;

public partial class SaleManagementViewModel
{
    private List<SaleVariantItem> allVariants = new();
    private bool replacingLines;
    private SaleLineItem? editingLine;
    public ObservableCollection<SaleVariantItem> Variants { get; } = new();
    public ObservableCollection<SaleLineItem> Lines { get; } = new();
    public ObservableCollection<string> PendingSerials { get; } = new();
    public ObservableCollection<string> Brands { get; } = new() { "Tất cả thương hiệu" };
    public ObservableCollection<string> Categories { get; } = new() { "Tất cả danh mục" };
    [ObservableProperty] private SaleVariantItem? selectedVariant;
    [ObservableProperty] private string searchText = "";
    [ObservableProperty] private string selectedBrand = "Tất cả thương hiệu";
    [ObservableProperty] private string selectedCategory = "Tất cả danh mục";
    [ObservableProperty] private string serialInput = "";

    public IReadOnlyList<SaleWarrantyOption> WarrantyOptions { get; } = new[]
    {
        new SaleWarrantyOption(0, "Không bảo hành"), new(3, "3 tháng"), new(6, "6 tháng"), new(12, "12 tháng"), new(24, "24 tháng")
    };

    [ObservableProperty] private int? selectedWarrantyMonths = 12;
    [ObservableProperty] private string quantityText = "1";
    [ObservableProperty] private string scanMessage = "";

    public bool IsEditingLine => editingLine != null;
    public bool CanChangeLines => CanEdit && !IsEditingLine;
    private bool HasPendingLine => IsEditingLine || PendingSerials.Count > 0 || !string.IsNullOrWhiteSpace(SerialInput);
    public bool CanChooseVariant => CanEdit && !HasPendingLine;
    public bool CanReload => IsPageEnabled && !HasPendingLine;
    public bool HasSelection => SelectedVariant != null;
    public bool NeedsSerial => SelectedVariant?.RequiresSerial == true;
    public bool NeedsQuantity => SelectedVariant is { RequiresSerial: false };
    public string PendingSummary => $"Đã quét: {PendingSerials.Count} thiết bị";
    public string SubtotalText => SaleInvoiceItem.DinhDangTien(Lines.Sum(x => x.Quantity * x.Price));
    public string DiscountText => SaleInvoiceItem.DinhDangTien(Lines.Sum(x => x.Discount));
    public string TotalText => SaleInvoiceItem.DinhDangTien(Lines.Sum(x => x.Total));
    public string LineSummary => $"{Lines.Count} dòng hàng · {Lines.Sum(x => x.Quantity)} sản phẩm";
    partial void OnSerialInputChanged(string value) => CapNhatTrangThai();

    partial void OnSelectedVariantChanged(SaleVariantItem? oldValue, SaleVariantItem? newValue)
    {
        if (!applying && oldValue != null && HasPendingLine && oldValue.Id != newValue?.Id)
        {
            applying = true;
            SelectedVariant = oldValue;
            applying = false;
            BaoLoi("Không thể đổi biến thể", "Hãy hoàn tất dòng hàng hoặc xóa các mã đang nhập trước khi đổi sản phẩm.");
            return;
        }
        ScanMessage = "";
        QuantityText = "1";
        SelectedWarrantyMonths = Lines.FirstOrDefault(x => x.VariantId == newValue?.Id)?.WarrantyMonths ?? 12;
        CapNhatTrangThai();
    }

    partial void OnSearchTextChanged(string value) => LocBienThe();
    partial void OnSelectedBrandChanged(string value) => LocBienThe();
    partial void OnSelectedCategoryChanged(string value) => LocBienThe();

    private void LocBienThe()
    {
        var selectedId = SelectedVariant?.Id;
        var selected = allVariants.FirstOrDefault(x => x.Id == selectedId);
        var warranty = SelectedWarrantyMonths;
        var quantity = QuantityText;
        var key = SaleValidation.TaoKhoaTimKiem(SearchText);
        applying = true;
        Variants.Clear();
        foreach (var row in allVariants.Where(x => (SelectedBrand == "Tất cả thương hiệu" || x.Brand == SelectedBrand) &&
            (SelectedCategory == "Tất cả danh mục" || x.Category == SelectedCategory) &&
            SaleValidation.TaoKhoaTimKiem(x.Name + x.Description).Contains(key)))
            Variants.Add(row);
        // Không để việc lọc làm mất biến thể đang có danh sách mã chưa thêm.
        if (HasPendingLine && selected != null && !Variants.Contains(selected))
            Variants.Insert(0, selected);
        SelectedVariant = selected != null && Variants.Contains(selected) ? selected : null;
        if (SelectedVariant != null)
        {
            SelectedWarrantyMonths = warranty;
            QuantityText = quantity;
        }
        applying = false;
    }

    [RelayCommand]
    private void DatLaiBoLoc()
    {
        if (!CanChooseVariant) return;
        SearchText = "";
        SelectedBrand = Brands[0];
        SelectedCategory = Categories[0];
    }

    [RelayCommand]
    private void DieuChinhSoLuong(string direction)
    {
        if (!CanEdit || !NeedsQuantity || !int.TryParse(QuantityText, out var current)) return;
        var inCart = Lines.Where(x => x.VariantId == SelectedVariant!.Id && x != editingLine).Sum(x => x.Quantity);
        var limit = Math.Min(SelectedVariant!.Stock - inCart, 1_000_000);
        if (direction == "+" && current >= 0 && current < limit) QuantityText = (current + 1).ToString();
        if (direction == "-" && current > 1) QuantityText = (current - 1).ToString();
    }

    [RelayCommand]
    private async Task QuetSeriAsync()
    {
        if (!CanEdit || SelectedVariant is not { RequiresSerial: true } variant)
            return;
        await ThucHienAsync("Không thể nhận mã", async () =>
        {
            var otherLines = Lines.Where(x => x != editingLine);
            var existing = otherLines.SelectMany(x => x.Serials).Concat(PendingSerials);
            var codes = DeviceCodes.TachMa(SerialInput, DeviceKind.Serial, existing, allowLegacy: true);
            var inCart = otherLines.Where(x => x.VariantId == variant.Id).Sum(x => x.Quantity);
            if (inCart + PendingSerials.Count + codes.Count > variant.Stock)
                throw new InvalidOperationException($"Chỉ còn {variant.Stock} sản phẩm.");
            for (var i = 0; i < codes.Count; i++)
            {
                try { await repository.KiemTraSeriAsync(codes[i], variant.Id, persisted.Id); }
                catch (InvalidOperationException ex)
                {
                    throw new InvalidOperationException($"Dòng {i + 1} ({codes[i]}): {ex.Message}", ex);
                }
            }
            foreach (var code in codes) PendingSerials.Add(code);
            ScanMessage = $"Đã nhận {codes.Count} mã cho BT{variant.Id:D3}.";
            SerialInput = "";
        });
    }

    [RelayCommand]
    private void BoSeri(string? serial)
    {
        if (!CanEdit || serial == null || !PendingSerials.Remove(serial)) return;
        ScanMessage = $"Đã bỏ một mã. Còn {PendingSerials.Count} mã chờ thêm vào hóa đơn.";
    }

    [RelayCommand]
    private void XoaDanhSachSeri()
    {
        if (!CanEdit) return;
        if (PendingSerials.Count == 0 && SerialInput.Length == 0)
        {
            ScanMessage = "Chưa có mã để xóa. Nhập hoặc quét sê-ri để tiếp tục.";
            Notices.PhatThongBao(NoticeKind.Info, ScanMessage);
            return;
        }
        var invoice = persisted;
        var variant = SelectedVariant;
        var edit = editingLine;
        var serials = PendingSerials.ToArray();
        var input = SerialInput;
        PendingSerials.Clear();
        SerialInput = "";
        ScanMessage = "Đã xóa danh sách mã đang quét.";
        Notices.PhatThongBao(NoticeKind.Info, ScanMessage, () =>
        {
            if (!CanEdit || invoice != persisted || variant != SelectedVariant || edit != editingLine || PendingSerials.Count != 0 ||
                SerialInput.Length != 0 || Lines.Where(line => line != editingLine).SelectMany(line => line.Serials).Intersect(serials, StringComparer.OrdinalIgnoreCase).Any())
            {
                Notices.PhatThongBao(NoticeKind.Warning, "Hóa đơn hoặc danh sách mã đã thay đổi. Kiểm tra và quét lại mã cần thêm.");
                return;
            }
            foreach (var serial in serials) PendingSerials.Add(serial);
            SerialInput = input;
            ScanMessage = "Đã khôi phục danh sách mã đang quét.";
            Notices.PhatThongBao(NoticeKind.Info, ScanMessage);
        });
    }

    [RelayCommand]
    private void ThemDongHang()
    {
        if (!CanEdit || SelectedVariant is not { } variant)
            return;
        const string title = "Không thể thêm vào hóa đơn";
        if (!string.IsNullOrWhiteSpace(SerialInput))
        {
            BaoLoi(title, "Nhấn Enter hoặc Kiểm tra để nhận mã đang nhập trước.");
            return;
        }
        int quantity;
        if (variant.RequiresSerial)
            quantity = PendingSerials.Count;
        else if (!int.TryParse(QuantityText, out quantity))
        {
            BaoLoi(title, "Số lượng phải là số nguyên từ 1 đến 1.000.000.");
            return;
        }
        if (quantity is < 1 or > 1000000)
        {
            BaoLoi(title, variant.RequiresSerial ? "Hãy quét ít nhất một sê-ri." : "Số lượng phải từ 1 đến 1.000.000.");
            return;
        }
        var existing = Lines.FirstOrDefault(x => x.VariantId == variant.Id && x != editingLine);
        if ((long)quantity + (existing?.Quantity ?? 0) > variant.Stock)
        {
            BaoLoi(title, $"Tổng số lượng vượt tồn kho ({variant.Stock}).");
            return;
        }
        if (SelectedWarrantyMonths is not (0 or 3 or 6 or 12 or 24))
        {
            BaoLoi(title, "Hãy chọn thời hạn bảo hành.");
            return;
        }
        if (existing != null && existing.WarrantyMonths != SelectedWarrantyMonths)
        {
            BaoLoi(title, "Sản phẩm đã có trong hóa đơn với thời hạn bảo hành khác. Hãy sửa dòng hàng để đổi thời hạn cho toàn bộ số lượng.");
            return;
        }
        var combined = quantity + (existing?.Quantity ?? 0);
        var promotions = LayKhuyenMaiHienTai(variant);
        var line = new SaleLineItem
        {
            VariantId = variant.Id,
            Name = variant.Name,
            Description = variant.Description,
            RequiresSerial = variant.RequiresSerial,
            SkipPromotions = promotions.Count == 0,
            Quantity = combined,
            Price = variant.Price,
            Discount = promotions.Sum(x => x.UnitDiscount) * combined,
            Promotions = promotions,
            WarrantyMonths = SelectedWarrantyMonths,
            Serials = (existing?.Serials ?? new()).Concat(PendingSerials).ToList()
        };
        if (editingLine != null)
            Lines[Lines.IndexOf(editingLine)] = line;
        else if (existing == null)
            Lines.Add(line);
        else
            Lines[Lines.IndexOf(existing)] = line;
        Notice = IsEditingLine ? $"Đã cập nhật {variant.Name}." : $"Đã thêm {quantity} {variant.Name} vào hóa đơn.";
        DatLaiBieuMauDongHang();
    }

    private void DatLaiBieuMauDongHang()
    {
        editingLine = null;
        PendingSerials.Clear();
        SerialInput = "";
        SelectedVariant = null;
        CapNhatTrangThai();
    }

    [RelayCommand]
    private void HuySuaDongHang()
    {
        if (!CanEdit || !IsEditingLine) return;
        DatLaiBieuMauDongHang();
        Notice = "Đã giữ nguyên dòng hàng.";
    }

    [RelayCommand]
    private void BoDongHang(SaleLineItem? line)
    {
        if (!CanChangeLines || line == null) return;
        var index = Lines.IndexOf(line);
        if (index < 0) return;
        var invoice = persisted;
        var selectedOffers = selectedPromotionIds.ToArray();
        Lines.RemoveAt(index);
        Notice = $"Đã bỏ {line.Name} khỏi hóa đơn. Thay đổi chưa được lưu.";
        Notices.PhatThongBao(NoticeKind.Info, Notice, () =>
        {
            if (!CanChangeLines || invoice != persisted || !selectedPromotionIds.SetEquals(selectedOffers) ||
                Lines.Any(x => x.VariantId == line.VariantId) ||
                PendingSerials.Count != 0 || SerialInput.Length != 0)
            {
                Notices.PhatThongBao(NoticeKind.Warning, "Hóa đơn đã thay đổi. Hãy kiểm tra và thêm lại sản phẩm.");
                return;
            }
            Lines.Insert(Math.Min(index, Lines.Count), line);
            Notice = $"Đã khôi phục {line.Name}. Kiểm tra khuyến mãi trước khi lưu.";
            Notices.PhatThongBao(NoticeKind.Info, Notice);
        });
    }

    [RelayCommand]
    private void SuaDongHang(SaleLineItem? line)
    {
        if (!CanChangeLines || line == null || !Lines.Contains(line))
            return;
        if (PendingSerials.Count > 0 || !string.IsNullOrWhiteSpace(SerialInput))
        {
            BaoLoi("Không thể sửa dòng hàng", "Hãy thêm hoặc xóa danh sách sê-ri đang nhập trước khi sửa dòng hàng.");
            return;
        }
        var variant = allVariants.FirstOrDefault(x => x.Id == line.VariantId);
        if (variant == null)
        {
            BaoLoi("Không thể sửa dòng hàng", "Biến thể đã ngừng kinh doanh. Hãy xóa dòng hàng này.");
            return;
        }
        if (!Variants.Contains(variant)) DatLaiBoLoc();
        SelectedVariant = variant;
        editingLine = line;
        QuantityText = line.Quantity.ToString();
        SelectedWarrantyMonths = line.WarrantyMonths;
        foreach (var serial in line.Serials)
            PendingSerials.Add(serial);
        CapNhatTrangThai();
        Notice = "Đang sửa dòng hàng. Bấm Cập nhật để áp dụng thay đổi.";
    }
}
