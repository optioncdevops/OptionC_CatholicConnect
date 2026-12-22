namespace CatholicConnect.Unified.Tests
{
    /// <summary>
    /// Tests for the phone conversion of <see cref="ConversionHelper"/> (ConversionHelper.Phone.cs).
    /// </summary>
    public class ConversionHelperPhoneTests
    {
        /// <summary>
        /// Formatting characters and a typed country code are removed, leaving the national digits.
        /// </summary>
        /// <param name="phone">The typed number.</param>
        /// <param name="code">The country code.</param>
        /// <param name="expected">The national digits.</param>
        [Theory]
        [InlineData("(202) 555-0123", "+1", "2025550123")]
        [InlineData("+1 202-555-0123", "+1", "2025550123")]
        [InlineData("1 202 555 0123", "+1", "2025550123")]
        [InlineData("202.555.0123", null, "2025550123")]
        [InlineData("+91 98765 43210", "+91", "9876543210")]
        [InlineData("  2025550123  ", "+1", "2025550123")]
        public void ToNationalPhoneDigits_TypedNumber_GivesDigitsOnly(string phone, string? code, string expected)
        {
            Assert.Equal(expected, ConversionHelper.ToNationalPhoneDigits(phone, code));
        }

        /// <summary>
        /// Blank text, null and text without a digit give null.
        /// </summary>
        /// <param name="phone">The typed number.</param>
        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        [InlineData("()-")]
        public void ToNationalPhoneDigits_NoDigits_GivesNull(string? phone)
        {
            Assert.Null(ConversionHelper.ToNationalPhoneDigits(phone, "+1"));
        }
    }
}
