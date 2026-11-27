namespace CatholicConnect.Donor.API.Tests.Validators.EventSetting
{
    /// <summary>
    /// Tests of the Event Settings validators (the legacy matched the switches to the events by position in comma lists, defect 18): the paging
    /// of the two lists, and the save: 1 to 100 rows, an event once, every row with a positive event.
    /// </summary>
    public class EventSettingValidatorTests
    {
        /// <summary>A save of the given rows.</summary>
        /// <param name="eventIds">The events.</param>
        /// <returns>The save.</returns>
        private static EventSettingSaveDTO Save(params int[] eventIds)
        {
            return new EventSettingSaveDTO { Settings = [.. eventIds.Select(id => new EventSettingLineDTO { EventId = id, IsShowRaised = true })] };
        }

        /// <summary>The two lists keep the paging rules.</summary>
        [Fact]
        public void Queries_Paging_IsChecked()
        {
            Assert.True(new UpcomingEventQueryDTOValidator().Validate(new UpcomingEventQueryDTO()).IsValid);
            Assert.False(new UpcomingEventQueryDTOValidator().Validate(new UpcomingEventQueryDTO { PageNumber = 0 }).IsValid);
            Assert.True(new EventSettingQueryDTOValidator().Validate(new EventSettingQueryDTO()).IsValid);
            Assert.False(new EventSettingQueryDTOValidator().Validate(new EventSettingQueryDTO { PageSize = 0 }).IsValid);
        }

        /// <summary>A save of one to 100 distinct events is valid.</summary>
        [Fact]
        public void Save_OneTo100DistinctEvents_IsValid()
        {
            Assert.True(new EventSettingSaveDTOValidator().Validate(Save(27)).IsValid);
            Assert.True(new EventSettingSaveDTOValidator().Validate(Save([.. Enumerable.Range(1, 100)])).IsValid);
        }

        /// <summary>No row, 101 rows, the same event twice and an event of 0 are refused with their catalogue texts.</summary>
        [Fact]
        public void Save_Refusals_HaveTheirMessages()
        {
            var validator = new EventSettingSaveDTOValidator();

            Assert.Equal(DonorMessages.EventSettingsRange, Assert.Single(validator.Validate(Save()).Errors).ErrorMessage);
            Assert.Equal(DonorMessages.EventSettingsRange, Assert.Single(validator.Validate(Save([.. Enumerable.Range(1, 101)])).Errors).ErrorMessage);
            Assert.Equal(DonorMessages.EventSettingsEventTwice, Assert.Single(validator.Validate(Save(27, 27)).Errors).ErrorMessage);
            Assert.Equal(DonorMessages.EventSelectRequired, Assert.Single(validator.Validate(Save(0)).Errors).ErrorMessage);
        }
    }
}
