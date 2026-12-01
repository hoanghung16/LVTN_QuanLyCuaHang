using System.Text;

namespace LVTN_HoangHung.Validation;

// Lưu nhãn ưu đãi trong ghi_chu hiện có; không thay đổi loai_km hoặc schema.
public static class PromotionAudienceCodec
{
    private const string SpecialPrefix = "@SHOP_AUDIENCE_V1:";
    private const string NotesPrefix = "@SHOP_NOTES_V1:\n";
    private const string AllProductsPrefix = "@SHOP_ALL_PRODUCTS_V1:\n";

    public static string Encode(string audience, string notes, bool allProducts = false)
    {
        string encoded;
        if (string.IsNullOrWhiteSpace(audience))
            encoded = notes.StartsWith(SpecialPrefix, StringComparison.Ordinal) || notes.StartsWith(NotesPrefix, StringComparison.Ordinal) ||
                notes.StartsWith(AllProductsPrefix.TrimEnd('\n'), StringComparison.Ordinal)
                ? NotesPrefix + notes : notes;
        else encoded = SpecialPrefix + Convert.ToBase64String(Encoding.UTF8.GetBytes(audience.Trim())) + "\n" + notes;
        return allProducts ? AllProductsPrefix + encoded : encoded;
    }

    public static (string Audience, string Notes, bool AllProducts) Decode(string? stored)
    {
        var text = stored ?? "";
        if (text == AllProductsPrefix.TrimEnd('\r', '\n')) return ("", "", true);
        var allProducts = text.StartsWith(AllProductsPrefix, StringComparison.Ordinal);
        if (allProducts) text = text[AllProductsPrefix.Length..];
        if (text.StartsWith(NotesPrefix, StringComparison.Ordinal)) return ("", text[NotesPrefix.Length..], allProducts);
        if (!text.StartsWith(SpecialPrefix, StringComparison.Ordinal)) return ("", text, allProducts);
        var end = text.IndexOf('\n');
        if (end < 0) end = text.Length;
        try
        {
            var audience = new UTF8Encoding(false, true).GetString(Convert.FromBase64String(text[SpecialPrefix.Length..end].TrimEnd('\r')));
            if (audience.Length is < 1 or > 60 || audience.Any(char.IsControl)) return ("", text, allProducts);
            return (audience, end == text.Length ? "" : text[(end + 1)..], allProducts);
        }
        catch (Exception ex) when (ex is FormatException or DecoderFallbackException) { return ("", text, allProducts); }
    }
}
