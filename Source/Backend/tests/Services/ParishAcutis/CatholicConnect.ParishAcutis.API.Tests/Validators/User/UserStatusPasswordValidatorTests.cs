namespace CatholicConnect.ParishAcutis.API.Tests.Validators.User
{
    /// <summary>
    /// Tests for <see cref="UserStatusDTOValidator"/> and <see cref="UserPasswordDTOValidator"/>: a valid request passes and each failing rule gives its catalog message.
    /// </summary>
    public class UserStatusPasswordValidatorTests
    {
        private static UserPasswordDTO ValidPassword()
        {
            return new UserPasswordDTO { Id = 4, NewPassword = "N3w!Password", ConfirmPassword = "N3w!Password" };
        }

        private static string[] Messages(UserPasswordDTO input)
        {
            return [.. new UserPasswordDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage)];
        }

        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void Status_ValidRequest_Passes(bool isActive)
        {
            Assert.True(new UserStatusDTOValidator().Validate(new UserStatusDTO { Id = 4, IsActive = isActive }).IsValid);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-3)]
        public void Status_NoIdentifier_FailsWithUserIdRequired(int id)
        {
            var errors = new UserStatusDTOValidator().Validate(new UserStatusDTO { Id = id }).Errors;

            Assert.Equal([ParishAcutisMessages.UserIdRequired], errors.Select(error => error.ErrorMessage));
        }

        [Fact]
        public void Password_ValidRequest_Passes()
        {
            Assert.True(new UserPasswordDTOValidator().Validate(ValidPassword()).IsValid);
        }

        [Fact]
        public void Password_NoIdentifier_FailsWithUserIdRequired()
        {
            var input = ValidPassword();
            input.Id = 0;

            Assert.Equal([ParishAcutisMessages.UserIdRequired], Messages(input));
        }

        [Theory]
        [InlineData("", ParishAcutisMessages.NewPasswordRequired)]
        [InlineData("S!1a", ParishAcutisMessages.UserPasswordTooShort)]
        [InlineData("alllowercase1!", ParishAcutisMessages.UserPasswordWeak)]
        [InlineData("NoSpecial1234", ParishAcutisMessages.UserPasswordWeak)]
        [InlineData("NoDigits!!!!!", ParishAcutisMessages.UserPasswordWeak)]
        public void Password_InvalidNewPassword_FailsWithTheMessage(string password, string message)
        {
            var input = ValidPassword();
            input.NewPassword = password;
            input.ConfirmPassword = password;

            Assert.Contains(message, Messages(input));
        }

        [Fact]
        public void Password_TooLong_FailsWithPasswordTooLong()
        {
            var input = ValidPassword();
            input.NewPassword = "N3w!" + new string('a', AuthenticationLimits.PasswordMaxLength);
            input.ConfirmPassword = input.NewPassword;

            Assert.Equal([ParishAcutisMessages.PasswordTooLong], Messages(input));
        }

        [Fact]
        public void Password_ConfirmationMissing_FailsWithConfirmPasswordRequired()
        {
            var input = ValidPassword();
            input.ConfirmPassword = string.Empty;

            Assert.Equal([ParishAcutisMessages.ConfirmPasswordRequired], Messages(input));
        }

        [Fact]
        public void Password_ConfirmationDiffers_FailsWithPasswordsDoNotMatch()
        {
            var input = ValidPassword();
            input.ConfirmPassword = "Other!Passw0rd";

            Assert.Equal([ParishAcutisMessages.UserPasswordsDoNotMatch], Messages(input));
        }
    }
}
