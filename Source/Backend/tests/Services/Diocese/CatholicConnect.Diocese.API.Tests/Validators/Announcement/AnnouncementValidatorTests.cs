namespace CatholicConnect.Diocese.API.Tests.Validators.Announcement
{
    /// <summary>
    /// Tests for the announcement validators: the title and the text (limits are those of dbo.Announcement and the form), the dates, the audience codes, the identifier of an update and the
    /// list query (the shared paging rules and the previous-announcements range).
    /// </summary>
    public class AnnouncementValidatorTests
    {
        private static AnnouncementDTO Valid()
        {
            return new AnnouncementDTO { Title = "Lenten Retreat", Content = "Plain text.", DateFrom = DateTime.Today.AddDays(1), DateTo = DateTime.Today.AddDays(15), AudienceIds = [-1, 7] };
        }

        private static string[] Messages(AnnouncementDTO input)
        {
            return [.. new AnnouncementDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage)];
        }

        [Fact]
        public void Valid_PassesWithoutErrors()
        {
            Assert.Empty(Messages(Valid()));
        }

        [Fact]
        public void DateTo_MayBeNullOrEqualToDateFrom()
        {
            var input = Valid();
            input.DateTo = null;
            Assert.Empty(Messages(input));

            input.DateTo = input.DateFrom;
            Assert.Empty(Messages(input));
        }

        [Theory]
        [InlineData("")]
        [InlineData("   ")]
        public void Title_Empty_FailsWithTitleRequired(string title)
        {
            var input = Valid();
            input.Title = title;

            Assert.Equal([DioceseMessages.AnnouncementTitleRequired], Messages(input));
        }

        [Fact]
        public void Title_AtTheLimit_PassesAndOneOverFails()
        {
            var input = Valid();
            input.Title = new string('t', AnnouncementLimits.TitleMaxLength);
            Assert.Empty(Messages(input));

            input.Title = new string('t', AnnouncementLimits.TitleMaxLength + 1);
            Assert.Equal([DioceseMessages.AnnouncementTitleTooLong], Messages(input));
        }

        [Theory]
        [InlineData("")]
        [InlineData("  ")]
        public void Content_Empty_FailsWithContentRequired(string content)
        {
            var input = Valid();
            input.Content = content;

            Assert.Equal([DioceseMessages.AnnouncementContentRequired], Messages(input));
        }

        [Theory]
        [InlineData("<script>alert(1)</script>")]
        [InlineData("<p><br></p>")]
        [InlineData("<img src=x onerror=alert(1)>")]
        public void Content_OnlyMarkupWithNoText_FailsWithContentRequired(string content)
        {
            var input = Valid();
            input.Content = content;

            Assert.Equal([DioceseMessages.AnnouncementContentRequired], Messages(input));
        }

        [Fact]
        public void Content_ThatGrowsPastTheLimitWhenCleaned_FailsWithContentTooLong()
        {
            var input = Valid();
            input.Content = string.Concat(Enumerable.Repeat("&", AnnouncementLimits.ContentMaxLength / 2));

            Assert.Equal([DioceseMessages.AnnouncementContentTooLong], Messages(input));
        }

        [Fact]
        public void Content_AtTheLimit_PassesAndOneOverFails()
        {
            var input = Valid();
            input.Content = "<p>" + new string('c', 997) + string.Concat(Enumerable.Repeat("<br>", 4749)) + "</p>";
            Assert.Empty(Messages(input));

            input.Content = "<p>" + new string('c', 998) + string.Concat(Enumerable.Repeat("<br>", 4749)) + "</p>";
            Assert.Equal([DioceseMessages.AnnouncementContentTooLong], Messages(input));
        }

        [Fact]
        public void DateFrom_NotGiven_FailsWithRequired()
        {
            var input = Valid();
            input.DateFrom = default;
            input.DateTo = null;

            Assert.Equal([DioceseMessages.AnnouncementDateFromRequired], Messages(input));
        }

        [Fact]
        public void DateTo_BeforeDateFrom_Fails()
        {
            var input = Valid();
            input.DateTo = input.DateFrom.AddDays(-1);

            Assert.Equal([DioceseMessages.AnnouncementDateToBeforeFrom], Messages(input));
        }

        [Fact]
        public void Audience_None_FailsWithPostToRequired()
        {
            var input = Valid();
            input.AudienceIds = [];

            Assert.Equal([DioceseMessages.AnnouncementAudienceRequired], Messages(input));
        }

        [Fact]
        public void Audience_OverTheLimit_Fails()
        {
            var input = Valid();
            input.AudienceIds = [.. Enumerable.Range(1, AnnouncementLimits.MaxAudiences + 1)];

            Assert.Equal([DioceseMessages.AnnouncementAudienceTooMany], Messages(input));
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-7)]
        [InlineData(-100)]
        public void Audience_CodeThatIsNeitherARoleNorASpecialAudience_Fails(int code)
        {
            var input = Valid();
            input.AudienceIds = [code];

            Assert.Equal([DioceseMessages.AnnouncementAudienceCodeInvalid], Messages(input));
        }

        [Fact]
        public void Audience_SameCodeTwice_Fails()
        {
            var input = Valid();
            input.AudienceIds = [-1, -1];

            Assert.Equal([DioceseMessages.AnnouncementAudienceCodeInvalid], Messages(input));
        }

        [Theory]
        [InlineData(-1)]
        [InlineData(-3)]
        [InlineData(-5)]
        [InlineData(-6)]
        [InlineData(5)]
        public void Audience_SpecialCodesAndRoles_Pass(int code)
        {
            var input = Valid();
            input.AudienceIds = [code];

            Assert.Empty(Messages(input));
        }

        [Fact]
        public void Update_WithoutAnId_FailsWithAnnouncementRequired()
        {
            var input = new AnnouncementUpdateDTO { Title = "T", Content = "C", DateFrom = new DateTime(2026, 11, 16), AudienceIds = [-1] };

            string[] messages = [.. new AnnouncementUpdateDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage)];

            Assert.Equal([DioceseMessages.AnnouncementIdRequired], messages);
        }

        [Fact]
        public void Update_WithAnId_Passes()
        {
            var input = new AnnouncementUpdateDTO { Id = 3, Title = "T", Content = "C", DateFrom = new DateTime(2026, 11, 16), AudienceIds = [-1] };

            Assert.True(new AnnouncementUpdateDTOValidator().Validate(input).IsValid);
        }

        [Fact]
        public void Query_PagingRulesAreTheSharedOnes()
        {
            Assert.True(new AnnouncementQueryDTOValidator().Validate(new AnnouncementQueryDTO { PageNumber = 1, PageSize = 10 }).IsValid);
            Assert.False(new AnnouncementQueryDTOValidator().Validate(new AnnouncementQueryDTO { PageNumber = 0, PageSize = 10 }).IsValid);
            Assert.False(new AnnouncementQueryDTOValidator().Validate(new AnnouncementQueryDTO { PageNumber = 1, PageSize = Constant.Paging.MaxPageSize + 1 }).IsValid);
        }

        [Fact]
        public void Query_RangeWithBothDates_Passes()
        {
            var query = new AnnouncementQueryDTO { FromDate = new DateTime(2026, 1, 1), ToDate = new DateTime(2026, 6, 30) };

            Assert.True(new AnnouncementQueryDTOValidator().Validate(query).IsValid);
        }

        [Fact]
        public void Query_RangeWithOneDateOnly_FailsWithBothRequired()
        {
            string[] fromOnly = [.. new AnnouncementQueryDTOValidator().Validate(new AnnouncementQueryDTO { FromDate = new DateTime(2026, 1, 1) }).Errors.Select(error => error.ErrorMessage)];
            string[] toOnly = [.. new AnnouncementQueryDTOValidator().Validate(new AnnouncementQueryDTO { ToDate = new DateTime(2026, 1, 1) }).Errors.Select(error => error.ErrorMessage)];

            Assert.Contains(DioceseMessages.AnnouncementRangeIncomplete, fromOnly);
            Assert.Contains(DioceseMessages.AnnouncementRangeIncomplete, toOnly);
        }

        [Fact]
        public void Query_RangeEndingBeforeItStarts_Fails()
        {
            var query = new AnnouncementQueryDTO { FromDate = new DateTime(2026, 6, 30), ToDate = new DateTime(2026, 1, 1) };

            string[] messages = [.. new AnnouncementQueryDTOValidator().Validate(query).Errors.Select(error => error.ErrorMessage)];

            Assert.Equal([DioceseMessages.AnnouncementRangeInverted], messages);
        }

        [Theory]
        [InlineData("QA TEST <b>html</b>")]
        [InlineData("Title<img src=x onerror=alert(1)>")]
        [InlineData("Note <!-- hidden -->")]
        public void Title_WithMarkup_FailsWithTitleHasMarkup(string title)
        {
            var input = Valid();
            input.Title = title;

            Assert.Equal([DioceseMessages.AnnouncementTitleHasMarkup], Messages(input));
        }

        [Fact]
        public void Title_WithLessThanAndAmpersandButNoTag_Passes()
        {
            var input = Valid();
            input.Title = "Youth & Families: Grades < 5 > Seniors";

            Assert.Empty(Messages(input));
        }

        [Fact]
        public void Add_AlreadyOver_FailsWithAlreadyExpired()
        {
            var input = Valid();
            input.DateFrom = new DateTime(2020, 1, 1);
            input.DateTo = new DateTime(2020, 1, 2);
            Assert.Equal([DioceseMessages.AnnouncementAlreadyExpired], Messages(input));

            input.DateTo = null;
            Assert.Equal([DioceseMessages.AnnouncementAlreadyExpired], Messages(input));
        }

        [Fact]
        public void Add_StartedInThePastButEndingToday_Passes()
        {
            var input = Valid();
            input.DateFrom = DateTime.Today.AddDays(-10);
            input.DateTo = DateTime.Today;

            Assert.Empty(Messages(input));
        }

        [Fact]
        public void Update_OfAnAnnouncementThatIsOver_IsNotRefused()
        {
            var input = new AnnouncementUpdateDTO { Id = 3, Title = "T", Content = "C", DateFrom = new DateTime(2020, 1, 1), DateTo = new DateTime(2020, 1, 2), AudienceIds = [-1] };

            Assert.True(new AnnouncementUpdateDTOValidator().Validate(input).IsValid);
        }

        [Fact]
        public void Content_TextLength_AtTheLimitPassesAndOneOverFails()
        {
            var input = Valid();
            input.Content = "<p>" + new string('c', AnnouncementLimits.ContentTextMaxLength) + "</p>";
            Assert.Empty(Messages(input));

            input.Content = "<p>" + new string('c', AnnouncementLimits.ContentTextMaxLength + 1) + "</p>";
            Assert.Equal([DioceseMessages.AnnouncementContentTextTooLong], Messages(input));
        }
    }
}
