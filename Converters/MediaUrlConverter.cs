using System.Globalization;
using ShoppingMaui.Helpers;

namespace ShoppingMaui.Converters;

public class MediaUrlConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        MediaImages.From(value as string);

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
