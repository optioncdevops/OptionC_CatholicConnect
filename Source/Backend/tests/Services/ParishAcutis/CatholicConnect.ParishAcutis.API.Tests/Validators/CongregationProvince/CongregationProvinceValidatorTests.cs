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
    }
}
