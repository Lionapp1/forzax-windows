using ForzaX.Core.Models;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Navigation;
using Windows.ApplicationModel.DataTransfer;

namespace ForzaX.Views;

public sealed partial class EditorialPage : Page
{
    private EditorialDigest? _digest;

    public EditorialPage()
    {
        InitializeComponent();
    }

    protected override void OnNavigatedTo(NavigationEventArgs e)
    {
        base.OnNavigatedTo(e);
        if (e.Parameter is not EditorialDigest digest) return;

        _digest = digest;
        TitleText.Text = digest.Title;
        IntroText.Text = digest.Intro;
        GeneratedText.Text = digest.GeneratedAtText;
        EntriesList.ItemsSource = digest.Entries;
        SourcesText.Text = digest.Sources.Count == 0
            ? ""
            : "Kaynaklar: " + string.Join(" · ", digest.Sources);
    }

    private void Back_Click(object sender, RoutedEventArgs e)
    {
        if (Frame.CanGoBack) Frame.GoBack();
    }

    private void Copy_Click(object sender, RoutedEventArgs e)
    {
        if (_digest is null) return;

        var package = new DataPackage();
        package.SetText(_digest.PlainText);
        Clipboard.SetContent(package);

        CopyButton.Content = "Kopyalandı ✓";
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
