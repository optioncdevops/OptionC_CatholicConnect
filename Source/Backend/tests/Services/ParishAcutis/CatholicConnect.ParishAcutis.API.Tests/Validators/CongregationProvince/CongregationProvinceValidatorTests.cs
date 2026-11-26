namespace CatholicConnect.ParishAcutis.API.Tests.Validators.CongregationProvince
{
    /// <summary>
    /// Tests for <see cref="CongregationProvinceDTOValidator"/>, <see cref="CongregationProvinceUpdateDTOValidator"/> and
    /// <see cref="CongregationProvinceQueryDTOValidator"/>: a valid form passes and each failing rule gives its catalog message.
    /// </summary>
    public class CongregationProvinceValidatorTests
    {
        private static CongregationProvinceDTO Valid()
        {
            return new CongregationProvinceDTO { CongregationId = 3, Name = "USA East Province", City = "Baltimore", StateId = 21, CountryId = 1, Email = "office@example.org", Phone = "(410) 555-0100", Website = "https://example.org" };
        }

        private static string[] Messages(CongregationProvinceDTO input)
        {
            return [.. new CongregationProvinceDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage)];
        }

        [Fact]
        public void Add_ValidForm_IsValid()
        {
            Assert.True(new CongregationProvinceDTOValidator().Validate(Valid()).IsValid);
        }

        [Fact]
        public void Add_OnlyTheName_IsValid()
        {
            Assert.True(new CongregationProvinceDTOValidator().Validate(new CongregationProvinceDTO { CongregationId = 3, Name = "East" }).IsValid);
        }

        [Fact]
        public void Add_NameMissingOrTooLong_GivesTheNameMessages()
        {
            var input = Valid();
            input.Name = " ";
            Assert.Contains(ParishAcutisMessages.ProvinceNameRequired, Messages(input));

            input.Name = new string('a', CongregationLimits.ProvinceNameMaxLength + 1);
            Assert.Contains(ParishAcutisMessages.ProvinceNameTooLong, Messages(input));
        }

        [Fact]
        public void Add_WithoutCongregation_GivesCongregationIdRequired()
        {
            var input = Valid();
            input.CongregationId = 0;

            Assert.Contains(ParishAcutisMessages.CongregationIdRequired, Messages(input));
        }

        [Fact]
        public void Add_StateWithoutCountry_GivesStateCountryRequired()
        {
            var input = Valid();
            input.CountryId = null;

            Assert.Contains(ParishAcutisMessages.StateCountryRequired, Messages(input));
        }

        [Fact]
        public void Add_BadContactValues_GiveTheirMessages()
        {
            var input = Valid();
            input.Email = "not-an-email";
            input.Phone = "12ab";
            input.Website = "example.org";
            input.ProvincialSuperior = new string('a', CongregationLimits.ProvincialSuperiorMaxLength + 1);
            input.ZipCode = new string('1', CongregationLimits.ZipMaxLength + 1);
            input.City = new string('a', CongregationLimits.CityMaxLength + 1);

            string[] messages = Messages(input);

            Assert.Contains(ParishAcutisMessages.EmailInvalid, messages);
            Assert.Contains(ParishAcutisMessages.PhoneInvalid, messages);
            Assert.Contains(ParishAcutisMessages.WebsiteInvalid, messages);
            Assert.Contains(ParishAcutisMessages.ProvincialSuperiorTooLong, messages);
            Assert.Contains(ParishAcutisMessages.ZipTooLong, messages);
            Assert.Contains(ParishAcutisMessages.CityTooLong, messages);
        }

        [Fact]
        public void Update_WithoutId_GivesProvinceIdRequired()
        {
            var update = new CongregationProvinceUpdateDTO { Name = "East" };

            Assert.Contains(ParishAcutisMessages.ProvinceIdRequired, new CongregationProvinceUpdateDTOValidator().Validate(update).Errors.Select(error => error.ErrorMessage));
            update.Id = 4;
            Assert.True(new CongregationProvinceUpdateDTOValidator().Validate(update).IsValid);
        }

        [Fact]
        public void Query_WithoutCongregation_GivesCongregationIdRequired()
        {
            Assert.Contains(ParishAcutisMessages.CongregationIdRequired, new CongregationProvinceQueryDTOValidator().Validate(new CongregationProvinceQueryDTO()).Errors.Select(error => error.ErrorMessage));
            Assert.True(new CongregationProvinceQueryDTOValidator().Validate(new CongregationProvinceQueryDTO { CongregationId = 3, SortBy = "city" }).IsValid);
        }

        [Theory]
        [InlineData(nameof(CongregationProvinceDTO.AddressLine1), CongregationLimits.AddressMaxLength, ParishAcutisMessages.Address1TooLong)]
        [InlineData(nameof(CongregationProvinceDTO.AddressLine2), CongregationLimits.AddressMaxLength, ParishAcutisMessages.Address2TooLong)]
        [InlineData(nameof(CongregationProvinceDTO.City), CongregationLimits.CityMaxLength, ParishAcutisMessages.CityTooLong)]
        [InlineData(nameof(CongregationProvinceDTO.ZipCode), CongregationLimits.ZipMaxLength, ParishAcutisMessages.ZipTooLong)]
        [InlineData(nameof(CongregationProvinceDTO.ProvincialSuperior), CongregationLimits.ProvincialSuperiorMaxLength, ParishAcutisMessages.ProvincialSuperiorTooLong)]
        public void Add_TextFieldAtTheLimitPassesAndOneOverFailsAlone(string property, int limit, string message)
        {
            var input = Valid();
            var setter = typeof(CongregationProvinceDTO).GetProperty(property)!;

            setter.SetValue(input, new string('a', limit));
            Assert.Empty(Messages(input));

            setter.SetValue(input, new string('a', limit + 1));
            Assert.Equal([message], Messages(input));
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        public void Add_CountryNotPositive_GivesCountryInvalidValue(int countryId)
        {
            var input = Valid();
            input.CountryId = countryId;

            Assert.Contains(ParishAcutisMessages.CountryInvalidValue, Messages(input));
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        public void Add_StateNotPositive_GivesStateInvalidValue(int stateId)
        {
            var input = Valid();
            input.StateId = stateId;

            Assert.Contains(ParishAcutisMessages.StateInvalidValue, Messages(input));
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-3)]
        public void Add_CongregationNotPositive_GivesCongregationIdRequired(int congregationId)
        {
            var input = Valid();
            input.CongregationId = congregationId;

            Assert.Equal([ParishAcutisMessages.CongregationIdRequired], Messages(input));
        }

        [Theory]
        [InlineData("555-0100")]
        [InlineData("(41) 555-010")]
        public void Add_PhoneWithTooFewDigits_GivesPhoneInvalid(string phone)
        {
            var input = Valid();
            input.Phone = phone;

            Assert.Equal([ParishAcutisMessages.PhoneInvalid], Messages(input));
        }

        [Fact]
        public void Add_PhoneWithExactlyTheMinimumDigits_IsValid()
        {
            var input = Valid();
            input.Phone = new string('5', UserLimits.PhoneMinDigits);

            Assert.Empty(Messages(input));
        }

        [Fact]
        public void Update_Valid_PassesAndAnEditedTextFieldTooLongFails()
        {
            var update = new CongregationProvinceUpdateDTO { Id = 4, Name = "East", City = "Baltimore", CountryId = 1, StateId = 21 };
            Assert.True(new CongregationProvinceUpdateDTOValidator().Validate(update).IsValid);

            update.City = new string('a', CongregationLimits.CityMaxLength + 1);
            Assert.Equal([ParishAcutisMessages.CityTooLong], new CongregationProvinceUpdateDTOValidator().Validate(update).Errors.Select(error => error.ErrorMessage));
        }

        [Theory]
        [InlineData(0, 10, false)]
        [InlineData(1, Constant.Paging.MinPageSize, true)]
        [InlineData(1, 0, false)]
        [InlineData(1, Constant.Paging.MaxPageSize, true)]
        [InlineData(1, Constant.Paging.MaxPageSize + 1, false)]
        public void Query_PagingBoundaries(int pageNumber, int pageSize, bool valid)
        {
            Assert.Equal(valid, new CongregationProvinceQueryDTOValidator().Validate(new CongregationProvinceQueryDTO { CongregationId = 3, PageNumber = pageNumber, PageSize = pageSize }).IsValid);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        public void Query_CongregationNotPositive_GivesCongregationIdRequired(int congregationId)
        {
            Assert.Equal([ParishAcutisMessages.CongregationIdRequired], new CongregationProvinceQueryDTOValidator().Validate(new CongregationProvinceQueryDTO { CongregationId = congregationId }).Errors.Select(error => error.ErrorMessage));
        }
    }
}
