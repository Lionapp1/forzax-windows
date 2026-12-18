using ForzaX.Helpers;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Windows.Graphics;

namespace ForzaX;

/// <summary>Açılışta bir hata olursa boş ekran yerine okunabilir bir hata penceresi gösterir.</summary>
internal sealed class ErrorWindow : Window
{
    public ErrorWindow(Exception exception)
    {
        Title = "forzaX - Başlatma hatası";

        var report = App.BuildReport(exception);
        var content = new StackPanel { Spacing = 14, Margin = new Thickness(28) };
        content.Children.Add(new TextBlock
        {
            Text = "forzaX başlatılamadı",
            FontSize = 24,
            FontWeight = Microsoft.UI.Text.FontWeights.SemiBold
        });
        content.Children.Add(new TextBlock
        {
            Text = "Beklenmeyen bir hata oluştu. Ayrıntılar aşağıda; günlük dosyası %LOCALAPPDATA%\\forzaX\\logs klasöründe.",
            TextWrapping = TextWrapping.Wrap,
            Foreground = new Microsoft.UI.Xaml.Media.SolidColorBrush(Windows.UI.Color.FromArgb(255, 107, 100, 103))
        });
        content.Children.Add(new TextBlock
        {
            Text = report,
            FontFamily = new Microsoft.UI.Xaml.Media.FontFamily("Consolas"),
            FontSize = 12,
            TextWrapping = TextWrapping.Wrap,
            IsTextSelectionEnabled = true
        });

        Content = new ScrollViewer { Content = content };

        try
        {
            AppWindow.Resize(new SizeInt32(920, 640));
        }
        catch (Exception)
        {
            // Pencere boyutu ayarlanamasa da hata mesajı görünür.
        }
    }
}
