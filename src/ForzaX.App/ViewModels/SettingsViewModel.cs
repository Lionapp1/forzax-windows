using System.Diagnostics;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ForzaX.Core.Models;
using ForzaX.Helpers;
using Microsoft.UI.Xaml;
using Windows.System;

namespace ForzaX.ViewModels;

/// <summary>Ayarlar: yenileme, güncelleme, önbellek ve hakkında.</summary>
public partial class SettingsViewModel : ObservableObject
{
    private readonly AppServices _services;

    public IReadOnlyList<string> RefreshOptions { get; } = new[] { "Kapalı", "2 dakika", "5 dakika", "10 dakika" };

    [ObservableProperty] private int _refreshIndex;
    [ObservableProperty] private bool _checkUpdatesOnStartup;
    [ObservableProperty] private bool _isChecking;
    [ObservableProperty] private bool _isDownloading;
    [ObservableProperty] private double _downloadProgress;
    [ObservableProperty] private bool _hasUpdate;
    [ObservableProperty] private ReleaseInfo? _availableRelease;
    [ObservableProperty] private string _updateStatus = "Güncellemeleri kontrol etmek için butona bas.";
    [ObservableProperty] private string? _updateNotes;
    [ObservableProperty] private bool _updateFailed;
    [ObservableProperty] private string _cacheStatus = "";

    public string VersionText => $"forzaX {AppInfo.VersionText}";
    public string RepoText => AppInfo.RepoUrl.Replace("https://", "");
    public bool HasNotes => !string.IsNullOrWhiteSpace(UpdateNotes);

    public SettingsViewModel(AppServices services)
    {
        _services = services;
        _refreshIndex = services.Settings.Current.AutoRefreshMinutes switch
        {
            0 => 0,
            5 => 2,
            10 => 3,
            _ => 1
        };
        _checkUpdatesOnStartup = services.Settings.Current.CheckUpdatesOnStartup;
    }

    [RelayCommand]
    private async Task CheckUpdatesAsync()
    {
        if (IsChecking) return;

        IsChecking = true;
        UpdateFailed = false;
        UpdateStatus = "Kontrol ediliyor…";
        try
        {
            var release = await _services.Updates.CheckAsync();
            AvailableRelease = release;
            HasUpdate = release is not null;
            UpdateNotes = release?.Notes;
            UpdateStatus = release is null
                ? "Uygulama güncel."
                : $"Yeni sürüm hazır: {release.VersionText}. İndirip kurabilirsin.";
        }
        catch (Exception)
        {
            UpdateFailed = true;
            UpdateStatus = "Kontrol edilemedi. İnternet bağlantını kontrol et.";
        }
        finally
        {
            IsChecking = false;
        }
    }

    [RelayCommand(CanExecute = nameof(CanInstallUpdate))]
    private async Task InstallUpdateAsync()
    {
        if (AvailableRelease is null || IsDownloading) return;

        IsDownloading = true;
        DownloadProgress = 0;
        UpdateFailed = false;
        UpdateStatus = "Güncelleme indiriliyor…";

        try
        {
            var progress = new Progress<double>(value => DownloadProgress = value);

            // Kurulum varsayılan olarak %LOCALAPPDATA%\Programs\forzaX altına yapılır.
            // Taşınabilir klasörden güncelleniyorsa yeni kurulan EXE başlatılmalı.
            var defaultRoot = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "Programs", "forzaX");
            var restartExe = _services.InstallDir.StartsWith(defaultRoot, StringComparison.OrdinalIgnoreCase)
                ? Path.Combine(_services.InstallDir, "ForzaX.exe")
                : Path.Combine(defaultRoot, "ForzaX.exe");

            var updater = await _services.Updates.DownloadAndStageAsync(
                AvailableRelease, _services.DataDir, _services.InstallDir, "ForzaX.exe", restartExe, progress);

            UpdateStatus = "Güncelleme hazır. Uygulama yeniden başlatılıyor…";

            Process.Start(new ProcessStartInfo
            {
                FileName = "cmd.exe",
                Arguments = $"/c \"{updater}\"",
                UseShellExecute = false,
                CreateNoWindow = true,
                WorkingDirectory = _services.InstallDir
            });

            Application.Current.Exit();
        }
        catch (Exception)
        {
            UpdateFailed = true;
            UpdateStatus = "Güncelleme kurulamadı. Tekrar deneyebilirsin.";
        }
        finally
        {
            IsDownloading = false;
        }
    }

    private bool CanInstallUpdate() => HasUpdate && !IsDownloading;

    [RelayCommand]
    private void ClearCache()
    {
        try
        {
            var count = 0;
            foreach (var file in Directory.EnumerateFiles(_services.DataDir, "*-cache.json"))
            {
                File.Delete(file);
                count++;
            }

            var articles = Path.Combine(_services.DataDir, "articles");
            if (Directory.Exists(articles))
            {
                count += Directory.EnumerateFiles(articles).Count();
                Directory.Delete(articles, recursive: true);
            }

            CacheStatus = count == 0 ? "Temizlenecek önbellek yok." : "Önbellek temizlendi.";
        }
        catch (Exception)
        {
            CacheStatus = "Önbellek temizlenemedi.";
        }
    }

    [RelayCommand]
    private async Task OpenRepoAsync() => await Launcher.LaunchUriAsync(new Uri(AppInfo.RepoUrl));

    [RelayCommand]
    private async Task OpenReleasesAsync() => await Launcher.LaunchUriAsync(new Uri(AppInfo.ReleasesUrl));

    public void SetRefreshIndex(int index)
    {
        if (index < 0 || index == RefreshIndex) return;
        RefreshIndex = index;
    }

    partial void OnRefreshIndexChanged(int value)
    {
        var minutes = value switch { 1 => 2, 2 => 5, 3 => 10, _ => 0 };
        _services.Settings.Update(s => s.AutoRefreshMinutes = minutes);
    }

    partial void OnCheckUpdatesOnStartupChanged(bool value)
        => _services.Settings.Update(s => s.CheckUpdatesOnStartup = value);

    partial void OnHasUpdateChanged(bool value) => InstallUpdateCommand.NotifyCanExecuteChanged();

    partial void OnIsDownloadingChanged(bool value) => InstallUpdateCommand.NotifyCanExecuteChanged();

    partial void OnUpdateNotesChanged(string? value) => OnPropertyChanged(nameof(HasNotes));
}
