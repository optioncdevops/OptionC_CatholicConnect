namespace CatholicConnect.ParishAcutis.API.Tests.Validators.LiturgyReading
{
    /// <summary>
    /// Tests for <see cref="LiturgyReadingDTOValidator"/>, <see cref="LiturgyReadingUpdateDTOValidator"/>, <see cref="LiturgyReadingQueryDTOValidator"/> and
    /// <see cref="LiturgyCalendarQueryDTOValidator"/>: a valid request passes and each failing rule gives its catalog message (decisions D-C6 to D-C8 of the migration).
    /// </summary>
    public class LiturgyReadingValidatorTests
    {
        private static LiturgyReadingDTO Valid()
        {
            return new LiturgyReadingDTO { LiturgyDate = new DateOnly(2027, 12, 25), LiturgyTitle = "Christmas Day", FirstReading = "Isaiah 9:1-6", Alleluia = "Alleluia, alleluia.", Gospel = "Luke 2:1-14" };
        }

        private static string[] Messages(LiturgyReadingDTO input)
        {
            return [.. new LiturgyReadingDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage)];
        }

        private static string[] CalendarMessages(DateOnly? from, DateOnly? to)
        {
            return [.. new LiturgyCalendarQueryDTOValidator().Validate(new LiturgyCalendarQueryDTO { From = from, To = to }).Errors.Select(error => error.ErrorMessage)];
        }

        private static string[] RangeMessages(DateOnly? from, DateOnly? to)
        {
            return [.. new LiturgyReadingQueryDTOValidator().Validate(new LiturgyReadingQueryDTO { FromDate = from, ToDate = to }).Errors.Select(error => error.ErrorMessage)];
        }

        [Fact]
        public void Reading_MandatorySetOnly_IsValid()
        {
            Assert.True(new LiturgyReadingDTOValidator().Validate(Valid()).IsValid);
        }

        [Fact]
        public void Reading_AllFieldsFilled_IsValid()
        {
            var input = Valid();
            input.Psalms = "Psalm 96";
            input.SecondReading = "Titus 2:11-14";
            input.DayOfSpecial = "Solemnity";
            input.Notes = "Midnight Mass";

            Assert.True(new LiturgyReadingDTOValidator().Validate(input).IsValid);
        }

        [Theory]
        [InlineData(2090, 1, 1)]
        [InlineData(1900, 1, 1)]
        [InlineData(2100, 12, 31)]
        public void Reading_FutureAndBoundaryDates_AreValid(int year, int month, int day)
        {
            var input = Valid();
            input.LiturgyDate = new DateOnly(year, month, day);

            Assert.True(new LiturgyReadingDTOValidator().Validate(input).IsValid);
        }

        [Fact]
        public void Reading_NoDate_FailsWithDateRequired()
        {
            var input = Valid();
            input.LiturgyDate = null;

            Assert.Equal([ParishAcutisMessages.ReadingDateRequired], Messages(input));
        }

        [Theory]
        [InlineData(1899, 12, 31)]
        [InlineData(2101, 1, 1)]
        [InlineData(1, 1, 1)]
        public void Reading_DateOutsideTheYearRange_FailsWithDateOutOfRange(int year, int month, int day)
        {
            var input = Valid();
            input.LiturgyDate = new DateOnly(year, month, day);

            Assert.Equal([ParishAcutisMessages.ReadingDateOutOfRange], Messages(input));
        }

        [Theory]
        [InlineData("Sunday 2 - Ordinary Time, Week 3: (Year C)")]
        [InlineData("Saint John's Day 24/06")]
        [InlineData("1")]
        public void Reading_TitleWithDigitsAndPunctuation_IsValid(string title)
        {
            var input = Valid();
            input.LiturgyTitle = title;

            Assert.True(new LiturgyReadingDTOValidator().Validate(input).IsValid);
        }

        [Theory]
        [InlineData("")]
        [InlineData("   ")]
        public void Reading_EmptyTitle_FailsWithTitleRequired(string title)
        {
            var input = Valid();
            input.LiturgyTitle = title;

            Assert.Equal([ParishAcutisMessages.ReadingTitleRequired], Messages(input));
        }

        [Fact]
        public void Reading_TitleAtTheLimit_IsValid()
        {
            var input = Valid();
            input.LiturgyTitle = new string('T', LiturgyReadingLimits.TitleMaxLength);

            Assert.True(new LiturgyReadingDTOValidator().Validate(input).IsValid);
        }

        [Fact]
        public void Reading_TitleOverTheLimit_FailsWithTitleTooLong()
        {
            var input = Valid();
            input.LiturgyTitle = new string('T', LiturgyReadingLimits.TitleMaxLength + 1);

            Assert.Equal([ParishAcutisMessages.ReadingTitleTooLong], Messages(input));
        }

        [Fact]
        public void Reading_MissingFirstReadingAlleluiaAndGospel_FailsWithEachRequiredMessage()
        {
            var input = Valid();
            input.FirstReading = string.Empty;
            input.Alleluia = " ";
            input.Gospel = string.Empty;

            string[] messages = Messages(input);

            Assert.Equal(3, messages.Length);
            Assert.Contains(ParishAcutisMessages.ReadingFirstReadingRequired, messages);
            Assert.Contains(ParishAcutisMessages.ReadingAlleluiaRequired, messages);
            Assert.Contains(ParishAcutisMessages.ReadingGospelRequired, messages);
        }

        [Fact]
        public void Reading_LineBreaksAndNonAsciiText_AreValid()
        {
            var input = Valid();
            input.FirstReading = "Line one\r\nLine two\nLine three éñ 日本語 добрый";
            input.Notes = "\r\n";

            Assert.True(new LiturgyReadingDTOValidator().Validate(input).IsValid);
        }

        [Fact]
        public void Reading_TextsAtTheLimit_AreValid()
        {
            var input = Valid();
            string text = new('x', LiturgyReadingLimits.TextMaxLength);
            input.FirstReading = text;
            input.Psalms = text;
            input.SecondReading = text;
            input.Alleluia = text;
            input.Gospel = text;
            input.DayOfSpecial = text;
            input.Notes = text;

            Assert.True(new LiturgyReadingDTOValidator().Validate(input).IsValid);
        }

        [Fact]
        public void Reading_EveryTextOverTheLimit_FailsWithItsOwnMessage()
        {
            var input = Valid();
            string text = new('x', LiturgyReadingLimits.TextMaxLength + 1);
            input.FirstReading = text;
            input.Psalms = text;
            input.SecondReading = text;
            input.Alleluia = text;
            input.Gospel = text;
            input.DayOfSpecial = text;
            input.Notes = text;

            string[] expected =
            [
                ParishAcutisMessages.ReadingFirstReadingTooLong, ParishAcutisMessages.ReadingPsalmsTooLong, ParishAcutisMessages.ReadingSecondReadingTooLong,
                ParishAcutisMessages.ReadingAlleluiaTooLong, ParishAcutisMessages.ReadingGospelTooLong, ParishAcutisMessages.ReadingDayOfSpecialTooLong, ParishAcutisMessages.ReadingNotesTooLong
            ];
            Assert.Equal(expected.Order(), Messages(input).Order());
        }

        [Fact]
        public void Update_ValidWithId_IsValid()
        {
            var input = new LiturgyReadingUpdateDTO { Id = 3, LiturgyDate = new DateOnly(2027, 12, 25), LiturgyTitle = "Christmas Day", FirstReading = "Isaiah", Alleluia = "Alleluia", Gospel = "Luke" };

            Assert.True(new LiturgyReadingUpdateDTOValidator().Validate(input).IsValid);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-5)]
        public void Update_NoId_FailsWithIdRequired(int id)
        {
            var input = new LiturgyReadingUpdateDTO { Id = id, LiturgyDate = new DateOnly(2027, 12, 25), LiturgyTitle = "Christmas Day", FirstReading = "Isaiah", Alleluia = "Alleluia", Gospel = "Luke" };

            Assert.Equal([ParishAcutisMessages.ReadingIdRequired], new LiturgyReadingUpdateDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage));
        }

        [Fact]
        public void Update_SharedRulesApply_EmptyFormFailsEveryRequiredField()
        {
            string[] messages = [.. new LiturgyReadingUpdateDTOValidator().Validate(new LiturgyReadingUpdateDTO { Id = 3 }).Errors.Select(error => error.ErrorMessage)];

            Assert.Contains(ParishAcutisMessages.ReadingDateRequired, messages);
            Assert.Contains(ParishAcutisMessages.ReadingTitleRequired, messages);
            Assert.Contains(ParishAcutisMessages.ReadingFirstReadingRequired, messages);
            Assert.Contains(ParishAcutisMessages.ReadingAlleluiaRequired, messages);
            Assert.Contains(ParishAcutisMessages.ReadingGospelRequired, messages);
        }

        [Fact]
        public void Query_NoFilters_IsValid()
        {
            Assert.True(new LiturgyReadingQueryDTOValidator().Validate(new LiturgyReadingQueryDTO()).IsValid);
        }

        [Fact]
        public void Query_TitleSearchAndSort_IsValid()
        {
            Assert.True(new LiturgyReadingQueryDTOValidator().Validate(new LiturgyReadingQueryDTO { PageNumber = 3, PageSize = 25, Search = "Sunday", SortBy = "title", SortDescending = true }).IsValid);
        }

        [Fact]
        public void Query_PageSizeOverTheMaximum_Fails()
        {
            Assert.False(new LiturgyReadingQueryDTOValidator().Validate(new LiturgyReadingQueryDTO { PageSize = Constant.Paging.MaxPageSize + 1 }).IsValid);
        }

        [Fact]
        public void Query_OneSidedAndOrderedRange_IsValid()
        {
            Assert.Empty(RangeMessages(new DateOnly(2027, 1, 1), null));
            Assert.Empty(RangeMessages(null, new DateOnly(2027, 12, 31)));
            Assert.Empty(RangeMessages(new DateOnly(2027, 12, 25), new DateOnly(2027, 12, 25)));
        }

        [Fact]
        public void Query_RangeEndsBeforeItStarts_FailsWithRangeInvalid()
        {
            Assert.Equal([ParishAcutisMessages.ReadingRangeInvalid], RangeMessages(new DateOnly(2027, 12, 31), new DateOnly(2027, 1, 1)));
        }

        [Fact]
        public void Query_DatesOutsideTheYearRange_FailWithOutOfRange()
        {
            Assert.Equal([ParishAcutisMessages.ReadingFromOutOfRange], RangeMessages(new DateOnly(1800, 1, 1), null));
            Assert.Equal([ParishAcutisMessages.ReadingToOutOfRange], RangeMessages(null, new DateOnly(2200, 1, 1)));
        }

        [Fact]
        public void Calendar_AMonthWindow_IsValid()
        {
            Assert.Empty(CalendarMessages(new DateOnly(2027, 11, 28), new DateOnly(2028, 1, 8)));
        }

        [Fact]
        public void Calendar_OneDayWindow_IsValid()
        {
            Assert.Empty(CalendarMessages(new DateOnly(2027, 12, 25), new DateOnly(2027, 12, 25)));
        }

        [Fact]
        public void Calendar_TheLongestWindow_IsValid()
        {
            var from = new DateOnly(2027, 1, 1);

            Assert.Empty(CalendarMessages(from, from.AddDays(LiturgyReadingLimits.CalendarMaxDays - 1)));
        }

        [Fact]
        public void Calendar_OneDayOverTheLongestWindow_FailsWithWindowTooLong()
        {
            var from = new DateOnly(2027, 1, 1);

            Assert.Equal([ParishAcutisMessages.ReadingWindowTooLong], CalendarMessages(from, from.AddDays(LiturgyReadingLimits.CalendarMaxDays)));
        }

        [Fact]
        public void Calendar_MissingDates_FailWithRequired()
        {
            Assert.Equal([ParishAcutisMessages.ReadingFromRequired], CalendarMessages(null, new DateOnly(2027, 12, 31)));
            Assert.Equal([ParishAcutisMessages.ReadingToRequired], CalendarMessages(new DateOnly(2027, 12, 1), null));
            Assert.Equal([ParishAcutisMessages.ReadingFromRequired, ParishAcutisMessages.ReadingToRequired], CalendarMessages(null, null));
        }

        [Fact]
        public void Calendar_EndBeforeStart_FailsWithRangeInvalid()
        {
            Assert.Equal([ParishAcutisMessages.ReadingRangeInvalid], CalendarMessages(new DateOnly(2027, 12, 31), new DateOnly(2027, 12, 1)));
        }

        [Fact]
        public void Calendar_DatesOutsideTheYearRange_FailWithOutOfRange()
        {
            Assert.Equal([ParishAcutisMessages.ReadingFromOutOfRange], CalendarMessages(new DateOnly(1899, 12, 1), new DateOnly(1899, 12, 31)).Take(1));
            Assert.Contains(ParishAcutisMessages.ReadingToOutOfRange, CalendarMessages(new DateOnly(2100, 12, 1), new DateOnly(2101, 1, 5)));
        }

        [Fact]
        public void Query_FromEqualsTo_IsValidAtEveryEdgeOfTheYearRange()
        {
            var first = new DateOnly(LiturgyReadingLimits.MinYear, 1, 1);
            var last = new DateOnly(LiturgyReadingLimits.MaxYear, 12, 31);

            Assert.Empty(RangeMessages(first, first));
            Assert.Empty(RangeMessages(last, last));
            Assert.Empty(CalendarMessages(first, first));
            Assert.Empty(CalendarMessages(last, last));
        }

        [Fact]
        public void Query_ToOneDayBeforeFrom_FailsWithRangeInvalid()
        {
            Assert.Equal([ParishAcutisMessages.ReadingRangeInvalid], RangeMessages(new DateOnly(2027, 12, 25), new DateOnly(2027, 12, 24)));
        }
    }
}
