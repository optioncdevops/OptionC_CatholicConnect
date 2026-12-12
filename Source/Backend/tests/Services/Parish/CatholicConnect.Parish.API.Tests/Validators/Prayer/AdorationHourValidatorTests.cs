namespace CatholicConnect.Parish.API.Tests.Validators.Prayer
{
    /// <summary>
    /// Tests for the adoration hour validators: the day, the start hour, the optional end hour, the location and the sort whitelist.
    /// </summary>
    public class AdorationHourValidatorTests
    {
        /// <summary>Creates a valid single hour.</summary>
        /// <returns>The hour.</returns>
        private static AdorationHourDTO Valid()
        {
            return new AdorationHourDTO { Date = new DateTime(2026, 12, 11), StartHour = 9 };
        }

        /// <summary>A single hour and a range pass.</summary>
        [Fact]
        public void ASingleHourAndARange_Pass()
        {
            var validator = new AdorationHourDTOValidator();
            var range = Valid();
            range.EndHour = 17;
            var sameHour = Valid();
            sameHour.EndHour = 9;

            Assert.True(validator.Validate(Valid()).IsValid);
            Assert.True(validator.Validate(range).IsValid);
            Assert.True(validator.Validate(sameHour).IsValid);
        }

        /// <summary>A negative identifier is refused and a missing day is refused.</summary>
        [Fact]
        public void ANegativeIdAndAMissingDay_AreRefused()
        {
            var validator = new AdorationHourDTOValidator();
            var negative = Valid();
            negative.Id = -2;
            var noDay = Valid();
            noDay.Date = null;

            Assert.Equal([ParishMessages.AdorationHourNotFound], validator.Validate(negative).Errors.Select(error => error.ErrorMessage));
            Assert.Equal([ParishMessages.AdorationDayRequired], validator.Validate(noDay).Errors.Select(error => error.ErrorMessage));
        }

        /// <summary>The start hour is 0 to 23.</summary>
        /// <param name="hour">The start hour.</param>
        /// <param name="valid">Whether it passes.</param>
        [Theory]
        [InlineData(-1, false)]
        [InlineData(0, true)]
        [InlineData(23, true)]
        [InlineData(24, false)]
        public void StartHour_IsZeroToTwentyThree(int hour, bool valid)
        {
            var input = Valid();
            input.StartHour = hour;

            Assert.Equal(valid, new AdorationHourDTOValidator().Validate(input).IsValid);
        }

        /// <summary>The end hour is from the start hour to 23.</summary>
        /// <param name="end">The end hour.</param>
        /// <param name="valid">Whether it passes.</param>
        [Theory]
        [InlineData(8, false)]
        [InlineData(9, true)]
        [InlineData(23, true)]
        [InlineData(24, false)]
        public void EndHour_IsFromTheStartHourToTwentyThree(int end, bool valid)
        {
            var input = Valid();
            input.EndHour = end;

            Assert.Equal(valid, new AdorationHourDTOValidator().Validate(input).IsValid);
        }

        /// <summary>The location is bounded by its column.</summary>
        [Fact]
        public void Location_IsBounded()
        {
            var tooLong = Valid();
            tooLong.Location = new string('a', PrayerContentLimits.LocationMaxLength + 1);
            var atLimit = Valid();
            atLimit.Location = new string('a', PrayerContentLimits.LocationMaxLength);

            Assert.Equal([ParishMessages.AdorationLocationTooLong], new AdorationHourDTOValidator().Validate(tooLong).Errors.Select(error => error.ErrorMessage));
            Assert.True(new AdorationHourDTOValidator().Validate(atLimit).IsValid);
        }

        /// <summary>The list sorts by the whitelist or by nothing.</summary>
        [Fact]
        public void Query_SortsByTheWhitelistOnly()
        {
            var validator = new AdorationHourQueryDTOValidator();

            Assert.True(validator.Validate(new AdorationHourQueryDTO()).IsValid);
            Assert.True(validator.Validate(new AdorationHourQueryDTO { SortBy = PrayerContentLimits.SortByDate }).IsValid);
            Assert.True(validator.Validate(new AdorationHourQueryDTO { SortBy = PrayerContentLimits.SortByHour }).IsValid);
            Assert.Equal([ValidationMessages.SortByInvalid], validator.Validate(new AdorationHourQueryDTO { SortBy = "Location" }).Errors.Select(error => error.ErrorMessage));
        }
    }
}
