using ForzaX.Core.Models;
using ForzaX.Core.Services;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Navigation;

namespace ForzaX.Views;

public sealed partial class EditorialPage : Page
{
    public EditorialPage()
    {
        InitializeComponent();
    }

    protected override void OnNavigatedTo(NavigationEventArgs e)
    {
        base.OnNavigatedTo(e);

        BackButton.Visibility = Frame.CanGoBack ? Visibility.Visible : Visibility.Collapsed;

        if (e.Parameter is EditorialDigest digest)
        {
            Show(digest);
            return;
        }

        var cached = App.Services.Editorial.GetCachedDigest();
        if (cached is not null && DateTimeOffset.Now - cached.GeneratedAt < EditorialService.RefreshInterval)
        {
            Show(cached);
            return;
        }

        _ = RefreshAsync(force: false);
    }

    private void Show(EditorialDigest digest)
    {
        TitleText.Text = digest.Title;
        IntroText.Text = digest.Intro;
        GeneratedText.Text = digest.GeneratedAtText;
        EntriesList.ItemsSource = digest.Entries;
        SourcesText.Text = digest.Sources.Count == 0
            ? ""
            : "Kaynaklar: " + string.Join(" · ", digest.Sources);
    }

    private async Task RefreshAsync(bool force)
    {
        try
        {
            var news = await App.Services.News.GetNewsAsync();
            var digest = App.Services.Editorial.GetDigest(news.Items, DateTimeOffset.Now, force);
            if (digest is not null)
            {
                Show(digest);
            }
            else
            {
                TitleText.Text = "Henüz özel derleme yok";
                IntroText.Text = "Haberler yüklendiğinde derleme otomatik oluşturulur.";
                EntriesList.ItemsSource = null;
            }
        }
        catch (Exception)
        {
            IntroText.Text = "Derleme yenilenemedi. İnternet bağlantını kontrol et.";
        }
    }

    private void Back_Click(object sender, RoutedEventArgs e)
    {
        if (Frame.CanGoBack) Frame.GoBack();
    }

    private void Entry_Tapped(object sender, TappedRoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.DataContext is not EditorialEntry entry) return;

        var item = new NewsItem
        {
            Id = entry.Url,
            Title = entry.Title,
            Summary = entry.Summary,
            Url = entry.Url,
            Source = entry.Sources.Split(", ")[0],
            Kind = NewsKind.Press,
            PublishedAt = entry.PublishedAt
        };

        Frame.Navigate(typeof(NewsDetailPage), item);
    }
}
