namespace CatholicConnect.Diocese.API.Tests.Validators.Diocese
{
    /// <summary>
    /// Tests for <see cref="DioceseDTOValidator"/>: the rules of the legacy diocese details form, each with its catalog message.
    /// </summary>
    public class DioceseDTOValidatorTests
    {
        private readonly DioceseDTOValidator _validator = new();

        private static DioceseDTO Valid()
        {
            return new DioceseDTO
            {
                Name = "Diocese",
                StartedOn = new DateTime(2001, 1, 1),
                EstablishedOn = new DateTime(2001, 6, 1),
                AddressLine1 = "1 Square",
                City = "City",
                StateId = 5,
                ZipCode = "95014",
                CountryId = 1,
                Email = "office@example.org",
                Mobile = "(555) 555-0101",
                BishopId = 3,
                BishopSecretaryId = 4,
                VicarGeneralId = 5,
                AdministratorId = 3
            };
        }

        [Fact]
        public void Validate_CompleteForm_IsValid()
        {
            Assert.True(_validator.Validate(Valid()).IsValid);
        }

        [Fact]
        public void Validate_OptionalFieldsInTheirFormat_IsValid()
        {
            var input = Valid();
            input.Phone = "+1 555 555 0102";
            input.Fax = "5555550103";
            input.Website = "https://example.org";
            input.ZipCode = "95014-1234";

            Assert.True(_validator.Validate(input).IsValid);
        }

        [Fact]
        public void Validate_EmptyForm_ListsEveryRequiredField()
        {
            var messages = _validator.Validate(new DioceseDTO()).Errors.Select(error => error.ErrorMessage).ToList();

            Assert.Contains(DioceseMessages.DioceseNameRequired, messages);
            Assert.Contains(DioceseMessages.StartDateRequired, messages);
            Assert.Contains(DioceseMessages.EstablishmentDateRequired, messages);
            Assert.Contains(DioceseMessages.AddressLine1Required, messages);
            Assert.Contains(DioceseMessages.CityRequired, messages);
            Assert.Contains(DioceseMessages.StateRequired, messages);
            Assert.Contains(DioceseMessages.ZipCodeRequired, messages);
            Assert.Contains(DioceseMessages.CountryRequired, messages);
            Assert.Contains(DioceseMessages.EmailRequired, messages);
            Assert.Contains(DioceseMessages.MobileRequired, messages);
            Assert.Contains(DioceseMessages.BishopRequired, messages);
            Assert.Contains(DioceseMessages.BishopSecretaryRequired, messages);
            Assert.Contains(DioceseMessages.VicarRequired, messages);
            Assert.Contains(DioceseMessages.AdministratorRequired, messages);
        }

        [Fact]
        public void Validate_EstablishmentBeforeStart_Fails()
        {
            var input = Valid();
            input.EstablishedOn = input.StartedOn!.Value.AddDays(-1);

            Assert.Contains(_validator.Validate(input).Errors, error => error.ErrorMessage == DioceseMessages.EstablishmentDateBeforeStart);
        }

        [Fact]
        public void Validate_StartDateNextWeek_Fails()
        {
            var input = Valid();
            input.StartedOn = DateTime.UtcNow.Date.AddDays(7);
            input.EstablishedOn = input.StartedOn;

            Assert.Contains(_validator.Validate(input).Errors, error => error.ErrorMessage == DioceseMessages.StartDateInFuture);
        }

        [Theory]
        [InlineData("1234")]
        [InlineData("ABCDE")]
        public void Validate_ZipCodeNotInTheLegacyFormat_Fails(string zipCode)
        {
            var input = Valid();
            input.ZipCode = zipCode;

            Assert.Contains(_validator.Validate(input).Errors, error => error.ErrorMessage == DioceseMessages.ZipCodeInvalid);
        }

        [Fact]
        public void Validate_MobileWithFewerThanTenDigits_Fails()
        {
            var input = Valid();
            input.Mobile = "555-0101";

            Assert.Contains(_validator.Validate(input).Errors, error => error.ErrorMessage == DioceseMessages.MobileInvalid);
        }

        [Fact]
        public void Validate_FaxWithLetters_Fails()
        {
            var input = Valid();
            input.Fax = "555-FAX";

            Assert.Contains(_validator.Validate(input).Errors, error => error.ErrorMessage == DioceseMessages.FaxInvalid);
        }

        [Theory]
        [InlineData("example.org")]
        [InlineData("ftp://example.org")]
        public void Validate_WebsiteNotAnHttpAddress_Fails(string website)
        {
            var input = Valid();
            input.Website = website;

            Assert.Contains(_validator.Validate(input).Errors, error => error.ErrorMessage == DioceseMessages.WebsiteInvalid);
        }

        [Fact]
        public void Validate_PersonIdZero_Fails()
        {
            var input = Valid();
            input.VicarGeneralId = 0;

            Assert.Contains(_validator.Validate(input).Errors, error => error.ErrorMessage == DioceseMessages.PersonInvalid);
        }

        [Fact]
        public void Validate_NameLongerThanTheColumn_Fails()
        {
            var input = Valid();
            input.Name = new string('a', DioceseLimits.NameMaxLength + 1);

            Assert.Contains(_validator.Validate(input).Errors, error => error.ErrorMessage == DioceseMessages.DioceseNameTooLong);
        }
    }
}
