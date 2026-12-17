using ForzaX.ViewModels;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Navigation;

namespace ForzaX.Views;

public sealed partial class StandingsPage : Page
{
    public StandingsViewModel ViewModel { get; }

    public StandingsPage()
    {
        ViewModel = new StandingsViewModel(App.Services.Standings);
        InitializeComponent();
    }

    protected override void OnNavigatedTo(NavigationEventArgs e)
    {
        base.OnNavigatedTo(e);
        _ = ViewModel.LoadAsync();
    }
}
