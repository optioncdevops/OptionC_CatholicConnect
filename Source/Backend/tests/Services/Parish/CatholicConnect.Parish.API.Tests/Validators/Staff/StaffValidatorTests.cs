namespace CatholicConnect.Parish.API.Tests.Validators.Staff
{
    /// <summary>
    /// Tests for <see cref="StaffBaseDTOValidator"/> (through the forms that include it), <see cref="StaffDTOValidator"/>, <see cref="StaffUpdateDTOValidator"/>
    /// and <see cref="StaffQueryDTOValidator"/>: a valid form passes and each failing rule gives its catalog message, the contact rules of My Profile, the roles,
    /// the password policy and the photo signature included.
    /// </summary>
    public class StaffValidatorTests
    {
        private static readonly byte[] _png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 1, 2, 3];

        private static void Fill(StaffBaseDTO input)
        {
            input.FirstName = "Ann";
            input.LastName = "Smith";
            input.Gender = 1;
            input.DateOfBirth = new DateTime(1985, 6, 1, 0, 0, 0, DateTimeKind.Utc);
            input.BloodGroupId = 1;
            input.PrimaryRoleId = 7;
            input.RoleIds = [7];
            input.LoginEmail = "ann.smith@example.org";
            input.Mobile = "(555) 123-4567";
            input.MailingAddressLine1 = "1 Main Street";
            input.MailingCity = "Springfield";
            input.MailingStateId = 3;
            input.MailingCountryId = 1;
            input.MailingZipCode = "12345";
            input.IsPhysicalSameAsMailing = true;
        }

        private static StaffDTO Staff()
        {
            var input = new StaffDTO { Password = "Passw0rd!", ConfirmPassword = "Passw0rd!" };
            Fill(input);
            return input;
        }

        private static StaffUpdateDTO Update()
        {
            var input = new StaffUpdateDTO { Id = 3 };
            Fill(input);
            return input;
        }

        private static string[] Messages(StaffDTO input)
        {
            return [.. new StaffDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage)];
        }

        private static string[] Messages(StaffUpdateDTO input)
        {
            return [.. new StaffUpdateDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage)];
        }

        [Fact]
        public void Staff_ValidForm_IsValid()
        {
            Assert.Empty(Messages(Staff()));
        }

        [Fact]
        public void Update_ValidFormWithoutPassword_IsValid()
        {
            Assert.Empty(Messages(Update()));
        }

        [Fact]
        public void Staff_NoPassword_IsRefused()
        {
            var input = Staff();
            input.Password = null;
            input.ConfirmPassword = null;

            Assert.Contains(ParishMessages.PasswordRequired, Messages(input));
        }

        [Theory]
        [InlineData("short1!")]
        [InlineData("alllowercase1!")]
        [InlineData("NoDigitsHere!")]
        [InlineData("NoSpecial123")]
        public void Staff_WeakPassword_IsRefused(string password)
        {
            var input = Staff();
            input.Password = password;
            input.ConfirmPassword = password;

            Assert.Contains(ParishMessages.PasswordInvalid, Messages(input));
        }

        [Fact]
        public void Staff_ConfirmPasswordDiffers_IsRefused()
        {
            var input = Staff();
            input.ConfirmPassword = "Different1!";

            Assert.Contains(ParishMessages.ConfirmPasswordMismatch, Messages(input));
        }

        [Fact]
        public void Update_TypedPasswordIsChecked()
        {
            var input = Update();
            input.Password = "weak";
            input.ConfirmPassword = "weak";

            Assert.Contains(ParishMessages.PasswordInvalid, Messages(input));
        }

        [Fact]
        public void Staff_MissingNamesGenderDateAndBloodGroup_GiveTheirMessages()
        {
            var input = Staff();
            input.FirstName = string.Empty;
            input.LastName = string.Empty;
            input.Gender = null;
            input.DateOfBirth = null;
            input.BloodGroupId = 0;

            string[] messages = Messages(input);

            Assert.Contains(ParishMessages.FirstNameRequired, messages);
            Assert.Contains(ParishMessages.LastNameRequired, messages);
            Assert.Contains(ParishMessages.GenderRequired, messages);
            Assert.Contains(ParishMessages.DateOfBirthRequired, messages);
            Assert.Contains(ParishMessages.BloodGroupRequired, messages);
        }

        [Fact]
        public void Staff_DateOfBirthInTheFuture_IsRefused()
        {
            var input = Staff();
            input.DateOfBirth = DateTime.UtcNow.AddDays(3);

            Assert.Contains(ParishMessages.DateOfBirthInFuture, Messages(input));
        }

        [Fact]
        public void Staff_NamesLongerThanTheColumn_AreRefused()
        {
            var input = Staff();
            input.MiddleName = new string('a', StaffLimits.NameMaxLength + 1);

            Assert.Contains(ParishMessages.PersonNameTooLong, Messages(input));
        }

        [Fact]
        public void Staff_NoPrimaryRole_IsRefused()
        {
            var input = Staff();
            input.PrimaryRoleId = 0;

            Assert.Contains(ParishMessages.PrimaryRoleRequired, Messages(input));
        }

        [Fact]
        public void Staff_TooManyRoles_IsRefused()
        {
            var input = Staff();
            input.RoleIds = [.. Enumerable.Range(1, StaffLimits.MaxRoles + 1)];

            Assert.Contains(ParishMessages.StaffTooManyRoles, Messages(input));
        }

        [Fact]
        public void Staff_InvalidRoleId_IsRefused()
        {
            var input = Staff();
            input.RoleIds = [7, 0];

            Assert.Contains(ParishMessages.ParishSelectionInvalid, Messages(input));
        }

        [Fact]
        public void Staff_LoginEmailMissingOrInvalid_IsRefused()
        {
            var missing = Staff();
            missing.LoginEmail = string.Empty;
            var invalid = Staff();
            invalid.LoginEmail = "not-an-email";

            Assert.Contains(ParishMessages.SignInDataRequired, Messages(missing));
            Assert.Contains(ParishMessages.LoginEmailInvalid, Messages(invalid));
        }

        [Fact]
        public void Staff_ContactEmailInvalid_IsRefused()
        {
            var input = Staff();
            input.Email = "nope";

            Assert.Contains(ParishMessages.ParishEmailInvalid, Messages(input));
        }

        [Fact]
        public void Staff_ContactRulesOfMyProfile_Apply()
        {
            var input = Staff();
            input.Mobile = "123";
            input.MailingCity = string.Empty;
            input.MailingZipCode = "1234";

            string[] messages = Messages(input);

            Assert.Contains(ParishMessages.MobileInvalid, messages);
            Assert.Contains(ParishMessages.CityRequired, messages);
            Assert.Contains(ParishMessages.ZipInvalidUnitedStates, messages);
        }

        [Fact]
        public void Staff_SeparatePhysicalAddress_IsRequired()
        {
            var input = Staff();
            input.IsPhysicalSameAsMailing = false;

            string[] messages = Messages(input);

            Assert.Contains(ParishMessages.Address1Required, messages);
            Assert.Contains(ParishMessages.CountryRequired, messages);
        }

        [Fact]
        public void Staff_CodeLongerThanTheColumn_IsRefused()
        {
            var input = Staff();
            input.Code = new string('C', StaffLimits.CodeMaxLength + 1);

            Assert.Contains(ParishMessages.StaffCodeTooLong, Messages(input));
        }

        [Fact]
        public void Staff_PngPhoto_IsValid()
        {
            var input = Staff();
            input.Photo = new FormFile(new MemoryStream(_png), 0, _png.Length, "photo", "photo.png");

            Assert.Empty(Messages(input));
        }

        [Fact]
        public void Staff_PhotoWithWrongSignature_IsRefused()
        {
            var input = Staff();
            input.Photo = new FormFile(new MemoryStream(_png), 0, _png.Length, "photo", "photo.jpg");

            Assert.Contains(ParishMessages.PhotoInvalidType, Messages(input));
        }

        [Fact]
        public void Staff_MobileInvalidAlone_FailsWithMobileInvalid()
        {
            var input = Staff();
            input.Mobile = "abc";

            Assert.Equal([ParishMessages.MobileInvalid], Messages(input));
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-3)]
        public void Staff_RoleIdNotPositive_FailsWithParishSelectionInvalidAlone(int roleId)
        {
            var input = Staff();
            input.RoleIds = [7, roleId];

            Assert.Equal([ParishMessages.ParishSelectionInvalid], Messages(input));
        }

        [Theory]
        [InlineData((byte)2)]
        [InlineData((byte)255)]
        public void Staff_GenderOutOfRange_FailsWithGenderRequired(byte gender)
        {
            var input = Staff();
            input.Gender = gender;

            Assert.Equal([ParishMessages.GenderRequired], Messages(input));
        }

        [Fact]
        public void Update_NoIdentifier_IsRefused()
        {
            var input = Update();
            input.Id = 0;

            Assert.Contains(ParishMessages.StaffInvalid, Messages(input));
        }

        [Fact]
        public void Query_PageSizeOverTheMaximum_IsRefused()
        {
            var result = new StaffQueryDTOValidator().Validate(new StaffQueryDTO { PageSize = 1_000 });

            Assert.False(result.IsValid);
        }
    }
}
