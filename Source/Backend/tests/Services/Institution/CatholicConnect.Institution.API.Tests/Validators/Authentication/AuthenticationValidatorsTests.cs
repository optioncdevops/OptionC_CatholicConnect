namespace CatholicConnect.Institution.API.Tests.Validators.Authentication
{
    /// <summary>
    /// Tests for the validators of the Institution portal sign-in (<see cref="SignInDTOValidator"/>, <see cref="ForgotPasswordDTOValidator"/>, <see cref="SelectInstitutionDTOValidator"/>,
    /// <see cref="CfrLaunchDTOValidator"/>, <see cref="SetPasswordDTOValidator"/>, <see cref="ChangePasswordDTOValidator"/>): a valid body passes and each failing rule answers its message.
    /// </summary>
    public class AuthenticationValidatorsTests
    {
        private const string StrongPassword = "Strong!Pass1";

        private static string[] Messages<T>(AbstractValidator<T> validator, T input)
        {
            return [.. validator.Validate(input).Errors.Select(error => error.ErrorMessage)];
        }

        [Fact]
        public void SignIn_Valid_Passes()
        {
            Assert.Empty(Messages(new SignInDTOValidator(), new SignInDTO { Email = "admin@example.org", Password = "x" }));
        }

        [Theory]
        [InlineData("", "x", InstitutionMessages.EmailRequired)]
        [InlineData("not-an-email", "x", InstitutionMessages.EmailInvalid)]
        [InlineData("admin@example.org", "", InstitutionMessages.PasswordRequired)]
        public void SignIn_Invalid_AnswersTheRuleMessage(string email, string password, string message)
        {
            Assert.Contains(message, Messages(new SignInDTOValidator(), new SignInDTO { Email = email, Password = password }));
        }

        [Fact]
        public void SignIn_TooLong_AnswersTheLengthMessages()
        {
            string[] messages = Messages(new SignInDTOValidator(), new SignInDTO { Email = new string('a', AuthenticationLimits.EmailMaxLength) + "@example.org", Password = new string('p', AuthenticationLimits.PasswordMaxLength + 1) });

            Assert.Contains(InstitutionMessages.EmailTooLong, messages);
            Assert.Contains(InstitutionMessages.PasswordTooLong, messages);
        }

        [Theory]
        [InlineData("admin@example.org", null)]
        [InlineData("", InstitutionMessages.EmailRequired)]
        [InlineData("bad", InstitutionMessages.EmailInvalid)]
        public void ForgotPassword_Rules(string email, string? message)
        {
            string[] messages = Messages(new ForgotPasswordDTOValidator(), new ForgotPasswordDTO { Email = email });

            if (message is null)
            {
                Assert.Empty(messages);
            }
            else
            {
                Assert.Contains(message, messages);
            }
        }

        [Theory]
        [InlineData(1, true)]
        [InlineData(0, false)]
        [InlineData(-3, false)]
        public void SelectInstitution_NeedsAPositiveId(int institutionId, bool valid)
        {
            string[] messages = Messages(new SelectInstitutionDTOValidator(), new SelectInstitutionDTO { InstitutionId = institutionId });

            Assert.Equal(valid, messages.Length == 0);
            if (!valid)
            {
                Assert.Contains(InstitutionMessages.InstitutionRequired, messages);
            }
        }

        [Fact]
        public void CfrLaunch_ValidWithAndWithoutEntity_Passes()
        {
            Assert.Empty(Messages(new CfrLaunchDTOValidator(), new CfrLaunchDTO { Code = "abc" }));
            Assert.Empty(Messages(new CfrLaunchDTOValidator(), new CfrLaunchDTO { Code = "abc", EntityType = "institution", EntityId = 12 }));
        }

        [Fact]
        public void CfrLaunch_Invalid_AnswersTheRuleMessages()
        {
            Assert.Contains(InstitutionMessages.LaunchCodeRequired, Messages(new CfrLaunchDTOValidator(), new CfrLaunchDTO()));
            Assert.Contains(InstitutionMessages.LaunchCodeTooLong, Messages(new CfrLaunchDTOValidator(), new CfrLaunchDTO { Code = new string('c', AuthenticationLimits.LaunchCodeMaxLength + 1) }));
            Assert.Contains(InstitutionMessages.LaunchEntityTypeTooLong, Messages(new CfrLaunchDTOValidator(), new CfrLaunchDTO { Code = "abc", EntityType = new string('e', AuthenticationLimits.LaunchEntityTypeMaxLength + 1) }));
            Assert.Contains(InstitutionMessages.LaunchEntityIdInvalid, Messages(new CfrLaunchDTOValidator(), new CfrLaunchDTO { Code = "abc", EntityId = 0 }));
        }

        [Fact]
        public void SetPassword_Valid_Passes()
        {
            Assert.Empty(Messages(new SetPasswordDTOValidator(), new SetPasswordDTO { Token = "token", NewPassword = StrongPassword, ConfirmPassword = StrongPassword }));
        }

        [Theory]
        [InlineData("", StrongPassword, StrongPassword, InstitutionMessages.TokenRequired)]
        [InlineData("token", "", "", InstitutionMessages.PasswordRequired)]
        [InlineData("token", "Ab1!", "Ab1!", InstitutionMessages.NewPasswordTooShort)]
        [InlineData("token", "alllowercase1!", "alllowercase1!", InstitutionMessages.NewPasswordWeak)]
        [InlineData("token", StrongPassword, "Other!Pass1", InstitutionMessages.PasswordsDoNotMatch)]
        public void SetPassword_Invalid_AnswersTheRuleMessage(string token, string password, string confirm, string message)
        {
            Assert.Contains(message, Messages(new SetPasswordDTOValidator(), new SetPasswordDTO { Token = token, NewPassword = password, ConfirmPassword = confirm }));
        }

        [Fact]
        public void SetPassword_TokenTooLong_IsRefused()
        {
            Assert.Contains(InstitutionMessages.TokenTooLong, Messages(new SetPasswordDTOValidator(), new SetPasswordDTO { Token = new string('t', PasswordResetLimits.TokenMaxLength + 1), NewPassword = StrongPassword, ConfirmPassword = StrongPassword }));
        }

        [Fact]
        public void ChangePassword_Rules()
        {
            Assert.Empty(Messages(new ChangePasswordDTOValidator(), new ChangePasswordDTO { CurrentPassword = "old", NewPassword = StrongPassword, ConfirmPassword = StrongPassword }));
            Assert.Contains(InstitutionMessages.CurrentPasswordRequired, Messages(new ChangePasswordDTOValidator(), new ChangePasswordDTO { NewPassword = StrongPassword, ConfirmPassword = StrongPassword }));
            Assert.Contains(InstitutionMessages.PasswordsDoNotMatch, Messages(new ChangePasswordDTOValidator(), new ChangePasswordDTO { CurrentPassword = "old", NewPassword = StrongPassword, ConfirmPassword = "x" }));
        }
    }
}
