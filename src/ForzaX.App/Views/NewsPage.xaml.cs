using ForzaX.Core.Models;
using ForzaX.ViewModels;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Navigation;

namespace ForzaX.Views;

public sealed partial class NewsPage : Page
{
    public NewsViewModel ViewModel { get; }

    public NewsPage()
    {
        ViewModel = new NewsViewModel(App.Services.News, App.Services.Editorial, DispatcherQueue);
        InitializeComponent();
    }

    protected override void OnNavigatedTo(NavigationEventArgs e)
    {
        base.OnNavigatedTo(e);
        ViewModel.StartAutoRefresh(App.Services.Settings.Current.AutoRefreshMinutes);
        _ = ViewModel.LoadAsync();
    }

    protected override void OnNavigatedFrom(NavigationEventArgs e)
    {
        base.OnNavigatedFrom(e);
        ViewModel.StopAutoRefresh();
    }

    private void FilterBar_SelectionChanged(SelectorBar sender, SelectorBarSelectionChangedEventArgs args)
    {
        var text = (sender.SelectedItem as SelectorBarItem)?.Text;
        ViewModel.SelectedFilterIndex = text switch
        {
            "Kulüp" => 1,
            "Basın" => 2,
            _ => 0
        };
    }

    private void SearchBox_TextChanged(AutoSuggestBox sender, AutoSuggestBoxTextChangedEventArgs args)
    {
        if (args.Reason == AutoSuggestionBoxTextChangeReason.UserInput)
            ViewModel.SearchText = sender.Text;
    }

    private void NewsList_ItemClick(object sender, ItemClickEventArgs e)
    {
        if (e.ClickedItem is NewsItem item)
            Frame.Navigate(typeof(NewsDetailPage), item);
    }

    private void Hero_Tapped(object sender, TappedRoutedEventArgs e)
    {
        if (ViewModel.Hero is NewsItem item)
            Frame.Navigate(typeof(NewsDetailPage), item);
    }

    private void Digest_Tapped(object sender, TappedRoutedEventArgs e)
    {
        if (ViewModel.LatestDigest is Core.Models.EditorialDigest digest)
            Frame.Navigate(typeof(EditorialPage), digest);
    }
}
