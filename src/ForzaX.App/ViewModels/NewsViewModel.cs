using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ForzaX.Core.Models;
using ForzaX.Core.Services;
using ForzaX.Core.Text;
using Microsoft.UI.Dispatching;

namespace ForzaX.ViewModels;

/// <summary>Haber akışı: kaynak birleştirme, filtre, arama, otomatik yenileme ve forzaX Özel.</summary>
public partial class NewsViewModel : ObservableObject
{
    private readonly NewsService _news;
    private readonly EditorialService _editorial;
    private readonly DispatcherQueue _dispatcher;
    private readonly List<NewsItem> _all = new();
    private DispatcherQueueTimer? _timer;
    private string _lastSignature = "";

    public ObservableCollection<NewsItem> VisibleItems { get; } = new();
    public ObservableCollection<string> DigestHighlights { get; } = new();

    [ObservableProperty] private bool _isLoading;
    [ObservableProperty] private bool _hasError;
    [ObservableProperty] private string? _errorMessage;
    [ObservableProperty] private bool _hasHero;
    [ObservableProperty] private NewsItem? _hero;
    [ObservableProperty] private string _lastUpdatedText = "";
    [ObservableProperty] private string _countText = "";
    [ObservableProperty] private bool _isEmpty;
    [ObservableProperty] private int _selectedFilterIndex;
    [ObservableProperty] private string _searchText = "";
    [ObservableProperty] private bool _hasDigest;
    [ObservableProperty] private EditorialDigest? _latestDigest;
    [ObservableProperty] private string _digestTitle = "";
    [ObservableProperty] private string _digestIntro = "";
    [ObservableProperty] private string _digestTimeText = "";

    public NewsViewModel(NewsService news, EditorialService editorial, DispatcherQueue dispatcher)
    {
        _news = news;
        _editorial = editorial;
        _dispatcher = dispatcher;
    }

    [RelayCommand]
    private Task RefreshAsync() => LoadAsync(force: true);

    public async Task LoadAsync(bool force = false)
    {
        if (IsLoading) return;

        IsLoading = true;
        HasError = false;
        try
        {
            var result = await _news.GetNewsAsync(force);

            LastUpdatedText = result.UpdatedAt == DateTimeOffset.MinValue
                ? ""
                : $"Son güncelleme: {TurkishText.FormatTime(result.UpdatedAt)}";

            if (result.Items.Count == 0 && result.Errors.Count > 0)
            {
                HasError = true;
                ErrorMessage = "Haberler yüklenemedi. İnternet bağlantını kontrol et.";
            }

            // İçerik değişmediyse listeyi yeniden kurma: akış zıplamasın, kaydırma konumu korunsun.
            var signature = Signature(result.Items);
            if (signature != _lastSignature)
            {
                _lastSignature = signature;
                _all.Clear();
                _all.AddRange(result.Items);
                ApplyFilter();
            }

            RefreshDigest();
        }
        catch (Exception)
        {
            HasError = true;
            ErrorMessage = "Haberler yüklenemedi. İnternet bağlantını kontrol et.";
        }
        finally
        {
            IsLoading = false;
            IsEmpty = VisibleItems.Count == 0 && !HasHero && !IsLoading;
        }
    }

    private void RefreshDigest()
    {
        var digest = _editorial.GetDigest(_all, DateTimeOffset.Now);
        if (digest is null) return;

        var changed = LatestDigest?.GeneratedAt != digest.GeneratedAt;
        LatestDigest = digest;
        HasDigest = true;
        DigestTitle = digest.Title;
        DigestIntro = digest.Intro;
        DigestTimeText = $"forzaX Özel · {digest.GeneratedAtText}";

        if (!changed) return;

        DigestHighlights.Clear();
        foreach (var entry in digest.Entries.Take(3))
            DigestHighlights.Add(entry.Title);
    }

    private static string Signature(IReadOnlyList<NewsItem> items) =>
        $"{items.Count}:{string.Join("|", items.Select(i => i.Id))}";

    public void StartAutoRefresh(int minutes)
    {
        StopAutoRefresh();
        if (minutes <= 0) return;

        _timer = _dispatcher.CreateTimer();
        _timer.Interval = TimeSpan.FromMinutes(minutes);
        _timer.Tick += async (_, _) => await LoadAsync();
        _timer.Start();
    }

    public void StopAutoRefresh()
    {
        _timer?.Stop();
        _timer = null;
    }

    partial void OnSelectedFilterIndexChanged(int value) => ApplyFilter();

    partial void OnSearchTextChanged(string value) => ApplyFilter();

    private void ApplyFilter()
    {
        IEnumerable<NewsItem> filtered = _all;

        if (SelectedFilterIndex == 1) filtered = filtered.Where(i => i.Kind == NewsKind.Club);
        else if (SelectedFilterIndex == 2) filtered = filtered.Where(i => i.Kind == NewsKind.Press);

        if (!string.IsNullOrWhiteSpace(SearchText))
        {
            var query = TurkishText.Lower(SearchText.Trim());
            filtered = filtered.Where(i =>
                TurkishText.Lower(i.Title).Contains(query, StringComparison.Ordinal)
                || TurkishText.Lower(i.Source).Contains(query, StringComparison.Ordinal));
        }

        var list = filtered.ToList();

        Hero = list.FirstOrDefault();
        HasHero = Hero is not null;

        VisibleItems.Clear();
        foreach (var item in list.Skip(1)) VisibleItems.Add(item);

        CountText = list.Count == 0 ? "" : $"{list.Count} haber";
        IsEmpty = list.Count == 0 && !IsLoading;
    }
}
