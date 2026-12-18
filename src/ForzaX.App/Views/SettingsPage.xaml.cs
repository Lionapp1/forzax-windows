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

    private void RefreshBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (sender is ComboBox { SelectedIndex: >= 0 } box)
            ViewModel.SetRefreshIndex(box.SelectedIndex);
    }
}
