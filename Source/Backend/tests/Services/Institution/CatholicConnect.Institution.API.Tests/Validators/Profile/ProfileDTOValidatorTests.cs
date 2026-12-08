namespace CatholicConnect.Institution.API.Tests.Validators.Profile
{
    /// <summary>
    /// Tests for <see cref="ProfileDTOValidator"/>: names required and at most 100 characters.
    /// </summary>
    public class ProfileDTOValidatorTests
    {
        private static string[] Messages(ProfileDTO input)
        {
            return [.. new ProfileDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage)];
        }

        [Fact]
        public void Valid_Passes()
        {
            Assert.Empty(Messages(new ProfileDTO { FirstName = "Ada", LastName = "Lee" }));
        }

        [Fact]
        public void Missing_AnswersTheRequiredMessages()
        {
            string[] messages = Messages(new ProfileDTO());

            Assert.Contains(InstitutionMessages.FirstNameRequired, messages);
            Assert.Contains(InstitutionMessages.LastNameRequired, messages);
        }

        [Fact]
        public void TooLong_AnswersTheLengthMessages()
        {
            string tooLong = new('n', AuthenticationLimits.NameMaxLength + 1);

            string[] messages = Messages(new ProfileDTO { FirstName = tooLong, LastName = tooLong });

            Assert.Contains(InstitutionMessages.FirstNameTooLong, messages);
            Assert.Contains(InstitutionMessages.LastNameTooLong, messages);
        }
    }
}
