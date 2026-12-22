namespace CatholicConnect.Diocese.API.Tests.Validators.Activity
{
    /// <summary>
    /// Tests for the activity validators: the title, the start, the status, the texts, the participant counts, the expenses (a number in range) and the organizers (at least one, no more than
    /// the limit, positive and distinct ids), the owner of an add, the identifier of an update, the list query and the form-lists query.
    /// </summary>
    public class ActivityValidatorTests
    {
        private static ActivityDTO Valid()
        {
            return new ActivityDTO { OwnerId = 4, Title = "Walk", StartsAt = new DateTime(2024, 3, 10, 9, 30, 0), Status = 1, Objective = "O", SponsoredBy = "S", ParticipantsMen = 1, ParticipantsWomen = 2, ParticipantsChildren = 3, Expenses = 10.5m, ResultsAchieved = "R", OrganizerIds = [1, 2] };
        }

        private static string[] Messages(ActivityDTO input)
        {
            return [.. new ActivityDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage)];
        }

        [Fact]
        public void Valid_PassesWithoutErrors()
        {
            Assert.Empty(Messages(Valid()));
        }

        [Fact]
        public void Start_MayBeInTheFuture_AnActivityCanBePlanned()
        {
            var input = Valid();
            input.StartsAt = DateTime.UtcNow.AddMonths(2);

            Assert.Empty(Messages(input));
        }

        [Fact]
        public void Title_Empty_FailsAndTooLongFails()
        {
            var input = Valid();
            input.Title = "";
            Assert.Equal([DioceseMessages.ActivityTitleRequired], Messages(input));

            input.Title = new string('t', ActivityLimits.TitleMaxLength);
            Assert.Empty(Messages(input));

            input.Title = new string('t', ActivityLimits.TitleMaxLength + 1);
            Assert.Equal([DioceseMessages.ActivityTitleTooLong], Messages(input));
        }

        [Fact]
        public void Start_NotGiven_Fails()
        {
            var input = Valid();
            input.StartsAt = default;

            Assert.Equal([DioceseMessages.ActivityStartRequired], Messages(input));
        }

        [Theory]
        [InlineData(1)]
        [InlineData(6)]
        public void Status_OneToSix_Passes(int status)
        {
            var input = Valid();
            input.Status = status;

            Assert.Empty(Messages(input));
        }

        [Theory]
        [InlineData(0)]
        [InlineData(7)]
        public void Status_OutsideOneToSix_Fails(int status)
        {
            var input = Valid();
            input.Status = status;

            Assert.Equal([DioceseMessages.ActivityStatusInvalid], Messages(input));
        }

        [Fact]
        public void Texts_OverTheirLimits_EachFails()
        {
            var input = Valid();
            input.Objective = new string('o', ActivityLimits.TextMaxLength + 1);
            input.ResultsAchieved = new string('r', ActivityLimits.TextMaxLength + 1);
            input.SponsoredBy = new string('s', ActivityLimits.SponsoredByMaxLength + 1);

            string[] messages = Messages(input);

            Assert.Contains(DioceseMessages.ActivityObjectiveTooLong, messages);
            Assert.Contains(DioceseMessages.ActivityResultsTooLong, messages);
            Assert.Contains(DioceseMessages.ActivitySponsorTooLong, messages);
        }

        [Theory]
        [InlineData(-1)]
        [InlineData(10000)]
        public void Participants_OutOfRange_EachKindFails(int count)
        {
            var input = Valid();
            input.ParticipantsMen = count;
            input.ParticipantsWomen = count;
            input.ParticipantsChildren = count;

            string[] messages = Messages(input);

            Assert.Equal(3, messages.Count(message => message == DioceseMessages.ActivityParticipantsInvalid));
        }

        [Theory]
        [InlineData(0)]
        [InlineData(9999)]
        public void Participants_AtTheEdges_Pass(int count)
        {
            var input = Valid();
            input.ParticipantsMen = count;
            input.ParticipantsWomen = count;
            input.ParticipantsChildren = count;

            Assert.Empty(Messages(input));
        }

        [Fact]
        public void Expenses_ZeroAndTheMaximum_PassNegativeAndOverFail()
        {
            var input = Valid();
            input.Expenses = 0m;
            Assert.Empty(Messages(input));

            input.Expenses = ActivityLimits.ExpensesMax;
            Assert.Empty(Messages(input));

            input.Expenses = -0.01m;
            Assert.Equal([DioceseMessages.ActivityExpensesInvalid], Messages(input));

            input.Expenses = ActivityLimits.ExpensesMax + 0.01m;
            Assert.Equal([DioceseMessages.ActivityExpensesInvalid], Messages(input));
        }

        [Fact]
        public void Organizers_None_FailsWithRequired()
        {
            var input = Valid();
            input.OrganizerIds = [];

            Assert.Equal([DioceseMessages.ActivityOrganizersRequired], Messages(input));
        }

        [Fact]
        public void Organizers_MoreThanTheLimit_Fails()
        {
            var input = Valid();
            input.OrganizerIds = [.. Enumerable.Range(1, ActivityLimits.MaxOrganizers + 1)];

            Assert.Equal([DioceseMessages.ActivityOrganizersTooMany], Messages(input));
        }

        [Fact]
        public void Organizers_AtTheLimit_Pass()
        {
            var input = Valid();
            input.OrganizerIds = [.. Enumerable.Range(1, ActivityLimits.MaxOrganizers)];

            Assert.Empty(Messages(input));
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-3)]
        public void Organizers_ANonPositiveId_Fails(int id)
        {
            var input = Valid();
            input.OrganizerIds = [1, id];

            Assert.Equal([DioceseMessages.ActivityOrganizerIdInvalid], Messages(input));
        }

        [Fact]
        public void Organizers_ThePersonTwice_Fails()
        {
            var input = Valid();
            input.OrganizerIds = [5, 5];

            Assert.Equal([DioceseMessages.ActivityOrganizerIdInvalid], Messages(input));
        }

        [Fact]
        public void Add_WithoutAnOwner_FailsWithOwnerRequired()
        {
            var input = Valid();
            input.OwnerId = 0;

            Assert.Equal([DioceseMessages.ActivityOwnerRequired], Messages(input));
        }

        [Fact]
        public void Update_NeedsAnId_AndTakesNoOwner()
        {
            var valid = new ActivityUpdateDTO { Id = 3, Title = "Walk", StartsAt = new DateTime(2024, 3, 10), Status = 1, OrganizerIds = [1] };
            var noId = new ActivityUpdateDTO { Title = "Walk", StartsAt = new DateTime(2024, 3, 10), Status = 1, OrganizerIds = [1] };

            Assert.True(new ActivityUpdateDTOValidator().Validate(valid).IsValid);
            Assert.Equal([DioceseMessages.ActivityIdRequired], new ActivityUpdateDTOValidator().Validate(noId).Errors.Select(error => error.ErrorMessage));
            Assert.DoesNotContain(typeof(ActivityUpdateDTO).GetProperties(), property => property.Name == "OwnerId");
        }

        [Fact]
        public void Query_NeedsTheOwnerAndTheSharedPagingRules()
        {
            Assert.True(new ActivityQueryDTOValidator().Validate(new ActivityQueryDTO { OwnerId = 1, PageNumber = 1, PageSize = 10 }).IsValid);
            Assert.False(new ActivityQueryDTOValidator().Validate(new ActivityQueryDTO { OwnerId = 0, PageNumber = 1, PageSize = 10 }).IsValid);
            Assert.False(new ActivityQueryDTOValidator().Validate(new ActivityQueryDTO { OwnerId = 1, PageNumber = 0, PageSize = 10 }).IsValid);
        }

        [Theory]
        [InlineData(1, true)]
        [InlineData(50, true)]
        [InlineData(0, false)]
        [InlineData(51, false)]
        public void PersonQuery_RowCountBetweenOneAndFifty(int rows, bool valid)
        {
            var result = new ActivityPersonQueryDTOValidator().Validate(new ActivityPersonQueryDTO { OwnerId = 1, PageSize = rows });

            Assert.Equal(valid, result.IsValid);
        }

        [Fact]
        public void PersonQuery_NeedsTheOwner_AndALimitedSearch()
        {
            Assert.False(new ActivityPersonQueryDTOValidator().Validate(new ActivityPersonQueryDTO { OwnerId = 0, PageSize = 10 }).IsValid);
            Assert.False(new ActivityPersonQueryDTOValidator().Validate(new ActivityPersonQueryDTO { OwnerId = 1, PageSize = 10, Search = new string('x', Constant.Paging.MaxSearchLength + 1) }).IsValid);
        }

        /// <summary>
        /// Every plain-text field of an activity refuses an HTML tag with its own message.
        /// </summary>
        [Fact]
        public void PlainTextFields_WithHtmlTag_EachFailsWithTheHtmlMessage()
        {
            var input = Valid();
            input.Title = "<b>x</b>";
            input.Objective = "<b>x</b>";
            input.ResultsAchieved = "<b>x</b>";
            input.SponsoredBy = "<b>x</b>";

            Assert.Equal(["Title Must Not Contain HTML Tags.", "Objective Must Not Contain HTML Tags.", "Results Achieved Must Not Contain HTML Tags.", "Sponsored By Must Not Contain HTML Tags."], Messages(input));
        }

        /// <summary>
        /// Plain text with an apostrophe, an ampersand and a less-than sign that opens no tag passes.
        /// </summary>
        [Fact]
        public void PlainTextFields_WithPunctuation_Pass()
        {
            var input = Valid();
            input.Title = "Faith & Light, St. Mary's";
            input.Objective = "Under 5 < 6 people";
            input.ResultsAchieved = "Done";
            input.SponsoredBy = "Knights of Columbus";

            Assert.Empty(Messages(input));
        }
    }
}
