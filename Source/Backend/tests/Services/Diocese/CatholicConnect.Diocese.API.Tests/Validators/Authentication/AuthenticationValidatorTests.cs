namespace CatholicConnect.Diocese.API.Tests.Validators.Authentication
{
    /// <summary>
    /// Tests for <see cref="SignInDTOValidator"/>, <see cref="SwitchRoleDTOValidator"/> and <see cref="ChangePasswordDTOValidator"/>:
    /// a valid input passes and each failing rule gives its catalog message (one message per field).
    /// </summary>
    public class AuthenticationValidatorTests
    {
        [Fact]
        public void SignIn_ValidInput_IsValid()
        {
            Assert.True(new SignInDTOValidator().Validate(new SignInDTO { Email = "user@example.org", Password = "x" }).IsValid);
        }

        [Theory]
        [InlineData("", "x", DioceseMessages.EmailRequired)]
        [InlineData("not-an-email", "x", DioceseMessages.EmailInvalid)]
        [InlineData("user@example.org", "", DioceseMessages.PasswordRequired)]
        public void SignIn_InvalidInput_FailsWithTheMessage(string email, string password, string message)
        {
            var result = new SignInDTOValidator().Validate(new SignInDTO { Email = email, Password = password });

            Assert.Single(result.Errors, error => error.ErrorMessage == message);
        }

        [Fact]
        public void SignIn_PasswordTooLong_Fails()
        {
            var result = new SignInDTOValidator().Validate(new SignInDTO { Email = "user@example.org", Password = new string('x', AuthenticationLimits.PasswordMaxLength + 1) });

            Assert.Contains(result.Errors, error => error.ErrorMessage == DioceseMessages.PasswordTooLong);
        }

        [Theory]
        [InlineData(0, false)]
        [InlineData(4, true)]
        public void SwitchRole_RoleId_MustBePositive(int roleId, bool valid)
        {
            var result = new SwitchRoleDTOValidator().Validate(new SwitchRoleDTO { RoleId = roleId });

            Assert.Equal(valid, result.IsValid);
            Assert.All(result.Errors, error => Assert.Equal(DioceseMessages.RoleRequired, error.ErrorMessage));
        }

        [Fact]
        public void ChangePassword_StrongMatchingPassword_IsValid()
        {
            Assert.True(new ChangePasswordDTOValidator().Validate(new ChangePasswordDTO { CurrentPassword = "old", NewPassword = "N3w!Password", ConfirmPassword = "N3w!Password" }).IsValid);
        }

        [Theory]
        [InlineData("", "N3w!Password", "N3w!Password", DioceseMessages.CurrentPasswordRequired)]
        [InlineData("old", "Sh0rt!", "Sh0rt!", DioceseMessages.NewPasswordTooShort)]
        [InlineData("old", "nouppercase1!", "nouppercase1!", DioceseMessages.NewPasswordWeak)]
        [InlineData("old", "NoDigits!Here", "NoDigits!Here", DioceseMessages.NewPasswordWeak)]
        [InlineData("old", "N0Special1234", "N0Special1234", DioceseMessages.NewPasswordWeak)]
        [InlineData("old", "N3w!Password", "Other!Passw0rd", DioceseMessages.PasswordsDoNotMatch)]
        public void ChangePassword_InvalidInput_FailsWithTheMessage(string current, string newPassword, string confirm, string message)
        {
            var result = new ChangePasswordDTOValidator().Validate(new ChangePasswordDTO { CurrentPassword = current, NewPassword = newPassword, ConfirmPassword = confirm });

            Assert.Single(result.Errors);
            Assert.Equal(message, result.Errors[0].ErrorMessage);
        }
    }
}
