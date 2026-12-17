using Microsoft.UI;
using Microsoft.UI.Xaml.Data;
using Microsoft.UI.Xaml.Media;
using Windows.UI;

namespace ForzaX.Converters;

/// <summary>Galatasaray'ın sonuç harfini (G/B/M) renge çevirir.</summary>
public sealed class ResultToBrushConverter : IValueConverter
{
    private static readonly SolidColorBrush WinBrush = new(Color.FromArgb(255, 27, 122, 67));
    private static readonly SolidColorBrush DrawBrush = new(Color.FromArgb(255, 190, 138, 0));
    private static readonly SolidColorBrush LossBrush = new(Color.FromArgb(255, 170, 38, 47));
    private static readonly SolidColorBrush NeutralBrush = new(Colors.Transparent);

    public object Convert(object value, Type targetType, object parameter, string language)
        => value is string letter
            ? letter switch
            {
                "G" => WinBrush,
                "B" => DrawBrush,
                "M" => LossBrush,
                _ => NeutralBrush
            }
            : NeutralBrush;

    public object ConvertBack(object value, Type targetType, object parameter, string language)
        => throw new NotSupportedException();
}
