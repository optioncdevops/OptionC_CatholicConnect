namespace CatholicConnect.Parish.API.Tests.Validators.Prayer
{
    /// <summary>
    /// Tests for AdorationDTOValidator: the hour is named.
    /// </summary>
    public class AdorationValidatorTests
    {
        /// <summary>A positive identifier passes; zero and a negative one give the not-found message.</summary>
        [Fact]
        public void Hour_NeedsAPositiveId()
        {
            var validator = new AdorationDTOValidator();

            Assert.True(validator.Validate(new AdorationDTO { Id = 1 }).IsValid);
            Assert.Equal([ParishMessages.AdorationHourNotFound], validator.Validate(new AdorationDTO { Id = 0 }).Errors.Select(error => error.ErrorMessage));
            Assert.False(validator.Validate(new AdorationDTO { Id = -4 }).IsValid);
        }
    }
}
