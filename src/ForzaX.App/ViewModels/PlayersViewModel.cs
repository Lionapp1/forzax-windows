using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ForzaX.Core.Models;
using ForzaX.Core.Services;

namespace ForzaX.ViewModels;

/// <summary>Futbolcu keşfet: kadro, arama ve pozisyon filtresi.</summary>
public partial class PlayersViewModel : ObservableObject
{
    private readonly SquadService _squad;
    private readonly PlayerSearchService _search;
    private List<PlayerProfile> _squadProfiles = new();
    private List<PlayerProfile> _current = new();
    private CancellationTokenSource? _searchCts;

    public string[] PositionFilters { get; } = { "Tümü", "Kaleci", "Defans", "Orta Saha", "Forvet" };
    public ObservableCollection<PlayerProfile> Players { get; } = new();

    [ObservableProperty] private bool _isLoading;
    [ObservableProperty] private bool _isSearching;
    [ObservableProperty] private bool _hasError;
    [ObservableProperty] private string? _errorMessage;
    [ObservableProperty] private string _resultTitle = "Galatasaray Kadrosu";
    [ObservableProperty] private string _resultSubtitle = "";
    [ObservableProperty] private int _positionIndex;
    [ObservableProperty] private bool _hasPlayers;

    public PlayersViewModel(SquadService squad, PlayerSearchService search)
    {
        _squad = squad;
        _search = search;
    }

    [RelayCommand]
    private Task RefreshAsync() => LoadSquadAsync(force: true);

    public async Task LoadSquadAsync(bool force = false)
    {
        if (IsLoading) return;

        IsLoading = true;
        HasError = false;
        try
        {
            var squad = await _squad.GetSquadAsync(force);
            _squadProfiles = squad.Players.Select(MapSquadPlayer).ToList();

            _current = _squadProfiles;
            ResultTitle = "Galatasaray Kadrosu";
            ResultSubtitle = _squadProfiles.Count == 0
                ? "Kadro yüklenemedi."
                : $"{_squadProfiles.Count} oyuncu · ara ya da filtrele";

            if (_squadProfiles.Count == 0)
            {
                HasError = true;
                ErrorMessage = "Kadro yüklenemedi. İnternet bağlantını kontrol et.";
            }

            ApplyFilters();
        }
        catch (Exception)
        {
            HasError = true;
            ErrorMessage = "Kadro yüklenemedi. İnternet bağlantını kontrol et.";
        }
        finally
        {
            IsLoading = false;
        }
    }

    public async Task SearchAsync(string query)
    {
        _searchCts?.Cancel();
        _searchCts = new CancellationTokenSource();
        var ct = _searchCts.Token;

        query = (query ?? "").Trim();

        if (query.Length < 2)
        {
            _current = _squadProfiles;
            ResultTitle = "Galatasaray Kadrosu";
            ResultSubtitle = _squadProfiles.Count == 0
                ? ""
                : $"{_squadProfiles.Count} oyuncu · ara ya da filtrele";
            HasError = false;
            ApplyFilters();
            return;
        }

        IsSearching = true;
        HasError = false;
        try
        {
            var results = await _search.SearchAsync(query, ct);
            if (ct.IsCancellationRequested) return;

            _current = results.ToList();
            ResultTitle = $"“{query}” araması";
            ResultSubtitle = _current.Count == 0
                ? "Sonuç yok. Farklı bir isim dene."
                : $"{_current.Count} futbolcu bulundu";
            ApplyFilters();
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception)
        {
            HasError = true;
            ErrorMessage = "Arama yapılamadı. İnternet bağlantını kontrol et.";
        }
        finally
        {
            IsSearching = false;
        }
    }

    public void SetPositionIndex(int index)
    {
        if (index >= 0) PositionIndex = index;
    }

    partial void OnPositionIndexChanged(int value) => ApplyFilters();

    private void ApplyFilters()
    {
        IEnumerable<PlayerProfile> filtered = _current;

        if (PositionIndex > 0 && PositionIndex < PositionFilters.Length)
            filtered = filtered.Where(p => p.PositionGroup == PositionFilters[PositionIndex]);

        Players.Clear();
        foreach (var player in filtered) Players.Add(player);
        HasPlayers = Players.Count > 0;
    }

    private static PlayerProfile MapSquadPlayer(Player player) => new()
    {
        Id = "squad-" + player.Id,
        Name = player.Name,
        Team = "Galatasaray",
        Nationality = player.Country,
        Position = player.Position,
        PositionGroup = player.PositionGroup,
        Age = player.Age,
        Source = "Galatasaray kadrosu"
    };
}
