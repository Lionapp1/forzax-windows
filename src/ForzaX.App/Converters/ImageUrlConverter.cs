using Microsoft.UI.Xaml.Data;
using Microsoft.UI.Xaml.Media.Imaging;

namespace ForzaX.Converters;

/// <summary>URL metnini ImageSource'a çevirir; geçersizse null döner (yer tutucu görünür).</summary>
public sealed class ImageUrlConverter : IValueConverter
{
    public object? Convert(object value, Type targetType, object parameter, string language)
    {
        if (value is string raw
            && Uri.TryCreate(raw, UriKind.Absolute, out var uri)
            && uri.Scheme is "http" or "https")
        {
            return new BitmapImage { UriSource = uri };
        }
        return null;
    }

    public object ConvertBack(object value, Type targetType, object parameter, string language)
        => throw new NotSupportedException();
}
