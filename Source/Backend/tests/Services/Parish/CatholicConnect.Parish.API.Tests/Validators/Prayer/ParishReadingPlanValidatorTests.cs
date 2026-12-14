namespace CatholicConnect.Parish.API.Tests.Validators.Prayer
{
    /// <summary>
    /// Tests for the staff reading plan validators: the title, the dates, the passages and the sort whitelist.
    /// </summary>
    public class ParishReadingPlanValidatorTests
    {
        /// <summary>Creates a valid plan.</summary>
        /// <returns>The plan.</returns>
        private static ParishReadingPlanDTO Valid()
        {
            return new ParishReadingPlanDTO { Title = "Advent", StartDate = new DateTime(2026, 11, 29), EndDate = new DateTime(2026, 12, 24), Items = [new ParishReadingPlanItemDTO { Reference = "Isaiah 2:1-5" }] };
        }

        /// <summary>A complete plan passes, new or changed.</summary>
        [Fact]
        public void ACompletePlan_Passes()
        {
            var changed = Valid();
            changed.Id = 2;

            Assert.True(new ParishReadingPlanDTOValidator().Validate(Valid()).IsValid);
            Assert.True(new ParishReadingPlanDTOValidator().Validate(changed).IsValid);
        }

        /// <summary>A negative identifier is refused with the not-found message.</summary>
        [Fact]
        public void ANegativeId_IsRefused()
        {
            var input = Valid();
            input.Id = -1;

            Assert.Equal([ParishMessages.ParishReadingPlanNotFound], new ParishReadingPlanDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage));
        }

        /// <summary>The title is required and bounded, the description is bounded.</summary>
        [Fact]
        public void TitleAndDescription_AreChecked()
        {
            var empty = Valid();
            empty.Title = string.Empty;
            var tooLong = Valid();
            tooLong.Title = new string('a', PrayerContentLimits.ShortTitleMaxLength + 1);
            tooLong.Description = new string('a', PrayerContentLimits.DescriptionMaxLength + 1);

            Assert.Equal([ParishMessages.ContentTitleRequired], new ParishReadingPlanDTOValidator().Validate(empty).Errors.Select(error => error.ErrorMessage));
            Assert.Equal([ParishMessages.ContentShortTitleTooLong, ParishMessages.ContentDescriptionTooLong], new ParishReadingPlanDTOValidator().Validate(tooLong).Errors.Select(error => error.ErrorMessage));
        }

        /// <summary>Both dates are required and the end is not before the start.</summary>
        [Fact]
        public void Dates_AreRequired_AndInOrder()
        {
            var none = Valid();
            none.StartDate = null;
            none.EndDate = null;
            var reversed = Valid();
            reversed.EndDate = new DateTime(2026, 11, 1);
            var sameDay = Valid();
            sameDay.EndDate = sameDay.StartDate;

            Assert.Equal([ParishMessages.ContentStartDateRequired, ParishMessages.ContentEndDateRequired], new ParishReadingPlanDTOValidator().Validate(none).Errors.Select(error => error.ErrorMessage));
            Assert.Equal([ParishMessages.ContentEndBeforeStart], new ParishReadingPlanDTOValidator().Validate(reversed).Errors.Select(error => error.ErrorMessage));
            Assert.True(new ParishReadingPlanDTOValidator().Validate(sameDay).IsValid);
        }

        /// <summary>A plan needs a passage, at most the limit, each with a reference.</summary>
        [Fact]
        public void Items_AreRequired_BoundedAndValid()
        {
            var none = Valid();
            none.Items = [];
            var many = Valid();
            many.Items = [.. Enumerable.Range(1, PrayerContentLimits.PlanItemsMaxCount + 1).Select(index => new ParishReadingPlanItemDTO { Reference = "John " + index })];
            var bad = Valid();
            bad.Items = [new ParishReadingPlanItemDTO { Reference = string.Empty, Title = new string('a', PrayerContentLimits.ShortTitleMaxLength + 1) }];

            Assert.Equal([ParishMessages.PlanItemsRequired], new ParishReadingPlanDTOValidator().Validate(none).Errors.Select(error => error.ErrorMessage));
            Assert.Equal([ParishMessages.PlanItemsTooMany], new ParishReadingPlanDTOValidator().Validate(many).Errors.Select(error => error.ErrorMessage));
            Assert.Equal([ParishMessages.PlanItemReferenceRequired, ParishMessages.PlanItemTitleTooLong], new ParishReadingPlanDTOValidator().Validate(bad).Errors.Select(error => error.ErrorMessage));
        }

        /// <summary>The list sorts by the whitelist or by nothing.</summary>
        [Fact]
        public void Query_SortsByTheWhitelistOnly()
        {
            var validator = new ParishReadingPlanQueryDTOValidator();

            Assert.True(validator.Validate(new ParishReadingPlanQueryDTO()).IsValid);
            Assert.True(validator.Validate(new ParishReadingPlanQueryDTO { SortBy = PrayerContentLimits.SortByStartDate }).IsValid);
            Assert.Equal([ValidationMessages.SortByInvalid], validator.Validate(new ParishReadingPlanQueryDTO { SortBy = "Items" }).Errors.Select(error => error.ErrorMessage));
        }
    }
}
