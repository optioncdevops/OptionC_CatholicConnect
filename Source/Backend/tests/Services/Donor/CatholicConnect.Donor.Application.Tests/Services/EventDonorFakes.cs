namespace CatholicConnect.Donor.Application.Tests.Services
{
    /// <summary>
    /// In-memory IEventDonorRepository: answers the configured page, details and image name, records the inputs and can throw.
    /// </summary>
    public sealed class FakeEventDonorRepository: IEventDonorRepository
    {
        /// <summary>Gets or sets the page of the cards.</summary>
        public PagedResult<DonorEventCardResult> Page { get; set; } = new();

        /// <summary>Gets or sets the details, or null for an event the caller may not see.</summary>
        public DonorEventDetailResult? Detail { get; set; }

        /// <summary>Gets or sets the stored image name, or null for an image the caller may not see.</summary>
        public string? FileName { get; set; }

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the last input received.</summary>
        public object? LastInput { get; private set; }

        /// <summary>Returns the configured page.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The page.</returns>
        public Task<PagedResult<DonorEventCardResult>> GetEventsAsync(EventDonorQueryDTO query)
        {
            Seen(nameof(GetEventsAsync), query);
            return Task.FromResult(Page);
        }

        /// <summary>Returns the configured details.</summary>
        /// <param name="key">The event.</param>
        /// <returns>The details, or null.</returns>
        public Task<DonorEventDetailResult?> GetEventDetailsAsync(EventDonorKeyDTO key)
        {
            Seen(nameof(GetEventDetailsAsync), key);
            return Task.FromResult(Detail);
        }

        /// <summary>Returns the configured image name.</summary>
        /// <param name="key">The event and the image.</param>
        /// <returns>The name, or null.</returns>
        public Task<StoredFileResult?> GetImageFileNameAsync(EventDonorImageDTO key)
        {
            Seen(nameof(GetImageFileNameAsync), key);
            return Task.FromResult(FileName is null ? null : new StoredFileResult { FileName = FileName });
        }

        /// <summary>Records a call and throws when configured.</summary>
        /// <param name="name">The method.</param>
        /// <param name="input">The input.</param>
        private void Seen(string name, object? input)
        {
            Calls.Add(name);
            LastInput = input;
            if (Throws)
            {
                throw new InvalidOperationException(name);
            }
        }
    }

    /// <summary>
    /// In-memory IEventSettingRepository: answers the configured pages and outcome, records the inputs and can throw.
    /// </summary>
    public sealed class FakeEventSettingRepository: IEventSettingRepository
    {
        /// <summary>Gets or sets the page of Upcoming Events.</summary>
        public PagedResult<UpcomingEventResult> Upcoming { get; set; } = new();

        /// <summary>Gets or sets the page of Event Settings.</summary>
        public PagedResult<EventSettingResult> Settings { get; set; } = new();

        /// <summary>Gets or sets the outcome code of a save.</summary>
        public int Outcome { get; set; } = (int)DonationOutcome.Done;

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the last input received.</summary>
        public object? LastInput { get; private set; }

        /// <summary>Returns the configured upcoming page.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The page.</returns>
        public Task<PagedResult<UpcomingEventResult>> GetUpcomingAsync(UpcomingEventQueryDTO query)
        {
            Seen(nameof(GetUpcomingAsync), query);
            return Task.FromResult(Upcoming);
        }

        /// <summary>Returns the configured settings page.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The page.</returns>
        public Task<PagedResult<EventSettingResult>> GetSettingsAsync(EventSettingQueryDTO query)
        {
            Seen(nameof(GetSettingsAsync), query);
            return Task.FromResult(Settings);
        }

        /// <summary>Returns the configured outcome with the number of rows sent (0 unless Done).</summary>
        /// <param name="input">The switches.</param>
        /// <returns>The outcome.</returns>
        public Task<EventSettingSaveResult> SaveSettingsAsync(EventSettingSaveDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            Seen(nameof(SaveSettingsAsync), input);
            return Task.FromResult(new EventSettingSaveResult { Outcome = Outcome, SavedCount = Outcome == (int)DonationOutcome.Done ? input.Settings.Count : 0 });
        }

        /// <summary>Records a call and throws when configured.</summary>
        /// <param name="name">The method.</param>
        /// <param name="input">The input.</param>
        private void Seen(string name, object? input)
        {
            Calls.Add(name);
            LastInput = input;
            if (Throws)
            {
                throw new InvalidOperationException(name);
            }
        }
    }
}
