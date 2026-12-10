namespace CatholicConnect.Unified.Tests
{
    /// <summary>
    /// Tests for the strict text-to-number and text-to-flag conversions of <see cref="ConversionHelper"/> (ConversionHelper.Number.cs).
    /// </summary>
    public class ConversionHelperNumberTests
    {
        /// <summary>
        /// A whole number is read with an optional sign and surrounding blanks.
        /// </summary>
        /// <param name="value">The text.</param>
        /// <param name="expected">The expected number.</param>
        [Theory]
        [InlineData("0", 0L)]
        [InlineData("1024", 1024L)]
        [InlineData("  42  ", 42L)]
        [InlineData("-7", -7L)]
        [InlineData("+5", 5L)]
        public void TryToWholeNumber_WholeNumber_IsRead(string value, long expected)
        {
            Assert.True(ConversionHelper.TryToWholeNumber(value, out long result));
            Assert.Equal(expected, result);
        }

        /// <summary>
        /// Text that is not exactly a whole number is refused: a decimal point, a group separator, an exponent, words, blank and null.
        /// </summary>
        /// <param name="value">The text.</param>
        [Theory]
        [InlineData("1.5")]
        [InlineData("1,000")]
        [InlineData("1e3")]
        [InlineData("ten")]
        [InlineData("")]
        [InlineData("   ")]
        [InlineData(null)]
        [InlineData("99999999999999999999")]
        public void TryToWholeNumber_NotAWholeNumber_IsRefused(string? value)
        {
            Assert.False(ConversionHelper.TryToWholeNumber(value, out long result));
            Assert.Equal(0L, result);
        }

        /// <summary>
        /// A decimal number is read with the point as the separator in every culture.
        /// </summary>
        [Fact]
        public void TryToDecimalNumber_DecimalNumber_IsReadWhateverTheCulture()
        {
            var previous = CultureInfo.CurrentCulture;
            try
            {
                CultureInfo.CurrentCulture = new CultureInfo("fr-FR");
                Assert.True(ConversionHelper.TryToDecimalNumber(" 0.85 ", out decimal result));
                Assert.Equal(0.85m, result);
                Assert.True(ConversionHelper.TryToDecimalNumber("1", out result));
                Assert.Equal(1m, result);
                Assert.False(ConversionHelper.TryToDecimalNumber("0,85", out result));
            }
            finally
            {
                CultureInfo.CurrentCulture = previous;
            }
        }

        /// <summary>
        /// Text that is not a decimal number is refused.
        /// </summary>
        /// <param name="value">The text.</param>
        [Theory]
        [InlineData("abc")]
        [InlineData("1e-3")]
        [InlineData("1,000.5")]
        [InlineData("")]
        [InlineData(null)]
        public void TryToDecimalNumber_NotADecimalNumber_IsRefused(string? value)
        {
            Assert.False(ConversionHelper.TryToDecimalNumber(value, out decimal result));
            Assert.Equal(0m, result);
        }

        /// <summary>
        /// Only true and false (any letter case) are flags.
        /// </summary>
        /// <param name="value">The text.</param>
        /// <param name="expected">The expected flag.</param>
        [Theory]
        [InlineData("true", true)]
        [InlineData("False", false)]
        [InlineData(" TRUE ", true)]
        public void TryToFlag_TrueOrFalse_IsRead(string value, bool expected)
        {
            Assert.True(ConversionHelper.TryToFlag(value, out bool result));
            Assert.Equal(expected, result);
        }

        /// <summary>
        /// Any other text is not a flag.
        /// </summary>
        /// <param name="value">The text.</param>
        [Theory]
        [InlineData("1")]
        [InlineData("0")]
        [InlineData("yes")]
        [InlineData("")]
        [InlineData(null)]
        public void TryToFlag_OtherText_IsRefused(string? value)
        {
            Assert.False(ConversionHelper.TryToFlag(value, out bool result));
            Assert.False(result);
        }
    }
}
