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

        /// <summary>Builds a well-formed address of exactly the given length: a 64-character local part and domain labels of at most 63 characters (D64).</summary>
        private static string EmailOfLength(int length)
        {
            string local = new('a', 64);
            int domainLength = length - local.Length - 1;
            var labels = new List<string>();
            while (domainLength > 63 + 1 + 2)
            {
                labels.Add(new string('b', 63));
                domainLength -= 64;
            }

            labels.Add(new string('c', domainLength));
            return local + "@" + string.Join('.', labels);
        }

        [Fact]
        public void ForgotPassword_EmailOf254Characters_IsValid()
        {
            string email = EmailOfLength(AuthenticationLimits.EmailAddressMaxLength);

            Assert.Equal(AuthenticationLimits.EmailAddressMaxLength, email.Length);
            Assert.True(new ForgotPasswordDTOValidator().Validate(new ForgotPasswordDTO { Email = email }).IsValid);
        }

        [Fact]
        public void ForgotPassword_EmailOf255Characters_FailsWithEmailTooLong()
        {
            string email = EmailOfLength(AuthenticationLimits.EmailAddressMaxLength + 1);

            var result = new ForgotPasswordDTOValidator().Validate(new ForgotPasswordDTO { Email = email });

            Assert.Equal(AuthenticationLimits.EmailAddressMaxLength + 1, email.Length);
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
