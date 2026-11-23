namespace CatholicConnect.Donor.API.Tests.Controllers
{
    /// <summary>
    /// Records the calls of EventDonorController and answers the configured ResultArgs.
    /// </summary>
    public sealed class FakeEventDonorService: RecordingFake, IEventDonorService
    {
        /// <summary>Records GetEventsAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetEventsAsync(EventDonorQueryDTO query)
        {
            return Record(nameof(GetEventsAsync), query);
        }

        /// <summary>Records GetEventDetailsAsync.</summary>
        /// <param name="key">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetEventDetailsAsync(EventDonorKeyDTO key)
        {
            return Record(nameof(GetEventDetailsAsync), key);
        }

        /// <summary>Records GetImageAsync.</summary>
        /// <param name="key">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetImageAsync(EventDonorImageDTO key)
        {
            return Record(nameof(GetImageAsync), key);
        }
    }

    /// <summary>
    /// Records the calls of EventSettingController and answers the configured ResultArgs.
    /// </summary>
    public sealed class FakeEventSettingService: RecordingFake, IEventSettingService
    {
        /// <summary>Records GetUpcomingAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetUpcomingAsync(UpcomingEventQueryDTO query)
        {
            return Record(nameof(GetUpcomingAsync), query);
        }

        /// <summary>Records GetSettingsAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetSettingsAsync(EventSettingQueryDTO query)
        {
            return Record(nameof(GetSettingsAsync), query);
        }

        /// <summary>Records SaveSettingsAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> SaveSettingsAsync(EventSettingSaveDTO input)
        {
            return Record(nameof(SaveSettingsAsync), input);
        }
    }
}
