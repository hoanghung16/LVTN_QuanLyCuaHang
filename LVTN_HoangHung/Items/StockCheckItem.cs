using LVTN_HoangHung.Validation;

namespace LVTN_HoangHung.Items;

public enum StockAction { Register, Missing, Found }

public sealed record StockDevice(string Code, string Status, bool Reserved, bool HasSource);

public sealed record StockComparison(int VariantId, int Scanned, IReadOnlySet<string> Missing, IReadOnlyList<string> Extra)
{
    public string Summary => $"Đã quét {Scanned}   ·   Khớp {Scanned - Extra.Count}   ·   Chưa quét {Missing.Count}   ·   Ngoài danh sách tồn {Extra.Count}"
        + (Missing.Count == 0 ? "" : $"\nChưa quét: {string.Join(", ", Missing)}")
        + (Extra.Count == 0 ? "" : $"\nNgoài danh sách tồn: {string.Join(", ", Extra)}");
}

public sealed record StockCheckItem(int Id, string Name, DeviceKind Kind, int Stock, List<StockDevice> Devices)
{
    public string Configuration { get; init; } = "";
    public IEnumerable<StockDevice> InStock => Devices.Where(d => d.Status == "TON_KHO");
    public int Difference => Stock - InStock.Count();
    public string Label => $"BT{Id:D3} · {Name} · {Configuration} · Tồn {Stock} · Có mã {InStock.Count()}";

    public StockComparison DoiChieu(string input)
    {
        var scanned = string.IsNullOrWhiteSpace(input) ? new List<string>() : DeviceCodes.TachMa(input, Kind, allowLegacy: true);
        var expected = InStock.Select(d => d.Code).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var extra = scanned.Where(code => !expected.Contains(code)).ToList();
        expected.ExceptWith(scanned);
        return new StockComparison(Id, scanned.Count, expected, extra);
    }

    public IEnumerable<StockDevice> LayThietBiCanDieuChinh(StockAction action, StockComparison? comparison = null)
    {
        if (comparison != null && (comparison.VariantId != Id || action != StockAction.Missing))
            return [];
        return action switch
        {
            StockAction.Missing => InStock.Where(d => comparison == null || comparison.Missing.Contains(d.Code)),
            StockAction.Found => Devices.Where(d => d.Status == "THAT_LAC"),
            _ => []
        };
    }
}
