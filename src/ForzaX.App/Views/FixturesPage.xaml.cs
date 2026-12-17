using ForzaX.ViewModels;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Navigation;

namespace ForzaX.Views;

public sealed partial class FixturesPage : Page
{
    public FixturesViewModel ViewModel { get; }

    public FixturesPage()
    {
        ViewModel = new FixturesViewModel(App.Services.Fixtures, DispatcherQueue);
        InitializeComponent();
    }

    protected override void OnNavigatedTo(NavigationEventArgs e)
    {
        base.OnNavigatedTo(e);
        ViewModel.StartTimers();
        _ = ViewModel.LoadAsync();
    }

    protected override void OnNavigatedFrom(NavigationEventArgs e)
    {
        base.OnNavigatedFrom(e);
        ViewModel.StopTimers();
    }
}
