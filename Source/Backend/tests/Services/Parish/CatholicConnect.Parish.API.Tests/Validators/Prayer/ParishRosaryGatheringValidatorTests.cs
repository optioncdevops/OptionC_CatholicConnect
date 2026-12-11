namespace CatholicConnect.Parish.API.Tests.Validators.Prayer
{
    /// <summary>
    /// Tests for the rosary gathering validators: the title, the texts, the sort order and the sort whitelist.
    /// </summary>
    public class ParishRosaryGatheringValidatorTests
    {
        /// <summary>Creates a valid gathering.</summary>
        /// <returns>The gathering.</returns>
        private static ParishRosaryGatheringDTO Valid()
        {
            return new ParishRosaryGatheringDTO { Title = "Rosary before morning Mass", WhenText = "Mon–Sat · 7:30 AM", Tag = "Daily" };
        }

        /// <summary>A complete gathering passes, new or changed, and a negative identifier is refused.</summary>
        [Fact]
        public void ACompleteGathering_Passes_AndANegativeIdIsRefused()
        {
            var validator = new ParishRosaryGatheringDTOValidator();
            var changed = Valid();
            changed.Id = 3;
            var negative = Valid();
            negative.Id = -1;

            Assert.True(validator.Validate(Valid()).IsValid);
            Assert.True(validator.Validate(changed).IsValid);
            Assert.Equal([ParishMessages.ParishRosaryGatheringNotFound], validator.Validate(negative).Errors.Select(error => error.ErrorMessage));
        }

        /// <summary>The title is required and bounded.</summary>
        [Fact]
        public void Title_IsRequiredAndBounded()
        {
            var validator = new ParishRosaryGatheringDTOValidator();
            var empty = Valid();
            empty.Title = string.Empty;
            var tooLong = Valid();
            tooLong.Title = new string('a', PrayerContentLimits.ShortTitleMaxLength + 1);

            Assert.Equal([ParishMessages.ContentTitleRequired], validator.Validate(empty).Errors.Select(error => error.ErrorMessage));
            Assert.Equal([ParishMessages.ContentShortTitleTooLong], validator.Validate(tooLong).Errors.Select(error => error.ErrorMessage));
        }

        /// <summary>The schedule, the tag and the sort order are bounded by their columns.</summary>
        [Fact]
        public void ScheduleTagAndOrder_AreBounded()
        {
            var input = Valid();
            input.WhenText = new string('a', PrayerContentLimits.GatheringWhenMaxLength + 1);
            input.Tag = new string('a', PrayerContentLimits.GatheringTagMaxLength + 1);
            input.SortOrder = short.MaxValue + 1;

            Assert.Equal([ParishMessages.GatheringWhenTooLong, ParishMessages.GatheringTagTooLong, ParishMessages.ContentSortOrderInvalid], new ParishRosaryGatheringDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage));
        }

        /// <summary>The list sorts by the whitelist or by nothing.</summary>
        [Fact]
        public void Query_SortsByTheWhitelistOnly()
        {
            var validator = new ParishRosaryGatheringQueryDTOValidator();

            Assert.True(validator.Validate(new ParishRosaryGatheringQueryDTO()).IsValid);
            Assert.True(validator.Validate(new ParishRosaryGatheringQueryDTO { SortBy = PrayerContentLimits.SortBySortOrder }).IsValid);
            Assert.Equal([ValidationMessages.SortByInvalid], validator.Validate(new ParishRosaryGatheringQueryDTO { SortBy = "Tag" }).Errors.Select(error => error.ErrorMessage));
        }
    }
}
