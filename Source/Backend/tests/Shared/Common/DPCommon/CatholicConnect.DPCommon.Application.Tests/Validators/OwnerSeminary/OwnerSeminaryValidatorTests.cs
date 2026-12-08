namespace CatholicConnect.DPCommon.Application.Tests.Validators.OwnerSeminary
{
    /// <summary>
    /// Tests for the validators of the Seminaries page (<see cref="OwnerSeminaryDTOValidator"/>, <see cref="OwnerSeminaryUpdateDTOValidator"/>, <see cref="OwnerSeminaryStatusDTOValidator"/>,
    /// <see cref="OwnerSeminaryQueryDTOValidator"/>): a valid form passes; each failing rule answers its message; the stages must fit the type; a Diocese portal user
    /// (no congregation in the token) cannot add or edit a Religious Seminary, a Congregation portal user can.
    /// </summary>
    public class OwnerSeminaryValidatorTests
    {
        private static readonly UserContextData _dioceseUser = new() { UserId = 5, DioceseId = 1 };

        private static readonly UserContextData _congregationUser = new() { UserId = 6, CongregationId = 2 };

        private static OwnerSeminaryDTO Valid()
        {
            return new OwnerSeminaryDTO
            {
                Name = "St. Mary Seminary",
                SeminaryType = 2,
                StageIds = [1, 2, 3, 4],
                LocatedInDioceseId = 3,
                City = "Cleveland",
                CountryId = 1,
                Email = "office@stmary.org",
                AdminFirstName = "John",
                AdminLastName = "Kent",
                AdminEmail = "rector@stmary.org",
                AdminPassword = "Secret!12"
            };
        }

        private static IEnumerable<string> Errors(OwnerSeminaryDTO input)
        {
            return new OwnerSeminaryDTOValidator(_dioceseUser).Validate(input).Errors.Select(error => error.ErrorMessage);
        }

        [Fact]
        public void Add_ValidForm_Passes()
        {
            Assert.True(new OwnerSeminaryDTOValidator(_dioceseUser).Validate(Valid()).IsValid);
        }

        [Fact]
        public void Add_MinorSeminaryWithTheMinorPathway_Passes()
        {
            var input = Valid();
            input.SeminaryType = 1;
            input.StageIds = [5];

            Assert.True(new OwnerSeminaryDTOValidator(_dioceseUser).Validate(input).IsValid);
        }

        [Fact]
        public void Add_MinorSeminaryWithAPpfStage_IsRefused()
        {
            var input = Valid();
            input.SeminaryType = 1;
            input.StageIds = [1];

            Assert.Contains(DPCommonMessages.SeminaryStagesInvalid, Errors(input));
        }

        [Fact]
        public void Add_MajorSeminaryWithTheMinorPathway_IsRefused()
        {
            var input = Valid();
            input.StageIds = [5];

            Assert.Contains(DPCommonMessages.SeminaryStagesInvalid, Errors(input));
        }

        [Fact]
        public void Add_NoStage_IsRefused()
        {
            var input = Valid();
            input.StageIds = [];

            Assert.Contains(DPCommonMessages.SeminaryStagesRequired, Errors(input));
        }

        [Fact]
        public void Add_RequiredFieldsMissing_AnswerTheirMessages()
        {
            var errors = Errors(new OwnerSeminaryDTO { AdminPassword = "Secret!12" }).ToList();

            Assert.Contains(DPCommonMessages.SeminaryNameRequired, errors);
            Assert.Contains(DPCommonMessages.SeminaryTypeRequired, errors);
            Assert.Contains(DPCommonMessages.SeminaryLocatedInRequired, errors);
            Assert.Contains(DPCommonMessages.SeminaryCityRequired, errors);
            Assert.Contains(DPCommonMessages.SeminaryCountryRequired, errors);
            Assert.Contains(DPCommonMessages.SeminaryEmailRequired, errors);
            Assert.Contains(DPCommonMessages.SeminaryAdminFirstNameRequired, errors);
            Assert.Contains(DPCommonMessages.SeminaryAdminLastNameRequired, errors);
            Assert.Contains(DPCommonMessages.SeminaryAdminEmailRequired, errors);
        }

        [Theory]
        [InlineData("short1!")]
        [InlineData("nouppercase1!")]
        [InlineData("NoDigitHere!")]
        [InlineData("NoSymbol123")]
        public void Add_WeakPassword_IsRefused(string password)
        {
            var input = Valid();
            input.AdminPassword = password;

            Assert.Contains(DPCommonMessages.PasswordInvalid, Errors(input));
        }

        [Fact]
        public void Add_EstablishedInTheFuture_IsRefused()
        {
            var input = Valid();
            input.EstablishedOn = DateTime.UtcNow.AddDays(30);

            Assert.Contains(DPCommonMessages.SeminaryEstablishedInFuture, Errors(input));
        }

        [Fact]
        public void Add_WebsiteWithoutHttp_IsRefused()
        {
            var input = Valid();
            input.Website = "stmary.org";

            Assert.Contains(DPCommonMessages.WebsiteInvalid, Errors(input));
        }

        [Fact]
        public void Add_ReligiousSeminaryByADiocese_IsRefused()
        {
            var input = Valid();
            input.SeminaryType = 3;

            Assert.Contains(DPCommonMessages.SeminaryReligiousOwner, Errors(input));
        }

        [Fact]
        public void Add_ReligiousSeminaryByACongregation_Passes()
        {
            var input = Valid();
            input.SeminaryType = 3;

            Assert.True(new OwnerSeminaryDTOValidator(_congregationUser).Validate(input).IsValid);
        }

        [Fact]
        public void Update_ReligiousSeminaryByADiocese_IsRefused()
        {
            var input = new OwnerSeminaryUpdateDTO { Id = 4, Name = "St. Mary Seminary", SeminaryType = 3, StageIds = [1], LocatedInDioceseId = 3, City = "Cleveland", CountryId = 1, Email = "office@stmary.org" };

            Assert.Contains(DPCommonMessages.SeminaryReligiousOwner, new OwnerSeminaryUpdateDTOValidator(_dioceseUser).Validate(input).Errors.Select(error => error.ErrorMessage));
            Assert.True(new OwnerSeminaryUpdateDTOValidator(_congregationUser).Validate(input).IsValid);
        }

        [Fact]
        public void Update_NoSeminary_IsRefused()
        {
            Assert.Contains(DPCommonMessages.SelectionInvalid, new OwnerSeminaryUpdateDTOValidator(_dioceseUser).Validate(new OwnerSeminaryUpdateDTO()).Errors.Select(error => error.ErrorMessage));
        }

        [Fact]
        public void Status_NoSeminary_IsRefused()
        {
            Assert.False(new OwnerSeminaryStatusDTOValidator().Validate(new OwnerSeminaryStatusDTO()).IsValid);
        }

        [Theory]
        [InlineData("Name")]
        [InlineData("Type")]
        [InlineData("City")]
        [InlineData("Seminarians")]
        [InlineData("Status")]
        public void Query_SortKeyOfTheWhitelist_IsValid(string sortBy)
        {
            Assert.True(new OwnerSeminaryQueryDTOValidator().Validate(new OwnerSeminaryQueryDTO { SortBy = sortBy }).IsValid);
        }

        [Fact]
        public void Query_SortKeyOutsideTheWhitelist_IsRefused()
        {
            Assert.Equal([ValidationMessages.SortByInvalid], new OwnerSeminaryQueryDTOValidator().Validate(new OwnerSeminaryQueryDTO { SortBy = "Owner" }).Errors.Select(error => error.ErrorMessage));
        }

        /// <summary>A phone, fax or Administrator mobile with fewer than 10 digits is refused with its own message.</summary>
        [Fact]
        public void Add_ShortPhoneFaxAndMobile_AnswerTheirMessages()
        {
            var input = Valid();
            input.Phone = "(216) 555-01";
            input.Fax = "555-0101";
            input.AdminMobile = "12345";

            var errors = Errors(input).ToList();

            Assert.Contains(DPCommonMessages.SeminaryPhoneInvalid, errors);
            Assert.Contains(DPCommonMessages.SeminaryFaxInvalid, errors);
            Assert.Contains(DPCommonMessages.MobileInvalid, errors);
        }

        /// <summary>A masked 10-digit phone, fax and mobile pass.</summary>
        [Fact]
        public void Add_TenDigitPhoneFaxAndMobile_Pass()
        {
            var input = Valid();
            input.Phone = "(216) 555-0100";
            input.Fax = "(216) 555-0101";
            input.AdminMobile = "(216) 555-0102";

            Assert.True(new OwnerSeminaryDTOValidator(_dioceseUser).Validate(input).IsValid);
        }

        /// <summary>A United States zip code is 5 digits or ZIP+4; another country's zip code is not checked for that form.</summary>
        /// <param name="countryId">The country.</param>
        /// <param name="zipCode">The zip code.</param>
        /// <param name="valid">Whether the form passes.</param>
        [Theory]
        [InlineData(1, "44101", true)]
        [InlineData(1, "44101-1234", true)]
        [InlineData(1, "4410", false)]
        [InlineData(1, "441011234", false)]
        [InlineData(2, "SW1A 1AA", true)]
        public void Add_ZipCode_FollowsTheUnitedStatesRule(int countryId, string zipCode, bool valid)
        {
            var input = Valid();
            input.CountryId = countryId;
            input.ZipCode = zipCode;

            Assert.Equal(!valid, Errors(input).Contains(DPCommonMessages.ZipInvalidUnitedStates));
        }

        /// <summary>A seminary e-mail and a sign-in e-mail that are not e-mail addresses answer their messages; an empty sign-in e-mail only "Is Required".</summary>
        [Fact]
        public void Add_InvalidEmails_AnswerTheirMessages()
        {
            var input = Valid();
            input.Email = "office@stmary";
            input.AdminEmail = "rector";

            var errors = Errors(input).ToList();

            Assert.Contains(DPCommonMessages.EmailInvalid, errors);
            Assert.Contains(DPCommonMessages.SeminaryAdminEmailInvalid, errors);

            input.AdminEmail = "";
            Assert.Equal([DPCommonMessages.SeminaryAdminEmailRequired], new OwnerSeminaryDTOValidator(_dioceseUser).Validate(input).Errors.Where(error => error.PropertyName == nameof(OwnerSeminaryDTO.AdminEmail)).Select(error => error.ErrorMessage));
        }
    }
}
