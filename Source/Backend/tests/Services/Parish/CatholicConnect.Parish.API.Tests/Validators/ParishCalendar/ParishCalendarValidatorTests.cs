namespace CatholicConnect.Parish.API.Tests.Validators.ParishCalendar
{
    /// <summary>
    /// Tests for the Parish Calendar validators: a valid single, all-day and recurring item, update and range pass, and each failing rule gives its catalog
    /// message (category, title, texts, start and end, span, recurrence, last day, reminder, status, identifier, range).
    /// </summary>
    public class ParishCalendarValidatorTests
    {
        /// <summary>Creates a valid single timed item, changed by each test.</summary>
        /// <returns>The item.</returns>
        private static CalendarItemDTO Item()
        {
            return new CalendarItemDTO { CategoryId = 2, Title = "Bible Study", Location = "Parish Hall", StartsAt = new DateTime(2026, 12, 10, 18, 0, 0), EndsAt = new DateTime(2026, 12, 10, 20, 0, 0) };
        }

        /// <summary>Validates an add and answers the error messages.</summary>
        /// <param name="input">The item to validate.</param>
        /// <returns>The messages, empty when the item is valid.</returns>
        private static string[] Messages(CalendarItemDTO input)
        {
            return [.. new CalendarItemDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage)];
        }

        /// <summary>A single timed item passes.</summary>
        [Fact]
        public void Item_Valid_Passes()
        {
            Assert.Empty(Messages(Item()));
        }

        /// <summary>An all-day item may end on the day it starts, times aside, and may span 31 days.</summary>
        [Fact]
        public void Item_AllDayOverSeveralDays_Passes()
        {
            var item = Item();
            item.IsAllDay = true;
            item.StartsAt = new DateTime(2026, 12, 1, 9, 0, 0);
            item.EndsAt = new DateTime(2027, 1, 1, 8, 0, 0);

            Assert.Empty(Messages(item));
        }

        /// <summary>A weekly item with a last day and a reminder passes.</summary>
        [Fact]
        public void Item_WeeklyWithLastDayAndReminder_Passes()
        {
            var item = Item();
            item.Recurrence = CalendarRecurrence.Weekly;
            item.RecursUntil = new DateTime(2027, 6, 30);
            item.ReminderMinutes = 60;

            Assert.Empty(Messages(item));
        }

        /// <summary>The category is required and must be a known id.</summary>
        /// <param name="category">The category.</param>
        /// <param name="message">The expected message.</param>
        [Theory]
        [InlineData(null, ParishMessages.CalendarItemCategoryRequired)]
        [InlineData((byte)0, ParishMessages.CalendarItemCategoryInvalid)]
        [InlineData((byte)17, ParishMessages.CalendarItemCategoryInvalid)]
        public void Item_BadCategory_Fails(byte? category, string message)
        {
            var item = Item();
            item.CategoryId = category;

            Assert.Equal([message], Messages(item));
        }

        /// <summary>The title is required and at most 150 characters.</summary>
        [Fact]
        public void Item_BadTitle_Fails()
        {
            var empty = Item();
            empty.Title = string.Empty;
            var longTitle = Item();
            longTitle.Title = new string('a', ParishCalendarLimits.TitleMaxLength + 1);

            Assert.Equal([ParishMessages.CalendarItemTitleRequired], Messages(empty));
            Assert.Equal([ParishMessages.CalendarItemTitleTooLong], Messages(longTitle));
        }

        /// <summary>The optional texts stay within their columns.</summary>
        [Fact]
        public void Item_LongTexts_Fail()
        {
            var item = Item();
            item.Description = new string('a', ParishCalendarLimits.DescriptionMaxLength + 1);
            item.Location = new string('a', ParishCalendarLimits.LocationMaxLength + 1);
            item.Coordinator = new string('a', ParishCalendarLimits.CoordinatorMaxLength + 1);
            item.TargetAudience = new string('a', ParishCalendarLimits.AudienceMaxLength + 1);

            Assert.Equal(
                [ParishMessages.CalendarItemDescriptionTooLong, ParishMessages.CalendarItemLocationTooLong, ParishMessages.CalendarItemCoordinatorTooLong, ParishMessages.CalendarItemAudienceTooLong],
                Messages(item));
        }

        /// <summary>The start and the end are required.</summary>
        [Fact]
        public void Item_MissingTimes_Fail()
        {
            var item = Item();
            item.StartsAt = null;
            item.EndsAt = null;

            Assert.Equal([ParishMessages.CalendarItemStartRequired, ParishMessages.CalendarItemEndRequired], Messages(item));
        }

        /// <summary>A timed item must end after it starts.</summary>
        [Fact]
        public void Item_EndNotAfterStart_Fails()
        {
            var item = Item();
            item.EndsAt = item.StartsAt;

            Assert.Equal([ParishMessages.CalendarItemEndBeforeStart], Messages(item));
        }

        /// <summary>An all-day item must not end on an earlier day.</summary>
        [Fact]
        public void Item_AllDayEndingTheDayBefore_Fails()
        {
            var item = Item();
            item.IsAllDay = true;
            item.EndsAt = item.StartsAt!.Value.AddDays(-1);

            Assert.Equal([ParishMessages.CalendarItemEndBeforeStart], Messages(item));
        }

        /// <summary>A single item spans at most 31 days.</summary>
        [Fact]
        public void Item_LongerThan31Days_Fails()
        {
            var item = Item();
            item.EndsAt = item.StartsAt!.Value.AddDays(ParishCalendarLimits.ItemMaxSpanDays + 1);

            Assert.Equal([ParishMessages.CalendarItemSpanTooLong], Messages(item));
        }

        /// <summary>A recurring item starts and ends on the same day.</summary>
        [Fact]
        public void Item_RecurringOverTwoDays_Fails()
        {
            var item = Item();
            item.Recurrence = CalendarRecurrence.Daily;
            item.EndsAt = item.StartsAt!.Value.AddDays(1);

            Assert.Equal([ParishMessages.CalendarItemRecurringSameDay], Messages(item));
        }

        /// <summary>An unknown recurrence is refused.</summary>
        [Fact]
        public void Item_UnknownRecurrence_Fails()
        {
            var item = Item();
            item.Recurrence = (CalendarRecurrence)9;

            Assert.Equal([ParishMessages.CalendarItemRecurrenceInvalid], Messages(item));
        }

        /// <summary>The last day of a recurrence is not before the start; a single item ignores it.</summary>
        [Fact]
        public void Item_RecursUntilBeforeStart_FailsOnlyWhenRecurring()
        {
            var single = Item();
            single.RecursUntil = new DateTime(2026, 1, 1);
            var weekly = Item();
            weekly.Recurrence = CalendarRecurrence.Weekly;
            weekly.RecursUntil = new DateTime(2026, 12, 9);

            Assert.Empty(Messages(single));
            Assert.Equal([ParishMessages.CalendarItemRecursUntilInvalid], Messages(weekly));
        }

        /// <summary>Only the listed reminders are accepted.</summary>
        /// <param name="minutes">The reminder.</param>
        /// <param name="valid">Whether it is accepted.</param>
        [Theory]
        [InlineData(15, true)]
        [InlineData(60, true)]
        [InlineData(1440, true)]
        [InlineData(10080, true)]
        [InlineData(30, false)]
        [InlineData(0, false)]
        public void Item_Reminder_IsChecked(int minutes, bool valid)
        {
            var item = Item();
            item.ReminderMinutes = minutes;

            Assert.Equal(valid ? [] : [ParishMessages.CalendarItemReminderInvalid], Messages(item));
        }

        /// <summary>The status is 1 to 6.</summary>
        /// <param name="status">The status.</param>
        [Theory]
        [InlineData((byte)0)]
        [InlineData((byte)7)]
        public void Item_BadStatus_Fails(byte status)
        {
            var item = Item();
            item.Status = status;

            Assert.Equal([ParishMessages.CalendarItemStatusInvalid], Messages(item));
        }

        /// <summary>An update needs a positive identifier and the shared rules.</summary>
        [Fact]
        public void Update_IdIsChecked()
        {
            var update = new CalendarItemUpdateDTO { Id = 0, CategoryId = 2, Title = "Bible Study", StartsAt = new DateTime(2026, 12, 10, 18, 0, 0), EndsAt = new DateTime(2026, 12, 10, 19, 0, 0) };
            var validator = new CalendarItemUpdateDTOValidator();

            Assert.Equal([ParishMessages.CalendarItemInvalid], validator.Validate(update).Errors.Select(error => error.ErrorMessage));
            update.Id = 3;
            Assert.True(validator.Validate(update).IsValid);
            update.Title = string.Empty;
            Assert.Equal([ParishMessages.CalendarItemTitleRequired], validator.Validate(update).Errors.Select(error => error.ErrorMessage));
        }

        /// <summary>The range needs both days, in order, at most 62 days.</summary>
        /// <param name="fromDay">Days after 2026-11-29 for the first day, or -1 for none.</param>
        /// <param name="toDay">Days after 2026-11-29 for the last day, or -1 for none.</param>
        /// <param name="valid">Whether the range is accepted.</param>
        [Theory]
        [InlineData(0, 41, true)]
        [InlineData(0, 61, true)]
        [InlineData(0, 0, true)]
        [InlineData(0, 62, false)]
        [InlineData(5, 4, false)]
        [InlineData(-1, 4, false)]
        [InlineData(0, -1, false)]
        public void Range_IsChecked(int fromDay, int toDay, bool valid)
        {
            var start = new DateTime(2026, 11, 29);
            var query = new ParishCalendarQueryDTO { FromDate = fromDay < 0 ? null : start.AddDays(fromDay), ToDate = toDay < 0 ? null : start.AddDays(toDay) };

            var result = new ParishCalendarQueryDTOValidator().Validate(query);

            Assert.Equal(valid, result.IsValid);
            Assert.All(result.Errors, error => Assert.Equal(ParishMessages.ParishCalendarRangeInvalid, error.ErrorMessage));
        }
    }
}
