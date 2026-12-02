namespace CatholicConnect.ParishAcutis.API.Tests.Validators.Parish
{
    /// <summary>
    /// Tests for <see cref="ParishDTOValidator"/>, <see cref="ParishUpdateDTOValidator"/>, <see cref="ParishBaseDTOValidator"/>,
    /// <see cref="ParishQueryDTOValidator"/> and <see cref="ParishUserQueryDTOValidator"/>: a valid form passes and each failing rule gives its
    /// catalog message.
    /// </summary>
    public class ParishValidatorTests
    {
        private static readonly byte[] _png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 1, 2, 3];
        private static readonly byte[] _jpeg = [0xFF, 0xD8, 0xFF, 0xE0, 1, 2, 3];

        private static ParishDTO Valid()
        {
            return new ParishDTO
            {
                DioceseId = 2,
                Code = "PAR/0001",
                Name = "St. Mary's Parish",
                Patron = "Our Lady of Fatima 2",
                StartedOn = new DateTime(2000, 1, 1),
                EstablishedOn = new DateTime(2001, 1, 1),
                AddressLine1 = "1 Main Street",
                City = "Springfield",
                StateId = 5,
                CountryId = UserLimits.UnitedStatesCountryId,
                ZipCode = "12345",
                Mobile = "(555) 123-4567",
                Email = "parish@example.org",
                AdminFirstName = "First",
                AdminLastName = "Last",
                AdminGender = 0,
                AdminEmail = "admin@example.org",
                Password = "N3w!Password",
                ConfirmPassword = "N3w!Password"
            };
        }

        private static ParishUpdateDTO ValidUpdate()
        {
            var input = Valid();
            return new ParishUpdateDTO
            {
                Id = 3,
                Code = input.Code,
                Name = input.Name,
                Patron = input.Patron,
                StartedOn = input.StartedOn,
                EstablishedOn = input.EstablishedOn,
                AddressLine1 = input.AddressLine1,
                City = input.City,
                StateId = input.StateId,
                CountryId = input.CountryId,
                ZipCode = input.ZipCode,
                Mobile = input.Mobile,
                Email = input.Email
            };
        }

        private static FormFile File(byte[] content, string name)
        {
            return new FormFile(new MemoryStream(content), 0, content.Length, "logo", name);
        }

        private static string[] Messages(ParishDTO input)
        {
            return [.. new ParishDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage)];
        }

        private static string[] UpdateMessages(ParishUpdateDTO input)
        {
            return [.. new ParishUpdateDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage)];
        }

        [Fact]
        public void Add_ValidForm_IsValid()
        {
            Assert.True(new ParishDTOValidator().Validate(Valid()).IsValid);
        }

        [Fact]
        public void Add_OptionalFieldsEmpty_IsValid()
        {
            var input = Valid();
            input.AddressLine2 = null;
            input.Landline = null;
            input.Website = null;
            input.PastorId = null;

            Assert.True(new ParishDTOValidator().Validate(input).IsValid);
        }

        [Fact]
        public void Add_OptionalFieldsGiven_IsValid()
        {
            var input = Valid();
            input.Landline = "+1 (555) 123-4568";
            input.Website = "https://parish.example.org";
            input.IsMemberRegistrationEnabled = true;
            input.PastorId = 9;
            input.PastorIds = [13, 14];
            input.AssociatePastorIds = [10, 11];
            input.AssistantPastorIds = [12];

            Assert.True(new ParishDTOValidator().Validate(input).IsValid);
        }

        [Fact]
        public void Add_NamesWithPunctuationAndDigits_AreValid()
        {
            var input = Valid();
            input.Name = "St. Mary's Of The Valley 2";
            input.Patron = "O'Connell";
            input.City = "Saint-Louis 2";
            input.AdminFirstName = "Mary-Ann";
            input.AdminLastName = "O'Connell 2nd";

            Assert.True(new ParishDTOValidator().Validate(input).IsValid);
        }

        [Fact]
        public void Add_CountryOtherThanTheUnitedStates_AcceptsAnyZipText()
        {
            var input = Valid();
            input.CountryId = 3;
            input.ZipCode = "AB-1234";

            Assert.True(new ParishDTOValidator().Validate(input).IsValid);
        }

        [Fact]
        public void Add_DatesToday_AreValid()
        {
            var input = Valid();
            input.StartedOn = DateTime.UtcNow.Date;
            input.EstablishedOn = DateTime.UtcNow.Date;

            Assert.True(new ParishDTOValidator().Validate(input).IsValid);
        }

        [Theory]
        [InlineData("Code", "", ParishAcutisMessages.ParishCodeRequired)]
        [InlineData("Name", "", ParishAcutisMessages.ParishNameRequired)]
        [InlineData("Patron", "", ParishAcutisMessages.PatronRequired)]
        [InlineData("AddressLine1", "", ParishAcutisMessages.Address1Required)]
        [InlineData("City", "", ParishAcutisMessages.CityRequired)]
        [InlineData("ZipCode", "", ParishAcutisMessages.ZipRequired)]
        [InlineData("Email", "", ParishAcutisMessages.ParishEmailRequired)]
        [InlineData("Email", "not-an-email", ParishAcutisMessages.ParishEmailInvalid)]
        [InlineData("Mobile", "", ParishAcutisMessages.MobileRequired)]
        [InlineData("Mobile", "12345", ParishAcutisMessages.MobileInvalid)]
        [InlineData("Mobile", "abcdefghijk", ParishAcutisMessages.MobileInvalid)]
        [InlineData("Landline", "12345", ParishAcutisMessages.PhoneInvalid)]
        [InlineData("Landline", "abcdefghijk", ParishAcutisMessages.PhoneInvalid)]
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
            typeof(ParishDTO).GetProperty(property)!.SetValue(input, value);

            Assert.Contains(message, Messages(input));
        }

        [Theory]
        [InlineData("Code", ParishLimits.CodeMaxLength, ParishAcutisMessages.ParishCodeTooLong)]
        [InlineData("Name", ParishLimits.NameMaxLength, ParishAcutisMessages.ParishNameTooLong)]
        [InlineData("Patron", ParishLimits.NameMaxLength, ParishAcutisMessages.PatronTooLong)]
        [InlineData("AddressLine1", ParishLimits.TextMaxLength, ParishAcutisMessages.Address1TooLong)]
        [InlineData("AddressLine2", ParishLimits.TextMaxLength, ParishAcutisMessages.Address2TooLong)]
        [InlineData("City", ParishLimits.CityMaxLength, ParishAcutisMessages.CityTooLong)]
        [InlineData("AdminFirstName", ParishLimits.AdminNameMaxLength, ParishAcutisMessages.FirstNameTooLong)]
        [InlineData("AdminLastName", ParishLimits.AdminNameMaxLength, ParishAcutisMessages.LastNameTooLong)]
        public void Add_TextLongerThanTheColumn_GivesTheTooLongMessage(string property, int max, string message)
        {
            var input = Valid();
            typeof(ParishDTO).GetProperty(property)!.SetValue(input, new string('x', max + 1));

            Assert.Contains(message, Messages(input));
        }

        [Fact]
        public void Add_TextExactlyTheColumnLength_IsValid()
        {
            var input = Valid();
            input.Code = new string('x', ParishLimits.CodeMaxLength);
            input.Name = new string('x', ParishLimits.NameMaxLength);
            input.Patron = new string('x', ParishLimits.NameMaxLength);
            input.City = new string('x', ParishLimits.CityMaxLength);

            Assert.True(new ParishDTOValidator().Validate(input).IsValid);
        }

        [Fact]
        public void Add_LongParishEmail_GivesTheParishTooLongMessage()
        {
            var input = Valid();
            input.Email = new string('a', ParishLimits.TextMaxLength) + "@example.org";

            string[] messages = Messages(input);

            Assert.Contains(ParishAcutisMessages.ParishEmailTooLong, messages);
            Assert.DoesNotContain(ParishAcutisMessages.EmailTooLong, messages);
        }

        [Fact]
        public void Add_LongAdministratorEmail_GivesTheTooLongMessage()
        {
            var input = Valid();
            input.AdminEmail = new string('a', AuthenticationLimits.EmailMaxLength) + "@example.org";

            string[] messages = Messages(input);

            Assert.Contains(ParishAcutisMessages.EmailTooLong, messages);
            Assert.DoesNotContain(ParishAcutisMessages.ParishEmailTooLong, messages);
        }

        [Fact]
        public void Add_StateIdNotPositive_GivesTheStateInvalidMessage()
        {
            var input = Valid();
            input.StateId = 0;

            Assert.Contains(ParishAcutisMessages.StateInvalidValue, Messages(input));
        }

        [Fact]
        public void Add_NoState_IsValidHere_TheProcedureDecidesWhetherTheCountryNeedsOne()
        {
            var input = Valid();
            input.StateId = null;

            Assert.Empty(Messages(input));
        }

        [Fact]
        public void Add_CountryMissing_GivesTheCountryRequiredMessage()
        {
            var input = Valid();
            input.CountryId = 0;

            Assert.Contains(ParishAcutisMessages.CountryRequired, Messages(input));
        }

        [Fact]
        public void Add_DioceseMissing_GivesTheDioceseRequiredMessage()
        {
            var input = Valid();
            input.DioceseId = 0;

            Assert.Contains(ParishAcutisMessages.ParishDioceseRequired, Messages(input));
        }

        [Fact]
        public void Add_DatesMissing_AreAccepted()
        {
            var input = Valid();
            input.StartedOn = null;
            input.EstablishedOn = null;

            Assert.True(new ParishDTOValidator().Validate(input).IsValid);
        }

        [Theory]
        [InlineData(CustomersType.ActiveCustomers)]
        [InlineData(CustomersType.NonCustomers)]
        [InlineData(CustomersType.FormerCustomers)]
        [InlineData(CustomersType.TemporarilyClosed)]
        public void Add_EveryCustomersType_IsAccepted(CustomersType customersType)
        {
            var input = Valid();
            input.CustomersType = customersType;
            input.ParishPriest = "Fr Example";

            Assert.True(new ParishDTOValidator().Validate(input).IsValid);
        }

        [Fact]
        public void Add_UnknownCustomersType_IsRefused()
        {
            var input = Valid();
            input.CustomersType = (CustomersType)9;

            Assert.Contains(ParishAcutisMessages.CustomersTypeInvalid, Messages(input));
        }

        [Fact]
        public void Add_ParishPriestTooLong_IsRefused()
        {
            var input = Valid();
            input.ParishPriest = new string('a', ParishLimits.ParishPriestMaxLength + 1);

            Assert.Contains(ParishAcutisMessages.ParishPriestTooLong, Messages(input));
        }

        [Fact]
        public void Add_DatesInTheFuture_GiveTheFutureMessages()
        {
            var input = Valid();
            input.StartedOn = DateTime.UtcNow.Date.AddDays(3);
            input.EstablishedOn = DateTime.UtcNow.Date.AddDays(3);

            string[] messages = Messages(input);

            Assert.Contains(ParishAcutisMessages.StartDateInFuture, messages);
            Assert.Contains(ParishAcutisMessages.EstablishmentDateInFuture, messages);
        }

        [Fact]
        public void Add_EstablishmentBeforeStart_GivesTheOrderMessage()
        {
            var input = Valid();
            input.StartedOn = new DateTime(2005, 1, 1);
            input.EstablishedOn = new DateTime(2004, 1, 1);

            Assert.Contains(ParishAcutisMessages.EstablishmentDateBeforeStart, Messages(input));
        }

        [Theory]
        [InlineData(null)]
        [InlineData((byte)2)]
        public void Add_GenderMissingOrOutOfRange_GivesTheGenderMessage(byte? gender)
        {
            var input = Valid();
            input.AdminGender = gender;

            Assert.Contains(ParishAcutisMessages.GenderRequired, Messages(input));
        }

        [Fact]
        public void Add_PasswordMissing_GivesTheRequiredMessage()
        {
            var input = Valid();
            input.Password = string.Empty;
            input.ConfirmPassword = string.Empty;

            Assert.Contains(ParishAcutisMessages.PasswordRequired, Messages(input));
        }

        [Theory]
        [InlineData("Ab1!", ParishAcutisMessages.UserPasswordTooShort)]
        [InlineData("alllowercase1!", ParishAcutisMessages.UserPasswordWeak)]
        [InlineData("ALLUPPERCASE1!", ParishAcutisMessages.UserPasswordWeak)]
        [InlineData("NoDigitsHere!!", ParishAcutisMessages.UserPasswordWeak)]
        [InlineData("NoSpecial1234", ParishAcutisMessages.UserPasswordWeak)]
        public void Add_WeakPassword_GivesThePolicyMessage(string password, string message)
        {
            var input = Valid();
            input.Password = password;
            input.ConfirmPassword = password;

            Assert.Contains(message, Messages(input));
        }

        [Fact]
        public void Add_PasswordWithAnySpecialCharacter_IsValid()
        {
            var input = Valid();
            input.Password = "Valid#Pass-word_1.";
            input.ConfirmPassword = "Valid#Pass-word_1.";

            Assert.True(new ParishDTOValidator().Validate(input).IsValid);
        }

        [Fact]
        public void Add_PasswordTooLong_GivesTheTooLongMessage()
        {
            var input = Valid();
            input.Password = "Aa1!" + new string('x', AuthenticationLimits.PasswordMaxLength);
            input.ConfirmPassword = input.Password;

            Assert.Contains(ParishAcutisMessages.PasswordTooLong, Messages(input));
        }

        [Fact]
        public void Add_ConfirmationDiffers_GivesTheMismatchMessage()
        {
            var input = Valid();
            input.ConfirmPassword = "Different1!";

            Assert.Contains(ParishAcutisMessages.UserPasswordsDoNotMatch, Messages(input));
        }

        [Fact]
        public void Add_ConfirmationMissing_GivesTheConfirmationRequiredMessage()
        {
            var input = Valid();
            input.ConfirmPassword = string.Empty;

            Assert.Contains(ParishAcutisMessages.ConfirmPasswordRequired, Messages(input));
        }

        [Fact]
        public void Add_PastorIdNotPositive_GivesTheClergySelectionMessage()
        {
            var input = Valid();
            input.PastorId = 0;

            Assert.Contains(ParishAcutisMessages.ParishPersonInvalidValue, Messages(input));
        }

        [Fact]
        public void Add_ClergyIdNotPositive_GivesTheClergySelectionMessage()
        {
            var input = Valid();
            input.AssociatePastorIds = [10, -1];
            input.AssistantPastorIds = [0];

            Assert.Contains(ParishAcutisMessages.ParishPersonInvalidValue, Messages(input));
        }

        [Fact]
        public void Add_MoreThanTheMostClergy_GivesTheClergySelectionMessage()
        {
            var input = Valid();
            input.AssociatePastorIds = [.. Enumerable.Range(1, ParishLimits.ClergyMaxCount + 1)];

            Assert.Contains(ParishAcutisMessages.ParishPersonInvalidValue, Messages(input));
        }

        [Fact]
        public void Add_ExactlyTheMostClergy_IsValid()
        {
            var input = Valid();
            input.AssociatePastorIds = [.. Enumerable.Range(1, ParishLimits.ClergyMaxCount)];
            input.AssistantPastorIds = [.. Enumerable.Range(1000, ParishLimits.ClergyMaxCount)];

            Assert.True(new ParishDTOValidator().Validate(input).IsValid);
        }

        [Fact]
        public void Add_PersonChosenTwice_GivesTheDuplicateMessage()
        {
            var input = Valid();
            input.PastorId = 9;
            input.AssociatePastorIds = [9];

            Assert.Contains(ParishAcutisMessages.ParishClergyDuplicate, Messages(input));
        }

        [Fact]
        public void Add_PersonInBothClergyLists_GivesTheDuplicateMessage()
        {
            var input = Valid();
            input.AssociatePastorIds = [10, 11];
            input.AssistantPastorIds = [11];

            Assert.Contains(ParishAcutisMessages.ParishClergyDuplicate, Messages(input));
        }

        [Fact]
        public void Add_PastorsWithoutAParishPriest_IsValid()
        {
            var input = Valid();
            input.PastorId = null;
            input.PastorIds = [13, 14, 15];

            Assert.True(new ParishDTOValidator().Validate(input).IsValid);
        }

        [Fact]
        public void Add_PastorIdsNotPositive_GivesTheClergySelectionMessage()
        {
            var input = Valid();
            input.PastorIds = [13, 0];

            Assert.Contains(ParishAcutisMessages.ParishPersonInvalidValue, Messages(input));
        }

        [Fact]
        public void Add_MoreThanTheMostPastors_GivesTheClergySelectionMessage()
        {
            var input = Valid();
            input.PastorIds = [.. Enumerable.Range(1, ParishLimits.ClergyMaxCount + 1)];

            Assert.Contains(ParishAcutisMessages.ParishPersonInvalidValue, Messages(input));
        }

        [Fact]
        public void Add_ParishPriestAlsoOneOfThePastors_GivesOnlyTheParishPriestMessage()
        {
            var input = Valid();
            input.PastorId = 9;
            input.PastorIds = [13, 9];

            string[] messages = Messages(input);

            Assert.Contains(ParishAcutisMessages.ParishPriestAlsoPastor, messages);
            Assert.DoesNotContain(ParishAcutisMessages.ParishClergyDuplicate, messages);
        }

        [Fact]
        public void Add_PastorAlsoAnAssociatePastor_GivesTheDuplicateMessage()
        {
            var input = Valid();
            input.PastorIds = [13];
            input.AssociatePastorIds = [13];

            Assert.Contains(ParishAcutisMessages.ParishClergyDuplicate, Messages(input));
        }

        [Fact]
        public void Add_PastorAlsoAnAssistantPastor_GivesTheDuplicateMessage()
        {
            var input = Valid();
            input.PastorIds = [13];
            input.AssistantPastorIds = [13];

            Assert.Contains(ParishAcutisMessages.ParishClergyDuplicate, Messages(input));
        }

        [Fact]
        public void Add_PastorChosenTwiceInPastors_GivesTheDuplicateMessage()
        {
            var input = Valid();
            input.PastorIds = [13, 13];

            Assert.Contains(ParishAcutisMessages.ParishClergyDuplicate, Messages(input));
        }

        [Fact]
        public void Add_LogoPng_IsValid()
        {
            var input = Valid();
            input.Logo = File(_png, "crest.png");

            Assert.True(new ParishDTOValidator().Validate(input).IsValid);
        }

        [Theory]
        [InlineData("crest.jpg")]
        [InlineData("crest.jpeg")]
        [InlineData("CREST.JPG")]
        public void Add_LogoJpeg_IsValid(string name)
        {
            var input = Valid();
            input.Logo = File(_jpeg, name);

            Assert.True(new ParishDTOValidator().Validate(input).IsValid);
        }

        [Fact]
        public void Add_LogoLargerThanOneMegabyte_GivesTheTooLargeMessage()
        {
            var input = Valid();
            byte[] big = new byte[ParishLimits.LogoMaxBytes + 1];
            Array.Copy(_png, big, _png.Length);
            input.Logo = File(big, "crest.png");

            Assert.Contains(ParishAcutisMessages.LogoTooLarge, Messages(input));
        }

        [Fact]
        public void Add_LogoExactlyOneMegabyte_IsValid()
        {
            var input = Valid();
            byte[] exact = new byte[ParishLimits.LogoMaxBytes];
            Array.Copy(_png, exact, _png.Length);
            input.Logo = File(exact, "crest.png");

            Assert.True(new ParishDTOValidator().Validate(input).IsValid);
        }

        [Theory]
        [InlineData("page.html")]
        [InlineData("image.svg")]
        [InlineData("run.exe")]
        public void Add_LogoWithAnotherExtension_GivesTheTypeMessage(string name)
        {
            var input = Valid();
            input.Logo = File(_png, name);

            Assert.Contains(ParishAcutisMessages.LogoInvalidType, Messages(input));
        }

        [Fact]
        public void Add_LogoNamedPngButNotAnImage_GivesTheTypeMessage()
        {
            var input = Valid();
            input.Logo = File([0x3C, 0x68, 0x74, 0x6D, 0x6C, 0x3E, 1, 2, 3], "crest.png");

            Assert.Contains(ParishAcutisMessages.LogoInvalidType, Messages(input));
        }

        [Fact]
        public void Add_JpegContentWithAPngName_GivesTheTypeMessage()
        {
            var input = Valid();
            input.Logo = File(_jpeg, "crest.png");

            Assert.Contains(ParishAcutisMessages.LogoInvalidType, Messages(input));
        }

        [Fact]
        public void Update_ValidFormWithoutAdministratorAccount_IsValid()
        {
            Assert.True(new ParishUpdateDTOValidator().Validate(ValidUpdate()).IsValid);
        }

        [Fact]
        public void Update_HasNoRuleForTheAdministratorAccount()
        {
            string[] members = [.. new ParishUpdateDTOValidator().CreateDescriptor().GetMembersWithValidators().Select(group => group.Key ?? string.Empty)];

            Assert.DoesNotContain(members, member => member.StartsWith("Admin", StringComparison.Ordinal) || member.Contains("Password", StringComparison.Ordinal));
            Assert.Contains(nameof(ParishDTO.AdminEmail), new ParishDTOValidator().CreateDescriptor().GetMembersWithValidators().Select(group => group.Key));
        }

        [Fact]
        public void Update_IdMissing_GivesTheIdMessage()
        {
            var input = ValidUpdate();
            input.Id = 0;

            Assert.Contains(ParishAcutisMessages.ParishIdRequired, UpdateMessages(input));
        }

        [Fact]
        public void Update_StateIdNotPositive_GivesTheStateInvalidMessage()
        {
            var input = ValidUpdate();
            input.StateId = 0;

            Assert.Contains(ParishAcutisMessages.StateInvalidValue, UpdateMessages(input));
        }

        [Fact]
        public void Update_NoState_IsValidHere_TheProcedureDecidesWhetherTheCountryNeedsOne()
        {
            var input = ValidUpdate();
            input.StateId = null;

            Assert.Empty(UpdateMessages(input));
        }

        [Fact]
        public void Update_SharedRulesApply_EmptyParishEmailIsRefused()
        {
            var input = ValidUpdate();
            input.Email = string.Empty;

            Assert.Contains(ParishAcutisMessages.ParishEmailRequired, UpdateMessages(input));
        }

        [Fact]
        public void Update_LogoWithAnotherExtension_GivesTheTypeMessage()
        {
            var input = ValidUpdate();
            input.Logo = File(_png, "page.html");

            Assert.Contains(ParishAcutisMessages.LogoInvalidType, UpdateMessages(input));
        }

        [Fact]
        public void Base_Validator_AcceptsAValidForm()
        {
            Assert.True(new ParishBaseDTOValidator().Validate(ValidUpdate()).IsValid);
        }

        [Fact]
        public void Query_Defaults_AreValid()
        {
            Assert.True(new ParishQueryDTOValidator().Validate(new ParishQueryDTO()).IsValid);
        }

        [Fact]
        public void Query_DioceseFilterNotPositive_GivesTheDioceseMessage()
        {
            var result = new ParishQueryDTOValidator().Validate(new ParishQueryDTO { DioceseId = 0 });

            Assert.Contains(ParishAcutisMessages.ParishDioceseRequired, result.Errors.Select(error => error.ErrorMessage));
        }

        [Fact]
        public void Query_UnknownCustomersType_IsRefused()
        {
            var errors = new ParishQueryDTOValidator().Validate(new ParishQueryDTO { CustomersType = (CustomersType)9 }).Errors.Select(error => error.ErrorMessage);
            Assert.Contains(ParishAcutisMessages.CustomersTypeInvalid, errors);
        }

        [Fact]
        public void Query_DioceseFilterGiven_IsValid()
        {
            Assert.True(new ParishQueryDTOValidator().Validate(new ParishQueryDTO { DioceseId = 4, Search = "ab", SortBy = "dioceseName" }).IsValid);
        }

        [Fact]
        public void Query_PageSizeOverTheMaximum_IsRefusedByThePagingRules()
        {
            Assert.False(new ParishQueryDTOValidator().Validate(new ParishQueryDTO { PageSize = Constant.Paging.MaxPageSize + 1 }).IsValid);
        }

        [Fact]
        public void UserQuery_ParishGiven_IsValid()
        {
            Assert.True(new ParishUserQueryDTOValidator().Validate(new ParishUserQueryDTO { Id = 3 }).IsValid);
        }

        [Fact]
        public void UserQuery_ParishMissing_GivesTheParishMessage()
        {
            var result = new ParishUserQueryDTOValidator().Validate(new ParishUserQueryDTO { Id = 0 });

            Assert.Contains(ParishAcutisMessages.ParishIdRequired, result.Errors.Select(error => error.ErrorMessage));
        }

        [Fact]
        public void UserQuery_PageNumberZero_IsRefusedByThePagingRules()
        {
            Assert.False(new ParishUserQueryDTOValidator().Validate(new ParishUserQueryDTO { Id = 3, PageNumber = 0 }).IsValid);
        }
    }
}
