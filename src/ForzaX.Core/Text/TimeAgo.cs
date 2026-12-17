using System.Globalization;

namespace ForzaX.Core.Text;

/// <summary>"5 dk önce" gibi göreli zaman metinleri üretir.</summary>
public static class TimeAgo
{
    public static string Format(DateTimeOffset value, DateTimeOffset? now = null)
    {
        var reference = now ?? DateTimeOffset.Now;
        var diff = reference - value;

        if (diff < TimeSpan.Zero) diff = TimeSpan.Zero;

        if (diff.TotalSeconds < 60) return "az önce";
        if (diff.TotalMinutes < 60) return $"{(int)diff.TotalMinutes} dk önce";
        if (diff.TotalHours < 24) return $"{(int)diff.TotalHours} sa önce";
        if (diff.TotalDays < 7) return $"{(int)diff.TotalDays} gün önce";

        var local = value.ToLocalTime();
        return local.ToString("d MMM", TurkishText.Culture);
    }

    /// <summary>Geri sayım metni: "2 gün 4 saat" / "18 dk 05 sn".</summary>
    public static string Countdown(DateTimeOffset target, DateTimeOffset? now = null)
    {
        var diff = target - (now ?? DateTimeOffset.Now);
        if (diff <= TimeSpan.Zero) return "Başladı";

        if (diff.TotalDays >= 1)
            return $"{(int)diff.TotalDays} gün {diff.Hours} saat";

        if (diff.TotalHours >= 1)
            return $"{diff.Hours} sa {diff.Minutes:00} dk";

        return $"{diff.Minutes} dk {diff.Seconds:00} sn";
    }
}
