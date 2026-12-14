namespace CatholicConnect.Unified.Tests
{
    /// <summary>
    /// Tests of ConversionHelper.TryParseTypedDate (ConversionHelper.TypedDate.cs): the three written forms are read exactly and everything else is refused.
    /// </summary>
    public class ConversionHelperTypedDateTests
    {
        /// <summary>
        /// The accepted forms give the same date.
        /// </summary>
        /// <param name="text">The text typed.</param>
        [Theory]
        [InlineData("2015-01-15")]
        [InlineData("01/15/2015")]
        [InlineData("1/15/2015")]
        [InlineData("15-Jan-2015")]
        [InlineData("15-jan-2015")]
        [InlineData("  15-JAN-2015  ")]
        public void TryParseTypedDate_ReadsTheAcceptedForms(string text)
        {
            Assert.True(ConversionHelper.TryParseTypedDate(text, out var date));
            Assert.Equal(new DateOnly(2015, 1, 15), date);
        }

        /// <summary>
        /// A single-digit day or month without padding is read in the month-first and the day-first-with-name forms.
        /// </summary>
        [Fact]
        public void TryParseTypedDate_ReadsUnpaddedParts()
        {
            Assert.True(ConversionHelper.TryParseTypedDate("3/4/2026", out var us));
            Assert.Equal(new DateOnly(2026, 3, 4), us);
            Assert.True(ConversionHelper.TryParseTypedDate("5-Mar-2026", out var named));
            Assert.Equal(new DateOnly(2026, 3, 5), named);
        }

        /// <summary>
        /// A day-first slash date, a two-digit year, a swapped ISO form, an impossible day and free text are all refused (nothing is guessed).
        /// </summary>
        /// <param name="text">The text typed.</param>
        [Theory]
        [InlineData("15/01/2015")]
        [InlineData("01/15/15")]
        [InlineData("2015/01/15")]
        [InlineData("2015-15-01")]
        [InlineData("31-Feb-2015")]
        [InlineData("02/30/2015")]
        [InlineData("January 15, 2015")]
        [InlineData("15 Jan 2015")]
        [InlineData("tomorrow")]
        [InlineData("")]
        [InlineData("   ")]
        [InlineData(null)]
        public void TryParseTypedDate_RefusesEverythingElse(string? text)
        {
            Assert.False(ConversionHelper.TryParseTypedDate(text, out var date));
            Assert.Equal(default, date);
        }
    }
}
