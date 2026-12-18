namespace CatholicConnect.Diocese.API.Tests.Validators.LegacyDiocese
{
    /// <summary>
    /// Tests for <see cref="LegacyTrainingEventSaveDTOValidator"/>: event name, content, capacity 1 to 32767, registration dates, at least one
    /// session, each session valid and not before the registration start, and no overlap between sessions.
    /// </summary>
    public class LegacyTrainingEventSaveDTOValidatorTests
    {
        private static LegacyTrainingSessionSaveDTO Session(string start, string end)
        {
            return new LegacyTrainingSessionSaveDTO { StartDateTime = start, EndDateTime = end, CreditHours = "2", Instructor = "Sister Mary", Location = "Hall A" };
        }

        private static LegacyTrainingEventSaveDTO Valid()
        {
            return new LegacyTrainingEventSaveDTO
            {
                Title = "Catechist Day",
                Description = "<p>Agenda</p>",
                Capacity = 40,
                RegistrationStartDate = "2027-01-10",
                RegistrationEndDate = "2027-01-31",
                Sessions = [Session("2027-02-01T09:00:00", "2027-02-01T11:00:00"), Session("2027-02-01T11:00:00", "2027-02-01T13:00:00")],
            };
        }

        private static string[] Messages(LegacyTrainingEventSaveDTO input)
        {
            return [.. new LegacyTrainingEventSaveDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage)];
        }

        [Fact]
        public void Valid_PassesWithoutErrors()
        {
            Assert.Empty(Messages(Valid()));
        }

        [Fact]
        public void TitleRules_Apply()
        {
            var input = Valid();
            input.Title = null;
            Assert.Equal([LegacyDioceseMessages.TrainingTitleRequired], Messages(input));

            input.Title = new string('T', LegacyDioceseWriteLimits.TrainingTitleMaxLength + 1);
            Assert.Equal([LegacyDioceseMessages.TrainingTitleTooLong], Messages(input));
        }

        [Theory]
        [InlineData(null)]
        [InlineData("<p><br></p>")]
        [InlineData("<script>alert(1)</script>")]
        public void ContentWithoutText_IsRequired(string? content)
        {
            var input = Valid();
            input.Description = content;

            Assert.Equal([LegacyDioceseMessages.TrainingContentRequired], Messages(input));
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-5)]
        [InlineData(32768)]
        public void CapacityOutOfRange_IsRefused(int capacity)
        {
            var input = Valid();
            input.Capacity = capacity;

            Assert.Equal([LegacyDioceseMessages.TrainingCapacityInvalid], Messages(input));
        }

        [Fact]
        public void CapacityAtTheLimits_Passes()
        {
            var input = Valid();
            input.Capacity = LegacyDioceseWriteLimits.TrainingCapacityMax;
            Assert.Empty(Messages(input));

            input.Capacity = LegacyDioceseWriteLimits.TrainingCapacityMin;
            Assert.Empty(Messages(input));
        }

        [Fact]
        public void RegistrationDateRules_Apply()
        {
            var input = Valid();
            input.RegistrationStartDate = string.Empty;
            input.RegistrationEndDate = "someday";
            Assert.Equal([LegacyDioceseMessages.TrainingRegistrationStartRequired, LegacyDioceseMessages.TrainingRegistrationEndInvalid], Messages(input));

            input = Valid();
            input.RegistrationEndDate = "2027-01-09";
            Assert.Equal([LegacyDioceseMessages.TrainingRegistrationEndBeforeStart], Messages(input));
        }

        [Fact]
        public void NoSession_IsRequired()
        {
            var input = Valid();
            input.Sessions = [];

            Assert.Equal([LegacyDioceseMessages.TrainingSessionsRequired], Messages(input));
        }

        [Fact]
        public void OverlappingSessions_AreRefused()
        {
            var input = Valid();
            input.Sessions = [Session("2027-02-01T09:00:00", "2027-02-01T11:00:00"), Session("2027-02-01T10:30:00", "2027-02-01T12:00:00")];

            Assert.Equal([LegacyDioceseMessages.TrainingSessionsOverlap], Messages(input));
        }

        [Fact]
        public void SessionBeforeTheRegistrationStart_IsRefused()
        {
            var input = Valid();
            input.Sessions = [Session("2027-01-09T09:00:00", "2027-01-09T11:00:00")];

            Assert.Equal([LegacyDioceseMessages.TrainingSessionStartBeforeRegistration], Messages(input));
        }

        [Fact]
        public void InvalidSession_IsReportedWithItsIndex()
        {
            var input = Valid();
            input.Sessions![1].CreditHours = string.Empty;

            var errors = new LegacyTrainingEventSaveDTOValidator().Validate(input).Errors;

            var error = Assert.Single(errors);
            Assert.Equal("Sessions[1].CreditHours", error.PropertyName);
            Assert.Equal(LegacyDioceseMessages.TrainingCreditHoursRequired, error.ErrorMessage);
        }
    }
}
