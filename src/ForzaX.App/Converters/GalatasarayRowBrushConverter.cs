using Microsoft.UI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Data;
using Microsoft.UI.Xaml.Media;
using Windows.UI;

namespace ForzaX.Converters;

/// <summary>Galatasaray satırını puan durumunda hafif sarıyla vurgular.</summary>
public sealed class GalatasarayRowBrushConverter : IValueConverter
{
    private static readonly SolidColorBrush Highlight = new(Color.FromArgb(255, 255, 247, 224));
    private static readonly SolidColorBrush Transparent = new(Colors.Transparent);

    public object Convert(object value, Type targetType, object parameter, string language)
        => value is true ? Highlight : Transparent;

    public object ConvertBack(object value, Type targetType, object parameter, string language)
        => throw new NotSupportedException();
}
