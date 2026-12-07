namespace CatholicConnect.Seminary.API.Tests.Validators.SeminaryProfile
{
    /// <summary>
    /// Tests for the Seminary Profile validator: a valid form passes and each failing rule (stages of the type, academic year format, start month) answers its message.
    /// </summary>
    public class SeminaryProfileValidatorTests
    {
        private static SeminaryProfileDTO Profile()
        {
            return new SeminaryProfileDTO
            {
                Name = "St. Mary Seminary",
                SeminaryType = 2,
                StageIds = [1, 2, 3, 4],
                City = "Cleveland",
                CountryId = 1,
                Email = "office@stmary.org",
                AcademicYearStartMonth = 8,
                CurrentAcademicYear = "2026-2027",
            };
        }

        private static IEnumerable<string> Messages<T>(AbstractValidator<T> validator, T input)
        {
            return validator.Validate(input).Errors.Select(error => error.ErrorMessage);
        }

        [Fact]
        public void Profile_ValidForm_Passes()
        {
            Assert.True(new SeminaryProfileDTOValidator().Validate(Profile()).IsValid);
        }

        [Fact]
        public void Profile_MinorSeminaryWithAPpfStage_IsRefused()
        {
            var input = Profile();
            input.SeminaryType = 1;

            Assert.Contains(SeminaryMessages.StagesInvalid, Messages(new SeminaryProfileDTOValidator(), input));
        }

        [Theory]
        [InlineData("2026")]
        [InlineData("2026/2027")]
        [InlineData("")]
        public void Profile_AcademicYearNotLikeTheFormat_IsRefused(string academicYear)
        {
            var input = Profile();
            input.CurrentAcademicYear = academicYear;

            Assert.Contains(SeminaryMessages.AcademicYearInvalid, Messages(new SeminaryProfileDTOValidator(), input));
        }

        [Fact]
        public void Profile_StartMonthOutOfRange_IsRefused()
        {
            var input = Profile();
            input.AcademicYearStartMonth = 13;

            Assert.Contains(SeminaryMessages.StartMonthInvalid, Messages(new SeminaryProfileDTOValidator(), input));
        }

        /// <summary>A phone or fax with fewer than 10 digits is refused with its own message; masked 10-digit numbers pass.</summary>
        [Fact]
        public void Profile_PhoneAndFax_NeedTenDigits()
        {
            var input = Profile();
            input.Phone = "(216) 555-01";
            input.Fax = "555-0101";

            var messages = Messages(new SeminaryProfileDTOValidator(), input).ToList();

            Assert.Contains(SeminaryMessages.ProfilePhoneInvalid, messages);
            Assert.Contains(SeminaryMessages.ProfileFaxInvalid, messages);

            input.Phone = "(216) 555-0100";
            input.Fax = "(216) 555-0101";
            Assert.True(new SeminaryProfileDTOValidator().Validate(input).IsValid);
        }

        /// <summary>A United States zip code is 5 digits or ZIP+4; another country's zip code is not checked for that form.</summary>
        /// <param name="countryId">The country.</param>
        /// <param name="zipCode">The zip code.</param>
        /// <param name="valid">Whether the form passes.</param>
        [Theory]
        [InlineData(1, "44101", true)]
        [InlineData(1, "44101-1234", true)]
        [InlineData(1, "4410", false)]
        [InlineData(2, "SW1A 1AA", true)]
        public void Profile_ZipCode_FollowsTheUnitedStatesRule(int countryId, string zipCode, bool valid)
        {
            var input = Profile();
            input.CountryId = countryId;
            input.ZipCode = zipCode;

            Assert.Equal(!valid, Messages(new SeminaryProfileDTOValidator(), input).Contains(SeminaryMessages.ZipInvalidUnitedStates));
        }

        /// <summary>A seminary e-mail without a domain is refused.</summary>
        [Fact]
        public void Profile_EmailWithoutDomain_IsRefused()
        {
            var input = Profile();
            input.Email = "office@stmary";

            Assert.Contains(SeminaryMessages.ProfileEmailInvalid, Messages(new SeminaryProfileDTOValidator(), input));
        }
    }
}
