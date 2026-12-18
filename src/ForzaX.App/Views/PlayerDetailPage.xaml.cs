using ForzaX.Core.Models;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media.Imaging;
using Microsoft.UI.Xaml.Navigation;
using Windows.System;

namespace ForzaX.Views;

public sealed partial class PlayerDetailPage : Page
{
    private PlayerProfile? _player;

    public PlayerDetailPage()
    {
        InitializeComponent();
    }

    protected override void OnNavigatedTo(NavigationEventArgs e)
    {
        base.OnNavigatedTo(e);
        if (e.Parameter is not PlayerProfile player) return;

        _player = player;
        Show(player, detailsLoading: true);
        _ = LoadDetailsAsync(player);
    }

    private async Task LoadDetailsAsync(PlayerProfile player)
    {
        DetailRing.IsActive = true;
        DetailRing.Visibility = Visibility.Visible;

        try
        {
            var detailed = await App.Services.PlayerSearch.GetDetailsAsync(player);
            _player = detailed;
            Show(detailed, detailsLoading: false);
        }
        catch (Exception)
        {
            Show(player, detailsLoading: false);
        }
        finally
        {
            DetailRing.IsActive = false;
            DetailRing.Visibility = Visibility.Collapsed;
        }
    }

    private void Show(PlayerProfile player, bool detailsLoading)
    {
        NameText.Text = player.Name;
        TeamText.Text = player.MetaText;
        PositionPill.Text = player.PositionText;
        NationalityPill.Text = string.IsNullOrWhiteSpace(player.Nationality) ? "Milliyet bilinmiyor" : player.Nationality!;
        InitialsText.Text = player.Initials;

        PhotoBrush.ImageSource = Uri.TryCreate(player.PhotoUrl, UriKind.Absolute, out var photoUri)
            ? new BitmapImage { UriSource = photoUri }
            : null;

        BirthText.Text = string.IsNullOrWhiteSpace(player.BirthDateText) ? "—" : player.BirthDateText;
        AgeText.Text = string.IsNullOrWhiteSpace(player.AgeText) ? "—" : player.AgeText;
        HeightText.Text = string.IsNullOrWhiteSpace(player.Height) ? "—" : player.Height!;
        WeightText.Text = string.IsNullOrWhiteSpace(player.Weight) ? "—" : player.Weight!;

        DescriptionText.Text = player.Description
                               ?? (detailsLoading ? "Biyografi yükleniyor…" : "Bu oyuncu için biyografi bulunamadı.");

        EspnButton.Tag = player.EspnUrl;
        EspnButton.Visibility = string.IsNullOrWhiteSpace(player.EspnUrl)
            ? Visibility.Collapsed
            : Visibility.Visible;
    }

    private void Back_Click(object sender, RoutedEventArgs e)
    {
        if (Frame.CanGoBack) Frame.GoBack();
    }

    private async void Espn_Click(object sender, RoutedEventArgs e)
    {
        if (EspnButton.Tag is string url && Uri.TryCreate(url, UriKind.Absolute, out var uri))
            await Launcher.LaunchUriAsync(uri);
    }
}
