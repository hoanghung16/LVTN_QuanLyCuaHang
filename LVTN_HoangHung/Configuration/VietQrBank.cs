namespace LVTN_HoangHung.Configuration;

public sealed record VietQrBank(string Bin, string Name)
{
    // Ngân hàng hỗ trợ chuyển khoản từ https://api.vietqr.io/v2/banks.
    // Lưu mã BIN để thứ tự hiển thị không làm thay đổi ngân hàng đã chọn.
    public static IReadOnlyList<VietQrBank> All { get; } =
    [
        new("", "Không dùng VietQR"),
        new("970425", "ABBANK"),
        new("970416", "ACB"),
        new("970405", "Agribank"),
        new("970409", "BacABank"),
        new("970438", "BaoVietBank"),
        new("970418", "BIDV"),
        new("546034", "CAKE"),
        new("970444", "CBBank"),
        new("422589", "CIMB"),
        new("970446", "COOPBANK"),
        new("970431", "Eximbank"),
        new("970437", "HDBank"),
        new("970434", "IndovinaBank"),
        new("668888", "KBank"),
        new("970452", "KienLongBank"),
        new("970463", "KookminHCM"),
        new("970462", "KookminHN"),
        new("970449", "LPBank"),
        new("970422", "MBBank"),
        new("970414", "MBV"),
        new("970426", "MSB"),
        new("970428", "NamABank"),
        new("970419", "NCB"),
        new("970448", "OCB"),
        new("970430", "PGBank"),
        new("970412", "PVcomBank"),
        new("970403", "Sacombank"),
        new("970400", "SaigonBank"),
        new("970429", "SCB"),
        new("970440", "SeABank"),
        new("970443", "SHB"),
        new("970424", "ShinhanBank"),
        new("970407", "Techcombank"),
        new("963388", "Timo"),
        new("970423", "TPBank"),
        new("546035", "Ubank"),
        new("970441", "VIB"),
        new("970427", "VietABank"),
        new("970433", "VietBank"),
        new("970454", "VietCapitalBank"),
        new("970436", "Vietcombank"),
        new("970415", "VietinBank"),
        new("970432", "VPBank"),
        new("970457", "Woori")
    ];

    public static string LayTenNganHang(string bin) =>
        string.IsNullOrEmpty(bin) ? "" : All.FirstOrDefault(bank => bank.Bin == bin)?.Name ?? "";
}
