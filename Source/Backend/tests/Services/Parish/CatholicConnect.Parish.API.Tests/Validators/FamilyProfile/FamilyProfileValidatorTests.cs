namespace CatholicConnect.Parish.API.Tests.Validators.FamilyProfile
{
    /// <summary>
    /// Tests for <see cref="FamilyProfileUpdateDTOValidator"/>: a valid Edit Family Info dialog passes, and the home phone, e-mail, physical address and (when
    /// it differs) mailing address rules included from FamilyAddressDTOValidator give their catalog messages.
    /// </summary>
    public class FamilyProfileValidatorTests
    {
        /// <summary>Builds a valid form whose mailing address is the physical one.</summary>
        /// <returns>The form.</returns>
        private static FamilyProfileUpdateDTO Valid()
        {
            return new FamilyProfileUpdateDTO { HomePhone = "(555) 123-4567", Email = "smiths@example.org", AddressLine1 = "1 Main St", City = "Springfield", StateId = 5, ZipCode = "12345", CountryId = 1 };
        }

        /// <summary>Builds a valid form with a different, filled mailing address.</summary>
        /// <returns>The form.</returns>
        private static FamilyProfileUpdateDTO WithMailing()
        {
            var input = Valid();
            input.IsMailingSameAsPhysical = false;
            input.MailingAddressLine1 = "PO Box 9";
            input.MailingCity = "Shelbyville";
            input.MailingCountryId = 2;
            input.MailingZipCode = "A1B 2C3";
            return input;
        }

        /// <summary>The messages of the validator for a form, in order.</summary>
        /// <param name="input">The form.</param>
        /// <returns>The messages.</returns>
        private static string[] Messages(FamilyProfileUpdateDTO input)
        {
            return [.. new FamilyProfileUpdateDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage)];
        }

        /// <summary>A form with the mailing address the same as the physical one passes.</summary>
        [Fact]
        public void Update_ValidFormSameMailingAddress_IsValid()
        {
            Assert.Empty(Messages(Valid()));
        }

        /// <summary>A form with a different, filled mailing address passes.</summary>
        [Fact]
        public void Update_ValidFormDifferentMailingAddress_IsValid()
        {
            Assert.Empty(Messages(WithMailing()));
        }

        /// <summary>An empty form reports the phone, e-mail and physical address fields in order.</summary>
        [Fact]
        public void Update_EmptyForm_ReportsEachRequiredField()
        {
            Assert.Equal([ParishMessages.HomePhoneRequired, ParishMessages.ParishEmailRequired, ParishMessages.Address1Required, ParishMessages.CityRequired, ParishMessages.CountryRequired, ParishMessages.ZipRequired], Messages(new FamilyProfileUpdateDTO()));
        }

        /// <summary>A home phone that is too short or not a phone fails with HomePhoneInvalid.</summary>
        /// <param name="phone">The home phone.</param>
        [Theory]
        [InlineData("555-1234")]
        [InlineData("abc")]
        public void Update_HomePhoneInvalid_FailsWithHomePhoneInvalid(string phone)
        {
            var input = Valid();
            input.HomePhone = phone;

            Assert.Equal([ParishMessages.HomePhoneInvalid], Messages(input));
        }

        /// <summary>An e-mail that is not an address fails with ParishEmailInvalid.</summary>
        [Fact]
        public void Update_InvalidEmail_FailsWithParishEmailInvalid()
        {
            var input = Valid();
            input.Email = "not-an-email";

            Assert.Equal([ParishMessages.ParishEmailInvalid], Messages(input));
        }

        /// <summary>A different mailing address without its city fails with CityRequired.</summary>
        [Fact]
        public void Update_DifferentMailingAddressWithoutCity_FailsWithCityRequired()
        {
            var input = WithMailing();
            input.MailingCity = null;

            Assert.Equal([ParishMessages.CityRequired], Messages(input));
        }

        /// <summary>A United States zip in the wrong format fails with ZipInvalidUnitedStates.</summary>
        [Fact]
        public void Update_UnitedStatesZipInTheWrongFormat_FailsWithZipInvalid()
        {
            var input = Valid();
            input.ZipCode = "1234";

            Assert.Equal([ParishMessages.ZipInvalidUnitedStates], Messages(input));
        }
    }
}
