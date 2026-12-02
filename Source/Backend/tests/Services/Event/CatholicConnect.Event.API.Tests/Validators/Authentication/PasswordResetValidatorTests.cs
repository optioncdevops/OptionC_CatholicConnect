namespace CatholicConnect.Event.API.Tests.Validators.Authentication
{
    /// <summary>
    /// Tests for <see cref="ForgotPasswordDTOValidator"/> and <see cref="ResetPasswordDTOValidator"/>: a valid input passes and each failing
    /// rule gives its catalog message.
    /// </summary>
    public class PasswordResetValidatorTests
    {
        private const string StrongPassword = "N3w!Password";

        [Fact]
        public void ForgotPassword_ValidEmail_IsValid()
        {
            Assert.True(new ForgotPasswordDTOValidator().Validate(new ForgotPasswordDTO { Email = "user@example.org" }).IsValid);
        }

        [Theory]
        [InlineData("", EventMessages.EmailRequired)]
        [InlineData("not-an-email", EventMessages.EmailInvalid)]
        public void ForgotPassword_InvalidEmail_FailsWithTheMessage(string email, string message)
        {
            var result = new ForgotPasswordDTOValidator().Validate(new ForgotPasswordDTO { Email = email });

            Assert.Single(result.Errors, error => error.ErrorMessage == message);
        }

        [Fact]
        public void ForgotPassword_EmailTooLong_Fails()
        {
            var result = new ForgotPasswordDTOValidator().Validate(new ForgotPasswordDTO { Email = new string('a', AuthenticationLimits.EmailMaxLength) + "@example.org" });

            Assert.Contains(result.Errors, error => error.ErrorMessage == EventMessages.EmailTooLong);
        }

        [Fact]
        public void ResetPassword_ValidInput_IsValid()
        {
            Assert.True(new ResetPasswordDTOValidator().Validate(new ResetPasswordDTO { Token = "abc", NewPassword = StrongPassword, ConfirmPassword = StrongPassword }).IsValid);
        }

        [Theory]
        [InlineData("", StrongPassword, StrongPassword, EventMessages.TokenRequired)]
        [InlineData("abc", "", "", EventMessages.PasswordRequired)]
        [InlineData("abc", "Ab1!", "Ab1!", EventMessages.NewPasswordTooShort)]
        [InlineData("abc", "alllowercase1!", "alllowercase1!", EventMessages.NewPasswordWeak)]
        [InlineData("abc", StrongPassword, "Different1!", EventMessages.PasswordsDoNotMatch)]
        public void ResetPassword_InvalidInput_FailsWithTheMessage(string token, string newPassword, string confirmPassword, string message)
        {
            var result = new ResetPasswordDTOValidator().Validate(new ResetPasswordDTO { Token = token, NewPassword = newPassword, ConfirmPassword = confirmPassword });

            Assert.Contains(result.Errors, error => error.ErrorMessage == message);
        }

        [Fact]
        public void ResetPassword_TokenTooLong_Fails()
        {
            var result = new ResetPasswordDTOValidator().Validate(new ResetPasswordDTO { Token = new string('a', PasswordResetLimits.TokenMaxLength + 1), NewPassword = StrongPassword, ConfirmPassword = StrongPassword });

            Assert.Contains(result.Errors, error => error.ErrorMessage == EventMessages.TokenTooLong);
        }
    }
}
