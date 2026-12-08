namespace SearchComparisonNet.GUI.Converters;

public sealed class EngineeringInputConverter : IMultiValueConverter
{
    private static readonly EngineeringNumberConverter _numberConverter = new();

    public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
    {
        if (values.Length < 2 || values[0] is not string text || values[1] is not bool hasKeyboardFocus || hasKeyboardFocus)
        { return values.Length > 0 ? values[0]?.ToString() ?? string.Empty : string.Empty; }

        if (!int.TryParse(text, NumberStyles.Integer, CultureInfo.CurrentCulture, out var value))
        { return text; }

        return _numberConverter.Convert((double)value, typeof(string), null, CultureInfo.InvariantCulture)!;
    }

    public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture) =>
        [value, Binding.DoNothing];
}
