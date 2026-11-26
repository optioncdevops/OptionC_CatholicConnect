namespace CatholicConnect.DPCommon.Application.Tests.Validators.ChurchEvent
{
    /// <summary>
    /// Tests for <see cref="ChurchEventQueryDTOValidator"/> and <see cref="ChurchEventCalendarQueryDTOValidator"/>: the shared paging rules, the sort whitelist and the ranges
    /// of the list filters; the calendar range (two valid days, in order, at most 62 days apart) and its category (the form validators are tested in DPCommon.Application.Tests).
    /// </summary>
    public class ChurchEventQueryDTOValidatorTests
    {
        [Fact]
        public void Query_DefaultsAndEveryFilter_AreValid()
        {
            Assert.True(new ChurchEventQueryDTOValidator().Validate(new ChurchEventQueryDTO()).IsValid);
            Assert.True(new ChurchEventQueryDTOValidator().Validate(new ChurchEventQueryDTO { CategoryId = 1, Status = 3, IsFeatured = true, Source = 2, When = 2, SortBy = ChurchEventLimits.SortByStartDate, SortDescending = true }).IsValid);
        }

        [Theory]
        [InlineData("startDate")]
        [InlineData("title")]
        [InlineData("publishAt")]
        [InlineData("status")]
        public void Query_SortKeyOfTheWhitelist_IsValid(string sortBy)
        {
            Assert.True(new ChurchEventQueryDTOValidator().Validate(new ChurchEventQueryDTO { SortBy = sortBy }).IsValid);
        }

        [Fact]
        public void Query_SortKeyOutsideTheWhitelist_IsRefused()
        {
            Assert.Equal([ValidationMessages.SortByInvalid], new ChurchEventQueryDTOValidator().Validate(new ChurchEventQueryDTO { SortBy = "newsDate" }).Errors.Select(error => error.ErrorMessage));
        }

        [Fact]
        public void Query_FilterOutOfRange_IsRefusedWithTheFilterMessage()
        {
            foreach (var query in new[] { new ChurchEventQueryDTO { CategoryId = 0 }, new ChurchEventQueryDTO { Status = 4 }, new ChurchEventQueryDTO { Source = 3 }, new ChurchEventQueryDTO { When = 3 }, new ChurchEventQueryDTO { When = -1 } })
            {
                Assert.Equal([DPCommonMessages.NewsFilterInvalid], new ChurchEventQueryDTOValidator().Validate(query).Errors.Select(error => error.ErrorMessage));
            }
        }

        [Fact]
        public void Query_PageSizeOverTheMaximum_IsRefused()
        {
            Assert.False(new ChurchEventQueryDTOValidator().Validate(new ChurchEventQueryDTO { PageSize = 1_000 }).IsValid);
        }

        [Theory]
        [InlineData("2026-12-01", "2026-12-01")]
        [InlineData("2026-11-29", "2027-01-09")]
        [InlineData("2026-11-01", "2027-01-02")]
        public void Calendar_RangeOfAtMost62Days_IsValid(string fromDate, string toDate)
        {
            Assert.True(new ChurchEventCalendarQueryDTOValidator().Validate(new ChurchEventCalendarQueryDTO { FromDate = fromDate, ToDate = toDate, CategoryId = 3 }).IsValid);
        }

        [Theory]
        [InlineData("", "2026-12-31", "From Date Is Required And Must Be A Valid Date.")]
        [InlineData("2026-12-01", "31/12/2026", "To Date Is Required And Must Be A Valid Date.")]
        [InlineData("2026-12-31", "2026-12-01", "To Date Must Be On Or After From Date.")]
        [InlineData("2026-11-01", "2027-01-03", "The Calendar Range Can Be At Most 62 Days.")]
        public void Calendar_WrongRange_IsRefusedWithItsMessage(string fromDate, string toDate, string message)
        {
            Assert.Equal([message], new ChurchEventCalendarQueryDTOValidator().Validate(new ChurchEventCalendarQueryDTO { FromDate = fromDate, ToDate = toDate }).Errors.Select(error => error.ErrorMessage));
        }

        [Fact]
        public void Calendar_CategoryZero_IsRefused()
        {
            Assert.Equal([DPCommonMessages.NewsFilterInvalid], new ChurchEventCalendarQueryDTOValidator().Validate(new ChurchEventCalendarQueryDTO { FromDate = "2026-12-01", ToDate = "2026-12-31", CategoryId = 0 }).Errors.Select(error => error.ErrorMessage));
        }
    }
}
