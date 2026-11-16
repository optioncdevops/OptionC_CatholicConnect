namespace CatholicConnect.Unified.Tests
{
    /// <summary>
    /// Tests for <see cref="ConversionHelper.ToExperienceText"/>: the years, months and days of a posting.
    /// </summary>
    public class ConversionHelperExperienceTests
    {
        [Theory]
        [InlineData("2020-01-15", "2022-04-16", "2 Years 3 Months 1 Day")]
        [InlineData("2020-01-15", "2021-01-15", "1 Year")]
        [InlineData("2020-01-15", "2020-02-15", "1 Month")]
        [InlineData("2020-01-15", "2020-01-16", "1 Day")]
        [InlineData("2020-01-15", "2020-01-15", "0 Days")]
        [InlineData("2020-01-31", "2020-03-01", "1 Month 1 Day")]
        [InlineData("2019-12-31", "2020-01-30", "30 Days")]
        [InlineData("2000-02-29", "2024-02-29", "24 Years")]
        public void ToExperienceText_Period_ReturnsYearsMonthsDays(string from, string to, string expected)
        {
            Assert.Equal(expected, ConversionHelper.ToExperienceText(DateTime.Parse(from, CultureInfo.InvariantCulture), DateTime.Parse(to, CultureInfo.InvariantCulture)));
        }

        [Fact]
        public void ToExperienceText_TimeOfDayIsIgnored()
        {
            var from = new DateTime(2024, 5, 10, 23, 59, 0, DateTimeKind.Utc);
            var to = new DateTime(2024, 5, 11, 0, 1, 0, DateTimeKind.Utc);
            Assert.Equal("1 Day", ConversionHelper.ToExperienceText(from, to));
        }

        [Fact]
        public void ToExperienceText_EndBeforeStart_ReturnsEmpty()
        {
            Assert.Equal(string.Empty, ConversionHelper.ToExperienceText(new DateTime(2024, 5, 11), new DateTime(2024, 5, 10)));
        }
    }
}
