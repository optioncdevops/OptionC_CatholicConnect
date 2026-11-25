namespace CatholicConnect.Event.API.Tests.Validators.User
{
    /// <summary>
    /// Tests for the user validators (phase 12): each rule with a valid value and each failing value with its message.
    /// </summary>
    public class UserValidatorTests
    {
        private static UserDTO Valid()
        {
            return new UserDTO { FirstName = "Ann-Marie", LastName = "O'Brien Jr.", Email = "ann@example.com", Phone = "+91 (98765) 432-10", RoleId = 2, Password = "Abcdef1!x" };
        }

        private static string[] Messages(UserDTO input)
        {
            return [.. new UserDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage)];
        }

        [Fact]
        public void User_Valid_HasNoError()
        {
            Assert.Empty(Messages(Valid()));
        }

        [Fact]
        public void User_NoPhone_IsValid()
        {
            var input = Valid();
            input.Phone = null;

            Assert.Empty(Messages(input));
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        public void User_LastNameMissing_FailsWithLastNameRequired(string? lastName)
        {
            var input = Valid();
            input.LastName = lastName;

            Assert.Equal([EventMessages.UserLastNameRequired], Messages(input));
        }

        [Fact]
        public void User_FirstNameMissing_FailsWithFirstNameRequired()
        {
            var input = Valid();
            input.FirstName = string.Empty;

            Assert.Equal([EventMessages.UserFirstNameRequired], Messages(input));
        }

        [Fact]
        public void User_FirstNameOf51_FailsWithFirstNameRequired()
        {
            var input = Valid();
            input.FirstName = new string('a', UserLimits.NameMaxLength + 1);

            Assert.Equal([EventMessages.UserFirstNameRequired], Messages(input));
        }

        [Fact]
        public void User_NameWithDigits_FailsWithNameInvalid()
        {
            var input = Valid();
            input.FirstName = "Ann2";

            Assert.Equal([EventMessages.UserNameInvalid], Messages(input));
        }

        [Fact]
        public void User_LastNameOf51_FailsWithLastNameRequired()
        {
            var input = Valid();
            input.LastName = new string('a', UserLimits.NameMaxLength + 1);

            Assert.Equal([EventMessages.UserLastNameRequired], Messages(input));
        }

        [Theory]
        [InlineData("")]
        [InlineData("not-an-email")]
        [InlineData("a@b")]
        public void User_EmailMissingOrInvalid_FailsWithEmailInvalid(string email)
        {
            var input = Valid();
            input.Email = email;

            Assert.Equal([EventMessages.UserEmailInvalid], Messages(input));
        }

        [Fact]
        public void User_EmailOf51Characters_FailsWithEmailInvalid()
        {
            var input = Valid();
            input.Email = new string('a', UserLimits.EmailMaxLength - 10) + "@example.com";

            Assert.Equal([EventMessages.UserEmailInvalid], Messages(input));
        }

        [Theory]
        [InlineData("98765")]
        [InlineData("1234567890123456")]
        [InlineData("98765x43210")]
        public void User_PhoneWithoutTenToFifteenDigits_FailsWithPhoneInvalid(string phone)
        {
            var input = Valid();
            input.Phone = phone;

            Assert.Equal([EventMessages.UserPhoneInvalid], Messages(input));
        }

        [Fact]
        public void User_PasswordMissing_FailsWithPasswordRequired()
        {
            var input = Valid();
            input.Password = string.Empty;

            Assert.Equal([EventMessages.UserPasswordRequired], Messages(input));
        }

        [Fact]
        public void User_PasswordOf7_FailsWithTooShort()
        {
            var input = Valid();
            input.Password = "Abc1!ef";

            Assert.Equal([EventMessages.UserPasswordTooShort], Messages(input));
        }

        [Fact]
        public void User_PasswordOf41_FailsWithTooLong()
        {
            var input = Valid();
            input.Password = "Abc1!" + new string('x', UserLimits.PasswordMaxLength - 4);

            Assert.Equal([EventMessages.UserPasswordTooLong], Messages(input));
        }

        [Theory]
        [InlineData("abcdef1!x")]
        [InlineData("ABCDEF1!X")]
        [InlineData("Abcdefg!x")]
        [InlineData("Abcdefg1x")]
        public void User_PasswordMissingAClass_FailsWithWeak(string password)
        {
            var input = Valid();
            input.Password = password;

            Assert.Equal([EventMessages.UserPasswordWeak], Messages(input));
        }

        [Fact]
        public void UserBase_Valid_IsValid()
        {
            Assert.True(new UserBaseDTOValidator().Validate(new UserBaseDTO { FirstName = "Ann", LastName = "Lee", RoleId = 2 }).IsValid);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        public void User_RoleMissing_FailsWithRoleRequired(int roleId)
        {
            var input = Valid();
            input.RoleId = roleId;

            Assert.Equal([EventMessages.UserRoleRequired], Messages(input));
        }

        [Fact]
        public void UserBase_RoleMissing_IsNotValid()
        {
            Assert.False(new UserBaseDTOValidator().Validate(new UserBaseDTO { FirstName = "Ann", LastName = "Lee" }).IsValid);
        }

        [Fact]
        public void UserBase_FirstNameMissing_IsNotValid()
        {
            Assert.False(new UserBaseDTOValidator().Validate(new UserBaseDTO()).IsValid);
        }

        [Fact]
        public void Password_Valid_IsValid()
        {
            Assert.True(new UserPasswordDTOValidator().Validate(new UserPasswordDTO { Password = "Abcdef1!x" }).IsValid);
        }

        [Fact]
        public void Password_Weak_FailsWithWeak()
        {
            var errors = new UserPasswordDTOValidator().Validate(new UserPasswordDTO { Password = "abcdefgh" }).Errors.Select(error => error.ErrorMessage);

            Assert.Equal([EventMessages.UserPasswordWeak], errors);
        }

        [Fact]
        public void Query_DefaultPaging_IsValid()
        {
            Assert.True(new UserQueryDTOValidator().Validate(new UserQueryDTO()).IsValid);
        }

        [Fact]
        public void Query_PageZero_IsNotValid()
        {
            Assert.False(new UserQueryDTOValidator().Validate(new UserQueryDTO { PageNumber = 0 }).IsValid);
        }
    }
}
