namespace CatholicConnect.Diocese.API.Tests.Validators.LegacyDiocese
{
    /// <summary>
    /// Tests for <see cref="LegacyForwardDTOValidator"/>: the legacy controller and action are required, at most LegacyDioceseLimits.NameMaxLength
    /// characters, and letters and digits only.
    /// </summary>
    public class LegacyForwardDTOValidatorTests
    {
        private static string[] Messages(string controller, string action)
        {
            return [.. new LegacyForwardDTOValidator().Validate(new LegacyForwardDTO { LegacyController = controller, LegacyAction = action }).Errors.Select(error => error.ErrorMessage)];
        }

        [Fact]
        public void Valid_PassesWithoutErrors()
        {
            Assert.Empty(Messages("CatholicSchool", "GetEnrollmentChartData"));
        }

        [Fact]
        public void Empty_NamesAreRequired()
        {
            Assert.Equal([DioceseMessages.LegacyControllerRequired, DioceseMessages.LegacyActionRequired], Messages(string.Empty, string.Empty));
        }

        [Theory]
        [InlineData("..")]
        [InlineData("Auth%2FLogin")]
        [InlineData("Catholic School")]
        [InlineData("Reports?x=1")]
        [InlineData("a/b")]
        public void NotAPlainName_IsRefused(string name)
        {
            Assert.Equal([DioceseMessages.LegacyEndpointNotAvailable, DioceseMessages.LegacyEndpointNotAvailable], Messages(name, name));
        }

        [Fact]
        public void TooLong_IsRefused()
        {
            string name = new('A', LegacyDioceseLimits.NameMaxLength + 1);

            Assert.Contains(DioceseMessages.LegacyEndpointNotAvailable, Messages(name, "GetList"));
            Assert.Empty(Messages(new string('A', LegacyDioceseLimits.NameMaxLength), "GetList"));
        }
    }
}
