namespace CatholicConnect.Event.API.Tests.Validators.OrganizationProfile
{
    /// <summary>
    /// Tests for the organization profile validators: a valid request passes and each failing rule gives its catalog message.
    /// </summary>
    public class OrganizationProfileValidatorTests
    {
        private static OrganizationProfileDTO Valid()
        {
            return new OrganizationProfileDTO { OrganizationName = "St. Mary Parish", CountryId = 1, StateId = 5, Phone = "(555) 123-4567", Email = "office@example.org" };
        }

        private static string[] Messages(OrganizationProfileDTO input)
        {
            return [.. new OrganizationProfileDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage)];
        }

        [Fact]
        public void Dto_ValidProfile_IsValid()
        {
            Assert.True(new OrganizationProfileDTOValidator().Validate(Valid()).IsValid);
        }

        [Fact]
        public void Dto_FullProfile_IsValid()
        {
            var input = Valid();
            input.AddressLine1 = new string('a', 100);
            input.AddressLine2 = new string('b', 100);
            input.City = new string('c', 50);
            input.ZipCode = "1234567890";
            input.WebAddress = "https://example.org";
            input.Twitter = "https://twitter.com/x";
            input.Facebook = "https://facebook.com/x";

            Assert.True(new OrganizationProfileDTOValidator().Validate(input).IsValid);
        }

        [Fact]
        public void Dto_BlankName_FailsWithNameRequired()
        {
            var input = Valid();
            input.OrganizationName = " ";

            Assert.Equal([EventMessages.OrganizationNameRequired], Messages(input));
        }

        [Fact]
        public void Dto_NameOf251Characters_FailsWithNameTooLong()
        {
            var input = Valid();
            input.OrganizationName = new string('n', 251);

            Assert.Equal([EventMessages.OrganizationNameTooLong], Messages(input));
        }

        [Fact]
        public void Dto_AddressLineOf101Characters_FailsWithAddressTooLong()
        {
            var input = Valid();
            input.AddressLine1 = new string('a', 101);

            Assert.Equal([EventMessages.OrganizationAddressTooLong], Messages(input));
            input.AddressLine1 = null;
            input.AddressLine2 = new string('a', 101);
            Assert.Equal([EventMessages.OrganizationAddressTooLong], Messages(input));
        }

        [Fact]
        public void Dto_CityOf51Characters_FailsWithCityTooLong()
        {
            var input = Valid();
            input.City = new string('c', 51);

            Assert.Equal([EventMessages.OrganizationCityTooLong], Messages(input));
        }

        [Fact]
        public void Dto_StateZero_FailsWithStateInvalid()
        {
            var input = Valid();
            input.StateId = 0;

            Assert.Equal([EventMessages.OrganizationStateInvalid], Messages(input));
        }

        [Fact]
        public void Dto_NoState_IsValidHere()
        {
            var input = Valid();
            input.StateId = null;

            Assert.True(new OrganizationProfileDTOValidator().Validate(input).IsValid);
        }

        [Fact]
        public void Dto_ZipOf11Characters_FailsWithZipTooLong()
        {
            var input = Valid();
            input.ZipCode = "12345678901";

            Assert.Equal([EventMessages.OrganizationZipTooLong], Messages(input));
        }

        [Fact]
        public void Dto_NoCountry_FailsWithCountryRequired()
        {
            var input = Valid();
            input.CountryId = 0;

            Assert.Equal([EventMessages.OrganizationCountryRequired], Messages(input));
        }

        [Fact]
        public void Dto_BlankPhone_FailsWithPhoneRequired()
        {
            var input = Valid();
            input.Phone = "";

            Assert.Equal([EventMessages.OrganizationPhoneRequired], Messages(input));
        }

        [Theory]
        [InlineData("555-CALL-NOW")]
        [InlineData("1234567890123456")]
        [InlineData("555;123")]
        [InlineData("123456789")]
        [InlineData("+1 (555) 123-4567 ext 9")]
        public void Dto_BadPhone_FailsWithPhoneInvalid(string phone)
        {
            var input = Valid();
            input.Phone = phone;

            Assert.Equal([EventMessages.OrganizationPhoneInvalid], Messages(input));
        }

        [Theory]
        [InlineData("+1 (555) 123-4567")]
        [InlineData("555.123.4567")]
        [InlineData("+911234567890")]
        public void Dto_PhoneOfTheContactRule_IsValid(string phone)
        {
            var input = Valid();
            input.Phone = phone;

            Assert.True(new OrganizationProfileDTOValidator().Validate(input).IsValid);
        }

        [Theory]
        [InlineData("not a url")]
        [InlineData("example.org")]
        [InlineData("ftp://example.org")]
        [InlineData("javascript:alert(1)")]
        [InlineData("https://")]
        public void Dto_WebAddressNotHttpOrHttps_FailsWithWebAddressInvalid(string address)
        {
            var input = Valid();
            input.WebAddress = address;

            Assert.Equal([EventMessages.OrganizationWebAddressInvalid], Messages(input));
        }

        [Theory]
        [InlineData("")]
        [InlineData("  ")]
        [InlineData("http://example.org")]
        [InlineData("https://www.example.org/parish?x=1")]
        public void Dto_WebAddressEmptyOrHttpOrHttps_IsValid(string address)
        {
            var input = Valid();
            input.WebAddress = address;

            Assert.True(new OrganizationProfileDTOValidator().Validate(input).IsValid);
        }

        [Fact]
        public void Dto_BlankEmail_FailsWithEmailRequired()
        {
            var input = Valid();
            input.Email = "";

            Assert.Equal([EventMessages.EmailRequired], Messages(input));
        }

        [Fact]
        public void Dto_NotAnEmail_FailsWithEmailInvalid()
        {
            var input = Valid();
            input.Email = "not-an-email";

            Assert.Equal([EventMessages.EmailInvalid], Messages(input));
        }

        [Fact]
        public void Dto_EmailOf256Characters_FailsWithEmailTooLong()
        {
            var input = Valid();
            input.Email = new string('a', 250) + "@x.org";

            Assert.Equal([EventMessages.EmailTooLong], Messages(input));
        }

        [Fact]
        public void Dto_LinksOf256Characters_FailWithLinkTooLong()
        {
            var input = Valid();
            input.WebAddress = new string('w', 256);
            Assert.Equal([EventMessages.OrganizationLinkTooLong], Messages(input));
            input.WebAddress = null;
            input.Twitter = new string('t', 256);
            Assert.Equal([EventMessages.OrganizationLinkTooLong], Messages(input));
            input.Twitter = null;
            input.Facebook = new string('f', 256);
            Assert.Equal([EventMessages.OrganizationLinkTooLong], Messages(input));
        }

        [Theory]
        [InlineData(null, true)]
        [InlineData("INR", true)]
        [InlineData("IN", false)]
        [InlineData("I5R", false)]
        public void Profile_Currency_IsOptionalButMustBeThreeLettersWhenGiven(string? currency, bool valid)
        {
            var input = Valid();
            input.CurrencyCode = currency;

            Assert.Equal(valid ? [] : [EventMessages.CurrencyInvalid], Messages(input));
        }

        [Fact]
        public void Profile_IndustryAndBusinessType_AreOptionalButMustBePositiveWhenGiven()
        {
            var input = Valid();
            input.IndustryId = null;
            input.BusinessTypeId = null;
            Assert.Empty(Messages(input));
            input.IndustryId = 3;
            input.BusinessTypeId = 2;
            Assert.Empty(Messages(input));
            input.IndustryId = 0;
            Assert.Equal([EventMessages.OrganizationIndustryInvalid], Messages(input));
            input.IndustryId = null;
            input.BusinessTypeId = -1;
            Assert.Equal([EventMessages.OrganizationBusinessTypeInvalid], Messages(input));
        }

        [Theory]
        [InlineData(0, true)]
        [InlineData(7, true)]
        [InlineData(-1, false)]
        public void OptionsQuery_CountryId_IsCheckedForSign(int countryId, bool valid)
        {
            Assert.Equal(valid, new OrganizationProfileOptionsQueryDTOValidator().Validate(new OrganizationProfileOptionsQueryDTO { CountryId = countryId }).IsValid);
        }

        /// <summary>
        /// A junk address line 1 (too short or without a letter) fails with the address message; a real one passes.
        /// </summary>
        [Theory]
        [InlineData("r", false)]
        [InlineData("12", false)]
        [InlineData("1234", false)]
        [InlineData("12 Main Street", true)]
        public void Dto_AddressLine1_NeedsMinimumLengthAndALetter(string address, bool valid)
        {
            var input = Valid();
            input.AddressLine1 = address;

            Assert.Equal(valid ? [] : [EventMessages.OrganizationAddressInvalid], Messages(input));
        }

        /// <summary>
        /// A junk city (too short or with digits) fails with the city message; a real one passes.
        /// </summary>
        [Theory]
        [InlineData("r", false)]
        [InlineData("Austin2", false)]
        [InlineData("St. Mary-Le Bow", true)]
        public void Dto_City_NeedsMinimumLengthAndLetters(string city, bool valid)
        {
            var input = Valid();
            input.City = city;

            Assert.Equal(valid ? [] : [EventMessages.OrganizationCityInvalid], Messages(input));
        }
    }
}
