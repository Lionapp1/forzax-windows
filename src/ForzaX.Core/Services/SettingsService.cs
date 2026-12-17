using System.Text.Json;
using ForzaX.Core.Models;

namespace ForzaX.Core.Services;

/// <summary>Ayarları %LOCALAPPDATA%\forzaX\settings.json dosyasında saklar.</summary>
public sealed class SettingsService
{
    private readonly string _path;
    private readonly object _gate = new();

    public AppSettings Current { get; }

    public string FilePath => _path;

    public SettingsService(string dataDir)
    {
        Directory.CreateDirectory(dataDir);
        _path = Path.Combine(dataDir, "settings.json");
        Current = Load();
    }

    private AppSettings Load()
    {
        try
        {
            if (!File.Exists(_path)) return new AppSettings();
            var json = File.ReadAllText(_path);
            return JsonSerializer.Deserialize<AppSettings>(json, JsonFile.Options) ?? new AppSettings();
        }
        catch (Exception ex) when (ex is IOException or JsonException or UnauthorizedAccessException)
        {
            return new AppSettings();
        }
    }

    public void Save()
    {
        lock (_gate)
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
                var json = JsonSerializer.Serialize(Current, JsonFile.Options);
                var temp = _path + ".tmp";
                File.WriteAllText(temp, json);
                File.Move(temp, _path, overwrite: true);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                // Ayar yazılamasa da uygulama çalışmaya devam eder.
            }
        }
    }

    public void Update(Action<AppSettings> change)
    {
        lock (_gate)
        {
            change(Current);
        }
        Save();
    }
}
