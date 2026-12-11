namespace CatholicConnect.JobPortal.API.Tests.Validators.Authentication
{
    /// <summary>
    /// Tests for <see cref="PasswordSignInDTOValidator"/>, <see cref="ForgotPasswordDTOValidator"/> and <see cref="ResetPasswordDTOValidator"/>: the e-mail rules, the
    /// sign-in password (required and capped, no strength rule), and the reset token and the parish site's new-password rule, each with its catalog text.
    /// </summary>
    public class PasswordSignInValidatorsTests
    {
        private readonly PasswordSignInDTOValidator _signIn = new();

        private readonly ForgotPasswordDTOValidator _forgot = new();

        private readonly ResetPasswordDTOValidator _reset = new();

        [Fact]
        public void SignIn_ValidBody_IsValid()
        {
            Assert.True(_signIn.Validate(new PasswordSignInDTO { Email = "a@example.org", Password = "old" }).IsValid);
        }

        [Theory]
        [InlineData("", JobPortalMessages.EmailRequired)]
        [InlineData("not-an-email", JobPortalMessages.EmailInvalid)]
        [InlineData("seeker@example.org", JobPortalMessages.EmailInvalid)]
        [InlineData("seekеr@example.org", JobPortalMessages.EmailInvalid)]
        [InlineData("seeker @example.org", JobPortalMessages.EmailInvalid)]
        public void SignIn_BadEmail_FailsWithItsText(string email, string message)
        {
            Assert.Equal(message, Assert.Single(_signIn.Validate(new PasswordSignInDTO { Email = email, Password = "x" }).Errors).ErrorMessage);
        }

        [Fact]
        public void SignIn_EmailWithOuterSpaces_IsValid()
        {
            Assert.True(_signIn.Validate(new PasswordSignInDTO { Email = "  a@example.org ", Password = "old" }).IsValid);
        }

        [Fact]
        public void SignIn_EmailTooLong_FailsWithTheLengthText()
        {
            string email = new string('a', AuthenticationLimits.EmailMaxLength) + "@example.org";

            Assert.Equal(JobPortalMessages.EmailTooLong, Assert.Single(_signIn.Validate(new PasswordSignInDTO { Email = email, Password = "x" }).Errors).ErrorMessage);
        }

        [Fact]
        public void SignIn_PasswordMissing_FailsWithTheRequiredText()
        {
            Assert.Equal(JobPortalMessages.PasswordRequired, Assert.Single(_signIn.Validate(new PasswordSignInDTO { Email = "a@example.org", Password = string.Empty }).Errors).ErrorMessage);
        }

        [Fact]
        public void SignIn_PasswordTooLong_FailsWithTheLengthText()
        {
            var input = new PasswordSignInDTO { Email = "a@example.org", Password = new string('a', AuthenticationLimits.PasswordMaxLength + 1) };

            Assert.Equal(JobPortalMessages.PasswordTooLong, Assert.Single(_signIn.Validate(input).Errors).ErrorMessage);
        }

        [Fact]
        public void Forgot_ValidEmail_IsValidAndABadOneFails()
        {
            Assert.True(_forgot.Validate(new ForgotPasswordDTO { Email = "a@example.org" }).IsValid);
            Assert.Equal(JobPortalMessages.EmailInvalid, Assert.Single(_forgot.Validate(new ForgotPasswordDTO { Email = "a" }).Errors).ErrorMessage);
        }

        [Fact]
        public void Reset_ValidBody_IsValid()
        {
            Assert.True(_reset.Validate(new ResetPasswordDTO { Token = new string('a', 64), NewPassword = "New#Pass1" }).IsValid);
        }

        [Theory]
        [InlineData("", JobPortalMessages.NewPasswordRequired)]
        [InlineData("Ab#1", JobPortalMessages.NewPasswordTooShort)]
        [InlineData("newpass#1", JobPortalMessages.NewPasswordWeak)]
        [InlineData("NEWPASS#1", JobPortalMessages.NewPasswordWeak)]
        [InlineData("NewPass#x", JobPortalMessages.NewPasswordWeak)]
        [InlineData("NewPass11", JobPortalMessages.NewPasswordWeak)]
        public void Reset_BadNewPassword_FailsWithItsText(string password, string message)
        {
            Assert.Equal(message, Assert.Single(_reset.Validate(new ResetPasswordDTO { Token = "abc", NewPassword = password }).Errors).ErrorMessage);
        }

        [Fact]
        public void Reset_NewPasswordTooLong_FailsWithTheLengthText()
        {
            var input = new ResetPasswordDTO { Token = "abc", NewPassword = "Aa#1" + new string('a', AuthenticationLimits.PasswordMaxLength) };

            Assert.Equal(JobPortalMessages.PasswordTooLong, Assert.Single(_reset.Validate(input).Errors).ErrorMessage);
        }

        [Fact]
        public void Reset_TokenMissingOrTooLong_FailsWithItsText()
        {
            Assert.Equal(JobPortalMessages.ResetTokenRequired, Assert.Single(_reset.Validate(new ResetPasswordDTO { Token = string.Empty, NewPassword = "New#Pass1" }).Errors).ErrorMessage);
            Assert.Equal(JobPortalMessages.ResetTokenTooLong, Assert.Single(_reset.Validate(new ResetPasswordDTO { Token = new string('a', PasswordResetLimits.TokenMaxLength + 1), NewPassword = "New#Pass1" }).Errors).ErrorMessage);
        }
    }
}
