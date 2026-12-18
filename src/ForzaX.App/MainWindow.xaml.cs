using ForzaX.Helpers;
using ForzaX.Views;
using Microsoft.UI;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media.Animation;
using Windows.Graphics;
using Windows.UI;

namespace ForzaX;

public sealed partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        Title = "forzaX";
        ExtendsContentIntoTitleBar = true;
        SetTitleBar(AppTitleBar);

        // Başlık çubuğu ve boyutlandırma bazı Windows sürümlerinde desteklenmeyebilir;
        // uygulamanın açılmasını engellememeli.
        try { ConfigureTitleBar(); } catch (Exception) { }
        try { MaximizeWindow(); } catch (Exception) { }

        try
        {
            AppWindow.SetIcon(Path.Combine(AppContext.BaseDirectory, "Assets", "forzaX.ico"));
        }
        catch (Exception)
        {
            // Simge yoksa uygulama yine açılır.
        }
    }

    private void ConfigureTitleBar()
    {
        var titleBar = AppWindow.TitleBar;
        titleBar.PreferredHeightOption = TitleBarHeightOption.Tall;
        titleBar.ButtonBackgroundColor = Colors.Transparent;
        titleBar.ButtonInactiveBackgroundColor = Colors.Transparent;
        titleBar.ButtonForegroundColor = Color.FromArgb(255, 27, 26, 28);
        titleBar.ButtonInactiveForegroundColor = Color.FromArgb(255, 107, 100, 103);
        titleBar.ButtonHoverBackgroundColor = Color.FromArgb(18, 0, 0, 0);
        titleBar.ButtonHoverForegroundColor = Color.FromArgb(255, 27, 26, 28);
        titleBar.ButtonPressedBackgroundColor = Color.FromArgb(30, 0, 0, 0);
        titleBar.ButtonPressedForegroundColor = Color.FromArgb(255, 27, 26, 28);
    }

    private void ResizeAndCenter()
    {
        var display = DisplayArea.GetFromWindowId(AppWindow.Id, DisplayAreaFallback.Primary);
        var work = display.WorkArea;
        var width = Math.Min(1320, Math.Max(920, work.Width - 160));
        var height = Math.Min(880, Math.Max(660, work.Height - 140));
        var x = work.X + (work.Width - width) / 2;
        var y = work.Y + (work.Height - height) / 2;
        AppWindow.MoveAndResize(new RectInt32(x, y, width, height));
    }

    private void MaximizeWindow()
    {
        if (AppWindow.Presenter is OverlappedPresenter presenter)
            presenter.Maximize();
        else
            ResizeAndCenter();
    }

    private void NavView_Loaded(object sender, RoutedEventArgs e)
    {
        if (ContentFrame.Content is null && NavView.MenuItems.Count > 0)
        {
            NavView.SelectedItem = NavView.MenuItems[0];
            NavigateTo("news");
        }

        _ = CheckUpdatesOnStartupAsync();
    }

    private void NavView_ItemInvoked(NavigationView sender, NavigationViewItemInvokedEventArgs args)
    {
        if (args.InvokedItemContainer is NavigationViewItem { Tag: string tag })
            NavigateTo(tag);
    }

    private void NavigateTo(string tag)
    {
        var pageType = tag switch
        {
            "fixtures" => typeof(FixturesPage),
            "standings" => typeof(StandingsPage),
            "players" => typeof(PlayersPage),
            "editorial" => typeof(EditorialPage),
            "settings" => typeof(SettingsPage),
            _ => typeof(NewsPage)
        };

        if (ContentFrame.CurrentSourcePageType == pageType) return;

        ContentFrame.Navigate(pageType, null, new EntranceNavigationTransitionInfo());
        ContentFrame.BackStack.Clear();
    }

    private void SelectItem(string tag)
    {
        var item = NavView.MenuItems
            .Concat(NavView.FooterMenuItems)
            .OfType<NavigationViewItem>()
            .FirstOrDefault(i => (i.Tag as string) == tag);

        if (item is not null) NavView.SelectedItem = item;
        NavigateTo(tag);
    }

    private async Task CheckUpdatesOnStartupAsync()
    {
        if (!App.Services.Settings.Current.CheckUpdatesOnStartup) return;

        try
        {
            var release = await App.Services.Updates.CheckAsync();
            if (release is null) return;

            UpdateBar.Message = $"forzaX {release.VersionText} yayında. Ayarlar'dan kurabilirsin.";
            UpdateBar.IsOpen = true;
        }
        catch (Exception)
        {
            // Güncelleme kontrolü başarısız olsa da uygulama normal çalışır.
        }
    }

    private void UpdateBarAction_Click(object sender, RoutedEventArgs e)
    {
        SelectItem("settings");
    }
}
