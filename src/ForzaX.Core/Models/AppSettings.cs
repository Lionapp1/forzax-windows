namespace ForzaX.Core.Models;

/// <summary>Kullanıcı ayarları; %LOCALAPPDATA%\forzaX\settings.json içinde tutulur.</summary>
public sealed class AppSettings
{
    /// <summary>Haber otomatik yenileme aralığı (dakika). 0 = kapalı.</summary>
    public int AutoRefreshMinutes { get; set; } = 2;

    /// <summary>Açılışta yeni sürüm kontrolü yapılsın mı?</summary>
    public bool CheckUpdatesOnStartup { get; set; } = true;
}
