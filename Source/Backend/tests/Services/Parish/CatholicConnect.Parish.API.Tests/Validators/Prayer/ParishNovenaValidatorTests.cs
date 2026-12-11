namespace CatholicConnect.Parish.API.Tests.Validators.Prayer
{
    /// <summary>
    /// Tests for the staff novena validators: the title, the dates and their span, the prayer, the texts and the sort whitelist.
    /// </summary>
    public class ParishNovenaValidatorTests
    {
        /// <summary>Creates a valid novena.</summary>
        /// <returns>The novena.</returns>
        private static ParishNovenaDTO Valid()
        {
            return new ParishNovenaDTO { Title = "Immaculate Conception", StartDate = new DateTime(2026, 11, 30), EndDate = new DateTime(2026, 12, 8), Prayer = "O Mary" };
        }

        /// <summary>A complete novena passes, new or changed.</summary>
        [Fact]
        public void ACompleteNovena_Passes()
        {
            var changed = Valid();
            changed.Id = 2;

            Assert.True(new ParishNovenaDTOValidator().Validate(Valid()).IsValid);
            Assert.True(new ParishNovenaDTOValidator().Validate(changed).IsValid);
        }

        /// <summary>A negative identifier is refused with the not-found message.</summary>
        [Fact]
        public void ANegativeId_IsRefused()
        {
            var input = Valid();
            input.Id = -1;

            Assert.Equal([ParishMessages.ParishNovenaNotFound], new ParishNovenaDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage));
        }

        /// <summary>The title and the prayer are required and bounded.</summary>
        [Fact]
        public void TitleAndPrayer_AreRequiredAndBounded()
        {
            var empty = Valid();
            empty.Title = string.Empty;
            empty.Prayer = string.Empty;
            var tooLong = Valid();
            tooLong.Title = new string('a', PrayerContentLimits.ShortTitleMaxLength + 1);
            tooLong.Prayer = new string('a', PrayerContentLimits.PrayerMaxLength + 1);

            Assert.Equal([ParishMessages.ContentTitleRequired, ParishMessages.NovenaPrayerRequired], new ParishNovenaDTOValidator().Validate(empty).Errors.Select(error => error.ErrorMessage));
            Assert.Equal([ParishMessages.ContentShortTitleTooLong, ParishMessages.NovenaPrayerTooLong], new ParishNovenaDTOValidator().Validate(tooLong).Errors.Select(error => error.ErrorMessage));
        }

        /// <summary>The note and the feast note are bounded by their columns.</summary>
        [Fact]
        public void Notes_AreBounded()
        {
            var input = Valid();
            input.Note = new string('a', PrayerContentLimits.NoteMaxLength + 1);
            input.FeastNote = new string('a', PrayerContentLimits.FeastNoteMaxLength + 1);

            Assert.Equal([ParishMessages.NovenaNoteTooLong, ParishMessages.NovenaFeastNoteTooLong], new ParishNovenaDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage));
        }

        /// <summary>Both dates are required, the end is not before the start and the span stays under 60 days.</summary>
        [Fact]
        public void Dates_AreRequired_InOrder_AndShortEnough()
        {
            var none = Valid();
            none.StartDate = null;
            none.EndDate = null;
            var reversed = Valid();
            reversed.EndDate = new DateTime(2026, 11, 1);
            var longest = Valid();
            longest.EndDate = longest.StartDate!.Value.AddDays(PrayerContentLimits.NovenaMaxSpanDays);
            var tooLong = Valid();
            tooLong.EndDate = tooLong.StartDate!.Value.AddDays(PrayerContentLimits.NovenaMaxSpanDays + 1);

            Assert.Equal([ParishMessages.ContentStartDateRequired, ParishMessages.ContentEndDateRequired], new ParishNovenaDTOValidator().Validate(none).Errors.Select(error => error.ErrorMessage));
            Assert.Equal([ParishMessages.ContentEndBeforeStart], new ParishNovenaDTOValidator().Validate(reversed).Errors.Select(error => error.ErrorMessage));
            Assert.True(new ParishNovenaDTOValidator().Validate(longest).IsValid);
            Assert.Equal([ParishMessages.NovenaTooLong], new ParishNovenaDTOValidator().Validate(tooLong).Errors.Select(error => error.ErrorMessage));
        }

        /// <summary>The list sorts by the whitelist or by nothing.</summary>
        [Fact]
        public void Query_SortsByTheWhitelistOnly()
        {
            var validator = new ParishNovenaQueryDTOValidator();

            Assert.True(validator.Validate(new ParishNovenaQueryDTO()).IsValid);
            Assert.True(validator.Validate(new ParishNovenaQueryDTO { SortBy = PrayerContentLimits.SortByTitle }).IsValid);
            Assert.Equal([ValidationMessages.SortByInvalid], validator.Validate(new ParishNovenaQueryDTO { SortBy = "Prayer" }).Errors.Select(error => error.ErrorMessage));
        }
    }
}
