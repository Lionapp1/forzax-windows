using ForzaX.ViewModels;
using Microsoft.UI.Xaml.Controls;

namespace ForzaX.Views;

public sealed partial class SettingsPage : Page
{
    public SettingsViewModel ViewModel { get; }

    public SettingsPage()
    {
        ViewModel = new SettingsViewModel(App.Services);
        InitializeComponent();
    }
}
