namespace CatholicConnect.Diocese.API.Tests.Validators.Staff
{
    /// <summary>
    /// Tests for the staff validators (<see cref="StaffDTOValidator"/>, <see cref="StaffUpdateDTOValidator"/>, <see cref="StaffQueryDTOValidator"/>, <see cref="StaffPhotoDTOValidator"/>): the rules of
    /// the legacy Add Staff form, each with its catalog message.
    /// </summary>
    public class StaffValidatorTests
    {
        private static readonly byte[] _png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0x00];

        private static StaffDTO Valid()
        {
            return new StaffDTO
            {
                FirstName = "Ann",
                LastName = "Alpha",
                Gender = Gender.Female,
                BloodGroupId = 1,
                Mobile = "(555) 234-4567",
                AddressLine1 = "1 Church Street",
                City = "Springfield",
                StateId = 5,
                ZipCode = "12345",
                CountryId = 1,
                LoginEmail = "ann@example.org",
                Password = "Passw0rd!x",
                ConfirmPassword = "Passw0rd!x",
                PrimaryRoleId = 7,
                RoleIds = [7]
            };
        }

        private static StaffUpdateDTO ValidUpdate()
        {
            return new StaffUpdateDTO
            {
                Id = 4,
                FirstName = "Ann",
                LastName = "Alpha",
                Gender = Gender.Female,
                BloodGroupId = 1,
                Mobile = "(555) 234-4567",
                AddressLine1 = "1 Church Street",
                City = "Springfield",
                StateId = 5,
                ZipCode = "12345",
                CountryId = 1,
                LoginEmail = "ann@example.org",
                PrimaryRoleId = 7,
                RoleIds = [7]
            };
        }

        private static string[] Messages(StaffDTO input)
        {
            return [.. new StaffDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage)];
        }

        private static FormFile File(byte[] content, string name)
        {
            return new FormFile(new MemoryStream(content), 0, content.Length, "image", name);
        }

        [Fact]
        public void Add_CompleteForm_IsValid()
        {
            Assert.True(new StaffDTOValidator().Validate(Valid()).IsValid);
        }

        [Fact]
        public void Add_EmptyForm_ListsTheFirstFailingRuleOfEveryField()
        {
            var errors = new StaffDTOValidator().Validate(new StaffDTO()).Errors;

            Assert.Contains(errors, error => error.PropertyName == nameof(StaffDTO.FirstName) && error.ErrorMessage == DioceseMessages.StaffFirstNameRequired);
            Assert.Contains(errors, error => error.PropertyName == nameof(StaffDTO.LastName) && error.ErrorMessage == DioceseMessages.StaffLastNameRequired);
            Assert.Contains(errors, error => error.PropertyName == nameof(StaffDTO.Gender) && error.ErrorMessage == DioceseMessages.StaffGenderRequired);
            Assert.Contains(errors, error => error.PropertyName == nameof(StaffDTO.BloodGroupId) && error.ErrorMessage == DioceseMessages.StaffBloodGroupRequired);
            Assert.Contains(errors, error => error.PropertyName == nameof(StaffDTO.Mobile) && error.ErrorMessage == DioceseMessages.MobileRequired);
            Assert.Contains(errors, error => error.PropertyName == nameof(StaffDTO.AddressLine1) && error.ErrorMessage == DioceseMessages.AddressLine1Required);
            Assert.Contains(errors, error => error.PropertyName == nameof(StaffDTO.City) && error.ErrorMessage == DioceseMessages.CityRequired);
            Assert.Contains(errors, error => error.PropertyName == nameof(StaffDTO.StateId) && error.ErrorMessage == DioceseMessages.StateRequired);
            Assert.Contains(errors, error => error.PropertyName == nameof(StaffDTO.CountryId) && error.ErrorMessage == DioceseMessages.CountryRequired);
            Assert.Contains(errors, error => error.PropertyName == nameof(StaffDTO.ZipCode) && error.ErrorMessage == DioceseMessages.ZipCodeRequired);
            Assert.Contains(errors, error => error.PropertyName == nameof(StaffDTO.LoginEmail) && error.ErrorMessage == DioceseMessages.StaffLoginEmailRequired);
            Assert.Contains(errors, error => error.PropertyName == nameof(StaffDTO.RoleIds) && error.ErrorMessage == DioceseMessages.StaffRolesRequired);
            Assert.Contains(errors, error => error.PropertyName == nameof(StaffDTO.PrimaryRoleId) && error.ErrorMessage == DioceseMessages.StaffPrimaryRoleRequired);
            Assert.Contains(errors, error => error.PropertyName == nameof(StaffDTO.Password) && error.ErrorMessage == DioceseMessages.PasswordRequired);
        }

        [Fact]
        public void Add_NamesLongerThanTheColumn_Fail()
        {
            var input = Valid();
            input.FirstName = new string('a', StaffLimits.NameMaxLength + 1);
            input.LastName = new string('b', StaffLimits.NameMaxLength + 1);
            input.MiddleName = new string('c', StaffLimits.MiddleNameMaxLength + 1);

            string[] messages = Messages(input);

            Assert.Contains(DioceseMessages.StaffFirstNameTooLong, messages);
            Assert.Contains(DioceseMessages.StaffLastNameTooLong, messages);
            Assert.Contains(DioceseMessages.StaffMiddleNameTooLong, messages);
        }

        [Fact]
        public void Add_BirthDateInTheFuture_Fails()
        {
            var input = Valid();
            input.BirthDate = DateTime.UtcNow.AddDays(3);

            Assert.Contains(DioceseMessages.StaffBirthDateInFuture, Messages(input));
        }

        [Fact]
        public void Add_NoBirthDate_IsValid()
        {
            var input = Valid();
            input.BirthDate = null;

            Assert.True(new StaffDTOValidator().Validate(input).IsValid);
        }

        [Theory]
        [InlineData("5551234567")]
        [InlineData("(555)123-4567")]
        [InlineData("abc")]
        public void Add_MobileOutsideTheFormat_Fails(string mobile)
        {
            var input = Valid();
            input.Mobile = mobile;

            Assert.Contains(DioceseMessages.MobileInvalid, Messages(input));
        }

        [Fact]
        public void Add_ContactEmailIsOptionalButMustBeAnAddressWhenGiven()
        {
            var input = Valid();
            input.ContactEmail = null;
            Assert.True(new StaffDTOValidator().Validate(input).IsValid);

            input.ContactEmail = "not-an-email";
            Assert.Contains(DioceseMessages.EmailInvalid, Messages(input));

            input.ContactEmail = new string('a', StaffLimits.EmailMaxLength) + "@example.org";
            Assert.Contains(DioceseMessages.EmailTooLong, Messages(input));
        }

        [Fact]
        public void Add_LoginEmailNotAnAddress_Fails()
        {
            var input = Valid();
            input.LoginEmail = "ann";

            Assert.Contains(DioceseMessages.EmailInvalid, Messages(input));
        }

        [Theory]
        [InlineData("1234")]
        [InlineData("abcde")]
        [InlineData("12345-12")]
        public void Add_ZipCodeOutsideTheFormat_Fails(string zip)
        {
            var input = Valid();
            input.ZipCode = zip;

            Assert.Contains(DioceseMessages.ZipCodeInvalid, Messages(input));
        }

        /// <summary>The mobile refuses a number that fits the mask but cannot exist, and accepts a real one.</summary>
        /// <param name="mobile">The typed number.</param>
        /// <param name="valid">Whether it is accepted.</param>
        [Theory]
        [InlineData("(000) 000-0000", false)]
        [InlineData("(123) 456-7890", false)]
        [InlineData("(415) 555-2671", true)]
        public void Add_Mobile_FollowsTheUsNumberRule(string mobile, bool valid)
        {
            var input = Valid();
            input.Mobile = mobile;

            Assert.Equal(valid, !Messages(input).Contains(DioceseMessages.PhoneNumberImpossible.Replace("{PropertyName}", "Mobile")));
        }

        /// <summary>The city and the mailing city refuse digits and symbols and accept a real name.</summary>
        [Fact]
        public void Add_CityAndMailingCity_FollowTheCityRule()
        {
            var input = Valid();
            input.MailingSameAsAddress = false;
            input.MailingCity = "12345 @#$";
            input.City = "St. Louis";

            string[] messages = Messages(input);
            Assert.Contains(DioceseMessages.CityNameInvalid.Replace("{PropertyName}", "Mailing City"), messages);
            Assert.DoesNotContain(DioceseMessages.CityNameInvalid.Replace("{PropertyName}", "City"), messages);

            input.City = "Spring1field";
            Assert.Contains(DioceseMessages.CityNameInvalid.Replace("{PropertyName}", "City"), Messages(input));
        }

        /// <summary>The plain-text fields of the staff member refuse an HTML tag.</summary>
        [Fact]
        public void Add_PlainTextWithHtml_Fails()
        {
            var input = Valid();
            input.MailingSameAsAddress = false;
            input.FirstName = "<b>Mary</b>";
            input.LastName = "<i>Smith</i>";
            input.MiddleName = "<u>Ann</u>";
            input.AddressLine1 = "<b>1 Church</b>";
            input.AddressLine2 = "<b>Suite</b>";
            input.MailingAddressLine1 = "<b>PO Box</b>";
            input.MailingAddressLine2 = "<b>Box</b>";

            string[] messages = Messages(input);

            Assert.Contains(DioceseMessages.NameTextInvalid.Replace("{PropertyName}", "First Name"), messages);
            Assert.Contains(DioceseMessages.NameTextInvalid.Replace("{PropertyName}", "Last Name"), messages);
            Assert.Contains(DioceseMessages.NameTextInvalid.Replace("{PropertyName}", "Middle Name"), messages);
            Assert.Contains(DioceseMessages.HtmlTagNotAllowed.Replace("{PropertyName}", "Address Line1"), messages);
            Assert.Contains(DioceseMessages.HtmlTagNotAllowed.Replace("{PropertyName}", "Address Line2"), messages);
            Assert.Contains(DioceseMessages.HtmlTagNotAllowed.Replace("{PropertyName}", "Mailing Address Line1"), messages);
            Assert.Contains(DioceseMessages.HtmlTagNotAllowed.Replace("{PropertyName}", "Mailing Address Line2"), messages);
            Assert.DoesNotContain(DioceseMessages.NameTextInvalid.Replace("{PropertyName}", "First Name"), Messages(Valid()));
        }

        [Fact]
        public void Add_MailingNotTheSame_RequiresTheMailingAddress()
        {
            var input = Valid();
            input.MailingSameAsAddress = false;

            string[] messages = Messages(input);

            Assert.Contains(DioceseMessages.StaffMailingAddressLine1Required, messages);
            Assert.Contains(DioceseMessages.StaffMailingCityRequired, messages);
            Assert.Contains(DioceseMessages.StaffMailingStateRequired, messages);
            Assert.Contains(DioceseMessages.StaffMailingCountryRequired, messages);
            Assert.Contains(DioceseMessages.StaffMailingZipCodeRequired, messages);
        }

        [Fact]
        public void Add_MailingSame_IgnoresTheMailingFields()
        {
            var input = Valid();
            input.MailingSameAsAddress = true;
            input.MailingAddressLine1 = new string('x', 999);

            Assert.True(new StaffDTOValidator().Validate(input).IsValid);
        }

        [Fact]
        public void Add_RoleListRules_AreEnforced()
        {
            var admin = Valid();
            admin.PrimaryRoleId = StaffLimits.AdminRoleId;
            admin.RoleIds = [StaffLimits.AdminRoleId];
            Assert.Contains(DioceseMessages.StaffRoleIdInvalid, Messages(admin));

            var twice = Valid();
            twice.RoleIds = [7, 7];
            Assert.Contains(DioceseMessages.StaffRoleDuplicate, Messages(twice));

            var many = Valid();
            many.RoleIds = [.. Enumerable.Range(7, StaffLimits.MaxRoles + 1)];
            Assert.Contains(DioceseMessages.StaffTooManyRoles, Messages(many));

            var negative = Valid();
            negative.RoleIds = [7, -3];
            Assert.Contains(DioceseMessages.StaffRoleIdInvalid, Messages(negative));
        }

        [Fact]
        public void Add_PrimaryRoleNotAmongTheRoles_Fails()
        {
            var input = Valid();
            input.PrimaryRoleId = 99;
            input.RoleIds = [7, 40];

            Assert.Contains(DioceseMessages.StaffPrimaryRoleNotSelected, Messages(input));
        }

        [Fact]
        public void Add_CodeLongerThanTheColumn_Fails()
        {
            var input = Valid();
            input.Code = new string('9', StaffLimits.CodeMaxLength + 1);

            Assert.Contains(DioceseMessages.StaffCodeTooLong, Messages(input));
        }

        [Fact]
        public void Add_NoCode_IsValid()
        {
            var input = Valid();
            input.Code = null;

            Assert.True(new StaffDTOValidator().Validate(input).IsValid);
        }

        [Fact]
        public void Add_PasswordRules_AreEnforced()
        {
            var weak = Valid();
            weak.Password = "password";
            weak.ConfirmPassword = "password";
            Assert.Contains(DioceseMessages.NewPasswordWeak, Messages(weak));

            var shortOne = Valid();
            shortOne.Password = "Aa1!";
            shortOne.ConfirmPassword = "Aa1!";
            Assert.Contains(DioceseMessages.NewPasswordTooShort, Messages(shortOne));

            var mismatch = Valid();
            mismatch.ConfirmPassword = "Different1!x";
            Assert.Contains(DioceseMessages.PasswordsDoNotMatch, Messages(mismatch));
        }

        [Fact]
        public void Update_CompleteFormWithoutPassword_IsValid()
        {
            Assert.True(new StaffUpdateDTOValidator().Validate(ValidUpdate()).IsValid);
        }

        [Fact]
        public void Update_WithoutTheIdentifier_FailsWithStaffIdRequired()
        {
            var input = ValidUpdate();
            input.Id = 0;

            Assert.Contains(new StaffUpdateDTOValidator().Validate(input).Errors, error => error.ErrorMessage == DioceseMessages.StaffIdRequired);
        }

        [Fact]
        public void Update_NewPasswordTyped_IsCheckedAndConfirmed()
        {
            var input = ValidUpdate();
            input.Password = "weak";
            input.ConfirmPassword = "weak";
            Assert.Contains(new StaffUpdateDTOValidator().Validate(input).Errors, error => error.ErrorMessage == DioceseMessages.NewPasswordTooShort);

            input.Password = "NewPassw0rd!x";
            input.ConfirmPassword = "Other";
            Assert.Contains(new StaffUpdateDTOValidator().Validate(input).Errors, error => error.ErrorMessage == DioceseMessages.PasswordsDoNotMatch);

            input.ConfirmPassword = "NewPassw0rd!x";
            Assert.True(new StaffUpdateDTOValidator().Validate(input).IsValid);
        }

        [Fact]
        public void Query_DefaultPaging_IsValid()
        {
            Assert.True(new StaffQueryDTOValidator().Validate(new StaffQueryDTO()).IsValid);
        }

        [Fact]
        public void Query_PageNumberBelowOne_Fails()
        {
            Assert.False(new StaffQueryDTOValidator().Validate(new StaffQueryDTO { PageNumber = 0 }).IsValid);
        }

        [Fact]
        public void Photo_PngOfTheAllowedSize_IsValid()
        {
            var input = new StaffPhotoDTO { Id = 3, Image = File(_png, "photo.png") };

            Assert.True(new StaffPhotoDTOValidator().Validate(input).IsValid);
        }

        [Fact]
        public void Photo_WithoutAnImage_FailsWithImageRequired()
        {
            var errors = new StaffPhotoDTOValidator().Validate(new StaffPhotoDTO { Id = 3 }).Errors;

            Assert.Contains(errors, error => error.ErrorMessage == DioceseMessages.ImageRequired);
        }

        [Fact]
        public void Photo_TextWithAPngExtension_FailsWithImageInvalidType()
        {
            var input = new StaffPhotoDTO { Id = 3, Image = File("<script>alert(1)</script>"u8.ToArray(), "photo.png") };

            Assert.Contains(new StaffPhotoDTOValidator().Validate(input).Errors, error => error.ErrorMessage == DioceseMessages.ImageInvalidType);
        }

        [Fact]
        public void Photo_LargerThanOneMegabyte_FailsWithStaffImageTooLarge()
        {
            byte[] big = new byte[StaffLimits.ImageMaxBytes + 1];
            _png.CopyTo(big, 0);

            var errors = new StaffPhotoDTOValidator().Validate(new StaffPhotoDTO { Id = 3, Image = File(big, "photo.png") }).Errors;

            Assert.Contains(errors, error => error.ErrorMessage == DioceseMessages.StaffImageTooLarge);
        }

        [Fact]
        public void Photo_WithoutTheStaffMember_FailsWithStaffIdRequired()
        {
            var errors = new StaffPhotoDTOValidator().Validate(new StaffPhotoDTO { Image = File(_png, "photo.png") }).Errors;

            Assert.Contains(errors, error => error.ErrorMessage == DioceseMessages.StaffIdRequired);
        }

        [Theory]
        [InlineData("Text <b>bold</b>")]
        [InlineData("Text<img src=x onerror=alert(1)>")]
        public void FirstName_WithMarkup_FailsWithTheNameTextMessage(string value)
        {
            var input = Valid();
            input.FirstName = value;

            string[] messages = [.. new StaffDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage)];

            Assert.Contains(messages, message => message.EndsWith(" Must Start With A Letter And Contain Only Letters, Spaces, Periods, Apostrophes And Hyphens.", StringComparison.Ordinal));
        }

        [Theory]
        [InlineData("Text <b>bold</b>")]
        [InlineData("Text<img src=x onerror=alert(1)>")]
        public void MiddleName_WithMarkup_FailsWithTheNameTextMessage(string value)
        {
            var input = Valid();
            input.MiddleName = value;

            string[] messages = [.. new StaffDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage)];

            Assert.Contains(messages, message => message.EndsWith(" Must Start With A Letter And Contain Only Letters, Spaces, Periods, Apostrophes And Hyphens.", StringComparison.Ordinal));
        }

        [Theory]
        [InlineData("Text <b>bold</b>")]
        [InlineData("Text<img src=x onerror=alert(1)>")]
        public void LastName_WithMarkup_FailsWithTheNameTextMessage(string value)
        {
            var input = Valid();
            input.LastName = value;

            string[] messages = [.. new StaffDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage)];

            Assert.Contains(messages, message => message.EndsWith(" Must Start With A Letter And Contain Only Letters, Spaces, Periods, Apostrophes And Hyphens.", StringComparison.Ordinal));
        }
    }
}
