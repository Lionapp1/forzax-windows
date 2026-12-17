using ForzaX.Core.Models;
using ForzaX.Core.Text;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media.Imaging;
using Microsoft.UI.Xaml.Navigation;
using Windows.System;

namespace ForzaX.Views;

public sealed partial class NewsDetailPage : Page
{
    private NewsItem? _item;

    public NewsDetailPage()
    {
        InitializeComponent();
    }

    protected override void OnNavigatedTo(NavigationEventArgs e)
    {
        base.OnNavigatedTo(e);
        if (e.Parameter is not NewsItem item) return;

        _item = item;
        SourceText.Text = item.Source;
        CategoryText.Text = item.CategoryLabel;
        TimeText.Text = TimeAgo.Format(item.PublishedAt);
        TitleText.Text = item.Title;
        SummaryText.Text = item.Summary ?? "Bu haberin özeti yayınlanmadı. Tamamını kaynak sitede okuyabilirsin.";
        LinkText.Text = item.Url;

        if (!string.IsNullOrWhiteSpace(item.ImageUrl)
            && Uri.TryCreate(item.ImageUrl, UriKind.Absolute, out var imageUri))
        {
            HeroBrush.ImageSource = new BitmapImage { UriSource = imageUri };
        }
    }

    private void Back_Click(object sender, RoutedEventArgs e)
    {
        if (Frame.CanGoBack) Frame.GoBack();
    }

    private async void OpenArticle_Click(object sender, RoutedEventArgs e)
    {
        if (_item is null) return;
        if (Uri.TryCreate(_item.Url, UriKind.Absolute, out var uri))
            await Launcher.LaunchUriAsync(uri);
    }
}
