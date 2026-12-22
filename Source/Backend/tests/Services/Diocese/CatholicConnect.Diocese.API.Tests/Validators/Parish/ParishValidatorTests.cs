namespace CatholicConnect.Diocese.API.Tests.Validators.Parish
{
    /// <summary>
    /// Tests for <see cref="ParishDTOValidator"/>, <see cref="ParishUpdateDTOValidator"/> and <see cref="ParishQueryDTOValidator"/>: the rules
    /// of the legacy parish form and its administrator account, each with its catalog message.
    /// </summary>
    public class ParishValidatorTests
    {
        private static ParishDTO Valid()
        {
            return new ParishDTO
            {
                Name = "St. Mary",
                Patron = "Our Lady",
                StartedOn = new DateTime(1990, 1, 1),
                EstablishedOn = new DateTime(1990, 6, 1),
                AddressLine1 = "1 Church Road",
                City = "Springfield",
                StateId = 3,
                CountryId = 1,
                ZipCode = "12345",
                Mobile = "(555) 555-0102",
                Email = "stmary@example.org",
                AdminFirstName = "Anne",
                AdminLastName = "O'Neil",
                AdminGender = Gender.Female,
                AdminEmail = "admin.stmary@example.org",
                AdminPassword = "Adm1n!Password",
                AdminConfirmPassword = "Adm1n!Password",
                PastorId = 10,
                AssociatePastorIds = [11],
                AssistantPastorIds = [12]
            };
        }

        private static ParishUpdateDTO ValidUpdate()
        {
            var valid = Valid();
            return new ParishUpdateDTO
            {
                Id = 4,
                Name = valid.Name,
                Patron = valid.Patron,
                StartedOn = valid.StartedOn,
                EstablishedOn = valid.EstablishedOn,
                AddressLine1 = valid.AddressLine1,
                City = valid.City,
                StateId = valid.StateId,
                CountryId = valid.CountryId,
                ZipCode = valid.ZipCode,
                Mobile = valid.Mobile,
                Email = valid.Email
            };
        }

        private static List<string> Messages(ParishDTO input)
        {
            return [.. new ParishDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage)];
        }

        [Fact]
        public void Add_CompleteForm_IsValid()
        {
            Assert.True(new ParishDTOValidator().Validate(Valid()).IsValid);
        }

        [Fact]
        public void Add_EmptyForm_ListsEveryRequiredField()
        {
            var messages = Messages(new ParishDTO());

            Assert.Contains(DioceseMessages.NameRequired, messages);
            Assert.Contains(DioceseMessages.PatronRequired, messages);
            Assert.Contains(DioceseMessages.StartDateRequired, messages);
            Assert.Contains(DioceseMessages.EstablishmentDateRequired, messages);
            Assert.Contains(DioceseMessages.AddressLine1Required, messages);
            Assert.Contains(DioceseMessages.CityRequired, messages);
            Assert.Contains(DioceseMessages.StateRequired, messages);
            Assert.Contains(DioceseMessages.CountryRequired, messages);
            Assert.Contains(DioceseMessages.ZipCodeRequired, messages);
            Assert.Contains(DioceseMessages.MobileRequired, messages);
            Assert.Contains(DioceseMessages.EmailRequired, messages);
            Assert.Contains(DioceseMessages.FirstNameRequired, messages);
            Assert.Contains(DioceseMessages.LastNameRequired, messages);
            Assert.Contains(DioceseMessages.GenderRequired, messages);
            Assert.Contains(DioceseMessages.PasswordRequired, messages);
        }

        [Fact]
        public void Add_EstablishedBeforeStart_Fails()
        {
            var input = Valid();
            input.EstablishedOn = new DateTime(1989, 1, 1);

            Assert.Contains(DioceseMessages.EstablishmentDateBeforeStart, Messages(input));
        }

        [Fact]
        public void Add_StartNextWeek_Fails()
        {
            var input = Valid();
            input.StartedOn = DateTime.UtcNow.Date.AddDays(7);

            Assert.Contains(DioceseMessages.StartDateInFuture, Messages(input));
        }

        [Theory]
        [InlineData("1234")]
        [InlineData("ABCDE")]
        public void Add_ZipCodeOutsideTheLegacyFormat_Fails(string zipCode)
        {
            var input = Valid();
            input.ZipCode = zipCode;

            Assert.Contains(DioceseMessages.ZipCodeInvalid, Messages(input));
        }

        [Fact]
        public void Add_MobileWithFewerThanTenDigits_Fails()
        {
            var input = Valid();
            input.Mobile = "555-0102";

            Assert.Contains(DioceseMessages.PhoneNumberImpossible.Replace("{PropertyName}", "Mobile"), Messages(input));
        }

        [Fact]
        public void Add_WebsiteWithoutHttp_Fails()
        {
            var input = Valid();
            input.Website = "ftp://example.org";

            Assert.Contains(DioceseMessages.WebsiteAddressInvalid.Replace("{PropertyName}", "Website"), Messages(input));
        }

        /// <summary>The mobile and the landline refuse an impossible number and accept a real one.</summary>
        /// <param name="number">The typed number.</param>
        /// <param name="valid">Whether it is accepted.</param>
        [Theory]
        [InlineData("(000) 000-0000", false)]
        [InlineData("(123) 456-7890", false)]
        [InlineData("(415) 555-2671", true)]
        public void Add_MobileAndLandline_FollowTheUsNumberRule(string number, bool valid)
        {
            var input = Valid();
            input.Mobile = number;
            input.Landline = number;

            var messages = Messages(input);

            Assert.Equal(valid, !messages.Contains(DioceseMessages.PhoneNumberImpossible.Replace("{PropertyName}", "Mobile")));
            Assert.Equal(valid, !messages.Contains(DioceseMessages.PhoneNumberImpossible.Replace("{PropertyName}", "Landline")));
        }

        /// <summary>The city refuses digits and symbols; the website needs a full address.</summary>
        [Fact]
        public void Add_CityAndWebsite_FollowTheirRules()
        {
            var input = Valid();
            input.City = "12345 @#$";
            input.Website = "http://x";

            var messages = Messages(input);
            Assert.Contains(DioceseMessages.CityNameInvalid.Replace("{PropertyName}", "City"), messages);
            Assert.Contains(DioceseMessages.WebsiteAddressInvalid.Replace("{PropertyName}", "Website"), messages);

            input.City = "St. Louis";
            input.Website = "https://www.example.org";
            Assert.True(new ParishDTOValidator().Validate(input).IsValid);
        }

        /// <summary>The plain-text fields refuse an HTML tag.</summary>
        [Fact]
        public void Add_PlainTextWithHtml_Fails()
        {
            var input = Valid();
            input.Name = "<b>St. Mary</b>";
            input.Patron = "<i>Our Lady</i>";
            input.AddressLine1 = "<u>1 Main</u>";
            input.AddressLine2 = "<u>Suite</u>";
            input.Landmark = "<script>x</script>";

            var messages = Messages(input);

            Assert.Contains(DioceseMessages.HtmlTagNotAllowed.Replace("{PropertyName}", "Name"), messages);
            Assert.Contains(DioceseMessages.HtmlTagNotAllowed.Replace("{PropertyName}", "Patron"), messages);
            Assert.Contains(DioceseMessages.HtmlTagNotAllowed.Replace("{PropertyName}", "Address Line1"), messages);
            Assert.Contains(DioceseMessages.HtmlTagNotAllowed.Replace("{PropertyName}", "Address Line2"), messages);
            Assert.Contains(DioceseMessages.HtmlTagNotAllowed.Replace("{PropertyName}", "Landmark"), messages);
        }

        [Fact]
        public void Add_AdminNameWithDigits_Fails()
        {
            var input = Valid();
            input.AdminFirstName = "Anne2";

            Assert.Contains(DioceseMessages.PersonNameInvalid, Messages(input));
        }

        [Fact]
        public void Add_WeakPassword_Fails()
        {
            var input = Valid();
            input.AdminPassword = "alllowercase1";
            input.AdminConfirmPassword = input.AdminPassword;

            Assert.Contains(DioceseMessages.NewPasswordWeak, Messages(input));
        }

        [Fact]
        public void Add_PasswordsDiffer_Fails()
        {
            var input = Valid();
            input.AdminConfirmPassword = "Other!Pass1";

            Assert.Contains(DioceseMessages.PasswordsDoNotMatch, Messages(input));
        }

        [Fact]
        public void Add_PriestChosenTwice_Fails()
        {
            var input = Valid();
            input.AssistantPastorIds = [10];

            Assert.Contains(DioceseMessages.ClergyDuplicate, Messages(input));
        }

        [Fact]
        public void Add_WithPastors_IsValid()
        {
            var input = Valid();
            input.PastorIds = [13, 14];

            Assert.True(new ParishDTOValidator().Validate(input).IsValid);
        }

        [Fact]
        public void Add_ParishPriestAlsoInThePastors_Fails()
        {
            var input = Valid();
            input.PastorIds = [10, 13];

            var messages = Messages(input);

            Assert.Contains(DioceseMessages.ParishPriestInPastors, messages);
            Assert.Contains(DioceseMessages.ClergyDuplicate, messages);
        }

        [Fact]
        public void Add_APastorAlsoAnAssociatePastor_Fails()
        {
            var input = Valid();
            input.PastorIds = [11];

            Assert.Contains(DioceseMessages.ClergyDuplicate, Messages(input));
        }

        [Fact]
        public void Add_APastorTwice_Fails()
        {
            var input = Valid();
            input.PastorIds = [13, 13];

            Assert.Contains(DioceseMessages.ClergyDuplicate, Messages(input));
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-3)]
        public void Add_APastorIdNotPositive_Fails(int pastorId)
        {
            var input = Valid();
            input.PastorIds = [pastorId];

            Assert.Contains(DioceseMessages.PastorsInvalid, Messages(input));
        }

        [Fact]
        public void Add_CodeLongerThanTheColumn_Fails()
        {
            var input = Valid();
            input.Code = new string('P', ParishLimits.CodeMaxLength + 1);

            Assert.Contains(DioceseMessages.CodeTooLong, Messages(input));
        }

        [Fact]
        public void Update_WithoutAdministratorAccount_IsValid()
        {
            Assert.True(new ParishUpdateDTOValidator().Validate(ValidUpdate()).IsValid);
        }

        [Fact]
        public void Update_WithoutId_Fails()
        {
            var input = ValidUpdate();
            input.Id = 0;

            Assert.Equal(DioceseMessages.ParishIdRequired, Assert.Single(new ParishUpdateDTOValidator().Validate(input).Errors).ErrorMessage);
        }

        [Fact]
        public void Update_HasNoRuleForTheAdministratorAccount()
        {
            string[] members = [.. new ParishUpdateDTOValidator().CreateDescriptor().GetMembersWithValidators().Select(group => group.Key ?? string.Empty)];

            Assert.DoesNotContain(members, member => member.StartsWith("Admin", StringComparison.Ordinal));
            Assert.Contains(nameof(ParishDTO.AdminEmail), new ParishDTOValidator().CreateDescriptor().GetMembersWithValidators().Select(group => group.Key));
        }

        [Fact]
        public void Query_NegativeVicariate_Fails()
        {
            Assert.Contains(new ParishQueryDTOValidator().Validate(new ParishQueryDTO { VicariateId = -1 }).Errors, error => error.ErrorMessage == DioceseMessages.ParishVicariateInvalid);
        }

        [Fact]
        public void Query_Default_IsValid()
        {
            Assert.True(new ParishQueryDTOValidator().Validate(new ParishQueryDTO()).IsValid);
        }

        [Theory]
        [InlineData("Text <b>bold</b>")]
        [InlineData("Text<img src=x onerror=alert(1)>")]
        public void Name_WithMarkup_FailsWithTheHtmlMessage(string value)
        {
            var input = Valid();
            input.Name = value;

            string[] messages = [.. new ParishDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage)];

            Assert.Contains(messages, message => message.EndsWith(" Must Not Contain HTML Tags.", StringComparison.Ordinal));
        }
    }
}
