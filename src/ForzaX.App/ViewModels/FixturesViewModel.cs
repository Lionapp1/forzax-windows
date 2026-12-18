using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ForzaX.Core.Models;
using ForzaX.Core.Services;
using ForzaX.Core.Text;
using Microsoft.UI.Dispatching;

namespace ForzaX.ViewModels;

/// <summary>Fikstür, sonuçlar, geri sayım ve otomatik yenileme.</summary>
public partial class FixturesViewModel : ObservableObject
{
    private readonly FixtureService _fixtures;
    private readonly DispatcherQueue _dispatcher;
    private DispatcherQueueTimer? _refreshTimer;
    private DispatcherQueueTimer? _countdownTimer;

    public ObservableCollection<Fixture> Results { get; } = new();

    [ObservableProperty] private bool _isLoading;
    [ObservableProperty] private bool _hasError;
    [ObservableProperty] private string? _errorMessage;
    [ObservableProperty] private bool _hasNextMatch;
    [ObservableProperty] private Fixture? _nextMatch;
    [ObservableProperty] private string _countdownText = "";
    [ObservableProperty] private string _nextMatchDateText = "";
    [ObservableProperty] private string _lastUpdatedText = "";
    [ObservableProperty] private string _formText = "";
    [ObservableProperty] private bool _hasResults;
    [ObservableProperty] private string _playedText = "0";
    [ObservableProperty] private string _winsText = "0";
    [ObservableProperty] private string _drawsText = "0";
    [ObservableProperty] private string _lossesText = "0";
    [ObservableProperty] private string _goalsText = "0 - 0";

    public FixturesViewModel(FixtureService fixtures, DispatcherQueue dispatcher)
    {
        _fixtures = fixtures;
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
            var result = await _fixtures.GetFixturesAsync(force);

            NextMatch = result.Upcoming.FirstOrDefault();
            HasNextMatch = NextMatch is not null;
            NextMatchDateText = NextMatch is null ? "" : TurkishText.FormatDateTime(NextMatch.Kickoff);

            Results.Clear();
            foreach (var fixture in result.Results) Results.Add(fixture);
            HasResults = Results.Count > 0;

            FormText = result.Results.Count == 0
                ? ""
                : "Son 5: " + string.Join(" · ", result.Results.Take(5).Select(f => f.ResultLetter).Reverse());

            var played = result.Results.Where(f => f.HasScore).ToList();
            PlayedText = played.Count.ToString();
            WinsText = played.Count(f => f.ResultLetter == "G").ToString();
            DrawsText = played.Count(f => f.ResultLetter == "B").ToString();
            LossesText = played.Count(f => f.ResultLetter == "M").ToString();
            GoalsText = $"{played.Sum(f => f.GalatasarayScore ?? 0)} - {played.Sum(f => f.OpponentScore ?? 0)}";

            LastUpdatedText = result.UpdatedAt == DateTimeOffset.MinValue
                ? ""
                : $"Son güncelleme: {TurkishText.FormatTime(result.UpdatedAt)}";

            if (result.Upcoming.Count == 0 && result.Results.Count == 0)
            {
                HasError = true;
                ErrorMessage = "Fikstür yüklenemedi. İnternet bağlantını kontrol et.";
            }

            UpdateCountdown();
            StartCountdown();
        }
        catch (Exception)
        {
            HasError = true;
            ErrorMessage = "Fikstür yüklenemedi. İnternet bağlantını kontrol et.";
        }
        finally
        {
            IsLoading = false;
        }
    }

    public void StartTimers()
    {
        StartCountdown();

        _refreshTimer ??= _dispatcher.CreateTimer();
        _refreshTimer.Interval = TimeSpan.FromMinutes(5);
        _refreshTimer.Tick += async (_, _) => await LoadAsync();
        _refreshTimer.Start();
    }

    public void StopTimers()
    {
        _refreshTimer?.Stop();
        _refreshTimer = null;
        _countdownTimer?.Stop();
        _countdownTimer = null;
    }

    private void StartCountdown()
    {
        if (_countdownTimer is not null) return;

        _countdownTimer = _dispatcher.CreateTimer();
        _countdownTimer.Interval = TimeSpan.FromSeconds(1);
        _countdownTimer.Tick += (_, _) => UpdateCountdown();
        _countdownTimer.Start();
    }

    private void UpdateCountdown()
    {
        CountdownText = NextMatch is null ? "" : TimeAgo.Countdown(NextMatch.Kickoff);
    }
}
