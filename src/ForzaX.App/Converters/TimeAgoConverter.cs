using ForzaX.Core.Text;
using Microsoft.UI.Xaml.Data;

namespace ForzaX.Converters;

/// <summary>DateTimeOffset değerini "5 dk önce" biçimine çevirir.</summary>
public sealed class TimeAgoConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, string language)
        => value is DateTimeOffset moment ? TimeAgo.Format(moment) : string.Empty;

    public object ConvertBack(object value, Type targetType, object parameter, string language)
        => throw new NotSupportedException();
}
