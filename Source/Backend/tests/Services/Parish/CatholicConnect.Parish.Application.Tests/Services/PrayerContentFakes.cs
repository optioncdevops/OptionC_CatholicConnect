namespace CatholicConnect.Parish.Application.Tests.Services
{
    /// <summary>
    /// Hand-written fake of ILivestreamEventRepository, IParishVideoRepository and IAdorationHourRepository: records every call, answers the configured outcome and throws when configured.
    /// </summary>
    public sealed class FakePrayerContentRepository: ILivestreamEventRepository, IParishVideoRepository, IAdorationHourRepository
    {
        /// <summary>Gets or sets the Result of a save and of a delete.</summary>
        public int Outcome { get; set; } = 1;

        /// <summary>Gets or sets a value indicating whether every method throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Records a call, throws when configured, otherwise returns the value.</summary>
        /// <typeparam name="T">The value type.</typeparam>
        /// <param name="name">The method name.</param>
        /// <param name="value">The value to return.</param>
        /// <returns>The value.</returns>
        public Task<T> Record<T>(string name, T value)
        {
            Calls.Add(name);
            return Throws ? throw new InvalidOperationException("boom") : Task.FromResult(value);
        }

        /// <summary>Records GetLivestreamEventsAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>A page with one event.</returns>
        public Task<PagedResult<LivestreamEventListResult>> GetLivestreamEventsAsync(LivestreamEventQueryDTO query)
        {
            return Record(nameof(GetLivestreamEventsAsync), new PagedResult<LivestreamEventListResult> { Items = [new LivestreamEventListResult { Id = 1, Title = "Mass" }], TotalCount = 1 });
        }

        /// <summary>Records SaveLivestreamEventAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured outcome.</returns>
        public Task<ContentSaveResult> SaveLivestreamEventAsync(LivestreamEventDTO input)
        {
            return Record(nameof(SaveLivestreamEventAsync), new ContentSaveResult { Result = Outcome });
        }

        /// <summary>Records DeleteLivestreamEventAsync.</summary>
        /// <param name="id">The argument.</param>
        /// <returns>The configured outcome.</returns>
        public Task<ContentSaveResult> DeleteLivestreamEventAsync(int id)
        {
            return Record(nameof(DeleteLivestreamEventAsync), new ContentSaveResult { Result = Outcome });
        }

        /// <summary>Records GetParishVideosAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>A page with one video.</returns>
        public Task<PagedResult<ParishVideoListResult>> GetParishVideosAsync(ParishVideoQueryDTO query)
        {
            return Record(nameof(GetParishVideosAsync), new PagedResult<ParishVideoListResult> { Items = [new ParishVideoListResult { Id = 1, Title = "Homily" }], TotalCount = 1 });
        }

        /// <summary>Records SaveParishVideoAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured outcome.</returns>
        public Task<ContentSaveResult> SaveParishVideoAsync(ParishVideoDTO input)
        {
            return Record(nameof(SaveParishVideoAsync), new ContentSaveResult { Result = Outcome });
        }

        /// <summary>Records DeleteParishVideoAsync.</summary>
        /// <param name="id">The argument.</param>
        /// <returns>The configured outcome.</returns>
        public Task<ContentSaveResult> DeleteParishVideoAsync(int id)
        {
            return Record(nameof(DeleteParishVideoAsync), new ContentSaveResult { Result = Outcome });
        }

        /// <summary>Records GetAdorationHoursAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>A page with one hour.</returns>
        public Task<PagedResult<AdorationHourListResult>> GetAdorationHoursAsync(AdorationHourQueryDTO query)
        {
            return Record(nameof(GetAdorationHoursAsync), new PagedResult<AdorationHourListResult> { Items = [new AdorationHourListResult { Id = 1, StartHour = 9, Adorers = 2 }], TotalCount = 1 });
        }

        /// <summary>Records SaveAdorationHourAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured outcome.</returns>
        public Task<ContentSaveResult> SaveAdorationHourAsync(AdorationHourDTO input)
        {
            return Record(nameof(SaveAdorationHourAsync), new ContentSaveResult { Result = Outcome });
        }

        /// <summary>Records DeleteAdorationHourAsync.</summary>
        /// <param name="id">The argument.</param>
        /// <returns>The configured outcome.</returns>
        public Task<ContentSaveResult> DeleteAdorationHourAsync(int id)
        {
            return Record(nameof(DeleteAdorationHourAsync), new ContentSaveResult { Result = Outcome });
        }
    }
}
