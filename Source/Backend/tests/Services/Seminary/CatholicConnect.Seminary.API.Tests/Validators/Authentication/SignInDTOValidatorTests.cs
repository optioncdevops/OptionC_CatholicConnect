namespace CatholicConnect.Seminary.API.Tests.Validators.Authentication
{
    /// <summary>
    /// Tests for <see cref="SignInDTOValidator"/>: a valid form passes, and each failing rule answers its message.
    /// </summary>
    public class SignInDTOValidatorTests
    {
        private readonly SignInDTOValidator _validator = new();

        [Fact]
        public void Validate_ValidForm_Passes()
        {
            Assert.True(_validator.Validate(new SignInDTO { Email = "john@example.org", Password = "x" }).IsValid);
        }

        [Theory]
        [InlineData("", "x", "Email Is Required.")]
        [InlineData("not-an-email", "x", "Email Is Not Valid.")]
        [InlineData("john@example.org", "", "Password Is Required.")]
        public void Validate_FailingRule_AnswersItsMessage(string email, string password, string message)
        {
            var result = _validator.Validate(new SignInDTO { Email = email, Password = password });

            Assert.Contains(message, result.Errors.Select(error => error.ErrorMessage));
        }

        [Fact]
        public void Validate_EmailTooLong_AnswersItsMessage()
        {
            var result = _validator.Validate(new SignInDTO { Email = new string('a', AuthenticationLimits.EmailMaxLength) + "@example.org", Password = "x" });

            Assert.Contains(SeminaryMessages.EmailTooLong, result.Errors.Select(error => error.ErrorMessage));
        }

        [Fact]
        public void Validate_PasswordTooLong_AnswersItsMessage()
        {
            var result = _validator.Validate(new SignInDTO { Email = "john@example.org", Password = new string('a', AuthenticationLimits.PasswordMaxLength + 1) });

            Assert.Contains(SeminaryMessages.PasswordTooLong, result.Errors.Select(error => error.ErrorMessage));
        }
    }
}
