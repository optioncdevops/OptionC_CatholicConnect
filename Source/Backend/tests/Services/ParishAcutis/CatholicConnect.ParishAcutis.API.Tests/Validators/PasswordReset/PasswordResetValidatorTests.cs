namespace CatholicConnect.ParishAcutis.API.Tests.Validators.PasswordReset
{
    /// <summary>
    /// Tests for the validators of the forgot / reset password bodies: the e-mail rules, the token rules and the password rules that equal the ones of the change of a password.
    /// </summary>
    public class PasswordResetValidatorTests
    {
        private const string Strong = "N3w!Password";
        private const string Token = "0123456789abcdef0123456789abcdef0123456789abcdef0123456789abcdef";

        [Fact]
        public void Forgot_ValidEmail_IsValid()
        {
            Assert.True(new ForgotPasswordDTOValidator().Validate(new ForgotPasswordDTO { Email = "user@example.org" }).IsValid);
        }

        [Theory]
        [InlineData("", ParishAcutisMessages.EmailRequired)]
        [InlineData("not-an-email", ParishAcutisMessages.EmailInvalid)]
        public void Forgot_InvalidEmail_FailsWithTheMessage(string email, string message)
        {
            var result = new ForgotPasswordDTOValidator().Validate(new ForgotPasswordDTO { Email = email });

            Assert.Single(result.Errors);
            Assert.Equal(message, result.Errors[0].ErrorMessage);
        }

        [Fact]
        public void Forgot_EmailTooLong_FailsWithEmailTooLong()
        {
            var result = new ForgotPasswordDTOValidator().Validate(new ForgotPasswordDTO { Email = new string('a', AuthenticationLimits.EmailMaxLength) + "@example.org" });

            Assert.Single(result.Errors);
            Assert.Equal(ParishAcutisMessages.EmailTooLong, result.Errors[0].ErrorMessage);
        }

        [Fact]
        public void ValidateToken_ValidToken_IsValid()
        {
            Assert.True(new ValidateResetTokenDTOValidator().Validate(new ValidateResetTokenDTO { Token = Token }).IsValid);
        }

        [Fact]
        public void ValidateToken_AnythingThatIsNotARealTokenButShort_IsLeftToTheService()
        {
            Assert.True(new ValidateResetTokenDTOValidator().Validate(new ValidateResetTokenDTO { Token = "short" }).IsValid);
        }

        [Fact]
        public void ValidateToken_EmptyToken_FailsWithTokenRequired()
        {
            var result = new ValidateResetTokenDTOValidator().Validate(new ValidateResetTokenDTO { Token = string.Empty });

            Assert.Single(result.Errors);
            Assert.Equal(ParishAcutisMessages.ResetTokenRequired, result.Errors[0].ErrorMessage);
        }

        [Fact]
        public void ValidateToken_TokenAtTheLimit_IsValidAndOneMoreFails()
        {
            Assert.True(new ValidateResetTokenDTOValidator().Validate(new ValidateResetTokenDTO { Token = new string('a', PasswordResetLimits.TokenMaxLength) }).IsValid);

            var result = new ValidateResetTokenDTOValidator().Validate(new ValidateResetTokenDTO { Token = new string('a', PasswordResetLimits.TokenMaxLength + 1) });

            Assert.Single(result.Errors);
            Assert.Equal(ParishAcutisMessages.ResetTokenTooLong, result.Errors[0].ErrorMessage);
        }

        [Fact]
        public void Reset_ValidInput_IsValid()
        {
            Assert.True(new ResetPasswordDTOValidator().Validate(new ResetPasswordDTO { Token = Token, NewPassword = Strong, ConfirmPassword = Strong }).IsValid);
        }

        [Fact]
        public void Reset_MissingToken_FailsWithTokenRequired()
        {
            var result = new ResetPasswordDTOValidator().Validate(new ResetPasswordDTO { Token = string.Empty, NewPassword = Strong, ConfirmPassword = Strong });

            Assert.Single(result.Errors);
            Assert.Equal(ParishAcutisMessages.ResetTokenRequired, result.Errors[0].ErrorMessage);
        }

        [Theory]
        [InlineData("", ParishAcutisMessages.PasswordRequired)]
        [InlineData("Sh0rt!", ParishAcutisMessages.NewPasswordTooShort)]
        [InlineData("alllowercase1!", ParishAcutisMessages.NewPasswordWeak)]
        [InlineData("ALLUPPERCASE1!", ParishAcutisMessages.NewPasswordWeak)]
        [InlineData("NoDigitsHere!!", ParishAcutisMessages.NewPasswordWeak)]
        [InlineData("NoSpecial12345", ParishAcutisMessages.NewPasswordWeak)]
        public void Reset_InvalidPassword_FailsWithTheMessage(string password, string message)
        {
            var result = new ResetPasswordDTOValidator().Validate(new ResetPasswordDTO { Token = Token, NewPassword = password, ConfirmPassword = password });

            Assert.Single(result.Errors);
            Assert.Equal(message, result.Errors[0].ErrorMessage);
        }

        [Fact]
        public void Reset_PasswordTooLong_FailsWithPasswordTooLong()
        {
            string password = Strong + new string('x', AuthenticationLimits.PasswordMaxLength);

            var result = new ResetPasswordDTOValidator().Validate(new ResetPasswordDTO { Token = Token, NewPassword = password, ConfirmPassword = password });

            Assert.Single(result.Errors);
            Assert.Equal(ParishAcutisMessages.PasswordTooLong, result.Errors[0].ErrorMessage);
        }

        [Fact]
        public void Reset_ConfirmationDiffers_FailsWithPasswordsDoNotMatch()
        {
            var result = new ResetPasswordDTOValidator().Validate(new ResetPasswordDTO { Token = Token, NewPassword = Strong, ConfirmPassword = "Other!Passw0rd" });

            Assert.Single(result.Errors);
            Assert.Equal(ParishAcutisMessages.PasswordsDoNotMatch, result.Errors[0].ErrorMessage);
        }

        [Fact]
        public void Reset_PasswordRulesEqualTheOnesOfTheChangeOfAPassword()
        {
            foreach (string password in new[] { string.Empty, "Sh0rt!", "alllowercase1!", Strong })
            {
                bool resetValid = new ResetPasswordDTOValidator().Validate(new ResetPasswordDTO { Token = Token, NewPassword = password, ConfirmPassword = password }).IsValid;
                bool changeValid = new ChangePasswordDTOValidator().Validate(new ChangePasswordDTO { CurrentPassword = "Current!Passw0rd", NewPassword = password, ConfirmPassword = password }).IsValid;

                Assert.Equal(changeValid, resetValid);
            }
        }
    }
}
