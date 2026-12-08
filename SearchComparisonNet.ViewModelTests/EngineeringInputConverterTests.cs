namespace SearchComparisonNet.ViewModelTests;

public sealed class EngineeringInputConverterTests
{
    private static readonly EngineeringInputConverter _sut = new();

    [Theory]
    [InlineData(true, "500000")]
    [InlineData(false, "500.00E+03")]
    public void Convert_formats_numeric_input_only_while_unfocused(bool hasKeyboardFocus, string expected)
    {
        var result = _sut.Convert(["500000", hasKeyboardFocus], typeof(string), string.Empty, CultureInfo.InvariantCulture);

        Assert.Equal(expected, result);
    }

    [Fact]
    public void Convert_preserves_invalid_text_for_validation() =>
        Assert.Equal("invalid", _sut.Convert(["invalid", false], typeof(string), string.Empty, CultureInfo.InvariantCulture));

    [Fact]
    public void ConvertBack_updates_only_the_text_binding()
    {
        var result = _sut.ConvertBack("123456", [typeof(string), typeof(bool)], string.Empty, CultureInfo.InvariantCulture);

        Assert.Equal("123456", result[0]);
        Assert.Same(Binding.DoNothing, result[1]);
    }
}
