namespace CatholicConnect.JobPortal.API.Tests.Validators.Authentication
{
    /// <summary>
    /// Tests for <see cref="CfrLaunchDTOValidator"/>: the launch code is required and at most AuthenticationLimits.LaunchCodeMaxLength characters.
    /// </summary>
    public class CfrLaunchDTOValidatorTests
    {
        private readonly CfrLaunchDTOValidator _validator = new();

        [Fact]
        public void Validate_CodePresent_IsValid()
        {
            Assert.True(_validator.Validate(new CfrLaunchDTO { Code = new string('a', AuthenticationLimits.LaunchCodeMaxLength) }).IsValid);
        }

        [Theory]
        [InlineData("")]
        [InlineData("   ")]
        public void Validate_CodeMissing_FailsWithTheRequiredMessage(string code)
        {
            var result = _validator.Validate(new CfrLaunchDTO { Code = code });

            Assert.Equal(JobPortalMessages.LaunchCodeRequired, Assert.Single(result.Errors).ErrorMessage);
        }

        [Fact]
        public void Validate_CodeTooLong_FailsWithTheLengthMessage()
        {
            var result = _validator.Validate(new CfrLaunchDTO { Code = new string('a', AuthenticationLimits.LaunchCodeMaxLength + 1) });

            Assert.Equal(JobPortalMessages.LaunchCodeTooLong, Assert.Single(result.Errors).ErrorMessage);
        }
    }
}
