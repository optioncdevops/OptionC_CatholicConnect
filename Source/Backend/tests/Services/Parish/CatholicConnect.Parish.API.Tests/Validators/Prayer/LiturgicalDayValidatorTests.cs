namespace CatholicConnect.Parish.API.Tests.Validators.Prayer
{
    /// <summary>
    /// Tests for the staff liturgical day validators: the date, the title, the texts and the sort whitelist.
    /// </summary>
    public class LiturgicalDayValidatorTests
    {
        /// <summary>Creates a valid liturgical day.</summary>
        /// <returns>The day.</returns>
        private static LiturgicalDayDTO Valid()
        {
            return new LiturgicalDayDTO { DayDate = new DateTime(2026, 12, 8), Title = "Immaculate Conception" };
        }

        /// <summary>A complete day passes, new or changed.</summary>
        [Fact]
        public void ACompleteDay_Passes()
        {
            var changed = Valid();
            changed.Id = 2;

            Assert.True(new LiturgicalDayDTOValidator().Validate(Valid()).IsValid);
            Assert.True(new LiturgicalDayDTOValidator().Validate(changed).IsValid);
        }

        /// <summary>A negative identifier is refused with the not-found message.</summary>
        [Fact]
        public void ANegativeId_IsRefused()
        {
            var input = Valid();
            input.Id = -1;

            Assert.Equal([ParishMessages.LiturgicalDayNotFound], new LiturgicalDayDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage));
        }

        /// <summary>The date and the title are required, the title is bounded.</summary>
        [Fact]
        public void DateAndTitle_AreChecked()
        {
            var empty = Valid();
            empty.DayDate = null;
            empty.Title = string.Empty;
            var tooLong = Valid();
            tooLong.Title = new string('a', PrayerContentLimits.TitleMaxLength + 1);

            Assert.Equal([ParishMessages.ContentDateRequired, ParishMessages.ContentTitleRequired], new LiturgicalDayDTOValidator().Validate(empty).Errors.Select(error => error.ErrorMessage));
            Assert.Equal([ParishMessages.ContentTitleTooLong], new LiturgicalDayDTOValidator().Validate(tooLong).Errors.Select(error => error.ErrorMessage));
        }

        /// <summary>The other texts are bounded by their columns.</summary>
        [Fact]
        public void Texts_AreBoundedByTheirColumns()
        {
            var input = Valid();
            input.ShortName = new string('a', PrayerContentLimits.ShortNameMaxLength + 1);
            input.Season = new string('a', PrayerContentLimits.SeasonMaxLength + 1);
            input.Colour = new string('a', PrayerContentLimits.ColourMaxLength + 1);
            input.Quote = new string('a', PrayerContentLimits.QuoteMaxLength + 1);
            input.QuoteSource = new string('a', PrayerContentLimits.QuoteSourceMaxLength + 1);
            input.Details = new string('a', PrayerContentLimits.DetailsMaxLength + 1);

            Assert.Equal(
                [ParishMessages.LiturgicalShortNameTooLong, ParishMessages.LiturgicalSeasonTooLong, ParishMessages.LiturgicalColourTooLong, ParishMessages.LiturgicalQuoteTooLong, ParishMessages.LiturgicalQuoteSourceTooLong, ParishMessages.LiturgicalDetailsTooLong],
                new LiturgicalDayDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage));
        }

        /// <summary>The list sorts by the whitelist or by nothing.</summary>
        [Fact]
        public void Query_SortsByTheWhitelistOnly()
        {
            var validator = new LiturgicalDayQueryDTOValidator();

            Assert.True(validator.Validate(new LiturgicalDayQueryDTO()).IsValid);
            Assert.True(validator.Validate(new LiturgicalDayQueryDTO { SortBy = PrayerContentLimits.SortByDate }).IsValid);
            Assert.Equal([ValidationMessages.SortByInvalid], validator.Validate(new LiturgicalDayQueryDTO { SortBy = "Quote" }).Errors.Select(error => error.ErrorMessage));
        }
    }
}
