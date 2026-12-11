namespace CatholicConnect.Parish.API.Tests.Validators.Prayer
{
    /// <summary>
    /// Tests for the novena validators: the join form needs a novena, accepts an empty or a valid reminder time and an intention up to its column limit; the day body needs
    /// a positive novena and day; the query takes the shared paging rules.
    /// </summary>
    public class NovenaValidatorTests
    {
        /// <summary>A valid join form with no reminder and no intention, and a full one, pass.</summary>
        [Fact]
        public void ValidJoinForms_Pass()
        {
            var validator = new NovenaJoinDTOValidator();

            Assert.True(validator.Validate(new NovenaJoinDTO { Id = 1 }).IsValid);
            Assert.True(validator.Validate(new NovenaJoinDTO { Id = 1, ReminderTime = "19:00", Intention = new string('a', NovenaLimits.IntentionMaxLength) }).IsValid);
            Assert.True(validator.Validate(new NovenaJoinDTO { Id = 1, ReminderTime = "07:05:30" }).IsValid);
        }

        /// <summary>A missing novena gives its message.</summary>
        [Fact]
        public void JoinForm_WithoutANovena_GivesTheMessage()
        {
            var errors = new NovenaJoinDTOValidator().Validate(new NovenaJoinDTO { Id = 0 }).Errors.Select(error => error.ErrorMessage);

            Assert.Equal([ParishMessages.NovenaInvalid], errors);
        }

        /// <summary>A reminder that is not a time of day gives its message.</summary>
        /// <param name="reminder">The reminder text.</param>
        [Theory]
        [InlineData("24:00")]
        [InlineData("7:00")]
        [InlineData("19:60")]
        [InlineData("noon")]
        public void JoinForm_WithABadReminder_GivesTheMessage(string reminder)
        {
            var errors = new NovenaJoinDTOValidator().Validate(new NovenaJoinDTO { Id = 1, ReminderTime = reminder }).Errors.Select(error => error.ErrorMessage);

            Assert.Equal([ParishMessages.NovenaReminderInvalid], errors);
        }

        /// <summary>An intention one above its limit gives its message.</summary>
        [Fact]
        public void JoinForm_WithATooLongIntention_GivesTheMessage()
        {
            var errors = new NovenaJoinDTOValidator().Validate(new NovenaJoinDTO { Id = 1, Intention = new string('a', NovenaLimits.IntentionMaxLength + 1) }).Errors.Select(error => error.ErrorMessage);

            Assert.Equal([ParishMessages.NovenaIntentionTooLong], errors);
        }

        /// <summary>The day body needs a positive novena and day.</summary>
        [Fact]
        public void DayBody_NeedsAPositiveNovenaAndDay()
        {
            var validator = new NovenaDayDTOValidator();

            Assert.True(validator.Validate(new NovenaDayDTO { Id = 1, DayNo = 1 }).IsValid);
            Assert.Equal([ParishMessages.NovenaInvalid], validator.Validate(new NovenaDayDTO { Id = 0, DayNo = 1 }).Errors.Select(error => error.ErrorMessage));
            Assert.Equal([ParishMessages.NovenaDayInvalid], validator.Validate(new NovenaDayDTO { Id = 1, DayNo = 0 }).Errors.Select(error => error.ErrorMessage));
        }

        /// <summary>The query takes the shared paging rules.</summary>
        [Fact]
        public void Query_AppliesThePaging()
        {
            var validator = new NovenaQueryDTOValidator();

            Assert.True(validator.Validate(new NovenaQueryDTO()).IsValid);
            Assert.False(validator.Validate(new NovenaQueryDTO { PageNumber = 0 }).IsValid);
        }
    }
}
