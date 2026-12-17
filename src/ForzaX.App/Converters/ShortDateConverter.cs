using ForzaX.Core.Text;
using Microsoft.UI.Xaml.Data;

namespace ForzaX.Converters;

/// <summary>DateTimeOffset değerini kısa tarih-saat metnine çevirir.</summary>
public sealed class ShortDateConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, string language)
        => value is DateTimeOffset moment ? TurkishText.FormatShortDateTime(moment) : string.Empty;

    public object ConvertBack(object value, Type targetType, object parameter, string language)
        => throw new NotSupportedException();
}
