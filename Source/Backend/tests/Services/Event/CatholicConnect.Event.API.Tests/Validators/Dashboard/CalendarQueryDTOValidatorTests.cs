namespace CatholicConnect.Event.API.Tests.Validators.Dashboard
{
    /// <summary>
    /// Tests for <see cref="CalendarQueryDTOValidator"/>: a valid window, each failing rule with its message, and the 62-day boundary.
    /// </summary>
    public class CalendarQueryDTOValidatorTests
    {
        private static string[] Messages(CalendarQueryDTO input)
        {
            return [.. new CalendarQueryDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage)];
        }

        [Fact]
        public void Window_Valid_HasNoError()
        {
            Assert.Empty(Messages(new CalendarQueryDTO { StartDate = new DateTime(2026, 11, 1), EndDate = new DateTime(2026, 12, 12), EventTypeId = 3 }));
        }

        [Fact]
        public void Window_NoDates_FailsWithBothRequiredMessages()
        {
            string[] messages = Messages(new CalendarQueryDTO());

            Assert.Contains(EventMessages.CalendarStartDateRequired, messages);
            Assert.Contains(EventMessages.CalendarEndDateRequired, messages);
        }

        [Fact]
        public void Window_EndBeforeStart_FailsWithEndBeforeStart()
        {
            Assert.Equal([EventMessages.CalendarEndBeforeStart], Messages(new CalendarQueryDTO { StartDate = new DateTime(2026, 11, 10), EndDate = new DateTime(2026, 11, 9) }));
        }

        [Fact]
        public void Window_SingleDay_HasNoError()
        {
            Assert.Empty(Messages(new CalendarQueryDTO { StartDate = new DateTime(2026, 11, 10), EndDate = new DateTime(2026, 11, 10) }));
        }

        [Fact]
        public void Window_ExactlyTheMaximumDays_HasNoError()
        {
            DateTime start = new(2026, 11, 1);

            Assert.Empty(Messages(new CalendarQueryDTO { StartDate = start, EndDate = start.AddDays(DashboardLimits.CalendarMaxDays - 1) }));
        }

        [Fact]
        public void Window_OneDayOverTheMaximum_FailsWithWindowTooLong()
        {
            DateTime start = new(2026, 11, 1);

            Assert.Equal([EventMessages.CalendarWindowTooLong], Messages(new CalendarQueryDTO { StartDate = start, EndDate = start.AddDays(DashboardLimits.CalendarMaxDays) }));
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-4)]
        public void EventType_NotPositive_FailsWithEventTypeInvalid(int eventTypeId)
        {
            Assert.Equal([EventMessages.CalendarEventTypeInvalid], Messages(new CalendarQueryDTO { StartDate = new DateTime(2026, 11, 1), EndDate = new DateTime(2026, 11, 30), EventTypeId = eventTypeId }));
        }
    }
}
