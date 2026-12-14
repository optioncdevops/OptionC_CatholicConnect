namespace CatholicConnect.Parish.API.Tests.Validators.Prayer
{
    /// <summary>
    /// Tests for the journal validators: the entry is required and fits its column limit; the query takes the shared paging rules.
    /// </summary>
    public class JournalValidatorTests
    {
        /// <summary>An entry passes at the limit and gives its message when empty, blank or one above the limit.</summary>
        [Fact]
        public void Entry_IsRequiredAndLimited()
        {
            var validator = new JournalEntryDTOValidator();

            Assert.True(validator.Validate(new JournalEntryDTO { Entry = new string('a', PrayerTodayLimits.JournalEntryMaxLength) }).IsValid);
            Assert.Equal([ParishMessages.JournalEntryRequired], validator.Validate(new JournalEntryDTO { Entry = string.Empty }).Errors.Select(error => error.ErrorMessage));
            Assert.Equal([ParishMessages.JournalEntryRequired], validator.Validate(new JournalEntryDTO { Entry = "   " }).Errors.Select(error => error.ErrorMessage));
            Assert.Equal([ParishMessages.JournalEntryTooLong], validator.Validate(new JournalEntryDTO { Entry = new string('a', PrayerTodayLimits.JournalEntryMaxLength + 1) }).Errors.Select(error => error.ErrorMessage));
        }

        /// <summary>The query takes the shared paging rules.</summary>
        [Fact]
        public void Query_AppliesThePaging()
        {
            var validator = new JournalQueryDTOValidator();

            Assert.True(validator.Validate(new JournalQueryDTO()).IsValid);
            Assert.False(validator.Validate(new JournalQueryDTO { PageNumber = 0 }).IsValid);
        }
    }
}
