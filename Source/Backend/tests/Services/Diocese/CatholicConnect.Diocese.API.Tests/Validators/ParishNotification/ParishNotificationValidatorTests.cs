namespace CatholicConnect.Diocese.API.Tests.Validators.ParishNotification
{
    /// <summary>
    /// Tests for the parish notification validators: the title and the text (the limits of Diocese.ParishNotification), the recipient groups, the scope with its vicariate or parishes, the
    /// identifier of a cancel and the list query (the shared paging rules).
    /// </summary>
    public class ParishNotificationValidatorTests
    {
        private static ParishNotificationDTO Valid()
        {
            return new ParishNotificationDTO
            {
                Title = "Lenten Retreat",
                Content = "Plain text.",
                StartDate = DateTime.Today,
                EndDate = DateTime.Today.AddDays(30),
                ToAdministrators = true,
                ToStaff = false,
                Scope = ParishNotificationScope.EveryParish
            };
        }

        private static string[] Messages(ParishNotificationDTO input)
        {
            return [.. new ParishNotificationDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage)];
        }

        [Fact]
        public void Valid_EveryScope_PassesWithoutErrors()
        {
            Assert.Empty(Messages(Valid()));

            var vicariate = Valid();
            vicariate.Scope = ParishNotificationScope.Vicariate;
            vicariate.VicariateId = 3;
            Assert.Empty(Messages(vicariate));

            var chosen = Valid();
            chosen.Scope = ParishNotificationScope.ChosenParishes;
            chosen.ParishIds = [4, 5];
            Assert.Empty(Messages(chosen));
        }

        [Theory]
        [InlineData("")]
        [InlineData("   ")]
        public void Title_Empty_FailsWithTitleRequired(string title)
        {
            var input = Valid();
            input.Title = title;

            Assert.Equal([DioceseMessages.ParishNotificationTitleRequired], Messages(input));
        }

        [Fact]
        public void Title_AtTheLimit_PassesAndOneOverFails()
        {
            var input = Valid();
            input.Title = new string('t', ParishNotificationLimits.TitleMaxLength);
            Assert.Empty(Messages(input));

            input.Title = new string('t', ParishNotificationLimits.TitleMaxLength + 1);
            Assert.Equal([DioceseMessages.ParishNotificationTitleTooLong], Messages(input));
        }

        [Theory]
        [InlineData("")]
        [InlineData("  ")]
        public void Content_Empty_FailsWithContentRequired(string content)
        {
            var input = Valid();
            input.Content = content;

            Assert.Equal([DioceseMessages.ParishNotificationContentRequired], Messages(input));
        }

        [Fact]
        public void Content_AtTheLimit_PassesAndOneOverFails()
        {
            var input = Valid();
            input.Content = new string('c', ParishNotificationLimits.ContentMaxLength);
            Assert.Empty(Messages(input));

            input.Content = new string('c', ParishNotificationLimits.ContentMaxLength + 1);
            Assert.Equal([DioceseMessages.ParishNotificationContentTooLong], Messages(input));
        }

        [Fact]
        public void StartDate_Missing_FailsWithStartDateRequired()
        {
            var input = Valid();
            input.StartDate = null;

            Assert.Equal([DioceseMessages.ParishNotificationStartDateRequired], Messages(input));
        }

        [Fact]
        public void EndDate_Missing_FailsWithEndDateRequired()
        {
            var input = Valid();
            input.EndDate = null;

            Assert.Equal([DioceseMessages.ParishNotificationEndDateRequired], Messages(input));
        }

        [Fact]
        public void Dates_BothMissing_FailWithBothRequired()
        {
            var input = Valid();
            input.StartDate = null;
            input.EndDate = null;

            Assert.Equal([DioceseMessages.ParishNotificationStartDateRequired, DioceseMessages.ParishNotificationEndDateRequired], Messages(input));
        }

        [Fact]
        public void EndDate_SameDayAsStart_Passes()
        {
            var input = Valid();
            input.StartDate = DateTime.Today.AddDays(1);
            input.EndDate = DateTime.Today.AddDays(1).AddHours(18.5);

            Assert.Empty(Messages(input));
        }

        [Theory]
        [InlineData("Retreat <b>now</b>")]
        [InlineData("Retreat<img src=x onerror=alert(1)>")]
        public void Title_WithMarkup_FailsWithTitleHasMarkup(string title)
        {
            var input = Valid();
            input.Title = title;

            Assert.Equal([DioceseMessages.TitleHasMarkup], Messages(input));
        }

        [Fact]
        public void Dates_AlreadyOver_FailWithAlreadyExpired()
        {
            var input = Valid();
            input.StartDate = new DateTime(2020, 1, 1);
            input.EndDate = new DateTime(2020, 1, 2);

            Assert.Equal([DioceseMessages.ParishNotificationAlreadyExpired], Messages(input));
        }

        [Fact]
        public void Dates_StartedInThePastButEndingToday_Pass()
        {
            var input = Valid();
            input.StartDate = DateTime.Today.AddDays(-5);
            input.EndDate = DateTime.Today;

            Assert.Empty(Messages(input));
        }

        [Fact]
        public void EndDate_BeforeStart_FailsWithEndBeforeStart()
        {
            var input = Valid();
            input.StartDate = DateTime.Today.AddDays(2);
            input.EndDate = DateTime.Today.AddDays(1);

            Assert.Equal([DioceseMessages.ParishNotificationEndBeforeStart], Messages(input));
        }

        [Theory]
        [InlineData(true, false)]
        [InlineData(false, true)]
        [InlineData(true, true)]
        public void Recipients_AtLeastOneGroup_Passes(bool toAdministrators, bool toStaff)
        {
            var input = Valid();
            input.ToAdministrators = toAdministrators;
            input.ToStaff = toStaff;

            Assert.Empty(Messages(input));
        }

        [Fact]
        public void Recipients_NeitherGroup_FailsWithRecipientsRequired()
        {
            var input = Valid();
            input.ToAdministrators = false;
            input.ToStaff = false;

            Assert.Equal([DioceseMessages.ParishNotificationRecipientsRequired], Messages(input));
        }

        [Theory]
        [InlineData(0)]
        [InlineData(4)]
        public void Scope_NotOneToThree_FailsWithScopeInvalid(byte scope)
        {
            var input = Valid();
            input.Scope = (ParishNotificationScope)scope;

            Assert.Equal([DioceseMessages.ParishNotificationScopeInvalid], Messages(input));
        }

        [Theory]
        [InlineData(null)]
        [InlineData(0)]
        public void VicariateId_MissingForScopeTwo_FailsWithVicariateRequired(int? vicariateId)
        {
            var input = Valid();
            input.Scope = ParishNotificationScope.Vicariate;
            input.VicariateId = vicariateId;

            Assert.Equal([DioceseMessages.VicariateIdRequired], Messages(input));
        }

        [Fact]
        public void VicariateAndParishes_NotNeededForEveryParish()
        {
            var input = Valid();
            input.VicariateId = null;
            input.ParishIds = [];

            Assert.Empty(Messages(input));
        }

        [Fact]
        public void ParishIds_EmptyForScopeThree_FailsWithParishesRequired()
        {
            var input = Valid();
            input.Scope = ParishNotificationScope.ChosenParishes;
            input.ParishIds = [];

            Assert.Equal([DioceseMessages.ParishNotificationParishesRequired], Messages(input));
        }

        [Fact]
        public void ParishIds_AtTheLimit_PassesAndOneOverFails()
        {
            var input = Valid();
            input.Scope = ParishNotificationScope.ChosenParishes;
            input.ParishIds = [.. Enumerable.Range(1, ParishNotificationLimits.MaxParishes)];
            Assert.Empty(Messages(input));

            input.ParishIds = [.. Enumerable.Range(1, ParishNotificationLimits.MaxParishes + 1)];
            Assert.Equal([DioceseMessages.ParishNotificationParishesTooMany], Messages(input));
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        public void Cancel_IdNotPositive_FailsWithIdRequired(int id)
        {
            string[] messages = [.. new ParishNotificationCancelDTOValidator().Validate(new ParishNotificationCancelDTO { Id = id }).Errors.Select(error => error.ErrorMessage)];

            Assert.Equal([DioceseMessages.ParishNotificationIdRequired], messages);
        }

        [Fact]
        public void Cancel_PositiveId_Passes()
        {
            Assert.True(new ParishNotificationCancelDTOValidator().Validate(new ParishNotificationCancelDTO { Id = 5 }).IsValid);
        }

        [Fact]
        public void Query_Defaults_PassAndAPageSizeOverTheMaximumFails()
        {
            Assert.True(new ParishNotificationQueryDTOValidator().Validate(new ParishNotificationQueryDTO()).IsValid);

            Assert.False(new ParishNotificationQueryDTOValidator().Validate(new ParishNotificationQueryDTO { PageSize = Constant.Paging.MaxPageSize + 1 }).IsValid);
        }
    }
}
