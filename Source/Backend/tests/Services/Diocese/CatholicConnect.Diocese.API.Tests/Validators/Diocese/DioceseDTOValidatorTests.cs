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
            Assert.Contains(DioceseMessages.BishopRequired, messages);
            Assert.Contains(DioceseMessages.StartDateRequired, messages);
            Assert.Contains(DioceseMessages.EstablishmentDateRequired, messages);
            Assert.Contains(DioceseMessages.AddressLine1Required, messages);
            Assert.Contains(DioceseMessages.CityRequired, messages);
            Assert.Contains(DioceseMessages.StateRequired, messages);
            Assert.Contains(DioceseMessages.ZipCodeRequired, messages);
            Assert.Contains(DioceseMessages.CountryRequired, messages);
            Assert.Contains(DioceseMessages.EmailRequired, messages);
            Assert.Contains(DioceseMessages.MobileRequired, messages);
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

            Assert.True(Raised(_validator.Validate(input), nameof(DioceseDTO.Mobile), DioceseMessages.PhoneNumberImpossible));
        }

        [Fact]
        public void Validate_FaxWithLetters_Fails()
        {
            var input = Valid();
            input.Fax = "555-FAX";

            Assert.True(Raised(_validator.Validate(input), nameof(DioceseDTO.Fax), DioceseMessages.PhoneNumberImpossible));
        }

        [Theory]
        [InlineData("example.org")]
        [InlineData("ftp://example.org")]
        public void Validate_WebsiteNotAnHttpAddress_Fails(string website)
        {
            var input = Valid();
            input.Website = website;

            Assert.True(Raised(_validator.Validate(input), nameof(DioceseDTO.Website), DioceseMessages.WebsiteAddressInvalid));
        }

        [Fact]
        public void Validate_BishopMissing_FailsWithItsMessage()
        {
            var input = Valid();
            input.BishopId = null;

            Assert.Contains(_validator.Validate(input).Errors, error => error.ErrorMessage == DioceseMessages.BishopRequired);
        }

        [Fact]
        public void Validate_SecretaryVicarGeneralAndAdministratorMissing_Fails()
        {
            var input = Valid();
            input.BishopSecretaryId = null;
            input.VicarGeneralId = null;
            input.AdministratorId = null;

            var messages = _validator.Validate(input).Errors.Select(error => error.ErrorMessage).ToList();

            Assert.Contains(DioceseMessages.BishopSecretaryRequired, messages);
            Assert.Contains(DioceseMessages.VicarRequired, messages);
            Assert.Contains(DioceseMessages.AdministratorRequired, messages);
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

        /// <summary>Tells whether the result carries the shared message (its {PropertyName} placeholder filled by FluentValidation) for the property.</summary>
        /// <param name="result">The validation result.</param>
        /// <param name="property">The name of the property.</param>
        /// <param name="template">The catalog message, with its {PropertyName} placeholder.</param>
        /// <returns>True when a failure of the property carries the message.</returns>
        private static bool Raised(FluentValidation.Results.ValidationResult result, string property, string template)
        {
            return result.Errors.Any(error => error.PropertyName == property && error.ErrorMessage.EndsWith(template.Replace("{PropertyName} ", string.Empty), StringComparison.Ordinal));
        }

        /// <summary>The mobile, the landline and the fax of the 000 and 123 kind are refused; a real number passes.</summary>
        /// <param name="number">The typed number.</param>
        /// <param name="valid">Whether it is accepted.</param>
        [Theory]
        [InlineData("(000) 000-0000", false)]
        [InlineData("(123) 456-7890", false)]
        [InlineData("(415) 911-2671", false)]
        [InlineData("(415) 555-2671", true)]
        [InlineData("+1 415-555-2671", true)]
        public void Validate_MobilePhoneAndFax_FollowTheUsNumberRule(string number, bool valid)
        {
            var input = Valid();
            input.Mobile = number;
            input.Phone = number;
            input.Fax = number;

            var result = _validator.Validate(input);

            Assert.Equal(valid, !Raised(result, nameof(DioceseDTO.Mobile), DioceseMessages.PhoneNumberImpossible));
            Assert.Equal(valid, !Raised(result, nameof(DioceseDTO.Phone), DioceseMessages.PhoneNumberImpossible));
            Assert.Equal(valid, !Raised(result, nameof(DioceseDTO.Fax), DioceseMessages.PhoneNumberImpossible));
        }

        /// <summary>A US landline with the +1 code is refused when its area code is a service code; a number of another code keeps the international rule.</summary>
        [Fact]
        public void Validate_UsCodeLandlineWithServiceCode_Fails()
        {
            Assert.True(Raised(_validator.Validate(WithLandline("+1", "4119551234")), nameof(DioceseDTO.Phone), DioceseMessages.PhoneNumberImpossible));
            Assert.True(_validator.Validate(WithLandline("+1", "4155552671")).IsValid);
        }

        /// <summary>A city is letters, spaces, periods, apostrophes and hyphens.</summary>
        /// <param name="city">The typed city.</param>
        /// <param name="valid">Whether it is accepted.</param>
        [Theory]
        [InlineData("St. Louis", true)]
        [InlineData("12345 @#$", false)]
        public void Validate_City_FollowsTheCityRule(string city, bool valid)
        {
            var input = Valid();
            input.City = city;

            Assert.Equal(valid, !Raised(_validator.Validate(input), nameof(DioceseDTO.City), DioceseMessages.CityNameInvalid));
        }

        /// <summary>A website is a full address with a real domain.</summary>
        /// <param name="website">The typed address.</param>
        /// <param name="valid">Whether it is accepted.</param>
        [Theory]
        [InlineData("https://www.example.org", true)]
        [InlineData("http://x", false)]
        public void Validate_Website_FollowsTheWebsiteRule(string website, bool valid)
        {
            var input = Valid();
            input.Website = website;

            Assert.Equal(valid, !Raised(_validator.Validate(input), nameof(DioceseDTO.Website), DioceseMessages.WebsiteAddressInvalid));
        }

        /// <summary>The Diocese name accepts letters, spaces, periods, apostrophes and hyphens only: digits, symbols and HTML tags are refused.</summary>
        /// <param name="name">The typed Diocese name.</param>
        /// <param name="accepted">Whether the name is accepted.</param>
        [Theory]
        [InlineData("Archdiocese of Cincinnati", true)]
        [InlineData("Diocese of St. Mary's", true)]
        [InlineData("Diocese of Fort Wayne-South Bend", true)]
        [InlineData("Diocese of San José", true)]
        [InlineData("Ð#$#%$#^%%$&^#########$%&^*&(#####", false)]
        [InlineData("<b>Diocese</b>", false)]
        [InlineData("Diocese 2", false)]
        [InlineData("Diocese & Sons", false)]
        [InlineData("Diocese (Annex)", false)]
        [InlineData("-Diocese", false)]
        public void Validate_Name_AcceptsOnlyLettersSpacesPeriodsApostrophesAndHyphens(string name, bool accepted)
        {
            var input = Valid();
            input.Name = name;

            Assert.Equal(!accepted, Raised(_validator.Validate(input), nameof(DioceseDTO.Name), DioceseMessages.NameTextInvalid));
        }

        /// <summary>The plain-text fields refuse an HTML tag and accept plain text.</summary>
        [Fact]
        public void Validate_PlainTextWithHtml_FailsWithItsMessage()
        {
            var input = Valid();
            input.Name = "Archdiocese of Cincinnati";
            input.Motto = "<script>alert(1)</script>";
            input.AddressLine1 = "<i>1 Square</i>";
            input.AddressLine2 = "<u>Suite</u>";

            var result = _validator.Validate(input);

            Assert.False(Raised(result, nameof(DioceseDTO.Name), DioceseMessages.NameTextInvalid));
            Assert.True(Raised(result, nameof(DioceseDTO.Motto), DioceseMessages.HtmlTagNotAllowed));
            Assert.True(Raised(result, nameof(DioceseDTO.AddressLine1), DioceseMessages.HtmlTagNotAllowed));
            Assert.True(Raised(result, nameof(DioceseDTO.AddressLine2), DioceseMessages.HtmlTagNotAllowed));
            Assert.False(Raised(_validator.Validate(Valid()), nameof(DioceseDTO.Name), DioceseMessages.NameTextInvalid));
        }

        private DioceseDTO WithLandline(string? code, string? phone)
        {
            var input = Valid();
            input.LandlineCountryCode = code;
            input.Phone = phone;
            return input;
        }

        /// <summary>A US landline is accepted with or without formatting and with or without the leading +1.</summary>
        /// <param name="phone">The typed number.</param>
        [Theory]
        [InlineData("2025550123")]
        [InlineData("(202) 555-0123")]
        [InlineData("202-555-0123")]
        [InlineData("202.555.0123")]
        [InlineData("+1 (202) 555-0123")]
        [InlineData("1 202 555 0123")]
        public void Validate_UsLandline_IsValid(string phone)
        {
            Assert.True(_validator.Validate(WithLandline("+1", phone)).IsValid);
        }

        /// <summary>A US landline is refused when the area code or exchange code starts with 0 or 1, when the digits are too few or too many, or when letters are typed.</summary>
        /// <param name="phone">The typed number.</param>
        [Theory]
        [InlineData("0025550123")]
        [InlineData("1025550123")]
        [InlineData("2020550123")]
        [InlineData("2021550123")]
        [InlineData("202555012")]
        [InlineData("20255501234")]
        [InlineData("202-555-01AB")]
        public void Validate_UsLandlineBreakingTheRule_FailsWithItsMessage(string phone)
        {
            Assert.Contains(_validator.Validate(WithLandline("+1", phone)).Errors, error => error.ErrorMessage == DioceseMessages.PhoneUsInvalid);
        }

        /// <summary>A landline of another country holds four to fourteen digits.</summary>
        [Fact]
        public void Validate_OtherCountryLandline_FollowsTheInternationalRule()
        {
            Assert.True(_validator.Validate(WithLandline("+91", "98765 43210")).IsValid);
            Assert.Contains(_validator.Validate(WithLandline("+91", "123")).Errors, error => error.ErrorMessage == DioceseMessages.PhoneInternationalInvalid);
        }

        /// <summary>The country code is a plus sign and one to four digits.</summary>
        /// <param name="code">The code.</param>
        [Theory]
        [InlineData("1")]
        [InlineData("+0")]
        [InlineData("+12345")]
        [InlineData("+1a")]
        public void Validate_BadCountryCode_FailsWithItsMessage(string code)
        {
            Assert.Contains(_validator.Validate(WithLandline(code, "2025550123")).Errors, error => error.ErrorMessage == DioceseMessages.LandlineCountryCodeInvalid);
        }

        /// <summary>No landline is valid; a record without a country code keeps the legacy rule (ten digits, formatting allowed).</summary>
        [Fact]
        public void Validate_EmptyOrLegacyLandline_KeepsWorking()
        {
            Assert.True(_validator.Validate(WithLandline("+1", null)).IsValid);
            Assert.True(_validator.Validate(WithLandline("+1", string.Empty)).IsValid);
            Assert.True(_validator.Validate(WithLandline(null, "+1 555 555 0102")).IsValid);
            Assert.True(Raised(_validator.Validate(WithLandline(null, "12345")), nameof(DioceseDTO.Phone), DioceseMessages.PhoneNumberImpossible));
        }

        [Theory]
        [InlineData("Text <b>bold</b>")]
        [InlineData("Text<img src=x onerror=alert(1)>")]
        public void Name_WithMarkup_FailsWithTheNameTextMessage(string value)
        {
            var input = Valid();
            input.Name = value;

            string[] messages = [.. new DioceseDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage)];

            Assert.Contains(messages, message => message.EndsWith(" Must Start With A Letter And Contain Only Letters, Spaces, Periods, Apostrophes And Hyphens.", StringComparison.Ordinal));
        }
    }
}
