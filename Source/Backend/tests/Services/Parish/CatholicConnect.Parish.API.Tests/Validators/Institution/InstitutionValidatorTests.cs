namespace CatholicConnect.Parish.API.Tests.Validators.Institution
{
    /// <summary>
    /// Tests for <see cref="InstitutionDTOValidator"/>, <see cref="InstitutionUpdateDTOValidator"/> and <see cref="InstitutionQueryDTOValidator"/>: a valid form
    /// passes and each failing rule gives its catalog message, the dates, the zip format for the United States only, the phones, the e-mail and the website.
    /// </summary>
    public class InstitutionValidatorTests
    {
        private static void Fill(InstitutionDTO input)
        {
            input.Code = "SCH-1";
            input.Name = "Saint Test School";
            input.StartedOn = new DateTime(1990, 1, 1, 0, 0, 0, DateTimeKind.Utc);
            input.EstablishedOn = new DateTime(1991, 6, 1, 0, 0, 0, DateTimeKind.Utc);
            input.AddressLine1 = "1 School Road";
            input.City = "Testville";
            input.StateId = 3;
            input.CountryId = 1;
            input.ZipCode = "12345";
            input.Mobile = "(555) 123-4567";
            input.Email = "office@school.example.org";
        }

        private static InstitutionDTO Institution()
        {
            var input = new InstitutionDTO();
            Fill(input);
            return input;
        }

        private static string[] Messages(InstitutionDTO input)
        {
            return [.. new InstitutionDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage)];
        }

        [Fact]
        public void Institution_ValidForm_IsValid()
        {
            Assert.Empty(Messages(Institution()));
        }

        [Fact]
        public void Institution_EveryOptionalFieldFilled_IsValid()
        {
            var input = Institution();
            input.Motto = "Learn And Serve";
            input.Vision = "A vision.";
            input.Mission = "A mission.";
            input.AddressLine2 = "Block B";
            input.Landline = "555 765 4321";
            input.Website = "https://school.example.org";
            input.Notes = "Founded by the parish.";
            input.IsManagedByParish = false;

            Assert.Empty(Messages(input));
        }

        [Fact]
        public void Institution_EmptyCodeAndName_FailWithTheirMessages()
        {
            var input = Institution();
            input.Code = string.Empty;
            input.Name = string.Empty;

            Assert.Equal([ParishMessages.InstitutionCodeRequired, ParishMessages.InstitutionNameRequired], Messages(input));
        }

        [Fact]
        public void Institution_LongTexts_FailWithTheirMessages()
        {
            var input = Institution();
            input.Code = new string('a', InstitutionLimits.CodeMaxLength + 1);
            input.Name = new string('a', InstitutionLimits.NameMaxLength + 1);
            input.Motto = new string('a', InstitutionLimits.MottoMaxLength + 1);
            input.Vision = new string('a', InstitutionLimits.StatementMaxLength + 1);
            input.Mission = new string('a', InstitutionLimits.StatementMaxLength + 1);
            input.Notes = new string('a', InstitutionLimits.NotesMaxLength + 1);

            Assert.Equal([ParishMessages.InstitutionCodeTooLong, ParishMessages.InstitutionNameTooLong, ParishMessages.MottoTooLong, ParishMessages.VisionTooLong, ParishMessages.MissionTooLong, ParishMessages.InstitutionNotesTooLong], Messages(input));
        }

        [Fact]
        public void Institution_NoDates_FailWithTheRequiredMessages()
        {
            var input = Institution();
            input.StartedOn = null;
            input.EstablishedOn = null;

            Assert.Equal([ParishMessages.StartDateRequired, ParishMessages.EstablishmentDateRequired], Messages(input));
        }

        [Fact]
        public void Institution_FutureDates_FailWithTheFutureMessages()
        {
            var input = Institution();
            input.StartedOn = DateTime.UtcNow.AddDays(30);
            input.EstablishedOn = DateTime.UtcNow.AddDays(31);

            Assert.Equal([ParishMessages.StartDateInFuture, ParishMessages.EstablishmentDateInFuture], Messages(input));
        }

        [Fact]
        public void Institution_EstablishedBeforeStart_FailsWithEstablishmentBeforeStart()
        {
            var input = Institution();
            input.EstablishedOn = new DateTime(1989, 1, 1, 0, 0, 0, DateTimeKind.Utc);

            Assert.Equal([ParishMessages.EstablishmentBeforeStart], Messages(input));
        }

        [Fact]
        public void Institution_EmptyAddress_FailsWithEachRequiredMessage()
        {
            var input = Institution();
            input.AddressLine1 = string.Empty;
            input.City = string.Empty;
            input.CountryId = 0;
            input.ZipCode = string.Empty;

            Assert.Equal([ParishMessages.Address1Required, ParishMessages.CityRequired, ParishMessages.CountryRequired, ParishMessages.ZipRequired], Messages(input));
        }

        [Fact]
        public void Institution_UnitedStatesZipInBadFormat_FailsWithZipInvalidUnitedStates()
        {
            var input = Institution();
            input.ZipCode = "1234";

            Assert.Equal([ParishMessages.ZipInvalidUnitedStates], Messages(input));
        }

        [Fact]
        public void Institution_OtherCountryZip_IsNotCheckedForTheUnitedStatesFormat()
        {
            var input = Institution();
            input.CountryId = 2;
            input.StateId = null;
            input.ZipCode = "682 001";

            Assert.Empty(Messages(input));
        }

        [Fact]
        public void Institution_NegativeState_FailsWithStateInvalidValue()
        {
            var input = Institution();
            input.StateId = -1;

            Assert.Equal([ParishMessages.StateInvalidValue], Messages(input));
        }

        [Theory]
        [InlineData("", ParishMessages.MobileRequired)]
        [InlineData("555-1234", ParishMessages.MobileInvalid)]
        public void Institution_BadMobile_FailsWithItsMessage(string mobile, string message)
        {
            var input = Institution();
            input.Mobile = mobile;

            Assert.Equal([message], Messages(input));
        }

        [Fact]
        public void Institution_ShortLandline_FailsWithLandlineInvalid()
        {
            var input = Institution();
            input.Landline = "555 1234";

            Assert.Equal([ParishMessages.LandlineInvalid], Messages(input));
        }

        [Theory]
        [InlineData("", ParishMessages.ParishEmailRequired)]
        [InlineData("not-an-email", ParishMessages.ParishEmailInvalid)]
        public void Institution_BadEmail_FailsWithItsMessage(string email, string message)
        {
            var input = Institution();
            input.Email = email;

            Assert.Equal([message], Messages(input));
        }

        [Theory]
        [InlineData("ftp://school.example.org")]
        [InlineData("school")]
        public void Institution_BadWebsite_FailsWithWebsiteInvalid(string website)
        {
            var input = Institution();
            input.Website = website;

            Assert.Equal([ParishMessages.WebsiteInvalid], Messages(input));
        }

        [Fact]
        public void Update_ValidForm_IsValid()
        {
            var input = new InstitutionUpdateDTO { Id = 4 };
            Fill(input);

            Assert.True(new InstitutionUpdateDTOValidator().Validate(input).IsValid);
        }

        [Fact]
        public void Update_NoId_FailsWithInstitutionInvalid()
        {
            var input = new InstitutionUpdateDTO();
            Fill(input);

            Assert.Equal([ParishMessages.InstitutionInvalid], new InstitutionUpdateDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage));
        }

        [Fact]
        public void Query_PageSizeOverTheMaximum_IsRefused()
        {
            Assert.False(new InstitutionQueryDTOValidator().Validate(new InstitutionQueryDTO { PageSize = 1_000 }).IsValid);
        }
    }
}
