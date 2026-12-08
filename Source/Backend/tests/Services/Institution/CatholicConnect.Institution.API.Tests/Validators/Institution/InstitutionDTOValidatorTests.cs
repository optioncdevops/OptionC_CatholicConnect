namespace CatholicConnect.Institution.API.Tests.Validators.Institution
{
    /// <summary>
    /// Tests for <see cref="InstitutionDTOValidator"/> (Institution Profile form): an empty form and a full valid form pass; each failing rule answers its message.
    /// </summary>
    public class InstitutionDTOValidatorTests
    {
        private readonly InstitutionDTOValidator _validator = new();

        private static InstitutionDTO Valid()
        {
            return new InstitutionDTO
            {
                AddressLine1 = "1 Main Street",
                City = "Austin",
                CountryId = InstitutionProfileLimits.UnitedStatesCountryId,
                StateId = 43,
                ZipCode = "78701",
                Phone = "(512) 555-0100",
                Email = "office@example.org",
                Website = "https://example.org",
                Motto = "Faith And Learning",
                Logo = TestFiles.File("logo.png", TestFiles.Png)
            };
        }

        [Fact]
        public void Validate_EmptyForm_IsValid()
        {
            Assert.True(_validator.Validate(new InstitutionDTO()).IsValid);
        }

        [Fact]
        public void Validate_FullForm_IsValid()
        {
            Assert.True(_validator.Validate(Valid()).IsValid);
        }

        [Fact]
        public void Validate_JpegLogo_IsValid()
        {
            var input = Valid();
            input.Logo = TestFiles.File("logo.jpg", TestFiles.Jpeg);

            Assert.True(_validator.Validate(input).IsValid);
        }

        [Theory]
        [InlineData("zip", InstitutionProfileMessages.ZipInvalidUnitedStates)]
        [InlineData("phone", InstitutionProfileMessages.PhoneInvalid)]
        [InlineData("email", InstitutionProfileMessages.EmailInvalid)]
        [InlineData("website", InstitutionProfileMessages.WebsiteInvalid)]
        [InlineData("state", InstitutionProfileMessages.CountryRequiredForState)]
        [InlineData("motto", InstitutionProfileMessages.MottoTooLong)]
        [InlineData("vision", InstitutionProfileMessages.VisionTooLong)]
        [InlineData("city", InstitutionProfileMessages.CityTooLong)]
        public void Validate_InvalidField_AnswersItsMessage(string field, string message)
        {
            var input = Valid();
            switch (field)
            {
                case "zip": input.ZipCode = "ABC"; break;
                case "phone": input.Phone = "555-01"; break;
                case "email": input.Email = "not-an-email"; break;
                case "website": input.Website = "ftp://example.org"; break;
                case "state": input.CountryId = null; break;
                case "motto": input.Motto = new string('m', InstitutionProfileLimits.MottoMaxLength + 1); break;
                case "vision": input.Vision = new string('v', InstitutionProfileLimits.StatementMaxLength + 1); break;
                default: input.City = new string('c', InstitutionProfileLimits.CityMaxLength + 1); break;
            }

            var result = _validator.Validate(input);

            Assert.Contains(result.Errors, error => error.ErrorMessage == message);
        }

        [Fact]
        public void Validate_PdfOrRenamedLogo_IsRefused()
        {
            var pdf = Valid();
            pdf.Logo = TestFiles.File("logo.pdf", TestFiles.Pdf);
            var renamed = Valid();
            renamed.Logo = TestFiles.File("logo.png", TestFiles.Pdf);

            Assert.Contains(_validator.Validate(pdf).Errors, error => error.ErrorMessage == InstitutionProfileMessages.LogoInvalidType);
            Assert.Contains(_validator.Validate(renamed).Errors, error => error.ErrorMessage == InstitutionProfileMessages.LogoInvalidType);
        }

        [Fact]
        public void Validate_LogoOver1Mb_IsRefused()
        {
            var input = Valid();
            input.Logo = TestFiles.Sized("logo.png", InstitutionProfileLimits.LogoMaxBytes + 1);

            Assert.Contains(_validator.Validate(input).Errors, error => error.ErrorMessage == InstitutionProfileMessages.LogoTooLarge);
        }
    }
}
