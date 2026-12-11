namespace CatholicConnect.Parish.API.Tests.Validators.Prayer
{
    /// <summary>
    /// Tests for the staff reading validators: the date, the kind, the reference, the texts and the sort whitelist.
    /// </summary>
    public class ParishDailyReadingValidatorTests
    {
        /// <summary>Creates a valid reading.</summary>
        /// <returns>The reading.</returns>
        private static ParishDailyReadingDTO Valid()
        {
            return new ParishDailyReadingDTO { ReadingDate = new DateTime(2026, 12, 10), Kind = 5, Reference = "Luke 1:26-38" };
        }

        /// <summary>A complete reading passes, new or changed.</summary>
        [Fact]
        public void ACompleteReading_Passes()
        {
            var changed = Valid();
            changed.Id = 4;

            Assert.True(new ParishDailyReadingDTOValidator().Validate(Valid()).IsValid);
            Assert.True(new ParishDailyReadingDTOValidator().Validate(changed).IsValid);
        }

        /// <summary>A negative identifier is refused with the not-found message.</summary>
        [Fact]
        public void ANegativeId_IsRefused()
        {
            var input = Valid();
            input.Id = -1;

            Assert.Equal([ParishMessages.ParishDailyReadingNotFound], new ParishDailyReadingDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage));
        }

        /// <summary>The kind is 1 to 5.</summary>
        /// <param name="kind">The kind.</param>
        /// <param name="valid">Whether it passes.</param>
        [Theory]
        [InlineData(0, false)]
        [InlineData(1, true)]
        [InlineData(5, true)]
        [InlineData(6, false)]
        public void Kind_IsOneToFive(int kind, bool valid)
        {
            var input = Valid();
            input.Kind = kind;

            Assert.Equal(valid, new ParishDailyReadingDTOValidator().Validate(input).IsValid);
        }

        /// <summary>The date and the reference are required.</summary>
        [Fact]
        public void DateAndReference_AreRequired()
        {
            var input = Valid();
            input.ReadingDate = null;
            input.Reference = string.Empty;

            Assert.Equal([ParishMessages.ContentDateRequired, ParishMessages.ContentReferenceRequired], new ParishDailyReadingDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage));
        }

        /// <summary>The texts are bounded by their columns.</summary>
        [Fact]
        public void Texts_AreBoundedByTheirColumns()
        {
            var input = Valid();
            input.Reference = new string('a', PrayerContentLimits.ReferenceMaxLength + 1);
            input.Summary = new string('a', PrayerContentLimits.SummaryMaxLength + 1);
            input.Text = new string('a', PrayerContentLimits.ReadingTextMaxLength + 1);
            input.TextNote = new string('a', PrayerContentLimits.TextNoteMaxLength + 1);

            Assert.Equal([ParishMessages.ContentReferenceTooLong, ParishMessages.ContentSummaryTooLong, ParishMessages.ReadingTextTooLong, ParishMessages.ReadingTextNoteTooLong], new ParishDailyReadingDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage));
        }

        /// <summary>The list sorts by the whitelist or by nothing.</summary>
        [Fact]
        public void Query_SortsByTheWhitelistOnly()
        {
            var validator = new ParishDailyReadingQueryDTOValidator();

            Assert.True(validator.Validate(new ParishDailyReadingQueryDTO()).IsValid);
            Assert.True(validator.Validate(new ParishDailyReadingQueryDTO { SortBy = PrayerContentLimits.SortByDate }).IsValid);
            Assert.True(validator.Validate(new ParishDailyReadingQueryDTO { SortBy = PrayerContentLimits.SortByReference }).IsValid);
            Assert.Equal([ValidationMessages.SortByInvalid], validator.Validate(new ParishDailyReadingQueryDTO { SortBy = "Text" }).Errors.Select(error => error.ErrorMessage));
        }
    }
}
