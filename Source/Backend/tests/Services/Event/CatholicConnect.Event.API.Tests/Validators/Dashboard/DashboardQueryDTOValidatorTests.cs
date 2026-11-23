namespace CatholicConnect.Event.API.Tests.Validators.Dashboard
{
    /// <summary>
    /// Tests for <see cref="DashboardQueryDTOValidator"/>: no filter, a valid month, year and month together, and the range of each.
    /// </summary>
    public class DashboardQueryDTOValidatorTests
    {
        private static string[] Messages(DashboardQueryDTO input)
        {
            return [.. new DashboardQueryDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage)];
        }

        [Fact]
        public void Query_NoFilter_HasNoError()
        {
            Assert.Empty(Messages(new DashboardQueryDTO()));
        }

        [Theory]
        [InlineData(2026, 11)]
        [InlineData(2000, 1)]
        [InlineData(2100, 12)]
        public void Query_YearAndMonthInRange_HasNoError(int year, int month)
        {
            Assert.Empty(Messages(new DashboardQueryDTO { Year = year, Month = month }));
        }

        [Fact]
        public void Query_YearWithoutMonth_FailsWithPeriodIncomplete()
        {
            Assert.Equal([EventMessages.DashboardPeriodIncomplete], Messages(new DashboardQueryDTO { Year = 2026 }));
        }

        [Fact]
        public void Query_MonthWithoutYear_FailsWithPeriodIncomplete()
        {
            Assert.Equal([EventMessages.DashboardPeriodIncomplete], Messages(new DashboardQueryDTO { Month = 5 }));
        }

        [Theory]
        [InlineData(1999)]
        [InlineData(2101)]
        public void Query_YearOutOfRange_FailsWithYearInvalid(int year)
        {
            Assert.Equal([EventMessages.DashboardYearInvalid], Messages(new DashboardQueryDTO { Year = year, Month = 5 }));
        }

        [Theory]
        [InlineData(0)]
        [InlineData(13)]
        public void Query_MonthOutOfRange_FailsWithMonthInvalid(int month)
        {
            Assert.Equal([EventMessages.DashboardMonthInvalid], Messages(new DashboardQueryDTO { Year = 2026, Month = month }));
        }
    }
}
