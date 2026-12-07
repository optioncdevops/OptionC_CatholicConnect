namespace CatholicConnect.ParishAcutis.API.Tests.Validators.Seminary
{
    /// <summary>
    /// Tests for <see cref="AcutisSeminaryDTOValidator"/>, <see cref="AcutisSeminaryUpdateDTOValidator"/>, <see cref="AcutisSeminaryStatusDTOValidator"/>,
    /// <see cref="AcutisSeminaryTransferDTOValidator"/> and <see cref="AcutisSeminaryQueryDTOValidator"/>: a valid form passes and each failing rule gives its catalog message.
    /// </summary>
    public class AcutisSeminaryValidatorTests
    {
        /// <summary>A valid Add Seminary form for a diocese owner.</summary>
        /// <returns>The form.</returns>
        private static AcutisSeminaryDTO Valid()
        {
            return new AcutisSeminaryDTO { OwnerType = AcutisSeminaryLimits.OwnerDiocese, OwnerDioceseId = 3, Name = "St Joseph Seminary", Abbreviation = "SJS", SeminaryType = 2, StageIds = [1, 2], LocatedInDioceseId = 3, EstablishedOn = new DateTime(1950, 1, 1, 0, 0, 0, DateTimeKind.Utc), City = "Boston", CountryId = 1, StateId = 4, Phone = "+1 (617) 555-0100", Email = "office@sjs.org", Website = "https://sjs.org", AdminFirstName = "John", AdminLastName = "Doe", AdminEmail = "admin@sjs.org", AdminMobile = "6175550101", AdminPassword = "Secret#123" };
        }

        /// <summary>A valid Transfer Ownership form to a congregation with a province.</summary>
        /// <returns>The form.</returns>
        private static AcutisSeminaryTransferDTO ValidTransfer()
        {
            return new AcutisSeminaryTransferDTO { Id = 5, OwnerType = AcutisSeminaryLimits.OwnerCongregation, OwnerCongregationId = 8, OwnerProvinceId = 9, Reason = "Handed to the order.", EffectiveDate = new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc) };
        }

        /// <summary>The messages of the Add Seminary validator.</summary>
        /// <param name="input">The form.</param>
        /// <returns>The messages.</returns>
        private static string[] Messages(AcutisSeminaryDTO input)
        {
            return [.. new AcutisSeminaryDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage)];
        }

        /// <summary>The messages of the Transfer Ownership validator.</summary>
        /// <param name="input">The form.</param>
        /// <returns>The messages.</returns>
        private static string[] Messages(AcutisSeminaryTransferDTO input)
        {
            return [.. new AcutisSeminaryTransferDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage)];
        }

        /// <summary>The messages of the list query validator.</summary>
        /// <param name="input">The query.</param>
        /// <returns>The messages.</returns>
        private static string[] Messages(AcutisSeminaryQueryDTO input)
        {
            return [.. new AcutisSeminaryQueryDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage)];
        }

        /// <summary>A complete diocese-owned form is valid.</summary>
        [Fact]
        public void Add_ValidDioceseForm_IsValid()
        {
            Assert.True(new AcutisSeminaryDTOValidator().Validate(Valid()).IsValid);
        }

        /// <summary>A Minor Seminary of a congregation with a province, offering only the Minor Seminary pathway, is valid.</summary>
        [Fact]
        public void Add_ValidCongregationMinorSeminary_IsValid()
        {
            var input = Valid();
            input.OwnerType = AcutisSeminaryLimits.OwnerCongregation;
            input.OwnerDioceseId = null;
            input.OwnerCongregationId = 8;
            input.OwnerProvinceId = 9;
            input.SeminaryType = AcutisSeminaryLimits.TypeMinor;
            input.StageIds = [AcutisSeminaryLimits.StageMinorPathway];

            Assert.True(new AcutisSeminaryDTOValidator().Validate(input).IsValid);
        }

        /// <summary>An owner type other than Diocese or Congregation is refused.</summary>
        /// <param name="type">The owner type.</param>
        [Theory]
        [InlineData(0)]
        [InlineData(3)]
        public void Add_OwnerTypeNotDioceseOrCongregation_GivesOwnerTypeRequired(byte type)
        {
            var input = Valid();
            input.OwnerType = type;

            Assert.Contains(ParishAcutisMessages.SeminaryOwnerTypeRequired, Messages(input));
        }

        /// <summary>A diocese owner needs its diocese.</summary>
        /// <param name="dioceseId">The owner diocese.</param>
        [Theory]
        [InlineData(null)]
        [InlineData(0)]
        public void Add_DioceseOwnerWithoutDiocese_GivesOwnerDioceseRequired(int? dioceseId)
        {
            var input = Valid();
            input.OwnerDioceseId = dioceseId;

            Assert.Contains(ParishAcutisMessages.SeminaryOwnerDioceseRequired, Messages(input));
        }

        /// <summary>A congregation owner needs its congregation.</summary>
        /// <param name="congregationId">The owner congregation.</param>
        [Theory]
        [InlineData(null)]
        [InlineData(0)]
        public void Add_CongregationOwnerWithoutCongregation_GivesOwnerCongregationRequired(int? congregationId)
        {
            var input = Valid();
            input.OwnerType = AcutisSeminaryLimits.OwnerCongregation;
            input.OwnerCongregationId = congregationId;

            Assert.Contains(ParishAcutisMessages.SeminaryOwnerCongregationRequired, Messages(input));
        }

        /// <summary>A province is refused with a diocese owner, without a congregation, or when it is not positive.</summary>
        [Fact]
        public void Add_ProvinceWithoutCongregation_GivesProvinceWithoutCongregation()
        {
            var input = Valid();
            input.OwnerProvinceId = 9;
            Assert.Contains(ParishAcutisMessages.SeminaryProvinceWithoutCongregation, Messages(input));

            input.OwnerType = AcutisSeminaryLimits.OwnerCongregation;
            input.OwnerCongregationId = null;
            Assert.Contains(ParishAcutisMessages.SeminaryProvinceWithoutCongregation, Messages(input));

            input.OwnerCongregationId = 8;
            input.OwnerProvinceId = 0;
            Assert.Contains(ParishAcutisMessages.SeminaryProvinceWithoutCongregation, Messages(input));
        }

        /// <summary>The name is required and at most 200 characters; the abbreviation at most 30.</summary>
        [Fact]
        public void Add_NameAndAbbreviation_GiveTheirMessages()
        {
            var input = Valid();
            input.Name = " ";
            Assert.Contains(ParishAcutisMessages.SeminaryNameRequired, Messages(input));

            input.Name = new string('a', AcutisSeminaryLimits.NameMaxLength + 1);
            Assert.Contains(ParishAcutisMessages.SeminaryNameTooLong, Messages(input));

            input = Valid();
            input.Abbreviation = new string('a', AcutisSeminaryLimits.AbbreviationMaxLength + 1);
            Assert.Contains(ParishAcutisMessages.SeminaryAbbreviationTooLong, Messages(input));
        }

        /// <summary>The type must be 1 to 3.</summary>
        /// <param name="type">The seminary type.</param>
        [Theory]
        [InlineData(0)]
        [InlineData(4)]
        public void Add_TypeOutOfRange_GivesTypeRequired(int type)
        {
            var input = Valid();
            input.SeminaryType = type;

            Assert.Contains(ParishAcutisMessages.SeminaryTypeRequired, Messages(input));
        }

        /// <summary>A Religious Seminary owned by a Diocese is refused; owned by a Congregation it is valid.</summary>
        [Fact]
        public void Add_ReligiousSeminary_OnlyWithACongregationOwner()
        {
            var input = Valid();
            input.SeminaryType = AcutisSeminaryLimits.TypeReligious;

            Assert.Contains(ParishAcutisMessages.SeminaryReligiousOwner, Messages(input));

            input.OwnerType = AcutisSeminaryLimits.OwnerCongregation;
            input.OwnerDioceseId = null;
            input.OwnerCongregationId = 8;

            Assert.True(new AcutisSeminaryDTOValidator().Validate(input).IsValid);
        }

        /// <summary>At least one stage is required, and the stages fit the type.</summary>
        [Fact]
        public void Add_Stages_GiveTheirMessages()
        {
            var input = Valid();
            input.StageIds = [];
            Assert.Contains(ParishAcutisMessages.SeminaryStagesRequired, Messages(input));

            input.StageIds = [1, AcutisSeminaryLimits.StageMinorPathway];
            Assert.Contains(ParishAcutisMessages.SeminaryStagesInvalid, Messages(input));

            input.SeminaryType = AcutisSeminaryLimits.TypeMinor;
            input.StageIds = [1];
            Assert.Contains(ParishAcutisMessages.SeminaryStagesInvalid, Messages(input));
        }

        /// <summary>The located-in diocese, the city, the country and the e-mail are required.</summary>
        [Fact]
        public void Add_RequiredFields_GiveTheirMessages()
        {
            var input = Valid();
            input.LocatedInDioceseId = 0;
            input.City = "";
            input.CountryId = 0;
            input.Email = "";

            string[] messages = Messages(input);

            Assert.Contains(ParishAcutisMessages.SeminaryLocatedInRequired, messages);
            Assert.Contains(ParishAcutisMessages.CityRequired, messages);
            Assert.Contains(ParishAcutisMessages.CountryRequired, messages);
            Assert.Contains(ParishAcutisMessages.EmailRequired, messages);
        }

        /// <summary>An establishment date in the future is refused.</summary>
        [Fact]
        public void Add_EstablishedInFuture_GivesEstablishedInFuture()
        {
            var input = Valid();
            input.EstablishedOn = DateTime.UtcNow.AddDays(30);

            Assert.Contains(ParishAcutisMessages.SeminaryEstablishedInFuture, Messages(input));
        }

        /// <summary>Optional texts longer than their columns are refused.</summary>
        [Fact]
        public void Add_TextsTooLong_GiveTheirMessages()
        {
            var input = Valid();
            input.AddressLine1 = new string('a', AcutisSeminaryLimits.AddressMaxLength + 1);
            input.AddressLine2 = new string('a', AcutisSeminaryLimits.AddressMaxLength + 1);
            input.County = new string('a', AcutisSeminaryLimits.CityMaxLength + 1);
            input.ZipCode = new string('1', AcutisSeminaryLimits.ZipMaxLength + 1);
            input.City = new string('a', AcutisSeminaryLimits.CityMaxLength + 1);

            string[] messages = Messages(input);

            Assert.Equal(4, messages.Count(message => message == ParishAcutisMessages.SeminaryFieldTooLong));
            Assert.Contains(ParishAcutisMessages.CityTooLong, messages);
        }

        /// <summary>A state that is not positive, a bad phone, a bad e-mail and a bad website are refused.</summary>
        [Fact]
        public void Add_StatePhoneEmailWebsiteInvalid_GiveTheirMessages()
        {
            var input = Valid();
            input.StateId = 0;
            input.Phone = "abc";
            input.Email = "not-an-email";
            input.Website = "ftp://sjs.org";

            string[] messages = Messages(input);

            Assert.Contains(ParishAcutisMessages.StateInvalidValue, messages);
            Assert.Contains(ParishAcutisMessages.SeminaryPhoneInvalid, messages);
            Assert.Contains(ParishAcutisMessages.EmailInvalid, messages);
            Assert.Contains(ParishAcutisMessages.WebsiteInvalid, messages);
        }

        /// <summary>The Administrator's names and e-mail are required, the mobile is a phone number.</summary>
        [Fact]
        public void Add_Administrator_GivesTheirMessages()
        {
            var input = Valid();
            input.AdminFirstName = "";
            input.AdminLastName = "";
            input.AdminEmail = "nobody";
            input.AdminMobile = "call me";

            string[] messages = Messages(input);

            Assert.Contains(ParishAcutisMessages.SeminaryAdminFirstNameRequired, messages);
            Assert.Contains(ParishAcutisMessages.SeminaryAdminLastNameRequired, messages);
            Assert.Contains(ParishAcutisMessages.SeminaryAdminEmailInvalid, messages);
            Assert.Contains(ParishAcutisMessages.MobileInvalid, messages);
        }

        /// <summary>A password that is short, long or misses a character class is refused.</summary>
        /// <param name="password">The password.</param>
        [Theory]
        [InlineData("Ab#1")]
        [InlineData("alllowercase#1")]
        [InlineData("NoSymbol123")]
        [InlineData("Aa#1aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa")]
        public void Add_WeakPassword_GivesPasswordInvalid(string password)
        {
            var input = Valid();
            input.AdminPassword = password;

            Assert.Contains(ParishAcutisMessages.SeminaryAdminPasswordInvalid, Messages(input));
        }

        /// <summary>The update needs the seminary and applies the seminary field rules.</summary>
        [Fact]
        public void Update_RequiresTheIdAndTheFields()
        {
            var valid = new AcutisSeminaryUpdateDTO { Id = 4, Name = "St Joseph", SeminaryType = 2, StageIds = [1], LocatedInDioceseId = 3, City = "Boston", CountryId = 1, Email = "a@b.org" };
            Assert.True(new AcutisSeminaryUpdateDTOValidator().Validate(valid).IsValid);

            valid.Id = 0;
            valid.Name = "";
            string[] messages = [.. new AcutisSeminaryUpdateDTOValidator().Validate(valid).Errors.Select(error => error.ErrorMessage)];

            Assert.Contains(ParishAcutisMessages.SeminaryIdRequired, messages);
            Assert.Contains(ParishAcutisMessages.SeminaryNameRequired, messages);
        }

        /// <summary>The status change needs the seminary.</summary>
        [Fact]
        public void Status_RequiresTheId()
        {
            Assert.True(new AcutisSeminaryStatusDTOValidator().Validate(new AcutisSeminaryStatusDTO { Id = 4 }).IsValid);
            Assert.Contains(ParishAcutisMessages.SeminaryIdRequired, new AcutisSeminaryStatusDTOValidator().Validate(new AcutisSeminaryStatusDTO()).Errors.Select(error => error.ErrorMessage));
        }

        /// <summary>A complete transfer to a congregation and its province is valid.</summary>
        [Fact]
        public void Transfer_ValidForm_IsValid()
        {
            Assert.True(new AcutisSeminaryTransferDTOValidator().Validate(ValidTransfer()).IsValid);
        }

        /// <summary>The transfer needs the seminary, a reason of at most 500 characters and an effective date.</summary>
        [Fact]
        public void Transfer_IdReasonAndDate_GiveTheirMessages()
        {
            var input = ValidTransfer();
            input.Id = 0;
            input.Reason = " ";
            input.EffectiveDate = null;

            string[] messages = Messages(input);

            Assert.Contains(ParishAcutisMessages.SeminaryIdRequired, messages);
            Assert.Contains(ParishAcutisMessages.SeminaryTransferReasonRequired, messages);
            Assert.Contains(ParishAcutisMessages.SeminaryTransferEffectiveDateRequired, messages);

            input = ValidTransfer();
            input.Reason = new string('a', AcutisSeminaryLimits.ReasonMaxLength + 1);
            Assert.Contains(ParishAcutisMessages.SeminaryTransferReasonTooLong, Messages(input));
        }

        /// <summary>The transfer applies the owner rules.</summary>
        [Fact]
        public void Transfer_OwnerRules_GiveTheirMessages()
        {
            var input = ValidTransfer();
            input.OwnerCongregationId = null;
            Assert.Contains(ParishAcutisMessages.SeminaryOwnerCongregationRequired, Messages(input));

            input = ValidTransfer();
            input.OwnerType = AcutisSeminaryLimits.OwnerDiocese;
            input.OwnerDioceseId = null;
            string[] messages = Messages(input);
            Assert.Contains(ParishAcutisMessages.SeminaryOwnerDioceseRequired, messages);
            Assert.Contains(ParishAcutisMessages.SeminaryProvinceWithoutCongregation, messages);

            input.OwnerType = 5;
            Assert.Contains(ParishAcutisMessages.SeminaryOwnerTypeRequired, Messages(input));
        }

        /// <summary>Every column of the sort whitelist is accepted with both filters.</summary>
        /// <param name="sortBy">The sort column.</param>
        [Theory]
        [InlineData("Name")]
        [InlineData("Type")]
        [InlineData("OwnerType")]
        [InlineData("Owner")]
        [InlineData("City")]
        [InlineData("Diocese")]
        [InlineData("Seminarians")]
        [InlineData("Status")]
        public void Query_WhitelistedSort_IsValid(string sortBy)
        {
            Assert.True(new AcutisSeminaryQueryDTOValidator().Validate(new AcutisSeminaryQueryDTO { SortBy = sortBy, OwnerType = AcutisSeminaryLimits.OwnerCongregation, IsActive = false }).IsValid);
        }

        /// <summary>A sort column outside the whitelist is refused.</summary>
        [Fact]
        public void Query_UnknownSort_GivesSortByInvalid()
        {
            Assert.Contains(ValidationMessages.SortByInvalid, Messages(new AcutisSeminaryQueryDTO { SortBy = "Email" }));
        }

        /// <summary>An owner type filter other than 1 or 2 is refused.</summary>
        [Fact]
        public void Query_OwnerTypeInvalid_GivesOwnerTypeInvalid()
        {
            Assert.Contains(ParishAcutisMessages.SeminaryOwnerTypeInvalid, Messages(new AcutisSeminaryQueryDTO { OwnerType = 3 }));
        }

        /// <summary>The shared paging rules apply.</summary>
        [Fact]
        public void Query_PageSizeOutOfRange_IsInvalid()
        {
            Assert.False(new AcutisSeminaryQueryDTOValidator().Validate(new AcutisSeminaryQueryDTO { PageSize = 0 }).IsValid);
        }

        /// <summary>A phone, fax or Administrator mobile with fewer than 10 digits is refused with its own message; masked 10-digit numbers pass.</summary>
        [Fact]
        public void Add_PhoneFaxAndMobile_NeedTenDigits()
        {
            var input = Valid();
            input.Phone = "(617) 555-01";
            input.Fax = "555-0101";
            input.AdminMobile = "12345";

            string[] messages = Messages(input);

            Assert.Contains(ParishAcutisMessages.SeminaryPhoneInvalid, messages);
            Assert.Contains(ParishAcutisMessages.SeminaryFaxInvalid, messages);
            Assert.Contains(ParishAcutisMessages.MobileInvalid, messages);

            input.Phone = "(617) 555-0100";
            input.Fax = "(617) 555-0101";
            input.AdminMobile = "(617) 555-0102";
            Assert.Empty(Messages(input));
        }

        /// <summary>A United States zip code is 5 digits or ZIP+4; another country's zip code is not checked for that form.</summary>
        /// <param name="countryId">The country.</param>
        /// <param name="zipCode">The zip code.</param>
        /// <param name="valid">Whether the form passes.</param>
        [Theory]
        [InlineData(1, "02101", true)]
        [InlineData(1, "02101-1234", true)]
        [InlineData(1, "0210", false)]
        [InlineData(2, "SW1A 1AA", true)]
        public void Add_ZipCode_FollowsTheUnitedStatesRule(int countryId, string zipCode, bool valid)
        {
            var input = Valid();
            input.CountryId = countryId;
            input.ZipCode = zipCode;

            Assert.Equal(!valid, Messages(input).Contains(ParishAcutisMessages.ZipInvalidUnitedStates));
        }

        /// <summary>An empty sign-in e-mail answers only "Is Required"; an e-mail without a domain is refused.</summary>
        [Fact]
        public void Add_Emails_FollowTheEmailPattern()
        {
            var input = Valid();
            input.AdminEmail = "";
            input.Email = "office@sjs";

            string[] messages = Messages(input);

            Assert.Contains(ParishAcutisMessages.SeminaryAdminEmailRequired, messages);
            Assert.DoesNotContain(ParishAcutisMessages.SeminaryAdminEmailInvalid, messages);
            Assert.Contains(ParishAcutisMessages.EmailInvalid, messages);
        }
    }
}
