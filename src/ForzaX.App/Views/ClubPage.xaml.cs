using ForzaX.Core.Models;
using ForzaX.ViewModels;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Navigation;

namespace ForzaX.Views;

public sealed partial class ClubPage : Page
{
    public ClubViewModel ViewModel { get; }

    public ClubPage()
    {
        ViewModel = new ClubViewModel(App.Services.Squad, App.Services.News);
        InitializeComponent();
    }

    protected override void OnNavigatedTo(NavigationEventArgs e)
    {
        base.OnNavigatedTo(e);
        _ = ViewModel.LoadAsync();
    }

    private void PositionBar_SelectionChanged(SelectorBar sender, SelectorBarSelectionChangedEventArgs args)
    {
        var text = (sender.SelectedItem as SelectorBarItem)?.Text;
        var index = Array.IndexOf(ViewModel.PositionFilters, text);
        if (index >= 0) ViewModel.SetPositionIndex(index);
    }

    private void PlayerSearch_TextChanged(AutoSuggestBox sender, AutoSuggestBoxTextChangedEventArgs args)
    {
        if (args.Reason == AutoSuggestionBoxTextChangeReason.UserInput)
            ViewModel.SetSearch(sender.Text);
    }

    private void Transfer_Tapped(object sender, TappedRoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.DataContext is NewsItem item)
            Frame.Navigate(typeof(NewsDetailPage), item);
    }
}
