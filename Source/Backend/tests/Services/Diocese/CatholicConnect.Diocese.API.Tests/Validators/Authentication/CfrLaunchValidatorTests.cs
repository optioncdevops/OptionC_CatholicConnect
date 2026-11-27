namespace CatholicConnect.Diocese.API.Tests.Validators.Authentication
{
    /// <summary>
    /// Tests for <see cref="CfrLaunchDTOValidator"/>: the launch code is required with a maximum length; the entity-type hint is optional with a maximum length.
    /// </summary>
    public class CfrLaunchValidatorTests
    {
        [Fact]
        public void Validate_CodeOnly_IsValid()
        {
            Assert.True(new CfrLaunchDTOValidator().Validate(new CfrLaunchDTO { Code = "abc" }).IsValid);
        }

        [Fact]
        public void Validate_CodeAndHint_IsValid()
        {
            Assert.True(new CfrLaunchDTOValidator().Validate(new CfrLaunchDTO { Code = "abc", EntityType = "diocese" }).IsValid);
        }

        [Theory]
        [InlineData("")]
        [InlineData("   ")]
        public void Validate_MissingCode_FailsWithLaunchCodeRequired(string code)
        {
            var result = new CfrLaunchDTOValidator().Validate(new CfrLaunchDTO { Code = code });

            Assert.Equal(DioceseMessages.LaunchCodeRequired, Assert.Single(result.Errors).ErrorMessage);
        }

        [Fact]
        public void Validate_CodeAtTheLimit_IsValidAndOneOverFails()
        {
            Assert.True(new CfrLaunchDTOValidator().Validate(new CfrLaunchDTO { Code = new string('a', AuthenticationLimits.LaunchCodeMaxLength) }).IsValid);

            var result = new CfrLaunchDTOValidator().Validate(new CfrLaunchDTO { Code = new string('a', AuthenticationLimits.LaunchCodeMaxLength + 1) });

            Assert.Equal(DioceseMessages.LaunchCodeTooLong, Assert.Single(result.Errors).ErrorMessage);
        }

        [Fact]
        public void Validate_HintOverTheLimit_FailsWithEntityTypeTooLong()
        {
            var result = new CfrLaunchDTOValidator().Validate(new CfrLaunchDTO { Code = "abc", EntityType = new string('a', AuthenticationLimits.LaunchEntityTypeMaxLength + 1) });

            Assert.Equal(DioceseMessages.LaunchEntityTypeTooLong, Assert.Single(result.Errors).ErrorMessage);
        }
    }
}
