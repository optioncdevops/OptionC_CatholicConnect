namespace CatholicConnect.Parish.API.Tests.Validators.Prayer
{
    /// <summary>
    /// Tests for CandleDTOValidator: the intention is optional and fits its column limit.
    /// </summary>
    public class CandleValidatorTests
    {
        /// <summary>An empty intention and one at the limit pass; one above the limit gives its message.</summary>
        [Fact]
        public void Intention_IsOptionalAndLimited()
        {
            var validator = new CandleDTOValidator();

            Assert.True(validator.Validate(new CandleDTO()).IsValid);
            Assert.True(validator.Validate(new CandleDTO { Intention = new string('a', PrayerTodayLimits.CandleIntentionMaxLength) }).IsValid);
            Assert.Equal([ParishMessages.CandleIntentionTooLong], validator.Validate(new CandleDTO { Intention = new string('a', PrayerTodayLimits.CandleIntentionMaxLength + 1) }).Errors.Select(error => error.ErrorMessage));
        }
    }
}
