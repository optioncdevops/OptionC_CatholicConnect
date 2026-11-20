namespace CatholicConnect.ParishAcutis.API.Tests.Validators.Diocese
{
    /// <summary>
    /// Tests for <see cref="DioceseDTOValidator"/>, <see cref="DioceseUpdateDTOValidator"/>, <see cref="DioceseBaseDTOValidator"/>,
    /// <see cref="DioceseQueryDTOValidator"/> and <see cref="DioceseUserQueryDTOValidator"/>: a valid form passes and each failing rule gives its
    /// catalog message.
    /// </summary>
    public class DioceseValidatorTests
    {
        private static readonly byte[] _png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 1, 2, 3];
        private static readonly byte[] _jpeg = [0xFF, 0xD8, 0xFF, 0xE0, 1, 2, 3];

        private static DioceseDTO Valid()
        {
            return new DioceseDTO
            {
                Code = "DIO/TEST/0001",
                Name = "Test Diocese",
                StartedOn = new DateTime(2000, 1, 1),
                EstablishedOn = new DateTime(2001, 1, 1),
                AddressLine1 = "1 Main Street",
                City = "Springfield",
                StateId = 5,
                CountryId = UserLimits.UnitedStatesCountryId,
                ZipCode = "12345",
                Email = "office@example.org",
                Mobile = "(555) 123-4567",
                AdminFirstName = "First",
                AdminLastName = "Last",
                AdminGender = 0,
                AdminEmail = "admin@example.org",
                Password = "N3w!Password",
                ConfirmPassword = "N3w!Password"
            };
        }

        private static DioceseUpdateDTO ValidUpdate()
        {
            var input = Valid();
            return new DioceseUpdateDTO
            {
                Id = 3,
                Code = input.Code,
                Name = input.Name,
                StartedOn = input.StartedOn,
                EstablishedOn = input.EstablishedOn,
                AddressLine1 = input.AddressLine1,
                City = input.City,
                StateId = input.StateId,
                CountryId = input.CountryId,
                ZipCode = input.ZipCode,
                Email = input.Email,
                Mobile = input.Mobile,
                AdminFirstName = input.AdminFirstName,
                AdminLastName = input.AdminLastName,
                AdminGender = input.AdminGender,
                AdminEmail = input.AdminEmail
            };
        }

        private static FormFile File(byte[] content, string name)
        {
            return new FormFile(new MemoryStream(content), 0, content.Length, "logo", name);
        }

        private static string[] Messages(DioceseDTO input)
        {
            return [.. new DioceseDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage)];
        }

        private static string[] UpdateMessages(DioceseUpdateDTO input)
        {
            return [.. new DioceseUpdateDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage)];
        }

        [Fact]
        public void Add_ValidForm_IsValid()
        {
            Assert.True(new DioceseDTOValidator().Validate(Valid()).IsValid);
        }

        [Fact]
        public void Add_OptionalFieldsEmpty_IsValid()
        {
            var input = Valid();
            input.Motto = null;
            input.AddressLine2 = null;
            input.Phone = null;
            input.Fax = null;
            input.Website = null;

            Assert.True(new DioceseDTOValidator().Validate(input).IsValid);
        }

        [Fact]
        public void Add_OptionalFieldsGiven_IsValid()
        {
            var input = Valid();
            input.Motto = "Ut Unum Sint";
            input.Phone = "+1 (555) 123-4568";
            input.Fax = "5551234569";
            input.Website = "https://diocese.example.org";
            input.IsClosed = true;

            Assert.True(new DioceseDTOValidator().Validate(input).IsValid);
        }

        [Fact]
        public void Add_CountryWithoutStates_IsValidWithoutAStateAndAnyZipText()
        {
            var input = Valid();
            input.CountryId = 3;
            input.StateId = null;
            input.ZipCode = "AB-1234";

            Assert.True(new DioceseDTOValidator().Validate(input).IsValid);
        }

        [Fact]
        public void Add_NamesWithPunctuationAndDigits_AreValid()
        {
            var input = Valid();
            input.AdminFirstName = "Mary-Ann";
            input.AdminLastName = "O'Connell 2nd";

            Assert.True(new DioceseDTOValidator().Validate(input).IsValid);
        }

        [Fact]
        public void Add_StartDateToday_IsValid()
        {
            var input = Valid();
            input.StartedOn = DateTime.UtcNow.Date;
            input.EstablishedOn = DateTime.UtcNow.Date;

            Assert.True(new DioceseDTOValidator().Validate(input).IsValid);
        }

        [Theory]
        [InlineData("Code", "", ParishAcutisMessages.DioceseCodeRequired)]
        [InlineData("Name", "", ParishAcutisMessages.DioceseNameRequired)]
        [InlineData("AddressLine1", "", ParishAcutisMessages.Address1Required)]
        [InlineData("City", "", ParishAcutisMessages.CityRequired)]
        [InlineData("ZipCode", "", ParishAcutisMessages.ZipRequired)]
        [InlineData("Email", "", ParishAcutisMessages.DioceseEmailRequired)]
        [InlineData("Email", "not-an-email", ParishAcutisMessages.DioceseEmailInvalid)]
        [InlineData("Mobile", "", ParishAcutisMessages.MobileRequired)]
        [InlineData("Mobile", "12345", ParishAcutisMessages.MobileInvalid)]
        [InlineData("Mobile", "abcdefghijk", ParishAcutisMessages.MobileInvalid)]
        [InlineData("Phone", "12345", ParishAcutisMessages.PhoneInvalid)]
        [InlineData("Fax", "12-34", ParishAcutisMessages.FaxInvalid)]
        [InlineData("Fax", "1234567890123456", ParishAcutisMessages.FaxInvalid)]
        [InlineData("Website", "not a url", ParishAcutisMessages.WebsiteInvalid)]
        [InlineData("Website", "ftp://example.org", ParishAcutisMessages.WebsiteInvalid)]
        [InlineData("ZipCode", "1234", ParishAcutisMessages.ZipInvalidUnitedStates)]
        [InlineData("AdminFirstName", "", ParishAcutisMessages.FirstNameRequired)]
        [InlineData("AdminLastName", "", ParishAcutisMessages.LastNameRequired)]
        [InlineData("AdminEmail", "", ParishAcutisMessages.EmailRequired)]
        [InlineData("AdminEmail", "not-an-email", ParishAcutisMessages.EmailInvalid)]
        public void Add_InvalidText_GivesTheCatalogMessage(string property, string value, string message)
        {
            var input = Valid();
            typeof(DioceseDTO).GetProperty(property)!.SetValue(input, value);

            Assert.Contains(message, Messages(input));
        }

        [Theory]
        [InlineData("Code", DioceseLimits.CodeMaxLength, ParishAcutisMessages.DioceseCodeTooLong)]
        [InlineData("Name", DioceseLimits.NameMaxLength, ParishAcutisMessages.DioceseNameTooLong)]
        [InlineData("Motto", DioceseLimits.MottoMaxLength, ParishAcutisMessages.MottoTooLong)]
        [InlineData("AddressLine1", DioceseLimits.AddressMaxLength, ParishAcutisMessages.Address1TooLong)]
        [InlineData("AddressLine2", DioceseLimits.AddressMaxLength, ParishAcutisMessages.Address2TooLong)]
        [InlineData("City", DioceseLimits.CityMaxLength, ParishAcutisMessages.CityTooLong)]
        [InlineData("AdminFirstName", DioceseLimits.AdminNameMaxLength, ParishAcutisMessages.FirstNameTooLong)]
        [InlineData("AdminLastName", DioceseLimits.AdminNameMaxLength, ParishAcutisMessages.LastNameTooLong)]
        public void Add_TextLongerThanTheColumn_GivesTheTooLongMessage(string property, int max, string message)
        {
            var input = Valid();
            typeof(DioceseDTO).GetProperty(property)!.SetValue(input, new string('x', max + 1));

            Assert.Contains(message, Messages(input));
        }

        [Fact]
        public void Add_TextExactlyTheColumnLength_IsValid()
        {
            var input = Valid();
            input.Code = new string('x', DioceseLimits.CodeMaxLength);
            input.Name = new string('x', DioceseLimits.NameMaxLength);
            input.Motto = new string('x', DioceseLimits.MottoMaxLength);
            input.City = new string('x', DioceseLimits.CityMaxLength);

            Assert.True(new DioceseDTOValidator().Validate(input).IsValid);
        }

        [Fact]
        public void Add_LongDioceseEmail_GivesTheDioceseTooLongMessage()
        {
            var input = Valid();
            input.Email = new string('a', DioceseLimits.EmailMaxLength) + "@example.org";

            string[] messages = Messages(input);

            Assert.Contains(ParishAcutisMessages.DioceseEmailTooLong, messages);
            Assert.DoesNotContain(ParishAcutisMessages.EmailTooLong, messages);
        }

        [Fact]
        public void Add_LongAdministratorEmail_GivesTheTooLongMessage()
        {
            var input = Valid();
            input.AdminEmail = new string('a', AuthenticationLimits.EmailMaxLength) + "@example.org";

            string[] messages = Messages(input);

            Assert.Contains(ParishAcutisMessages.EmailTooLong, messages);
            Assert.DoesNotContain(ParishAcutisMessages.DioceseEmailTooLong, messages);
        }

        [Fact]
        public void Add_StartDateMissing_IsRefused()
        {
            var input = Valid();
            input.StartedOn = null;

            Assert.Contains(ParishAcutisMessages.StartDateRequired, Messages(input));
        }

        [Fact]
        public void Add_EstablishmentDateMissing_IsRefused()
        {
            var input = Valid();
            input.EstablishedOn = null;

            Assert.Contains(ParishAcutisMessages.EstablishmentDateRequired, Messages(input));
        }

        [Fact]
        public void Add_DatesInTheFuture_AreRefused()
        {
            var input = Valid();
            input.StartedOn = DateTime.UtcNow.AddDays(3).Date;
            input.EstablishedOn = DateTime.UtcNow.AddDays(3).Date;

            string[] messages = Messages(input);

            Assert.Contains(ParishAcutisMessages.StartDateInFuture, messages);
            Assert.Contains(ParishAcutisMessages.EstablishmentDateInFuture, messages);
        }

        [Fact]
        public void Add_EstablishmentBeforeStart_IsRefused()
        {
            var input = Valid();
            input.StartedOn = new DateTime(2010, 1, 1);
            input.EstablishedOn = new DateTime(2009, 12, 31);

            Assert.Contains(ParishAcutisMessages.EstablishmentDateBeforeStart, Messages(input));
        }

        [Fact]
        public void Add_EstablishmentSameDayAsStart_IsValid()
        {
            var input = Valid();
            input.StartedOn = new DateTime(2010, 1, 1);
            input.EstablishedOn = new DateTime(2010, 1, 1);

            Assert.True(new DioceseDTOValidator().Validate(input).IsValid);
        }

        [Fact]
        public void Add_CountryMissing_IsRefused()
        {
            var input = Valid();
            input.CountryId = 0;

            Assert.Contains(ParishAcutisMessages.CountryRequired, Messages(input));
        }

        [Fact]
        public void Add_StateIdNotPositive_IsRefused()
        {
            var input = Valid();
            input.StateId = 0;

            Assert.Contains(ParishAcutisMessages.StateInvalidValue, Messages(input));
        }

        [Theory]
        [InlineData(null)]
        [InlineData((byte)2)]
        public void Add_GenderMissingOrUnknown_IsRefused(byte? gender)
        {
            var input = Valid();
            input.AdminGender = gender;

            Assert.Contains(ParishAcutisMessages.GenderRequired, Messages(input));
        }

        [Fact]
        public void Add_PasswordMissing_IsRefused()
        {
            var input = Valid();
            input.Password = string.Empty;

            Assert.Contains(ParishAcutisMessages.PasswordRequired, Messages(input));
        }

        [Theory]
        [InlineData("Ab1!", ParishAcutisMessages.UserPasswordTooShort)]
        [InlineData("alllowercase1!", ParishAcutisMessages.UserPasswordWeak)]
        [InlineData("ALLUPPERCASE1!", ParishAcutisMessages.UserPasswordWeak)]
        [InlineData("NoDigitsHere!", ParishAcutisMessages.UserPasswordWeak)]
        [InlineData("NoSpecial12345", ParishAcutisMessages.UserPasswordWeak)]
        public void Add_WeakPassword_IsRefused(string password, string message)
        {
            var input = Valid();
            input.Password = password;
            input.ConfirmPassword = password;

            Assert.Contains(message, Messages(input));
        }

        [Fact]
        public void Add_PasswordTooLong_IsRefused()
        {
            var input = Valid();
            input.Password = "Aa1!" + new string('x', AuthenticationLimits.PasswordMaxLength);
            input.ConfirmPassword = input.Password;

            Assert.Contains(ParishAcutisMessages.PasswordTooLong, Messages(input));
        }

        [Theory]
        [InlineData("N3w-Password_")]
        [InlineData("N3w#Password.")]
        public void Add_AnySpecialCharacter_IsAccepted(string password)
        {
            var input = Valid();
            input.Password = password;
            input.ConfirmPassword = password;

            Assert.True(new DioceseDTOValidator().Validate(input).IsValid);
        }

        [Fact]
        public void Add_ConfirmationMissing_IsRefused()
        {
            var input = Valid();
            input.ConfirmPassword = string.Empty;

            Assert.Contains(ParishAcutisMessages.ConfirmPasswordRequired, Messages(input));
        }

        [Fact]
        public void Add_ConfirmationDiffers_IsRefused()
        {
            var input = Valid();
            input.ConfirmPassword = "Different1!";

            Assert.Contains(ParishAcutisMessages.UserPasswordsDoNotMatch, Messages(input));
        }

        [Fact]
        public void Add_PngLogo_IsValid()
        {
            var input = Valid();
            input.Logo = File(_png, "crest.PNG");

            Assert.True(new DioceseDTOValidator().Validate(input).IsValid);
        }

        [Theory]
        [InlineData("crest.jpg")]
        [InlineData("crest.jpeg")]
        public void Add_JpegLogo_IsValid(string name)
        {
            var input = Valid();
            input.Logo = File(_jpeg, name);

            Assert.True(new DioceseDTOValidator().Validate(input).IsValid);
        }

        [Fact]
        public void Add_LogoLargerThanOneMegabyte_IsRefused()
        {
            var input = Valid();
            byte[] big = new byte[DioceseLimits.LogoMaxBytes + 1];
            _png.CopyTo(big, 0);
            input.Logo = File(big, "crest.png");

            Assert.Contains(ParishAcutisMessages.LogoTooLarge, Messages(input));
        }

        [Theory]
        [InlineData("crest.png", new byte[] { 1, 2, 3, 4, 5, 6, 7, 8 })]
        [InlineData("crest.gif", new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A })]
        [InlineData("crest.html", new byte[] { 0x3C, 0x68, 0x74, 0x6D, 0x6C })]
        [InlineData("crest.jpg", new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A })]
        public void Add_LogoThatIsNotAPngOrJpeg_IsRefused(string name, byte[] content)
        {
            ArgumentNullException.ThrowIfNull(content);
            var input = Valid();
            input.Logo = File(content, name);

            Assert.Contains(ParishAcutisMessages.LogoInvalidType, Messages(input));
        }

        [Fact]
        public void Update_ValidFormWithoutPassword_IsValid()
        {
            Assert.True(new DioceseUpdateDTOValidator().Validate(ValidUpdate()).IsValid);
        }

        [Fact]
        public void Update_NewPasswordTypedTwice_IsValid()
        {
            var input = ValidUpdate();
            input.Password = "N3w!Password";
            input.ConfirmPassword = "N3w!Password";

            Assert.True(new DioceseUpdateDTOValidator().Validate(input).IsValid);
        }

        [Fact]
        public void Update_EmptyPasswordWithAConfirmation_IsIgnored()
        {
            var input = ValidUpdate();
            input.ConfirmPassword = "anything";

            Assert.True(new DioceseUpdateDTOValidator().Validate(input).IsValid);
        }

        [Theory]
        [InlineData("Ab1!", ParishAcutisMessages.UserPasswordTooShort)]
        [InlineData("NoSpecial12345", ParishAcutisMessages.UserPasswordWeak)]
        public void Update_WeakNewPassword_IsRefused(string password, string message)
        {
            var input = ValidUpdate();
            input.Password = password;
            input.ConfirmPassword = password;

            Assert.Contains(message, UpdateMessages(input));
        }

        [Fact]
        public void Update_NewPasswordWithoutConfirmation_IsRefused()
        {
            var input = ValidUpdate();
            input.Password = "N3w!Password";

            Assert.Contains(ParishAcutisMessages.ConfirmPasswordRequired, UpdateMessages(input));
        }

        [Fact]
        public void Update_ConfirmationDiffers_IsRefused()
        {
            var input = ValidUpdate();
            input.Password = "N3w!Password";
            input.ConfirmPassword = "Different1!";

            Assert.Contains(ParishAcutisMessages.UserPasswordsDoNotMatch, UpdateMessages(input));
        }

        [Fact]
        public void Update_IdMissing_IsRefused()
        {
            var input = ValidUpdate();
            input.Id = 0;

            Assert.Contains(ParishAcutisMessages.DioceseIdRequired, UpdateMessages(input));
        }

        [Fact]
        public void Update_SharedRulesApply_AMissingNameIsRefused()
        {
            var input = ValidUpdate();
            input.Name = string.Empty;

            Assert.Contains(ParishAcutisMessages.DioceseNameRequired, UpdateMessages(input));
        }

        [Fact]
        public void Update_InvalidLogo_IsRefused()
        {
            var input = ValidUpdate();
            input.Logo = File([1, 2, 3, 4, 5, 6, 7, 8], "crest.png");

            Assert.Contains(ParishAcutisMessages.LogoInvalidType, UpdateMessages(input));
        }

        [Fact]
        public void Query_DefaultValues_AreValid()
        {
            Assert.True(new DioceseQueryDTOValidator().Validate(new DioceseQueryDTO()).IsValid);
        }

        [Fact]
        public void Query_WithClosedFilter_IsValid()
        {
            Assert.True(new DioceseQueryDTOValidator().Validate(new DioceseQueryDTO { IsClosed = true, SortBy = "code", Search = "DIO" }).IsValid);
        }

        [Fact]
        public void Query_PageSizeAboveTheMaximum_IsRefused()
        {
            Assert.False(new DioceseQueryDTOValidator().Validate(new DioceseQueryDTO { PageSize = Constant.Paging.MaxPageSize + 1 }).IsValid);
        }

        [Fact]
        public void Query_SortByWithAnUnsafeName_IsRefused()
        {
            Assert.False(new DioceseQueryDTOValidator().Validate(new DioceseQueryDTO { SortBy = "name; DROP TABLE dbo.Diocese" }).IsValid);
        }

        [Theory]
        [InlineData(null, null)]
        [InlineData(77, 900)]
        [InlineData(1, 1)]
        [InlineData(int.MaxValue, int.MaxValue)]
        public void LegacyLink_BothOrNone_IsValid(int? legacyDioceseId, int? legacyUserId)
        {
            var input = Valid();
            input.LegacyDioceseId = legacyDioceseId;
            input.LegacyUserId = legacyUserId;
            var update = ValidUpdate();
            update.LegacyDioceseId = legacyDioceseId;
            update.LegacyUserId = legacyUserId;

            Assert.Empty(Messages(input));
            Assert.Empty(UpdateMessages(update));
        }

        [Theory]
        [InlineData(77, null)]
        [InlineData(null, 900)]
        public void LegacyLink_OnlyOneId_IsRefused(int? legacyDioceseId, int? legacyUserId)
        {
            var input = Valid();
            input.LegacyDioceseId = legacyDioceseId;
            input.LegacyUserId = legacyUserId;
            var update = ValidUpdate();
            update.LegacyDioceseId = legacyDioceseId;
            update.LegacyUserId = legacyUserId;

            Assert.Equal([ParishAcutisMessages.LegacyIdsTogether], Messages(input));
            Assert.Equal([ParishAcutisMessages.LegacyIdsTogether], UpdateMessages(update));
        }

        [Theory]
        [InlineData(0, 900, ParishAcutisMessages.LegacyDioceseIdInvalid)]
        [InlineData(-5, 900, ParishAcutisMessages.LegacyDioceseIdInvalid)]
        [InlineData(77, 0, ParishAcutisMessages.LegacyUserIdInvalid)]
        [InlineData(77, -1, ParishAcutisMessages.LegacyUserIdInvalid)]
        public void LegacyLink_IdNotPositive_IsRefused(int legacyDioceseId, int legacyUserId, string message)
        {
            var input = Valid();
            input.LegacyDioceseId = legacyDioceseId;
            input.LegacyUserId = legacyUserId;

            Assert.Equal([message], Messages(input));
        }

        [Fact]
        public void UserQuery_DioceseGiven_IsValid()
        {
            Assert.True(new DioceseUserQueryDTOValidator().Validate(new DioceseUserQueryDTO { Id = 3 }).IsValid);
        }

        [Fact]
        public void UserQuery_DioceseMissing_IsRefused()
        {
            var errors = new DioceseUserQueryDTOValidator().Validate(new DioceseUserQueryDTO()).Errors;

            Assert.Contains(errors, error => error.ErrorMessage == ParishAcutisMessages.DioceseIdRequired);
        }

        [Fact]
        public void UserQuery_PageNumberZero_IsRefused()
        {
            Assert.False(new DioceseUserQueryDTOValidator().Validate(new DioceseUserQueryDTO { Id = 3, PageNumber = 0 }).IsValid);
        }
    }
}
