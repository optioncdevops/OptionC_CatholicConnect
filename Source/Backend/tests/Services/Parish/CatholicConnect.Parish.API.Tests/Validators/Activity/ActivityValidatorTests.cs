namespace CatholicConnect.Parish.API.Tests.Validators.Activity
{
    /// <summary>
    /// Tests for the activity validators: a valid activity, update, query and calendar range pass, and each failing rule gives its catalog message (the title, the
    /// start, the status, the texts, the participants, the expenses, the organisers, the parent, the identifier and the calendar range rules).
    /// </summary>
    public class ActivityValidatorTests
    {
        /// <summary>Gets participant counts outside 0 to 9999.</summary>
        public static TheoryData<short> BadParticipants { get; } = [-1, ActivityLimits.ParticipantsMax + 1];

        /// <summary>Gets participant counts at the bounds.</summary>
        public static TheoryData<short> GoodParticipants { get; } = [0, ActivityLimits.ParticipantsMax];

        /// <summary>Gets expenses that are negative, above the column's maximum or with three decimals.</summary>
        public static TheoryData<decimal> BadExpenses { get; } = [-0.01m, ActivityLimits.ExpensesMax + 0.01m, 12.505m];

        /// <summary>Gets expenses within the column.</summary>
        public static TheoryData<decimal> GoodExpenses { get; } = [0m, 12.5m, ActivityLimits.ExpensesMax];

        private static ActivityDTO Activity()
        {
            return new ActivityDTO { Title = "Parish Retreat", StartsAt = new DateTime(2026, 3, 14, 9, 30, 0), OrganizerIds = [3, 4] };
        }

        private static ActivityUpdateDTO Update()
        {
            return new ActivityUpdateDTO { Id = 9, Title = "Parish Retreat", StartsAt = new DateTime(2026, 3, 14, 9, 30, 0), OrganizerIds = [3] };
        }

        private static ActivityCalendarQueryDTO Range(DateTime? from, DateTime? to)
        {
            return new ActivityCalendarQueryDTO { FromDate = from, ToDate = to };
        }

        private static string[] Messages(ActivityDTO input)
        {
            return [.. new ActivityDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage)];
        }

        private static string[] Messages(ActivityUpdateDTO input)
        {
            return [.. new ActivityUpdateDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage)];
        }

        private static string[] Messages(ActivityQueryDTO input)
        {
            return [.. new ActivityQueryDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage)];
        }

        private static string[] Messages(ActivityCalendarQueryDTO input)
        {
            return [.. new ActivityCalendarQueryDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage)];
        }

        [Fact]
        public void Activity_Valid_IsValid()
        {
            Assert.Empty(Messages(Activity()));
        }

        [Fact]
        public void Activity_EveryColumnAtItsLimit_IsValid()
        {
            var input = Activity();
            input.Title = new string('a', ActivityLimits.TitleMaxLength);
            input.Scope = new string('a', ActivityLimits.TextMaxLength);
            input.SponsoredBy = new string('a', ActivityLimits.SponsorMaxLength);
            input.Results = new string('a', ActivityLimits.TextMaxLength);
            input.OrganizerIds = [.. Enumerable.Range(1, ActivityLimits.OrganizersMax)];
            input.ParentId = 1;

            Assert.Empty(Messages(input));
        }

        [Fact]
        public void Activity_NoTitleNoStartNoOrganizer_GiveTheirMessages()
        {
            var input = Activity();
            input.Title = string.Empty;
            input.StartsAt = null;
            input.OrganizerIds = [];

            Assert.Equal([ParishMessages.ActivityTitleRequired, ParishMessages.ActivityStartRequired, ParishMessages.ActivityOrganizerRequired], Messages(input));
        }

        [Fact]
        public void Activity_TooLongTexts_GiveTheirMessages()
        {
            var input = Activity();
            input.Title = new string('a', ActivityLimits.TitleMaxLength + 1);
            input.Scope = new string('a', ActivityLimits.TextMaxLength + 1);
            input.SponsoredBy = new string('a', ActivityLimits.SponsorMaxLength + 1);
            input.Results = new string('a', ActivityLimits.TextMaxLength + 1);

            Assert.Equal([ParishMessages.ActivityTitleTooLong, ParishMessages.ActivityScopeTooLong, ParishMessages.ActivitySponsorTooLong, ParishMessages.ActivityResultsTooLong], Messages(input));
        }

        [Theory]
        [InlineData((byte)0)]
        [InlineData((byte)7)]
        public void Activity_StatusOutOfRange_GivesTheStatusMessage(byte status)
        {
            var input = Activity();
            input.Status = status;

            Assert.Equal([ParishMessages.RequestStatusInvalid], Messages(input));
        }

        [Theory]
        [InlineData(null)]
        [InlineData(ActivityStatus.Planned)]
        [InlineData(ActivityStatus.Cancelled)]
        public void Activity_StatusNoneOrInRange_IsValid(byte? status)
        {
            var input = Activity();
            input.Status = status;

            Assert.Empty(Messages(input));
        }

        [Theory]
        [MemberData(nameof(BadParticipants))]
        public void Activity_ParticipantsOutOfRange_GiveTheParticipantsMessageForEachCount(short count)
        {
            var input = Activity();
            input.ParticipantsMen = count;
            input.ParticipantsWomen = count;
            input.ParticipantsChildren = count;

            Assert.Equal([ParishMessages.ActivityParticipantsInvalid, ParishMessages.ActivityParticipantsInvalid, ParishMessages.ActivityParticipantsInvalid], Messages(input));
        }

        [Theory]
        [MemberData(nameof(GoodParticipants))]
        public void Activity_ParticipantsAtTheBounds_AreValid(short count)
        {
            var input = Activity();
            input.ParticipantsMen = count;
            input.ParticipantsWomen = count;
            input.ParticipantsChildren = count;

            Assert.Empty(Messages(input));
        }

        [Theory]
        [MemberData(nameof(BadExpenses))]
        public void Activity_ExpensesInvalid_GiveTheExpensesMessageOnce(decimal expenses)
        {
            var input = Activity();
            input.Expenses = expenses;

            Assert.Equal([ParishMessages.ActivityExpensesInvalid], Messages(input));
        }

        [Theory]
        [MemberData(nameof(GoodExpenses))]
        public void Activity_ExpensesWithinTheColumn_AreValid(decimal expenses)
        {
            var input = Activity();
            input.Expenses = expenses;

            Assert.Empty(Messages(input));
        }

        [Fact]
        public void Activity_TooManyOrganizers_GivesTheTooManyMessage()
        {
            var input = Activity();
            input.OrganizerIds = [.. Enumerable.Range(1, ActivityLimits.OrganizersMax + 1)];

            Assert.Equal([ParishMessages.ActivityOrganizersTooMany], Messages(input));
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-4)]
        public void Activity_ANonPositiveOrganizer_GivesTheOrganizerMessage(int id)
        {
            var input = Activity();
            input.OrganizerIds = [3, id];

            Assert.Equal([ParishMessages.ActivityOrganizerInvalid], Messages(input));
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        public void Activity_ANonPositiveParent_GivesTheParentMessage(int parentId)
        {
            var input = Activity();
            input.ParentId = parentId;

            Assert.Equal([ParishMessages.ActivityParentInvalid], Messages(input));
        }

        [Fact]
        public void Activity_NoParent_IsValid()
        {
            var input = Activity();
            input.ParentId = null;

            Assert.Empty(Messages(input));
        }

        [Fact]
        public void Update_Valid_IsValid()
        {
            Assert.Empty(Messages(Update()));
        }

        [Fact]
        public void Update_NoId_GivesTheActivityMessage()
        {
            var input = Update();
            input.Id = 0;

            Assert.Equal([ParishMessages.ActivityInvalid], Messages(input));
        }

        [Fact]
        public void Update_SharedRules_RunWithTheId()
        {
            var input = Update();
            input.Id = -1;
            input.Title = string.Empty;
            input.Status = 9;

            Assert.Equal([ParishMessages.ActivityTitleRequired, ParishMessages.RequestStatusInvalid, ParishMessages.ActivityInvalid], Messages(input));
        }

        [Fact]
        public void Query_DefaultsAndAParent_AreValid()
        {
            Assert.Empty(Messages(new ActivityQueryDTO()));
            Assert.Empty(Messages(new ActivityQueryDTO { ParentId = 4 }));
        }

        [Fact]
        public void Query_ParentZero_GivesTheParentMessage()
        {
            Assert.Equal([ParishMessages.ActivityParentInvalid], Messages(new ActivityQueryDTO { ParentId = 0 }));
        }

        [Fact]
        public void Query_PageSizeAboveTheMaximum_IsRefused()
        {
            Assert.False(new ActivityQueryDTOValidator().Validate(new ActivityQueryDTO { PageSize = Constant.Paging.MaxPageSize + 1 }).IsValid);
        }

        [Fact]
        public void Calendar_AMonth_IsValid()
        {
            Assert.Empty(Messages(Range(new DateTime(2026, 11, 1), new DateTime(2026, 11, 30))));
            Assert.Empty(Messages(Range(new DateTime(2026, 11, 1), new DateTime(2026, 11, 1))));
        }

        [Fact]
        public void Calendar_MissingDays_GiveTheRangeMessage()
        {
            Assert.Equal([ParishMessages.ActivityCalendarRangeInvalid], Messages(Range(null, new DateTime(2026, 11, 30))));
            Assert.Equal([ParishMessages.ActivityCalendarRangeInvalid], Messages(Range(new DateTime(2026, 11, 1), null)));
            Assert.Equal([ParishMessages.ActivityCalendarRangeInvalid, ParishMessages.ActivityCalendarRangeInvalid], Messages(Range(null, null)));
        }

        [Fact]
        public void Calendar_ToBeforeFrom_GivesTheRangeMessage()
        {
            Assert.Equal([ParishMessages.ActivityCalendarRangeInvalid], Messages(Range(new DateTime(2026, 11, 2), new DateTime(2026, 11, 1))));
        }

        [Fact]
        public void Calendar_SpanOfTheMaximumDays_IsRefusedAndOneLessIsValid()
        {
            var from = new DateTime(2026, 10, 26);

            Assert.Equal([ParishMessages.ActivityCalendarRangeInvalid], Messages(Range(from, from.AddDays(ActivityLimits.CalendarMaxDays))));
            Assert.Empty(Messages(Range(from, from.AddDays(ActivityLimits.CalendarMaxDays - 1))));
        }
    }
}
