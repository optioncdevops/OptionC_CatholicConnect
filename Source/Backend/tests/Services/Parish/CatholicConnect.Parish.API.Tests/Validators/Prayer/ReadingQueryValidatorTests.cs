namespace CatholicConnect.Parish.API.Tests.Validators.Prayer
{
    /// <summary>
    /// Tests for ReadingQueryDTOValidator: the date is optional and, when given, a real yyyy-MM-dd date.
    /// </summary>
    public class ReadingQueryValidatorTests
    {
        /// <summary>No date and a real date pass.</summary>
        [Fact]
        public void NoDateAndARealDate_Pass()
        {
            var validator = new ReadingQueryDTOValidator();

            Assert.True(validator.Validate(new ReadingQueryDTO()).IsValid);
            Assert.True(validator.Validate(new ReadingQueryDTO { Date = string.Empty }).IsValid);
            Assert.True(validator.Validate(new ReadingQueryDTO { Date = "2026-12-11" }).IsValid);
        }

        /// <summary>A wrong format or an impossible date is refused with the catalog text.</summary>
        /// <param name="date">The date.</param>
        [Theory]
        [InlineData("11/12/2026")]
        [InlineData("2026-13-01")]
        [InlineData("2026-02-30")]
        [InlineData("today")]
        public void ABadDate_IsRefused(string date)
        {
            var result = new ReadingQueryDTOValidator().Validate(new ReadingQueryDTO { Date = date });

            Assert.False(result.IsValid);
            Assert.Equal(ParishMessages.ReadingDateInvalid, Assert.Single(result.Errors).ErrorMessage);
        }
    }
}
