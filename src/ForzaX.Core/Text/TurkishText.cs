using System.Globalization;

namespace ForzaX.Core.Text;

/// <summary>Türkçe metin ve tarih biçimlendirme yardımcıları.</summary>
public static class TurkishText
{
    public static CultureInfo Culture { get; } = CreateCulture();

    private static CultureInfo CreateCulture()
    {
        try
        {
            return CultureInfo.GetCultureInfo("tr-TR");
        }
        catch (CultureNotFoundException)
        {
            return CultureInfo.InvariantCulture;
        }
    }

    public static string Lower(string? value) =>
        (value ?? string.Empty).ToLower(Culture);

    public static bool ContainsIgnoreCase(string? haystack, string needle) =>
        Lower(haystack).Contains(Lower(needle), StringComparison.Ordinal);

    public static string FormatDateTime(DateTimeOffset value)
    {
        var local = value.ToLocalTime();
        return local.ToString("d MMMM yyyy, dddd HH:mm", Culture);
    }

    public static string FormatShortDateTime(DateTimeOffset value)
    {
        var local = value.ToLocalTime();
        return local.ToString("d MMM, HH:mm", Culture);
    }

    public static string FormatTime(DateTimeOffset value) =>
        value.ToLocalTime().ToString("HH:mm", Culture);

    public static string FormatDay(DateTimeOffset value)
    {
        var local = value.ToLocalTime();
        return local.ToString("d MMMM dddd", Culture);
    }
}
