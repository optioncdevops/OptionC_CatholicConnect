namespace CatholicConnect.ParishAcutis.API.Tests.Validators.Authentication
{
    /// <summary>
    /// Tests for <see cref="SignInDTOValidator"/> and <see cref="ChangePasswordDTOValidator"/>: a valid input passes and each failing
    /// rule gives its catalog message (one message per field).
    /// </summary>
    public class AuthenticationValidatorTests
    {
        private const string Strong = "N3w!Password";

        [Fact]
        public void SignIn_ValidInput_IsValid()
        {
            Assert.True(new SignInDTOValidator().Validate(new SignInDTO { Email = "user@example.org", Password = "x" }).IsValid);
        }

        [Theory]
        [InlineData("", "x", ParishAcutisMessages.EmailRequired)]
        [InlineData("not-an-email", "x", ParishAcutisMessages.EmailInvalid)]
        [InlineData("user@example.org", "", ParishAcutisMessages.PasswordRequired)]
        public void SignIn_InvalidInput_FailsWithTheMessage(string email, string password, string message)
        {
            var result = new SignInDTOValidator().Validate(new SignInDTO { Email = email, Password = password });

            Assert.Single(result.Errors);
            Assert.Equal(message, result.Errors[0].ErrorMessage);
        }

        [Fact]
        public void SignIn_EmailTooLong_FailsWithEmailTooLong()
        {
            string email = new string('a', AuthenticationLimits.EmailMaxLength) + "@example.org";

            var result = new SignInDTOValidator().Validate(new SignInDTO { Email = email, Password = "x" });

            Assert.Single(result.Errors);
            Assert.Equal(ParishAcutisMessages.EmailTooLong, result.Errors[0].ErrorMessage);
        }

        [Fact]
        public void SignIn_PasswordTooLong_FailsWithPasswordTooLong()
        {
            var result = new SignInDTOValidator().Validate(new SignInDTO { Email = "user@example.org", Password = new string('x', AuthenticationLimits.PasswordMaxLength + 1) });

            Assert.Single(result.Errors);
            Assert.Equal(ParishAcutisMessages.PasswordTooLong, result.Errors[0].ErrorMessage);
        }

        [Fact]
        public void ChangePassword_StrongMatchingPassword_IsValid()
        {
            Assert.True(new ChangePasswordDTOValidator().Validate(new ChangePasswordDTO { CurrentPassword = "old", NewPassword = Strong, ConfirmPassword = Strong }).IsValid);
        }

        [Theory]
        [InlineData("", Strong, Strong, ParishAcutisMessages.CurrentPasswordRequired)]
        [InlineData("old", "", "", ParishAcutisMessages.PasswordRequired)]
        [InlineData("old", "Sh0rt!", "Sh0rt!", ParishAcutisMessages.NewPasswordTooShort)]
        [InlineData("old", "nouppercase1!", "nouppercase1!", ParishAcutisMessages.NewPasswordWeak)]
        [InlineData("old", "NOLOWERCASE1!", "NOLOWERCASE1!", ParishAcutisMessages.NewPasswordWeak)]
        [InlineData("old", "NoDigits!Here", "NoDigits!Here", ParishAcutisMessages.NewPasswordWeak)]
        [InlineData("old", "N0Special1234", "N0Special1234", ParishAcutisMessages.NewPasswordWeak)]
        [InlineData("old", Strong, "Other!Passw0rd", ParishAcutisMessages.PasswordsDoNotMatch)]
        public void ChangePassword_InvalidInput_FailsWithTheMessage(string current, string newPassword, string confirm, string message)
        {
            var result = new ChangePasswordDTOValidator().Validate(new ChangePasswordDTO { CurrentPassword = current, NewPassword = newPassword, ConfirmPassword = confirm });

            Assert.Single(result.Errors);
            Assert.Equal(message, result.Errors[0].ErrorMessage);
        }

        [Fact]
        public void ChangePassword_CurrentPasswordTooLong_FailsWithPasswordTooLong()
        {
            var result = new ChangePasswordDTOValidator().Validate(new ChangePasswordDTO { CurrentPassword = new string('x', AuthenticationLimits.PasswordMaxLength + 1), NewPassword = Strong, ConfirmPassword = Strong });

            Assert.Single(result.Errors);
            Assert.Equal(ParishAcutisMessages.PasswordTooLong, result.Errors[0].ErrorMessage);
        }

        [Fact]
        public void ChangePassword_NewPasswordTooLong_FailsWithPasswordTooLong()
        {
            string tooLong = "Aa1!" + new string('x', AuthenticationLimits.PasswordMaxLength);

            var result = new ChangePasswordDTOValidator().Validate(new ChangePasswordDTO { CurrentPassword = "old", NewPassword = tooLong, ConfirmPassword = tooLong });

            Assert.Single(result.Errors);
            Assert.Equal(ParishAcutisMessages.PasswordTooLong, result.Errors[0].ErrorMessage);
        }

        [Theory]
        [InlineData("user")]
        [InlineData("@example.org")]
        [InlineData("user@")]
        public void SignIn_EmailInABadFormat_FailsWithEmailInvalid(string email)
        {
            var result = new SignInDTOValidator().Validate(new SignInDTO { Email = email, Password = "x" });

            Assert.Equal([ParishAcutisMessages.EmailInvalid], result.Errors.Select(error => error.ErrorMessage));
        }

        [Fact]
        public void SignIn_EmailAndPasswordAtTheMaximumLength_AreValid()
        {
            const string domain = "@example.org";
            string email = new string('a', AuthenticationLimits.EmailMaxLength - domain.Length) + domain;

            Assert.True(new SignInDTOValidator().Validate(new SignInDTO { Email = email, Password = new string('x', AuthenticationLimits.PasswordMaxLength) }).IsValid);
        }

        [Fact]
        public void SignIn_EmailOneOverTheMaximum_FailsWithEmailTooLong()
        {
            const string domain = "@example.org";
            string email = new string('a', AuthenticationLimits.EmailMaxLength - domain.Length + 1) + domain;

            Assert.Equal([ParishAcutisMessages.EmailTooLong], new SignInDTOValidator().Validate(new SignInDTO { Email = email, Password = "x" }).Errors.Select(error => error.ErrorMessage));
        }

        [Fact]
        public void ChangePassword_ConfirmationEmptyWhileNewPasswordIsSet_FailsWithPasswordsDoNotMatch()
        {
            var result = new ChangePasswordDTOValidator().Validate(new ChangePasswordDTO { CurrentPassword = "old", NewPassword = Strong, ConfirmPassword = string.Empty });

            Assert.Equal([ParishAcutisMessages.PasswordsDoNotMatch], result.Errors.Select(error => error.ErrorMessage));
        }

        [Fact]
        public void ChangePassword_ConfirmationDiffersOnlyByCase_FailsWithPasswordsDoNotMatch()
        {
            var result = new ChangePasswordDTOValidator().Validate(new ChangePasswordDTO { CurrentPassword = "old", NewPassword = Strong, ConfirmPassword = Strong.ToUpperInvariant() });

            Assert.Equal([ParishAcutisMessages.PasswordsDoNotMatch], result.Errors.Select(error => error.ErrorMessage));
        }

        [Fact]
        public void ChangePassword_NewPasswordExactlyTheMinimumLength_IsValid()
        {
            string minimum = "Aa1!" + new string('x', AuthenticationLimits.PasswordMinLength - 4);

            Assert.True(new ChangePasswordDTOValidator().Validate(new ChangePasswordDTO { CurrentPassword = "old", NewPassword = minimum, ConfirmPassword = minimum }).IsValid);
        }

        [Fact]
        public void ChangePassword_NewPasswordOneUnderTheMinimum_FailsWithNewPasswordTooShort()
        {
            string shorter = "Aa1!" + new string('x', AuthenticationLimits.PasswordMinLength - 5);

            var result = new ChangePasswordDTOValidator().Validate(new ChangePasswordDTO { CurrentPassword = "old", NewPassword = shorter, ConfirmPassword = shorter });

            Assert.Equal([ParishAcutisMessages.NewPasswordTooShort], result.Errors.Select(error => error.ErrorMessage));
        }

        [Fact]
        public void ChangePassword_NewPasswordExactlyTheMaximumLength_IsValid()
        {
            string maximum = "Aa1!" + new string('x', AuthenticationLimits.PasswordMaxLength - 4);

            Assert.True(new ChangePasswordDTOValidator().Validate(new ChangePasswordDTO { CurrentPassword = new string('x', AuthenticationLimits.PasswordMaxLength), NewPassword = maximum, ConfirmPassword = maximum }).IsValid);
        }
    }
}
