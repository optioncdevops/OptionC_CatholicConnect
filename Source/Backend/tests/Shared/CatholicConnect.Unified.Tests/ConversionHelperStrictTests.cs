namespace CatholicConnect.Unified.Tests
{
    /// <summary>
    /// Tests for the strict conversions of <see cref="ConversionHelper"/> (ToInt64Null, ToDecimalNull, ToBooleanNull): a value that does not convert
    /// gives null, never a default, so a caller that validates input sees the failure.
    /// </summary>
    public class ConversionHelperStrictTests
    {
        [Theory]
        [InlineData("42", 42L)]
        [InlineData(" -7 ", -7L)]
        [InlineData("+9223372036854775807", long.MaxValue)]
        public void ToInt64Null_WholeNumber_ReturnsIt(string text, long expected)
        {
            Assert.Equal(expected, ConversionHelper.ToInt64Null(text));
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("4.5")]
        [InlineData("1,000")]
        [InlineData("abc")]
        [InlineData("9223372036854775808")]
        public void ToInt64Null_NotAWholeNumber_ReturnsNull(string? text)
        {
            Assert.Null(ConversionHelper.ToInt64Null(text));
        }

        [Theory]
        [InlineData("12.50", "12.50")]
        [InlineData(" -0.5 ", "-0.5")]
        [InlineData("100", "100")]
        public void ToDecimalNull_Number_ReturnsIt(string text, string expected)
        {
            Assert.Equal(decimal.Parse(expected, CultureInfo.InvariantCulture), ConversionHelper.ToDecimalNull(text));
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("1,000.00")]
        [InlineData("12,5")]
        [InlineData("1e3")]
        [InlineData("x")]
        public void ToDecimalNull_NotANumber_ReturnsNull(string? text)
        {
            Assert.Null(ConversionHelper.ToDecimalNull(text));
        }

        [Theory]
        [InlineData("true", true)]
        [InlineData(" FALSE ", false)]
        [InlineData("1", true)]
        [InlineData("0", false)]
        public void ToBooleanNull_BooleanText_ReturnsIt(string text, bool expected)
        {
            Assert.Equal(expected, ConversionHelper.ToBooleanNull(text));
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("yes")]
        [InlineData("2")]
        public void ToBooleanNull_OtherText_ReturnsNull(string? text)
        {
            Assert.Null(ConversionHelper.ToBooleanNull(text));
        }
    }
}
