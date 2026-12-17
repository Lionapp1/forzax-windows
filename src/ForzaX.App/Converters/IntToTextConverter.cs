using Microsoft.UI.Xaml.Data;

namespace ForzaX.Converters;

/// <summary>Sayısal değerleri tablo hücreleri için metne çevirir.</summary>
public sealed class IntToTextConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, string language)
        => value?.ToString() ?? "";

    public object ConvertBack(object value, Type targetType, object parameter, string language)
        => throw new NotSupportedException();
}
