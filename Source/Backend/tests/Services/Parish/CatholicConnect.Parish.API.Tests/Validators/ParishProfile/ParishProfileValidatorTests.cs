namespace CatholicConnect.Parish.API.Tests.Validators.ParishProfile
{
    /// <summary>
    /// Tests for <see cref="ParishPlaceBaseDTOValidator"/> (through the forms that include it), <see cref="ParishProfileUpdateDTOValidator"/>,
    /// <see cref="MissionParishDTOValidator"/>, <see cref="MissionParishUpdateDTOValidator"/> and <see cref="MissionParishQueryDTOValidator"/>: a valid form
    /// passes and each failing rule gives its catalog message.
    /// </summary>
    public class ParishProfileValidatorTests
    {
        private static readonly byte[] _png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 1, 2, 3];

        private static void Fill(ParishPlaceBaseDTO input)
        {
            input.Name = "St. Mary";
            input.Patron = "Mary";
            input.StartedOn = new DateTime(1950, 1, 1, 0, 0, 0, DateTimeKind.Utc);
            input.EstablishedOn = new DateTime(1951, 1, 1, 0, 0, 0, DateTimeKind.Utc);
            input.AddressLine1 = "1 Main St";
            input.City = "Springfield";
            input.StateId = 5;
            input.ZipCode = "12345";
            input.CountryId = 1;
            input.Mobile = "(555) 123-4567";
            input.Email = "parish@example.org";
        }

        private static ParishProfileUpdateDTO Parish()
        {
            var input = new ParishProfileUpdateDTO { VicariateId = 3, PastorId = 10, PastorIds = [13, 14], AssociatePastorIds = [11], AssistantPastorIds = [12] };
            Fill(input);
            return input;
        }

        private static MissionParishDTO Mission()
        {
            var input = new MissionParishDTO { Code = "MP1" };
            Fill(input);
            return input;
        }

        private static string[] Messages(ParishProfileUpdateDTO input)
        {
            return [.. new ParishProfileUpdateDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage)];
        }

        private static FormFile File(byte[] content, string name)
        {
            return new FormFile(new MemoryStream(content), 0, content.Length, "logo", name);
        }

        [Fact]
        public void Parish_ValidForm_IsValid()
        {
            Assert.Empty(Messages(Parish()));
        }

        [Fact]
        public void Parish_RequiredFieldsMissing_ReportEachOne()
        {
            var input = new ParishProfileUpdateDTO();

            Assert.Equal([ParishMessages.ParishNameRequired, ParishMessages.PatronRequired, ParishMessages.StartDateRequired, ParishMessages.EstablishmentDateRequired, ParishMessages.Address1Required, ParishMessages.CityRequired, ParishMessages.CountryRequired, ParishMessages.ZipRequired, ParishMessages.MobileRequired, ParishMessages.ParishEmailRequired], Messages(input));
        }

        [Fact]
        public void Parish_DatesInTheFutureOrOutOfOrder_FailWithTheirMessages()
        {
            var future = Parish();
            future.StartedOn = DateTime.UtcNow.AddDays(3);
            future.EstablishedOn = DateTime.UtcNow.AddDays(3);
            Assert.Equal([ParishMessages.StartDateInFuture, ParishMessages.EstablishmentDateInFuture], Messages(future));

            var reversed = Parish();
            reversed.EstablishedOn = new DateTime(1940, 1, 1, 0, 0, 0, DateTimeKind.Utc);
            Assert.Equal([ParishMessages.EstablishmentBeforeStart], Messages(reversed));
        }

        [Fact]
        public void Parish_FieldsLongerThanTheColumns_FailWithTooLong()
        {
            var input = Parish();
            input.Name = new string('n', 251);
            input.Patron = new string('p', 251);
            input.AddressLine2 = new string('a', 256);
            input.City = new string('c', 101);
            input.ZipCode = new string('1', 11);
            input.CountryId = 2;
            input.Landmark = new string('l', 256);

            Assert.Equal([ParishMessages.ParishNameTooLong, ParishMessages.PatronTooLong, ParishMessages.ParishAddressTooLong, ParishMessages.ParishCityTooLong, ParishMessages.ParishZipTooLong, ParishMessages.LandmarkTooLong], Messages(input));
        }

        [Theory]
        [InlineData("1234")]
        [InlineData("12345-67")]
        public void Parish_UnitedStatesZipInTheWrongFormat_FailsWithZipInvalid(string zip)
        {
            var input = Parish();
            input.ZipCode = zip;

            Assert.Equal([ParishMessages.ZipInvalidUnitedStates], Messages(input));
        }

        [Fact]
        public void Parish_PhonesWithTooFewDigits_FailWithTheirMessages()
        {
            var input = Parish();
            input.Mobile = "555-1234";
            input.Landline = "555-1234";

            Assert.Equal([ParishMessages.MobileInvalid, ParishMessages.LandlineInvalid], Messages(input));
        }

        [Theory]
        [InlineData("not-an-email", "Enter A Valid Email Address.")]
        public void Parish_EmailInvalid_FailsWithEmailInvalid(string email, string message)
        {
            var input = Parish();
            input.Email = email;

            Assert.Equal([message], Messages(input));
        }

        [Theory]
        [InlineData("www.example.org")]
        [InlineData("ftp://example.org")]
        public void Parish_WebsiteWithoutHttp_FailsWithWebsiteInvalid(string website)
        {
            var input = Parish();
            input.Website = website;

            Assert.Equal([ParishMessages.WebsiteInvalid], Messages(input));
        }

        [Fact]
        public void Parish_WebsiteWithHttps_IsValid()
        {
            var input = Parish();
            input.Website = "https://www.example.org/index.html";

            Assert.Empty(Messages(input));
        }

        [Fact]
        public void Parish_PriestChosenTwice_FailsWithClergyDuplicate()
        {
            var input = Parish();
            input.AssistantPastorIds = [11];

            Assert.Equal([ParishMessages.ClergyDuplicate], Messages(input));
        }

        [Fact]
        public void Parish_PastorAlsoAnAssociatePastor_FailsWithClergyDuplicate()
        {
            var input = Parish();
            input.AssociatePastorIds = [13];

            Assert.Equal([ParishMessages.ClergyDuplicate], Messages(input));
        }

        [Fact]
        public void Parish_PastorChosenTwiceInThePastors_FailsWithClergyDuplicate()
        {
            var input = Parish();
            input.PastorIds = [13, 13];

            Assert.Equal([ParishMessages.ClergyDuplicate], Messages(input));
        }

        [Theory]
        [InlineData(1)]
        [InlineData(2)]
        [InlineData(3)]
        public void Parish_ParishPriestAlsoInAList_FailsWithParishPriestInClergy(int list)
        {
            var input = Parish();
            switch (list)
            {
                case 1:
                    input.PastorIds = [10];
                    break;
                case 2:
                    input.AssociatePastorIds = [10];
                    break;
                default:
                    input.AssistantPastorIds = [10];
                    break;
            }

            Assert.Equal([ParishMessages.ParishPriestInClergy], Messages(input));
        }

        [Fact]
        public void Parish_NoParishPriestWithPastors_IsValid()
        {
            var input = Parish();
            input.PastorId = null;

            Assert.Empty(Messages(input));
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        public void Parish_VicariateOrPastorNotPositive_FailsWithSelectionInvalid(int id)
        {
            var input = Parish();
            input.VicariateId = id;
            input.PastorId = id;

            Assert.Equal([ParishMessages.ParishSelectionInvalid, ParishMessages.ParishSelectionInvalid], Messages(input));
        }

        [Fact]
        public void Parish_PngLogo_IsValid()
        {
            var input = Parish();
            input.Logo = File(_png, "logo.png");

            Assert.Empty(Messages(input));
        }

        [Fact]
        public void Parish_LogoLargerThanOneMegabyte_FailsWithLogoTooLarge()
        {
            byte[] content = new byte[ParishPlaceLimits.LogoMaxBytes + 1];
            _png.CopyTo(content, 0);
            var input = Parish();
            input.Logo = File(content, "logo.png");

            Assert.Equal([ParishMessages.LogoTooLarge], Messages(input));
        }

        [Theory]
        [InlineData("logo.gif")]
        [InlineData("logo.jpg")]
        public void Parish_PngContentWithAnotherExtension_FailsWithLogoInvalidType(string name)
        {
            var input = Parish();
            input.Logo = File(_png, name);

            Assert.Equal([ParishMessages.LogoInvalidType], Messages(input));
        }

        [Fact]
        public void Mission_ValidForm_IsValid()
        {
            Assert.True(new MissionParishDTOValidator().Validate(Mission()).IsValid);
            var update = new MissionParishUpdateDTO { Id = 4 };
            Fill(update);
            Assert.True(new MissionParishUpdateDTOValidator().Validate(update).IsValid);
        }

        [Fact]
        public void Parish_HistoryAndNotesAtTheLimit_AreValidAndOneLongerFail()
        {
            var input = Parish();
            input.History = new string('h', 20000);
            input.Notes = new string('n', 4000);
            Assert.Empty(Messages(input));

            input.History = new string('h', 20001);
            input.Notes = new string('n', 4001);
            Assert.Equal([ParishMessages.ParishHistoryTooLong, ParishMessages.ParishNotesTooLong], Messages(input));
        }

        [Fact]
        public void Mission_HistoryAndNotesTooLong_FailWithTheirMessages()
        {
            var input = Mission();
            input.History = new string('h', 20001);
            input.Notes = new string('n', 4001);

            Assert.Equal([ParishMessages.ParishHistoryTooLong, ParishMessages.ParishNotesTooLong], new MissionParishDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage));
        }

        [Fact]
        public void Mission_CodeLongerThanTheColumn_FailsWithCodeTooLong()
        {
            var input = Mission();
            input.Code = new string('c', 21);

            Assert.Equal([ParishMessages.ParishCodeTooLong], new MissionParishDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage));
        }

        [Fact]
        public void Mission_SharedRulesApply_FailsWithNameRequired()
        {
            var input = Mission();
            input.Name = string.Empty;

            Assert.Equal([ParishMessages.ParishNameRequired], new MissionParishDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage));
        }

        [Fact]
        public void MissionUpdate_IdMissing_FailsWithIdRequired()
        {
            var update = new MissionParishUpdateDTO { Id = 0 };
            Fill(update);

            Assert.Equal([ParishMessages.MissionParishIdRequired], new MissionParishUpdateDTOValidator().Validate(update).Errors.Select(error => error.ErrorMessage));
        }

        [Fact]
        public void MissionQuery_DefaultsAreValid_PageOutOfRangeIsNot()
        {
            Assert.True(new MissionParishQueryDTOValidator().Validate(new MissionParishQueryDTO()).IsValid);
            Assert.False(new MissionParishQueryDTOValidator().Validate(new MissionParishQueryDTO { PageSize = 100000 }).IsValid);
            Assert.False(new MissionParishQueryDTOValidator().Validate(new MissionParishQueryDTO { SortBy = "name; DROP TABLE" }).IsValid);
        }

        [Fact]
        public void PastorHistoryQuery_DefaultsAreValid()
        {
            Assert.True(new PastorHistoryQueryDTOValidator().Validate(new PastorHistoryQueryDTO { SortBy = "dateFrom", SortDescending = true }).IsValid);
        }

        [Fact]
        public void PastorHistoryQuery_PagingOutOfRangeOrBadSort_FailWithTheSharedMessages()
        {
            Assert.Equal([ValidationMessages.PageSizeInvalid], new PastorHistoryQueryDTOValidator().Validate(new PastorHistoryQueryDTO { PageSize = Constant.Paging.MaxPageSize + 1 }).Errors.Select(error => error.ErrorMessage));
            Assert.Equal([ValidationMessages.PageNumberInvalid], new PastorHistoryQueryDTOValidator().Validate(new PastorHistoryQueryDTO { PageNumber = 0 }).Errors.Select(error => error.ErrorMessage));
            Assert.Equal([ValidationMessages.SortByInvalid], new PastorHistoryQueryDTOValidator().Validate(new PastorHistoryQueryDTO { SortBy = "name; DROP TABLE" }).Errors.Select(error => error.ErrorMessage));
        }
    }
}
