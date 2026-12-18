namespace ForzaX.Core.Models;

/// <summary>Pozisyon adlarını Türkçe gruplara çevirir.</summary>
public static class Positions
{
    public static (string Group, string Label) Map(string? position)
    {
        var value = (position ?? "").ToLowerInvariant();

        if (value.Contains("keeper")) return ("Kaleci", "Kaleci");
        if (value.Contains("defend") || value.Contains("back")) return ("Defans", "Defans");
        if (value.Contains("midfield")) return ("Orta Saha", "Orta Saha");
        if (value.Contains("forward") || value.Contains("attack") || value.Contains("striker") || value.Contains("wing"))
            return ("Forvet", "Forvet");
        if (value.Contains("manager") || value.Contains("coach")) return ("Diğer", "Teknik Direktör");

        return ("Diğer", string.IsNullOrWhiteSpace(position) ? "Oyuncu" : position!);
    }
}
