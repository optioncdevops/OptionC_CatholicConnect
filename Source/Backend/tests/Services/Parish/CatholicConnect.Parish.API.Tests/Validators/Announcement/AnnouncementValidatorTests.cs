namespace CatholicConnect.Parish.API.Tests.Validators.Announcement
{
    /// <summary>
    /// Tests for the announcement validators: a valid add form, edit form and query pass; every rule gives its catalog message (one per field, the rules stop
    /// at the first failure); the title and the content pass at their limits and fail one character above them; Date From is required and Date To may be empty
    /// or on or after it; the audience holds one to twenty distinct non-zero codes (the negative codes of All, Family Head and Ministries Head are allowed); the
    /// edit form needs a positive identifier; the query keeps the shared paging and sort rules and takes both days of the range or neither, the last not before
    /// the first, at most 366 days counted inclusively.
    /// </summary>
    public class AnnouncementValidatorTests
    {
        /// <summary>Gets identifiers that are not positive.</summary>
        public static TheoryData<int> NonPositive { get; } = [0, -1];

        #region Builders

        /// <summary>Fills the shared columns of an announcement form with valid values.</summary>
        /// <typeparam name="T">The form type.</typeparam>
        /// <param name="input">The form.</param>
        /// <returns>The same form.</returns>
        private static T Fill<T>(T input)
            where T : AnnouncementBaseDTO
        {
            input.Title = "Parish Feast";
            input.Content = "Join us after the Sunday Mass.";
            input.DateFrom = new DateTime(2026, 11, 15);
            input.DateTo = new DateTime(2026, 11, 22);
            input.AudienceIds = [-1, 4];
            return input;
        }

        /// <summary>A valid add form.</summary>
        /// <returns>The form.</returns>
        private static AnnouncementDTO Form()
        {
            return Fill(new AnnouncementDTO());
        }

        /// <summary>A valid edit form.</summary>
        /// <returns>The form.</returns>
        private static AnnouncementUpdateDTO UpdateForm()
        {
            return Fill(new AnnouncementUpdateDTO { Id = 3 });
        }

        /// <summary>A number of distinct positive audiences.</summary>
        /// <param name="count">The number of audiences.</param>
        /// <returns>The audiences.</returns>
        private static List<int> Audiences(int count)
        {
            return [.. Enumerable.Range(1, count)];
        }

        /// <summary>A query over a range of days.</summary>
        /// <param name="from">The first day.</param>
        /// <param name="to">The last day.</param>
        /// <returns>The query.</returns>
        private static AnnouncementQueryDTO Range(DateTime? from, DateTime? to)
        {
            return new AnnouncementQueryDTO { FromDate = from, ToDate = to };
        }

        /// <summary>The messages of an add form.</summary>
        /// <param name="input">The form.</param>
        /// <returns>The messages, in rule order.</returns>
        private static string[] Messages(AnnouncementDTO input)
        {
            return [.. new AnnouncementDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage)];
        }

        /// <summary>The messages of an edit form.</summary>
        /// <param name="input">The form.</param>
        /// <returns>The messages, in rule order.</returns>
        private static string[] Messages(AnnouncementUpdateDTO input)
        {
            return [.. new AnnouncementUpdateDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage)];
        }

        /// <summary>The messages of a list query.</summary>
        /// <param name="input">The query.</param>
        /// <returns>The messages, in rule order.</returns>
        private static string[] Messages(AnnouncementQueryDTO input)
        {
            return [.. new AnnouncementQueryDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage)];
        }

        #endregion Builders

        #region Catalog and limits

        /// <summary>The validator messages are the catalog texts, in Title Case.</summary>
        [Fact]
        public void Messages_AreTheCatalogTexts()
        {
            Assert.Equal("Announcement Title Is Required.", ParishMessages.AnnouncementTitleRequired);
            Assert.Equal("Announcement Title Must Be 200 Characters Or Fewer.", ParishMessages.AnnouncementTitleTooLong);
            Assert.Equal("Announcement Is Required.", ParishMessages.AnnouncementContentRequired);
            Assert.Equal("Announcement Must Be 20000 Characters Or Fewer.", ParishMessages.AnnouncementContentTooLong);
            Assert.Equal("Date From Is Required.", ParishMessages.AnnouncementDateFromRequired);
            Assert.Equal("Date To Must Be On Or After Date From.", ParishMessages.AnnouncementDateToBeforeDateFrom);
            Assert.Equal("Post To Is Required.", ParishMessages.AnnouncementAudienceRequired);
            Assert.Equal("A Selected Audience Is Not Valid.", ParishMessages.AnnouncementAudienceInvalid);
            Assert.Equal("The Selected Announcement Is Not Valid.", ParishMessages.AnnouncementInvalid);
            Assert.Equal("Choose Both Dates Of The Range.", ParishMessages.AnnouncementRangeIncomplete);
            Assert.Equal("Choose A Date Range Of At Most One Year.", ParishMessages.AnnouncementRangeTooLong);
        }

        /// <summary>The limits are the column sizes and the request bounds.</summary>
        [Fact]
        public void Limits_AreTheColumnSizes()
        {
            Assert.Equal(200, AnnouncementLimits.TitleMaxLength);
            Assert.Equal(20000, AnnouncementLimits.ContentMaxLength);
            Assert.Equal(20, AnnouncementLimits.AudiencesMax);
            Assert.Equal(366, AnnouncementLimits.RangeMaxDays);
            Assert.Equal(-1, AnnouncementLimits.UnboundedTextSize);
        }

        #endregion Catalog and limits

        #region Add form

        /// <summary>A complete add form is valid, and so is one without Date To.</summary>
        [Fact]
        public void Add_Valid_IsValid()
        {
            var input = Form();

            Assert.Empty(Messages(input));
            input.DateTo = null;
            Assert.Empty(Messages(input));
        }

        /// <summary>An empty add form gives the required message of each required field, in rule order.</summary>
        [Fact]
        public void Add_Empty_GivesEveryRequiredMessage()
        {
            Assert.Equal(
                [
                    ParishMessages.AnnouncementTitleRequired, ParishMessages.AnnouncementContentRequired, ParishMessages.AnnouncementDateFromRequired,
                    ParishMessages.AnnouncementAudienceRequired
                ],
                Messages(new AnnouncementDTO()));
        }

        /// <summary>A title and a content of white space only count as missing.</summary>
        [Fact]
        public void Add_WhiteSpaceTexts_GiveTheRequiredMessages()
        {
            var input = Form();
            input.Title = "   ";
            input.Content = "\r\n ";

            Assert.Equal([ParishMessages.AnnouncementTitleRequired, ParishMessages.AnnouncementContentRequired], Messages(input));
        }

        /// <summary>The title and the content at their limits are valid.</summary>
        [Fact]
        public void Add_AtTheLimits_IsValid()
        {
            var input = Form();
            input.Title = new string('a', AnnouncementLimits.TitleMaxLength);
            input.Content = new string('a', AnnouncementLimits.ContentMaxLength);

            Assert.Empty(Messages(input));
        }

        /// <summary>The title and the content one character above their limits give their own messages, and only those.</summary>
        [Fact]
        public void Add_OneAboveTheLimits_GivesTheirMessages()
        {
            var input = Form();
            input.Title = new string('a', AnnouncementLimits.TitleMaxLength + 1);
            input.Content = new string('a', AnnouncementLimits.ContentMaxLength + 1);

            Assert.Equal([ParishMessages.AnnouncementTitleTooLong, ParishMessages.AnnouncementContentTooLong], Messages(input));
        }

        /// <summary>Date To before Date From gives its message only.</summary>
        [Fact]
        public void Add_DateToBeforeDateFrom_GivesTheOrderMessage()
        {
            var input = Form();
            input.DateTo = input.DateFrom!.Value.AddDays(-1);

            Assert.Equal([ParishMessages.AnnouncementDateToBeforeDateFrom], Messages(input));
        }

        /// <summary>Date To on Date From is valid (a one-day announcement).</summary>
        [Fact]
        public void Add_DateToOnDateFrom_IsValid()
        {
            var input = Form();
            input.DateTo = input.DateFrom;

            Assert.Empty(Messages(input));
        }

        /// <summary>Without Date From only the required message is given, the order rule of Date To does not run.</summary>
        [Fact]
        public void Add_NoDateFromWithDateTo_GivesTheRequiredMessageOnly()
        {
            var input = Form();
            input.DateFrom = null;

            Assert.Equal([ParishMessages.AnnouncementDateFromRequired], Messages(input));
        }

        /// <summary>An empty or missing audience gives the Post To message only.</summary>
        [Fact]
        public void Add_NoAudience_GivesTheRequiredMessage()
        {
            var empty = Form();
            empty.AudienceIds = [];
            var missing = Form();
            missing.AudienceIds = null!;

            Assert.Equal([ParishMessages.AnnouncementAudienceRequired], Messages(empty));
            Assert.Equal([ParishMessages.AnnouncementAudienceRequired], Messages(missing));
        }

        /// <summary>Twenty distinct audiences are valid and twenty-one give the audience message once.</summary>
        [Fact]
        public void Add_AudienceCount_TwentyIsTheEdge()
        {
            var atLimit = Form();
            atLimit.AudienceIds = Audiences(AnnouncementLimits.AudiencesMax);
            var overLimit = Form();
            overLimit.AudienceIds = Audiences(AnnouncementLimits.AudiencesMax + 1);

            Assert.Empty(Messages(atLimit));
            Assert.Equal([ParishMessages.AnnouncementAudienceInvalid], Messages(overLimit));
        }

        /// <summary>An audience given twice gives the audience message once.</summary>
        [Fact]
        public void Add_DuplicateAudience_GivesTheAudienceMessage()
        {
            var input = Form();
            input.AudienceIds = [4, -1, 4];

            Assert.Equal([ParishMessages.AnnouncementAudienceInvalid], Messages(input));
        }

        /// <summary>A zero audience gives the audience message once.</summary>
        [Fact]
        public void Add_ZeroAudience_GivesTheAudienceMessage()
        {
            var input = Form();
            input.AudienceIds = [-1, 0, 4];

            Assert.Equal([ParishMessages.AnnouncementAudienceInvalid], Messages(input));
        }

        /// <summary>The negative codes (All, Family Head, Ministries Head) and the positive roles are valid, alone or together.</summary>
        /// <param name="audience">An audience code.</param>
        [Theory]
        [InlineData(-1)]
        [InlineData(-2)]
        [InlineData(-3)]
        [InlineData(4)]
        public void Add_NonZeroAudience_IsValid(int audience)
        {
            var input = Form();
            input.AudienceIds = [audience];

            Assert.Empty(Messages(input));
            input.AudienceIds = [-1, -2, -3, 4, 5];
            Assert.Empty(Messages(input));
        }

        #endregion Add form

        #region Edit form

        /// <summary>A complete edit form is valid.</summary>
        [Fact]
        public void Update_Valid_IsValid()
        {
            Assert.Empty(Messages(UpdateForm()));
        }

        /// <summary>An edit form without a positive identifier gives the announcement message only.</summary>
        /// <param name="id">The identifier.</param>
        [Theory]
        [MemberData(nameof(NonPositive))]
        public void Update_NonPositiveId_GivesTheAnnouncementMessage(int id)
        {
            var input = UpdateForm();
            input.Id = id;

            Assert.Equal([ParishMessages.AnnouncementInvalid], Messages(input));
        }

        /// <summary>An edit form keeps every rule of the add form, then the identifier rule.</summary>
        [Fact]
        public void Update_KeepsTheAddRules()
        {
            var limits = UpdateForm();
            limits.Title = new string('a', AnnouncementLimits.TitleMaxLength + 1);
            limits.DateTo = limits.DateFrom!.Value.AddDays(-1);
            limits.AudienceIds = [4, 4];

            Assert.Equal(
                [
                    ParishMessages.AnnouncementTitleRequired, ParishMessages.AnnouncementContentRequired, ParishMessages.AnnouncementDateFromRequired,
                    ParishMessages.AnnouncementAudienceRequired, ParishMessages.AnnouncementInvalid
                ],
                Messages(new AnnouncementUpdateDTO()));
            Assert.Equal(
                [ParishMessages.AnnouncementTitleTooLong, ParishMessages.AnnouncementDateToBeforeDateFrom, ParishMessages.AnnouncementAudienceInvalid],
                Messages(limits));
        }

        #endregion Edit form

        #region Query

        /// <summary>A query without a range (the current announcements) and one with a valid range are valid.</summary>
        [Fact]
        public void Query_NoRangeOrAValidRange_IsValid()
        {
            Assert.Empty(Messages(new AnnouncementQueryDTO()));
            Assert.Empty(Messages(Range(new DateTime(2026, 11, 1), new DateTime(2026, 11, 30))));
        }

        /// <summary>A range of one day (the same first and last day) is valid.</summary>
        [Fact]
        public void Query_OneDayRange_IsValid()
        {
            Assert.Empty(Messages(Range(new DateTime(2026, 11, 15), new DateTime(2026, 11, 15))));
        }

        /// <summary>Only one day of the range gives the incomplete message only.</summary>
        [Fact]
        public void Query_OneDayOfTheRange_GivesTheIncompleteMessage()
        {
            Assert.Equal([ParishMessages.AnnouncementRangeIncomplete], Messages(Range(new DateTime(2026, 11, 1), null)));
            Assert.Equal([ParishMessages.AnnouncementRangeIncomplete], Messages(Range(null, new DateTime(2026, 11, 30))));
        }

        /// <summary>A last day before the first gives the order message only.</summary>
        [Fact]
        public void Query_LastDayBeforeTheFirst_GivesTheOrderMessage()
        {
            Assert.Equal([ParishMessages.AnnouncementDateToBeforeDateFrom], Messages(Range(new DateTime(2026, 11, 30), new DateTime(2026, 11, 1))));
        }

        /// <summary>A range of 366 days counted inclusively is valid (a leap year included), 367 days give the range message only.</summary>
        [Fact]
        public void Query_RangeLength_366DaysIsTheEdge()
        {
            var first = new DateTime(2026, 1, 1);

            Assert.Empty(Messages(Range(first, first.AddDays(AnnouncementLimits.RangeMaxDays - 1))));
            Assert.Empty(Messages(Range(new DateTime(2028, 1, 1), new DateTime(2028, 12, 31))));
            Assert.Equal([ParishMessages.AnnouncementRangeTooLong], Messages(Range(first, first.AddDays(AnnouncementLimits.RangeMaxDays))));
            Assert.Equal([ParishMessages.AnnouncementRangeTooLong], Messages(Range(first, first.AddYears(2))));
        }

        /// <summary>The known sort columns (dateFrom, the default, and title) pass in both directions, and so does no sort.</summary>
        /// <param name="sortBy">The sort column.</param>
        [Theory]
        [InlineData(null)]
        [InlineData("dateFrom")]
        [InlineData("title")]
        public void Query_KnownSort_IsValid(string? sortBy)
        {
            Assert.Empty(Messages(new AnnouncementQueryDTO { SortBy = sortBy }));
            Assert.Empty(Messages(new AnnouncementQueryDTO { SortBy = sortBy, SortDescending = true }));
        }

        /// <summary>A sort value that is not a plain column name gives the sort message.</summary>
        /// <param name="sortBy">The sort value.</param>
        [Theory]
        [InlineData("title;drop")]
        [InlineData("title desc")]
        [InlineData("[title]")]
        [InlineData("title--")]
        public void Query_NotAColumnName_GivesTheSortMessage(string sortBy)
        {
            string[] messages = Messages(new AnnouncementQueryDTO { SortBy = sortBy });
            Assert.NotEmpty(messages);
            Assert.All(messages, message => Assert.Equal(ValidationMessages.SortByInvalid, message));
        }

        /// <summary>A plain column name outside the whitelist (dateFrom, title) gives the sort message once.</summary>
        /// <param name="sortBy">The sort value.</param>
        [Theory]
        [InlineData("content")]
        [InlineData("dateTo")]
        [InlineData("Title")]
        [InlineData("datefrom")]
        public void Query_UnknownColumn_GivesTheSortMessage(string sortBy)
        {
            Assert.Equal([ValidationMessages.SortByInvalid], Messages(new AnnouncementQueryDTO { SortBy = sortBy }));
        }

        /// <summary>The query keeps the shared paging and search rules, alone and with a range.</summary>
        [Fact]
        public void Query_KeepsThePagingRules()
        {
            Assert.Empty(Messages(new AnnouncementQueryDTO { PageSize = Constant.Paging.MaxPageSize, Search = "Pa" }));
            Assert.Equal([ValidationMessages.PageSizeInvalid], Messages(new AnnouncementQueryDTO { PageSize = Constant.Paging.MaxPageSize + 1 }));
            Assert.Equal([ValidationMessages.PageSizeInvalid], Messages(new AnnouncementQueryDTO { PageSize = 0 }));
            Assert.Equal([ValidationMessages.PageNumberInvalid], Messages(new AnnouncementQueryDTO { PageNumber = 0 }));
            Assert.Equal([ValidationMessages.SearchTooLong], Messages(new AnnouncementQueryDTO { Search = new string('a', Constant.Paging.MaxSearchLength + 1) }));
            Assert.Equal(
                [ValidationMessages.PageNumberInvalid, ParishMessages.AnnouncementRangeIncomplete],
                Messages(new AnnouncementQueryDTO { PageNumber = 0, FromDate = new DateTime(2026, 11, 1) }));
        }

        #endregion Query

        /// <summary>Rich text with no text left once it is sanitised (an emptied editor, only a script) counts as missing (P67).</summary>
        /// <param name="content">The rich text.</param>
        [Theory]
        [InlineData("<p><br></p>")]
        [InlineData("<p>&nbsp;</p>")]
        [InlineData("<script>alert(1)</script>")]
        public void Content_RichTextWithoutText_GivesTheRequiredMessage(string content)
        {
            var input = Form();
            input.Content = content;

            Assert.Contains(ParishMessages.AnnouncementContentRequired, new AnnouncementDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage));
        }

        /// <summary>Formatted rich text is valid (P67).</summary>
        [Fact]
        public void Content_FormattedRichText_IsValid()
        {
            var input = Form();
            input.Content = "<p>Mass at <strong>nine</strong>.</p><ul><li>Bring a friend</li></ul>";

            Assert.Empty(new AnnouncementDTOValidator().Validate(input).Errors);
        }
    }
}
