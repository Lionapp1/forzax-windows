using ForzaX.Core.Models;
using ForzaX.Core.Text;
using Microsoft.UI.Text;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Documents;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;
using Microsoft.UI.Xaml.Navigation;
using Windows.System;
using Windows.UI.Text;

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

        if (!string.IsNullOrWhiteSpace(item.ImageUrl)
            && Uri.TryCreate(item.ImageUrl, UriKind.Absolute, out var imageUri))
        {
            HeroBrush.ImageSource = new BitmapImage { UriSource = imageUri };
        }

        _ = LoadArticleAsync(item);
    }

    private async Task LoadArticleAsync(NewsItem item)
    {
        ReadingRing.IsActive = true;
        ReadingRing.Visibility = Visibility.Visible;

        try
        {
            var article = await App.Services.Reader.GetArticleAsync(item.Url, item.Title);

            if (HeroBrush.ImageSource is null
                && !string.IsNullOrWhiteSpace(article.ImageUrl)
                && Uri.TryCreate(article.ImageUrl, UriKind.Absolute, out var imageUri))
            {
                HeroBrush.ImageSource = new BitmapImage { UriSource = imageUri };
            }

            ArticleText.Blocks.Clear();

            if (article.HasContent)
            {
                foreach (var block in article.Blocks) AddBlock(block);
                SummaryText.Visibility = Visibility.Collapsed;
            }
            else
            {
                ShowFallback(item.Summary);
            }
        }
        catch (Exception)
        {
            ShowFallback(item.Summary);
        }
        finally
        {
            ReadingRing.IsActive = false;
            ReadingRing.Visibility = Visibility.Collapsed;
        }
    }

    private void ShowFallback(string? summary)
    {
        if (!string.IsNullOrWhiteSpace(summary))
        {
            SummaryText.Text = summary;
            SummaryText.Visibility = Visibility.Visible;
        }
        ReadErrorBar.IsOpen = true;
    }

    private void AddBlock(ArticleBlock block)
    {
        var run = new Run { Text = block.Text };
        var paragraph = new Paragraph();

        switch (block.Kind)
        {
            case ArticleBlockKind.Heading:
                run.FontSize = 21;
                run.FontWeight = FontWeights.SemiBold;
                paragraph.Margin = new Thickness(0, 16, 0, 10);
                break;
            case ArticleBlockKind.Quote:
                run.FontSize = 16;
                run.FontStyle = FontStyle.Italic;
                run.Foreground = new SolidColorBrush(Windows.UI.Color.FromArgb(255, 107, 100, 103));
                paragraph.Margin = new Thickness(16, 4, 0, 18);
                break;
            default:
                run.FontSize = 17;
                paragraph.Margin = new Thickness(0, 0, 0, 16);
                break;
        }

        paragraph.Inlines.Add(run);
        ArticleText.Blocks.Add(paragraph);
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
