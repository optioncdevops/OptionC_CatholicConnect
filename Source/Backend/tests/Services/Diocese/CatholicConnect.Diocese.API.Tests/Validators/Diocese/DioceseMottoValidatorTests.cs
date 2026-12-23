namespace CatholicConnect.Diocese.API.Tests.Validators.Diocese
{
    /// <summary>
    /// Tests for the motto limit of <see cref="DioceseDTOValidator"/>: at most 255 characters (the size of dbo.Diocese.Motto since script 945).
    /// </summary>
    public class DioceseMottoValidatorTests
    {
        /// <summary>
        /// A motto of exactly the limit passes, and one character more is refused with its message.
        /// </summary>
        /// <param name="length">The number of characters.</param>
        /// <param name="accepted">Whether the motto is accepted.</param>
        [Theory]
        [InlineData(0, true)]
        [InlineData(50, true)]
        [InlineData(255, true)]
        [InlineData(256, false)]
        public void Validate_Motto_AllowsAtMost255Characters(int length, bool accepted)
        {
            var errors = new DioceseDTOValidator().Validate(new DioceseDTO { Motto = new string('a', length) }).Errors;

            Assert.Equal(!accepted, errors.Any(error => error.ErrorMessage == DioceseMessages.MottoTooLong));
        }
    }
}
