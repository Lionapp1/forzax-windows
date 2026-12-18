using ForzaX.Core.Models;
using ForzaX.ViewModels;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Navigation;

namespace ForzaX.Views;

public sealed partial class PlayersPage : Page
{
    private readonly DispatcherQueueTimer _searchTimer;

    public PlayersViewModel ViewModel { get; }

    public PlayersPage()
    {
        ViewModel = new PlayersViewModel(App.Services.Squad, App.Services.PlayerSearch);
        InitializeComponent();

        _searchTimer = DispatcherQueue.CreateTimer();
        _searchTimer.Interval = TimeSpan.FromMilliseconds(650);
        _searchTimer.IsRepeating = false;
        _searchTimer.Tick += (_, _) => _ = ViewModel.SearchAsync(SearchBox.Text);
    }

    protected override void OnNavigatedTo(NavigationEventArgs e)
    {
        base.OnNavigatedTo(e);
        if (ViewModel.Players.Count == 0) _ = ViewModel.LoadSquadAsync();
    }

    private void SearchBox_TextChanged(AutoSuggestBox sender, AutoSuggestBoxTextChangedEventArgs args)
    {
        if (args.Reason != AutoSuggestionBoxTextChangeReason.UserInput) return;
        _searchTimer.Stop();
        _searchTimer.Start();
    }

    private void SearchBox_QuerySubmitted(AutoSuggestBox sender, AutoSuggestBoxQuerySubmittedEventArgs args)
    {
        _searchTimer.Stop();
        _ = ViewModel.SearchAsync(sender.Text);
    }

    private void Search_Click(object sender, RoutedEventArgs e)
    {
        _searchTimer.Stop();
        _ = ViewModel.SearchAsync(SearchBox.Text);
    }

    private void Suggestion_Click(object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.Tag is not string name) return;
        SearchBox.Text = name;
        _searchTimer.Stop();
        _ = ViewModel.SearchAsync(name);
    }

    private void PositionBar_SelectionChanged(SelectorBar sender, SelectorBarSelectionChangedEventArgs args)
    {
        var text = (sender.SelectedItem as SelectorBarItem)?.Text;
        var index = Array.IndexOf(ViewModel.PositionFilters, text);
        if (index >= 0) ViewModel.SetPositionIndex(index);
    }

    private void Player_Click(object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.DataContext is PlayerProfile player)
            Frame.Navigate(typeof(PlayerDetailPage), player);
    }
}
