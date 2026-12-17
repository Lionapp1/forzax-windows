using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ForzaX.Core.Models;
using ForzaX.Core.Services;
using ForzaX.Core.Text;

namespace ForzaX.ViewModels;

/// <summary>Süper Lig puan durumu.</summary>
public partial class StandingsViewModel : ObservableObject
{
    private readonly StandingsService _standings;

    public ObservableCollection<StandingRow> Rows { get; } = new();

    [ObservableProperty] private bool _isLoading;
    [ObservableProperty] private bool _hasError;
    [ObservableProperty] private string? _errorMessage;
    [ObservableProperty] private string _seasonText = "";
    [ObservableProperty] private string _lastUpdatedText = "";
    [ObservableProperty] private bool _fromCache;

    public StandingsViewModel(StandingsService standings)
    {
        _standings = standings;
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
            var result = await _standings.GetStandingsAsync(force);

            Rows.Clear();
            foreach (var row in result.Rows) Rows.Add(row);

            SeasonText = string.IsNullOrEmpty(result.SeasonLabel) ? "Süper Lig" : $"Süper Lig · {result.SeasonLabel}";
            FromCache = result.FromCache;
            LastUpdatedText = result.UpdatedAt == DateTimeOffset.MinValue
                ? ""
                : $"Son güncelleme: {TurkishText.FormatTime(result.UpdatedAt)}";

            if (result.Rows.Count == 0)
            {
                HasError = true;
                ErrorMessage = "Puan durumu yüklenemedi. İnternet bağlantını kontrol et.";
            }
        }
        catch (Exception)
        {
            HasError = true;
            ErrorMessage = "Puan durumu yüklenemedi. İnternet bağlantını kontrol et.";
        }
        finally
        {
            IsLoading = false;
        }
    }
}
