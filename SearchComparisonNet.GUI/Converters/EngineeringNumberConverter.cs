namespace SearchComparisonNet.GUI.Converters;

public sealed class EngineeringNumberConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is not double number)
        { return value?.ToString(); }

        if (!double.IsFinite(number) || number == 0)
        { return number.ToString("0.00E+00", CultureInfo.InvariantCulture); }

        var scientific = Math.Abs(number).ToString("E16", CultureInfo.InvariantCulture);
        var separator = scientific.IndexOf('E');
        var significand = double.Parse(scientific.AsSpan(0, separator), CultureInfo.InvariantCulture);
        var exponent = int.Parse(scientific.AsSpan(separator + 1), CultureInfo.InvariantCulture);
        var engineeringExponent = (int)Math.Floor(exponent / 3d) * 3;
        significand *= Math.Pow(10, exponent - engineeringExponent);

        if (Math.Round(significand, 2, MidpointRounding.ToEven) >= 1000)
        {
            significand /= 1000;
            engineeringExponent += 3;
        }

        var sign = number < 0 ? "-" : string.Empty;
        var exponentSign = engineeringExponent < 0 ? "-" : "+";
        return $"{sign}{significand.ToString("0.00", CultureInfo.InvariantCulture)}E{exponentSign}{Math.Abs(engineeringExponent).ToString("00", CultureInfo.InvariantCulture)}";
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        Binding.DoNothing;
}
