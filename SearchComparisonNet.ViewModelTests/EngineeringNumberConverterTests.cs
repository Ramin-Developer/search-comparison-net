namespace SearchComparisonNet.ViewModelTests;

public sealed class EngineeringNumberConverterTests
{
    private static readonly EngineeringNumberConverter _sut = new();

    [Theory]
    [InlineData(0, "0.00E+00")]
    [InlineData(12.345, "12.35E+00")]
    [InlineData(999.999, "1.00E+03")]
    [InlineData(12345.6, "12.35E+03")]
    [InlineData(0.00012345, "123.45E-06")]
    [InlineData(-12345.6, "-12.35E+03")]
    public void Convert_formats_values_with_exponents_in_multiples_of_three(double input, string expected) =>
        Assert.Equal(expected, _sut.Convert(input, typeof(string), null, CultureInfo.InvariantCulture));
}
