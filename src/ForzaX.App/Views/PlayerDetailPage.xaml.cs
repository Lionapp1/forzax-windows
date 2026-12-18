using ForzaX.Core.Models;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media.Imaging;
using Microsoft.UI.Xaml.Navigation;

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

        AlternateText.Text = player.AlternateName ?? "";
        AlternateText.Visibility = string.IsNullOrWhiteSpace(player.AlternateName)
            ? Visibility.Collapsed
            : Visibility.Visible;

        TeamText.Text = player.MetaText;
        PositionPill.Text = player.PositionText;
        NationalityPill.Text = string.IsNullOrWhiteSpace(player.Nationality)
            ? "Milliyet bilinmiyor"
            : player.Nationality!;

        StatusPill.Text = player.Status ?? "";
        StatusPillBorder.Visibility = string.IsNullOrWhiteSpace(player.Status)
            ? Visibility.Collapsed
            : Visibility.Visible;

        InitialsText.Text = player.Initials;

        if (Uri.TryCreate(player.DetailPhotoUrl, UriKind.Absolute, out var photoUri))
        {
            PhotoImage.Source = new BitmapImage { UriSource = photoUri };
            InitialsText.Visibility = Visibility.Collapsed;
        }
        else
        {
            PhotoImage.Source = null;
            InitialsText.Visibility = Visibility.Visible;
        }

        BirthText.Text = string.IsNullOrWhiteSpace(player.BirthDateText) ? "—" : player.BirthDateText;
        BirthPlaceText.Text = string.IsNullOrWhiteSpace(player.BirthPlace) ? "—" : player.BirthPlace!;
        AgeText.Text = string.IsNullOrWhiteSpace(player.AgeText) ? "—" : player.AgeText;
        HeightText.Text = string.IsNullOrWhiteSpace(player.Height) ? "—" : player.Height!;
        WeightText.Text = string.IsNullOrWhiteSpace(player.Weight) ? "—" : player.Weight!;
        NationalityText.Text = string.IsNullOrWhiteSpace(player.Nationality) ? "—" : player.Nationality!;

        DescriptionText.Text = player.Description
                               ?? (detailsLoading
                                   ? "Biyografi yükleniyor…"
                                   : "Bu oyuncu için biyografi bulunamadı.");

        SetLink(InstagramButton, player.InstagramUrl);
        SetLink(TwitterButton, player.TwitterUrl);
        SetLink(FacebookButton, player.FacebookUrl);
        SetLink(WebsiteButton, player.WebsiteUrl);
        SetLink(EspnButton, player.EspnUrl);
        SetLink(TsdbButton,
            string.IsNullOrWhiteSpace(player.TsdbId) ? null : $"https://www.thesportsdb.com/player/{player.TsdbId}");
    }

    private static void SetLink(HyperlinkButton button, string? url)
    {
        if (!string.IsNullOrWhiteSpace(url) && Uri.TryCreate(url, UriKind.Absolute, out var uri))
        {
            button.NavigateUri = uri;
            button.Visibility = Visibility.Visible;
        }
        else
        {
            button.NavigateUri = null;
            button.Visibility = Visibility.Collapsed;
        }
    }

    private void Back_Click(object sender, RoutedEventArgs e)
    {
        if (Frame.CanGoBack) Frame.GoBack();
    }
}
