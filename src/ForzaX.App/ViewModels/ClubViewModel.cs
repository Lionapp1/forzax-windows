using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ForzaX.Core.Models;
using ForzaX.Core.Services;
using ForzaX.Core.Text;

namespace ForzaX.ViewModels;

/// <summary>Kulüp sayfası: kadro keşfi ve transfer gündemi.</summary>
public partial class ClubViewModel : ObservableObject
{
    private static readonly string[] TransferKeywords =
    {
        "transfer", "imza", "bonservis", "anlaşma", "anlasma", "kiralık", "kiralik",
        "sözleşme", "sozlesme", "ayrılık", "ayrilik", "kanca", "istedi", "hedef",
        "takip", "geldi", "gidiyor", "rotasyon", "opsiyon"
    };

    private readonly SquadService _squad;
    private readonly NewsService _news;
    private readonly List<Player> _allPlayers = new();

    public string[] PositionFilters { get; } = { "Tümü", "Kaleci", "Defans", "Orta Saha", "Forvet" };
    public ObservableCollection<Player> Players { get; } = new();
    public ObservableCollection<NewsItem> TransferNews { get; } = new();

    [ObservableProperty] private bool _isLoading;
    [ObservableProperty] private bool _hasError;
    [ObservableProperty] private string? _errorMessage;
    [ObservableProperty] private string _squadCountText = "";
    [ObservableProperty] private string _lastUpdatedText = "";
    [ObservableProperty] private int _positionIndex;
    [ObservableProperty] private string _searchText = "";
    [ObservableProperty] private bool _hasTransferNews;

    public ClubViewModel(SquadService squad, NewsService news)
    {
        _squad = squad;
        _news = news;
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
            var squadTask = _squad.GetSquadAsync(force);
            var newsTask = _news.GetNewsAsync(force);
            await Task.WhenAll(squadTask, newsTask);

            var squad = await squadTask;
            var news = await newsTask;

            _allPlayers.Clear();
            _allPlayers.AddRange(squad.Players);

            SquadCountText = _allPlayers.Count == 0 ? "" : $"{_allPlayers.Count} oyuncu";
            LastUpdatedText = squad.UpdatedAt == DateTimeOffset.MinValue
                ? ""
                : $"Son güncelleme: {TurkishText.FormatTime(squad.UpdatedAt)}";
            ApplyFilters();

            TransferNews.Clear();
            foreach (var item in news.Items.Where(IsTransferRelated).Take(10))
                TransferNews.Add(item);
            HasTransferNews = TransferNews.Count > 0;

            if (_allPlayers.Count == 0)
            {
                HasError = true;
                ErrorMessage = "Kadro yüklenemedi. İnternet bağlantını kontrol et.";
            }
        }
        catch (Exception)
        {
            HasError = true;
            ErrorMessage = "Kulüp verileri yüklenemedi. İnternet bağlantını kontrol et.";
        }
        finally
        {
            IsLoading = false;
        }
    }

    public void SetPositionIndex(int index)
    {
        if (index >= 0) PositionIndex = index;
    }

    public void SetSearch(string text) => SearchText = text;

    partial void OnPositionIndexChanged(int value) => ApplyFilters();

    partial void OnSearchTextChanged(string value) => ApplyFilters();

    private void ApplyFilters()
    {
        IEnumerable<Player> filtered = _allPlayers;

        if (PositionIndex > 0 && PositionIndex < PositionFilters.Length)
            filtered = filtered.Where(p => p.PositionGroup == PositionFilters[PositionIndex]);

        if (!string.IsNullOrWhiteSpace(SearchText))
        {
            var query = SearchText.Trim();
            filtered = filtered.Where(p =>
                TurkishText.ContainsIgnoreCase(p.Name, query)
                || TurkishText.ContainsIgnoreCase(p.Country, query)
                || TurkishText.ContainsIgnoreCase(p.Position, query));
        }

        Players.Clear();
        foreach (var player in filtered) Players.Add(player);
    }

    private static bool IsTransferRelated(NewsItem item) =>
        TransferKeywords.Any(keyword => TurkishText.ContainsIgnoreCase(item.Title, keyword));
}
