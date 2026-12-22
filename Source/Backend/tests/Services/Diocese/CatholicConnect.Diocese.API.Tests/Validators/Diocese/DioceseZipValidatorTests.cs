namespace CatholicConnect.Diocese.API.Tests.Validators.Diocese
{
    /// <summary>
    /// Tests for the zip code rule of <see cref="DioceseDTOValidator"/>: a zip code that cannot exist (five zeros, or a ZIP+4 add-on of four zeros) is refused; the format rule is unchanged.
    /// </summary>
    public class DioceseZipValidatorTests
    {
        /// <summary>
        /// A possible zip code raises no message of the impossible-zip rule; five zeros and a zero add-on raise it.
        /// </summary>
        /// <param name="zip">The typed zip code.</param>
        /// <param name="refused">Whether the impossible-zip message is expected.</param>
        [Theory]
        [InlineData("45202", false)]
        [InlineData("45202-1234", false)]
        [InlineData("00501", false)]
        [InlineData("00000", true)]
        [InlineData("00000-0000", true)]
        [InlineData("00000-1234", true)]
        [InlineData("45202-0000", true)]
        public void Validate_ZipCode_RefusesFiveZerosAndAZeroAddOn(string zip, bool refused)
        {
            var errors = new DioceseDTOValidator().Validate(new DioceseDTO { ZipCode = zip }).Errors;

            Assert.Equal(refused, errors.Any(error => error.PropertyName == nameof(DioceseDTO.ZipCode) && error.ErrorMessage == DioceseMessages.ZipCodeImpossible));
        }
    }
}
