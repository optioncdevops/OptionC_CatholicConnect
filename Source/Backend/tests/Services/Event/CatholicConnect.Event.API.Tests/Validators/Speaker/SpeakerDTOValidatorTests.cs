namespace CatholicConnect.Event.API.Tests.Validators.Speaker
{
    /// <summary>
    /// Tests for <see cref="SpeakerDTOValidator"/>: a typed speaker needs valid names and an e-mail; an existing-user speaker needs a positive user id only; the
    /// optional texts keep their column sizes in both cases.
    /// </summary>
    public class SpeakerDTOValidatorTests
    {
        private static SpeakerDTO Typed()
        {
            return new SpeakerDTO { FirstName = "Anne-Marie", LastName = "O'Neil Jr.", Email = "anne@example.org", JobTitle = "Pastor", Organization = "Parish", Profile = "Speaks." };
        }

        private static string[] Messages(SpeakerDTO input)
        {
            return [.. new SpeakerDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage)];
        }

        [Fact]
        public void Typed_ValidValues_IsValid()
        {
            Assert.Empty(Messages(Typed()));
        }

        [Fact]
        public void Typed_AccentedName_IsValid()
        {
            var input = Typed();
            input.FirstName = "José";

            Assert.Empty(Messages(input));
        }

        [Fact]
        public void Typed_NoFirstName_FailsWithFirstNameRequired()
        {
            var input = Typed();
            input.FirstName = " ";

            Assert.Equal([EventMessages.SpeakerFirstNameRequired], Messages(input));
        }

        [Fact]
        public void Typed_NoLastName_FailsWithLastNameRequired()
        {
            var input = Typed();
            input.LastName = string.Empty;

            Assert.Equal([EventMessages.SpeakerLastNameRequired], Messages(input));
        }

        [Fact]
        public void Typed_FirstNameOf101Characters_FailsWithTooLong()
        {
            var input = Typed();
            input.FirstName = new string('a', 101);

            Assert.Equal([EventMessages.SpeakerFirstNameTooLong], Messages(input));
        }

        [Fact]
        public void Typed_LastNameOf101Characters_FailsWithTooLong()
        {
            var input = Typed();
            input.LastName = new string('a', 101);

            Assert.Equal([EventMessages.SpeakerLastNameTooLong], Messages(input));
        }

        [Theory]
        [InlineData("Ann2")]
        [InlineData("<b>Ann</b>")]
        public void Typed_NameWithDigitsOrMarkup_FailsWithNameInvalid(string name)
        {
            var input = Typed();
            input.FirstName = name;

            Assert.Equal([EventMessages.SpeakerNameInvalid], Messages(input));
        }

        [Fact]
        public void Typed_NoEmail_FailsWithEmailRequired()
        {
            var input = Typed();
            input.Email = string.Empty;

            Assert.Equal([EventMessages.EmailRequired], Messages(input));
        }

        [Fact]
        public void Typed_InvalidEmail_FailsWithEmailInvalid()
        {
            var input = Typed();
            input.Email = "not-an-email";

            Assert.Equal([EventMessages.EmailInvalid], Messages(input));
        }

        [Fact]
        public void Typed_EmailOf256Characters_FailsWithTooLong()
        {
            var input = Typed();
            input.Email = new string('a', 244) + "@example.org";

            Assert.Equal([EventMessages.SpeakerEmailTooLong], Messages(input));
        }

        [Fact]
        public void ExistingUser_NoTypedNames_IsValid()
        {
            Assert.Empty(Messages(new SpeakerDTO { UserId = 8, Profile = "A profile." }));
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        public void ExistingUser_UserIdNotPositive_FailsWithUserInvalid(int userId)
        {
            Assert.Equal([EventMessages.SpeakerUserInvalid], Messages(new SpeakerDTO { UserId = userId }));
        }

        [Fact]
        public void Any_JobTitleOf251Characters_Fails()
        {
            var input = Typed();
            input.JobTitle = new string('a', 251);

            Assert.Equal([EventMessages.SpeakerJobTitleTooLong], Messages(input));
        }

        [Fact]
        public void Any_OrganizationOf101Characters_Fails()
        {
            Assert.Equal([EventMessages.SpeakerOrganizationTooLong], Messages(new SpeakerDTO { UserId = 8, Organization = new string('a', 101) }));
        }

        [Fact]
        public void Any_ProfileOf501Characters_Fails()
        {
            Assert.Equal([EventMessages.SpeakerProfileTooLong], Messages(new SpeakerDTO { UserId = 8, Profile = new string('a', 501) }));
        }

        [Fact]
        public void Any_ProfileOf500Characters_IsValid()
        {
            Assert.Empty(Messages(new SpeakerDTO { UserId = 8, Profile = new string('a', 500) }));
        }
    }
}
