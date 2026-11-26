namespace CatholicConnect.ParishAcutis.API.Tests.Validators.User
{
    /// <summary>
    /// Tests for <see cref="UserDTOValidator"/>, <see cref="UserUpdateDTOValidator"/>, <see cref="UserBaseDTOValidator"/> and
    /// <see cref="UserQueryDTOValidator"/>: a valid form passes and each failing rule gives its catalog message.
    /// </summary>
    public class UserValidatorTests
    {
        private static readonly byte[] _png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 1, 2, 3];
        private static readonly byte[] _jpeg = [0xFF, 0xD8, 0xFF, 0xE0, 1, 2, 3];

        private static UserDTO Valid()
        {
            return new UserDTO
            {
                FirstName = "First",
                LastName = "Last",
                Gender = 0,
                CellPhone = "(555) 123-4567",
                OfficePhone = "(555) 123-4568",
                Address1 = "1 Main Street",
                City = "Springfield",
                StateId = 5,
                CountryId = UserLimits.UnitedStatesCountryId,
                ZipCode = "12345",
                Email = "user@example.org",
                RoleId = 37,
                Password = "N3w!Password",
                ConfirmPassword = "N3w!Password"
            };
        }

        private static FormFile File(byte[] content, string name)
        {
            return new FormFile(new MemoryStream(content), 0, content.Length, "photo", name);
        }

        private static string[] Messages(UserDTO input)
        {
            return [.. new UserDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage)];
        }

        [Fact]
        public void Add_ValidForm_IsValid()
        {
            Assert.True(new UserDTOValidator().Validate(Valid()).IsValid);
        }

        [Fact]
        public void Add_OptionalFieldsEmpty_IsValid()
        {
            var input = Valid();
            input.MiddleName = null;
            input.HomePhone = null;
            input.Address2 = null;

            Assert.True(new UserDTOValidator().Validate(input).IsValid);
        }

        [Fact]
        public void Add_CountryWithoutStates_IsValidWithoutAState()
        {
            var input = Valid();
            input.CountryId = 3;
            input.StateId = null;
            input.ZipCode = "any text";

            Assert.True(new UserDTOValidator().Validate(input).IsValid);
        }

        [Fact]
        public void Add_StatusInactive_IsValid()
        {
            var input = Valid();
            input.IsActive = false;

            Assert.True(new UserDTOValidator().Validate(input).IsValid);
        }

        [Fact]
        public void Add_StatusOmitted_IsValidAndStaysUnknownSoNothingIsReactivated()
        {
            var input = Valid();

            Assert.Null(input.IsActive);
            Assert.Null(new UserUpdateDTO().IsActive);
            Assert.True(new UserDTOValidator().Validate(input).IsValid);
        }

        [Theory]
        [InlineData("FirstName", "", ParishAcutisMessages.FirstNameRequired)]
        [InlineData("LastName", "", ParishAcutisMessages.LastNameRequired)]
        [InlineData("CellPhone", "", ParishAcutisMessages.MobileRequired)]
        [InlineData("OfficePhone", "", ParishAcutisMessages.WorkPhoneRequired)]
        [InlineData("Address1", "", ParishAcutisMessages.Address1Required)]
        [InlineData("City", "", ParishAcutisMessages.CityRequired)]
        [InlineData("ZipCode", "", ParishAcutisMessages.ZipRequired)]
        [InlineData("Email", "", ParishAcutisMessages.EmailRequired)]
        [InlineData("Email", "not-an-email", ParishAcutisMessages.EmailInvalid)]
        [InlineData("CellPhone", "12345", ParishAcutisMessages.MobileInvalid)]
        [InlineData("CellPhone", "abcdefghijk", ParishAcutisMessages.MobileInvalid)]
        [InlineData("OfficePhone", "12345", ParishAcutisMessages.WorkPhoneInvalid)]
        [InlineData("HomePhone", "12345", ParishAcutisMessages.HomePhoneInvalid)]
        [InlineData("ZipCode", "1234", ParishAcutisMessages.ZipInvalidUnitedStates)]
        [InlineData("ZipCode", "12345-12", ParishAcutisMessages.ZipInvalidUnitedStates)]
        public void Add_InvalidText_FailsWithTheMessage(string property, string value, string message)
        {
            var input = Valid();
            typeof(UserDTO).GetProperty(property)!.SetValue(input, value);

            Assert.Equal([message], Messages(input));
        }

        [Fact]
        public void Add_ZipPlusFour_IsValidForTheUnitedStates()
        {
            var input = Valid();
            input.ZipCode = "12345-6789";

            Assert.True(new UserDTOValidator().Validate(input).IsValid);
        }

        [Theory]
        [InlineData("FirstName", UserLimits.FirstNameMaxLength, ParishAcutisMessages.FirstNameTooLong)]
        [InlineData("MiddleName", UserLimits.MiddleNameMaxLength, ParishAcutisMessages.MiddleNameTooLong)]
        [InlineData("LastName", UserLimits.LastNameMaxLength, ParishAcutisMessages.LastNameTooLong)]
        [InlineData("Address1", UserLimits.AddressMaxLength, ParishAcutisMessages.Address1TooLong)]
        [InlineData("Address2", UserLimits.AddressMaxLength, ParishAcutisMessages.Address2TooLong)]
        [InlineData("City", UserLimits.CityMaxLength, ParishAcutisMessages.CityTooLong)]
        public void Add_TextOneCharacterOverTheColumn_FailsWithTooLong(string property, int max, string message)
        {
            var input = Valid();
            typeof(UserDTO).GetProperty(property)!.SetValue(input, new string('a', max + 1));

            Assert.Equal([message], Messages(input));
        }

        [Theory]
        [InlineData("FirstName", UserLimits.FirstNameMaxLength)]
        [InlineData("MiddleName", UserLimits.MiddleNameMaxLength)]
        [InlineData("LastName", UserLimits.LastNameMaxLength)]
        [InlineData("Address1", UserLimits.AddressMaxLength)]
        [InlineData("Address2", UserLimits.AddressMaxLength)]
        [InlineData("City", UserLimits.CityMaxLength)]
        public void Add_TextExactlyTheColumnLength_IsValid(string property, int max)
        {
            var input = Valid();
            typeof(UserDTO).GetProperty(property)!.SetValue(input, new string('a', max));

            Assert.True(new UserDTOValidator().Validate(input).IsValid);
        }

        [Fact]
        public void Add_EmailTooLong_FailsWithEmailTooLong()
        {
            var input = Valid();
            input.Email = new string('a', AuthenticationLimits.EmailMaxLength) + "@example.org";

            Assert.Equal([ParishAcutisMessages.EmailTooLong], Messages(input));
        }

        [Fact]
        public void Add_ZipTooLong_FailsWithZipTooLong()
        {
            var input = Valid();
            input.CountryId = 3;
            input.ZipCode = new string('1', UserLimits.ZipMaxLength + 1);

            Assert.Equal([ParishAcutisMessages.ZipTooLong], Messages(input));
        }

        [Fact]
        public void Add_PhoneTooLong_FailsWithMobileInvalid()
        {
            var input = Valid();
            input.CellPhone = new string('1', UserLimits.PhoneMaxLength + 1);

            Assert.Equal([ParishAcutisMessages.MobileInvalid], Messages(input));
        }

        [Theory]
        [InlineData(null)]
        [InlineData((byte)2)]
        public void Add_GenderMissingOrOutOfRange_FailsWithGenderRequired(byte? gender)
        {
            var input = Valid();
            input.Gender = gender;

            Assert.Equal([ParishAcutisMessages.GenderRequired], Messages(input));
        }

        [Fact]
        public void Add_NoRoleOrCountry_FailsWithTheirMessages()
        {
            var input = Valid();
            input.RoleId = 0;
            input.CountryId = 0;

            string[] messages = Messages(input);

            Assert.Contains(ParishAcutisMessages.RoleRequired, messages);
            Assert.Contains(ParishAcutisMessages.CountryRequired, messages);
        }

        [Fact]
        public void Add_StateIdNotPositive_FailsWithStateInvalidValue()
        {
            var input = Valid();
            input.StateId = 0;

            Assert.Equal([ParishAcutisMessages.StateInvalidValue], Messages(input));
        }

        [Theory]
        [InlineData("", ParishAcutisMessages.PasswordRequired)]
        [InlineData("S!1a", ParishAcutisMessages.UserPasswordTooShort)]
        [InlineData("alllowercase1!", ParishAcutisMessages.UserPasswordWeak)]
        [InlineData("NoSpecial1234", ParishAcutisMessages.UserPasswordWeak)]
        [InlineData("NoDigits!!!!!", ParishAcutisMessages.UserPasswordWeak)]
        public void Add_InvalidPassword_FailsWithTheMessage(string password, string message)
        {
            var input = Valid();
            input.Password = password;
            input.ConfirmPassword = password;

            Assert.Contains(message, Messages(input));
        }

        [Fact]
        public void Add_PasswordTooLong_FailsWithPasswordTooLong()
        {
            var input = Valid();
            input.Password = "A1!a" + new string('x', AuthenticationLimits.PasswordMaxLength);
            input.ConfirmPassword = input.Password;

            Assert.Equal([ParishAcutisMessages.PasswordTooLong], Messages(input));
        }

        [Fact]
        public void Add_ConfirmPasswordDiffers_FailsWithPasswordsDoNotMatch()
        {
            var input = Valid();
            input.ConfirmPassword = "Different1!";

            Assert.Equal([ParishAcutisMessages.UserPasswordsDoNotMatch], Messages(input));
        }

        [Fact]
        public void Add_ConfirmPasswordMissing_FailsWithConfirmPasswordRequired()
        {
            var input = Valid();
            input.ConfirmPassword = string.Empty;

            Assert.Equal([ParishAcutisMessages.ConfirmPasswordRequired], Messages(input));
        }

        [Fact]
        public void Add_PngPhoto_IsValid()
        {
            var input = Valid();
            input.Photo = File(_png, "me.png");

            Assert.True(new UserDTOValidator().Validate(input).IsValid);
        }

        [Theory]
        [InlineData("me.jpg")]
        [InlineData("ME.JPEG")]
        public void Add_JpegPhoto_IsValid(string name)
        {
            var input = Valid();
            input.Photo = File(_jpeg, name);

            Assert.True(new UserDTOValidator().Validate(input).IsValid);
        }

        [Fact]
        public void Add_PhotoLargerThanOneMegabyte_FailsWithPhotoTooLarge()
        {
            var input = Valid();
            byte[] big = new byte[UserLimits.PhotoMaxBytes + 1];
            _png.CopyTo(big, 0);
            input.Photo = File(big, "me.png");

            Assert.Equal([ParishAcutisMessages.PhotoTooLarge], Messages(input));
        }

        [Fact]
        public void Add_PhotoExactlyOneMegabyte_IsValid()
        {
            var input = Valid();
            byte[] exact = new byte[UserLimits.PhotoMaxBytes];
            _png.CopyTo(exact, 0);
            input.Photo = File(exact, "me.png");

            Assert.True(new UserDTOValidator().Validate(input).IsValid);
        }

        [Theory]
        [InlineData("me.exe")]
        [InlineData("me.svg")]
        [InlineData("me.png.exe")]
        [InlineData("me")]
        [InlineData("me.jpg")]
        public void Add_PngContentWithAnotherExtension_FailsWithPhotoInvalidType(string name)
        {
            var input = Valid();
            input.Photo = File(_png, name);

            Assert.Equal([ParishAcutisMessages.PhotoInvalidType], Messages(input));
        }

        [Fact]
        public void Add_ExecutableRenamedToPng_FailsWithPhotoInvalidType()
        {
            var input = Valid();
            input.Photo = File([0x4D, 0x5A, 0x90, 0x00, 3, 0, 0, 0], "me.png");

            Assert.Equal([ParishAcutisMessages.PhotoInvalidType], Messages(input));
        }

        [Fact]
        public void Add_TextRenamedToJpg_FailsWithPhotoInvalidType()
        {
            var input = Valid();
            input.Photo = File(Encoding.ASCII.GetBytes("<svg onload=alert(1)>"), "me.jpg");

            Assert.Equal([ParishAcutisMessages.PhotoInvalidType], Messages(input));
        }

        [Fact]
        public void Add_EmptyPhoto_FailsWithPhotoInvalidType()
        {
            var input = Valid();
            input.Photo = File([], "me.png");

            Assert.Equal([ParishAcutisMessages.PhotoInvalidType], Messages(input));
        }

        [Fact]
        public void Update_ValidForm_IsValidWithoutAPassword()
        {
            var input = new UserUpdateDTO
            {
                Id = 4,
                FirstName = "First",
                LastName = "Last",
                Gender = 1,
                CellPhone = "(555) 123-4567",
                OfficePhone = "(555) 123-4568",
                Address1 = "1 Main Street",
                City = "Springfield",
                StateId = 5,
                CountryId = 1,
                ZipCode = "12345",
                Email = "user@example.org",
                RoleId = 37
            };

            Assert.True(new UserUpdateDTOValidator().Validate(input).IsValid);
        }

        [Fact]
        public void Update_NoId_FailsWithUserIdRequired()
        {
            var result = new UserUpdateDTOValidator().Validate(new UserUpdateDTO
            {
                FirstName = "First",
                LastName = "Last",
                Gender = 1,
                CellPhone = "(555) 123-4567",
                OfficePhone = "(555) 123-4568",
                Address1 = "1 Main Street",
                City = "Springfield",
                StateId = 5,
                CountryId = 1,
                ZipCode = "12345",
                Email = "user@example.org",
                RoleId = 37
            });

            Assert.Equal([ParishAcutisMessages.UserIdRequired], result.Errors.Select(error => error.ErrorMessage));
        }

        [Fact]
        public void Update_SharedRulesApply()
        {
            var result = new UserUpdateDTOValidator().Validate(new UserUpdateDTO { Id = 4 });

            Assert.Contains(ParishAcutisMessages.FirstNameRequired, result.Errors.Select(error => error.ErrorMessage));
        }

        [Fact]
        public void Query_DefaultValues_AreValid()
        {
            Assert.True(new UserQueryDTOValidator().Validate(new UserQueryDTO()).IsValid);
        }

        [Theory]
        [InlineData(0, 10)]
        [InlineData(1, 0)]
        [InlineData(1, 101)]
        public void Query_PageOutOfRange_IsInvalid(int pageNumber, int pageSize)
        {
            Assert.False(new UserQueryDTOValidator().Validate(new UserQueryDTO { PageNumber = pageNumber, PageSize = pageSize }).IsValid);
        }

        [Fact]
        public void Query_SortByWithSqlCharacters_IsInvalid()
        {
            Assert.False(new UserQueryDTOValidator().Validate(new UserQueryDTO { SortBy = "name; DROP TABLE" }).IsValid);
        }
    }
}
