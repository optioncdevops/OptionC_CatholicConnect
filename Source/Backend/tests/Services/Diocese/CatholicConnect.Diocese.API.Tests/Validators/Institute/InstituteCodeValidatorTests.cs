namespace CatholicConnect.Diocese.API.Tests.Validators.Institute
{
    /// <summary>
    /// Tests for the id rule of <see cref="InstituteDTOValidator"/>: an id starts with a letter or a digit and holds only letters, digits, periods, underscores and hyphens.
    /// </summary>
    public class InstituteCodeValidatorTests
    {
        /// <summary>
        /// An id of letters, digits, periods, underscores and hyphens is accepted; a tag, a space or a symbol is refused with the shared message.
        /// </summary>
        /// <param name="code">The typed id.</param>
        /// <param name="accepted">Whether the id is accepted.</param>
        [Theory]
        [InlineData("CL-001", true)]
        [InlineData("test-1", true)]
        [InlineData("DN_12.A", true)]
        [InlineData("12345", true)]
        [InlineData("<br>", false)]
        [InlineData("<img src=x>", false)]
        [InlineData("DN 12", false)]
        [InlineData("DN@1", false)]
        [InlineData("DN#1", false)]
        [InlineData("-DN1", false)]
        public void Validate_Code_AcceptsOnlyLettersDigitsPeriodsUnderscoresAndHyphens(string code, bool accepted)
        {
            var errors = new InstituteDTOValidator().Validate(new InstituteDTO { Code = code }).Errors;

            Assert.Equal(!accepted, errors.Any(error => error.ErrorMessage == DioceseMessages.CodeTextInvalid.Replace("{PropertyName}", "Code")));
        }

        /// <summary>
        /// An empty id passes this rule: the required rule of the form, or the diocese setting that generates ids, decides whether it may be empty.
        /// </summary>
        [Fact]
        public void Validate_EmptyCode_DoesNotRaiseTheIdFormatMessage()
        {
            var errors = new InstituteDTOValidator().Validate(new InstituteDTO { Code = string.Empty }).Errors;

            Assert.DoesNotContain(errors, error => error.ErrorMessage == DioceseMessages.CodeTextInvalid.Replace("{PropertyName}", "Code"));
        }
    }
}
