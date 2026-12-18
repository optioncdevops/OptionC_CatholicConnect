namespace CatholicConnect.Diocese.API.Tests.Validators.LegacyDiocese
{
    /// <summary>
    /// Tests for <see cref="LegacyTrainingSessionSaveDTOValidator"/>: start and end required and valid, the end after the start, credit hours a
    /// number above zero with at most two decimals and five characters, instructor and location required and at most 100 characters.
    /// </summary>
    public class LegacyTrainingSessionSaveDTOValidatorTests
    {
        private static LegacyTrainingSessionSaveDTO Valid()
        {
            return new LegacyTrainingSessionSaveDTO { StartDateTime = "2027-02-01T09:00:00", EndDateTime = "2027-02-01T12:00:00", CreditHours = "3", Instructor = "Sister Mary", Location = "Hall A" };
        }

        private static string[] Messages(LegacyTrainingSessionSaveDTO input)
        {
            return [.. new LegacyTrainingSessionSaveDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage)];
        }

        [Fact]
        public void Valid_PassesWithoutErrors()
        {
            Assert.Empty(Messages(Valid()));
        }

        [Fact]
        public void MissingTimes_AreRequired()
        {
            var input = Valid();
            input.StartDateTime = null;
            input.EndDateTime = string.Empty;

            Assert.Equal([LegacyDioceseMessages.TrainingSessionStartRequired, LegacyDioceseMessages.TrainingSessionEndRequired], Messages(input));
        }

        [Fact]
        public void InvalidTimes_AreRefused()
        {
            var input = Valid();
            input.StartDateTime = "tomorrow";
            input.EndDateTime = "later";

            Assert.Equal([LegacyDioceseMessages.TrainingSessionStartInvalid, LegacyDioceseMessages.TrainingSessionEndInvalid], Messages(input));
        }

        [Theory]
        [InlineData("2027-02-01T09:00:00")]
        [InlineData("2027-02-01T08:00:00")]
        public void EndNotAfterStart_IsRefused(string end)
        {
            var input = Valid();
            input.EndDateTime = end;

            Assert.Equal([LegacyDioceseMessages.TrainingSessionEndNotAfterStart], Messages(input));
        }

        [Theory]
        [InlineData("1.5")]
        [InlineData("0.25")]
        [InlineData("99999")]
        [InlineData("99.99")]
        public void CreditHoursInRange_Pass(string hours)
        {
            var input = Valid();
            input.CreditHours = hours;

            Assert.Empty(Messages(input));
        }

        [Theory]
        [InlineData("0")]
        [InlineData("-1")]
        [InlineData("1.255")]
        [InlineData("abc")]
        [InlineData("123456")]
        public void CreditHoursOutOfRange_AreRefused(string hours)
        {
            var input = Valid();
            input.CreditHours = hours;

            Assert.Equal([LegacyDioceseMessages.TrainingCreditHoursInvalid], Messages(input));
        }

        [Fact]
        public void EmptyCreditHours_AreRequired()
        {
            var input = Valid();
            input.CreditHours = " ";

            Assert.Equal([LegacyDioceseMessages.TrainingCreditHoursRequired], Messages(input));
        }

        [Fact]
        public void InstructorAndLocationRules_Apply()
        {
            var input = Valid();
            input.Instructor = string.Empty;
            input.Location = new string('L', LegacyDioceseWriteLimits.TrainingLocationMaxLength + 1);

            Assert.Equal([LegacyDioceseMessages.TrainingInstructorRequired, LegacyDioceseMessages.TrainingLocationTooLong], Messages(input));
        }
    }
}
