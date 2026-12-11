namespace CatholicConnect.Parish.API.Tests.Validators.Authentication
{
    /// <summary>
    /// Tests for <see cref="SignInDTOValidator"/>, <see cref="SwitchRoleDTOValidator"/>, <see cref="SwitchParishDTOValidator"/> and <see cref="ChangePasswordDTOValidator"/>:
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
        [InlineData("", "x", ParishMessages.EmailRequired)]
        [InlineData("not-an-email", "x", ParishMessages.EmailInvalid)]
        [InlineData("user@example.org", "", ParishMessages.PasswordRequired)]
        public void SignIn_InvalidInput_FailsWithTheMessage(string email, string password, string message)
        {
            var result = new SignInDTOValidator().Validate(new SignInDTO { Email = email, Password = password });

            Assert.Single(result.Errors, error => error.ErrorMessage == message);
        }

        [Fact]
        public void SignIn_PasswordTooLong_Fails()
        {
            var result = new SignInDTOValidator().Validate(new SignInDTO { Email = "user@example.org", Password = new string('x', AuthenticationLimits.PasswordMaxLength + 1) });

            Assert.Contains(result.Errors, error => error.ErrorMessage == ParishMessages.PasswordTooLong);
        }

        [Theory]
        [InlineData(0, false)]
        [InlineData(4, true)]
        public void SwitchRole_RoleId_MustBePositive(int roleId, bool valid)
        {
            var result = new SwitchRoleDTOValidator().Validate(new SwitchRoleDTO { RoleId = roleId });

            Assert.Equal(valid, result.IsValid);
            Assert.All(result.Errors, error => Assert.Equal(ParishMessages.RoleRequired, error.ErrorMessage));
        }

        [Theory]
        [InlineData(0, false)]
        [InlineData(-3, false)]
        [InlineData(15, true)]
        public void SwitchParish_ParishId_MustBePositive(int parishId, bool valid)
        {
            var result = new SwitchParishDTOValidator().Validate(new SwitchParishDTO { ParishId = parishId });

            Assert.Equal(valid, result.IsValid);
            Assert.All(result.Errors, error => Assert.Equal(ParishMessages.SwitchParishRequired, error.ErrorMessage));
        }

        [Fact]
        public void ChangePassword_StrongMatchingPassword_IsValid()
        {
            Assert.True(new ChangePasswordDTOValidator().Validate(new ChangePasswordDTO { CurrentPassword = "old", NewPassword = "N3w!Password", ConfirmPassword = "N3w!Password" }).IsValid);
        }

        [Theory]
        [InlineData("", "N3w!Password", "N3w!Password", ParishMessages.CurrentPasswordRequired)]
        [InlineData("old", "Sh0rt!", "Sh0rt!", ParishMessages.NewPasswordTooShort)]
        [InlineData("old", "nouppercase1!", "nouppercase1!", ParishMessages.NewPasswordWeak)]
        [InlineData("old", "NoDigits!Here", "NoDigits!Here", ParishMessages.NewPasswordWeak)]
        [InlineData("old", "N0Special1234", "N0Special1234", ParishMessages.NewPasswordWeak)]
        [InlineData("old", "N3w!Password", "Other!Passw0rd", ParishMessages.PasswordsDoNotMatch)]
        public void ChangePassword_InvalidInput_FailsWithTheMessage(string current, string newPassword, string confirm, string message)
        {
            var result = new ChangePasswordDTOValidator().Validate(new ChangePasswordDTO { CurrentPassword = current, NewPassword = newPassword, ConfirmPassword = confirm });

            Assert.Single(result.Errors);
            Assert.Equal(message, result.Errors[0].ErrorMessage);
        }
    }
}
