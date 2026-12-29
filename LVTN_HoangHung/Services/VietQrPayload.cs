using System.Globalization;
using QRCoder;

namespace LVTN_HoangHung.Services;

public static class VietQrPayload
{
    internal static byte[] TaoAnh(string bankBin, string accountNumber, decimal amount, string description) =>
        PngByteQRCodeHelper.GetQRCode(TaoNoiDungVietQR(bankBin, accountNumber, amount, description),
            QRCodeGenerator.ECCLevel.M, 6);

    public static string? KiemTraNguoiNhan(string bankBin, string accountNumber)
    {
        if (bankBin is not { Length: 6 } || !bankBin.All(char.IsAsciiDigit))
            return "Mã BIN ngân hàng phải gồm 6 chữ số.";
        if (accountNumber is not { Length: >= 1 and <= 19 } || !accountNumber.All(char.IsAsciiLetterOrDigit))
            return "Số tài khoản phải gồm 1–19 chữ số hoặc chữ cái không dấu, không có khoảng trắng.";
        return null;
    }

    public static string? KiemTraHopLe(string bankBin, string accountNumber, decimal amount, string description)
    {
        if (KiemTraNguoiNhan(bankBin, accountNumber) is { } error) return error;
        if (amount is <= 0 or > 9_999_999_999_999m || !decimal.IsInteger(amount))
            return "Số tiền VietQR phải là số nguyên dương và có tối đa 13 chữ số.";
        if (string.IsNullOrWhiteSpace(description) || description.Length > 25 ||
            description.Any(c => !char.IsAsciiLetterOrDigit(c) && c is not (' ' or '-')))
            return "Nội dung VietQR cần 1–25 ký tự, chỉ gồm chữ không dấu, số, khoảng trắng hoặc dấu gạch ngang.";
        return null;
    }

    public static string TaoNoiDungVietQR(string bankBin, string accountNumber, decimal amount, string description)
    {
        if (KiemTraHopLe(bankBin, accountNumber, amount, description) is { } error)
            throw new ArgumentException(error);

        // NAPAS QR IBFT, chuyển nhanh đến tài khoản. Trường 62.08 là nội dung chuyển tiền.
        var recipient = TaoTruong("00", bankBin) + TaoTruong("01", accountNumber);
        var napas = TaoTruong("00", "A000000727") + TaoTruong("01", recipient) + TaoTruong("02", "QRIBFTTA");
        var data = TaoTruong("00", "01") + TaoTruong("01", "12") + TaoTruong("38", napas)
            + TaoTruong("53", "704") + TaoTruong("54", amount.ToString("0", CultureInfo.InvariantCulture))
            + TaoTruong("58", "VN") + TaoTruong("62", TaoTruong("08", description)) + "6304";
        return data + TinhCrc16(data).ToString("X4", CultureInfo.InvariantCulture);
    }

    private static string TaoTruong(string id, string value) =>
        id + value.Length.ToString("D2", CultureInfo.InvariantCulture) + value;

    // CRC-16/CCITT-FALSE tính trên chuỗi ASCII đến hết mã và độ dài trường CRC (6304).
    private static ushort TinhCrc16(string data)
    {
        ushort crc = 0xFFFF;
        foreach (var c in data)
        {
            crc ^= (ushort)(c << 8);
            for (int bit = 0; bit < 8; bit++)
                crc = (ushort)((crc << 1) ^ ((crc & 0x8000) != 0 ? 0x1021 : 0));
        }
        return crc;
    }
}
