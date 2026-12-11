namespace CatholicConnect.Parish.Application.Tests.Services
{
    /// <summary>
    /// Hand-written fakes of ITodayRepository, ICandleRepository, IJournalRepository and IResourceRepository: records every call, answers the configured outcome and throws when configured.
    /// </summary>
    public sealed class FakePrayerDayRepository: ITodayRepository, ICandleRepository, IJournalRepository, IResourceRepository
    {
        /// <summary>Gets or sets the outcome of the candle, the journal add and the journal delete.</summary>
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

        /// <summary>Records GetTodayAsync.</summary>
        /// <returns>A Today tab with a liturgical day.</returns>
        public Task<TodayResult> GetTodayAsync()
        {
            return Record(nameof(GetTodayAsync), new TodayResult { LiturgicalDay = new LiturgicalDayResult { Title = "Advent" }, BurningCandleCount = 2, Saint = new SaintOfDayResult { Name = "Our Lady of Loreto" } });
        }

        /// <summary>Records LightAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured outcome.</returns>
        public Task<CandleSaveResult> LightAsync(CandleDTO input)
        {
            return Record(nameof(LightAsync), new CandleSaveResult { Result = Outcome });
        }

        /// <summary>Records GetEntriesAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>One entry.</returns>
        public Task<PagedResult<JournalEntryResult>> GetEntriesAsync(JournalQueryDTO query)
        {
            return Record(nameof(GetEntriesAsync), new PagedResult<JournalEntryResult> { Items = [new JournalEntryResult { Id = 1, Entry = "Grateful" }], TotalCount = 1 });
        }

        /// <summary>Records AddAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured outcome as the new identifier.</returns>
        public Task<JournalSaveResult> AddAsync(JournalEntryDTO input)
        {
            return Record(nameof(AddAsync), new JournalSaveResult { Result = Outcome });
        }

        /// <summary>Records DeleteAsync.</summary>
        /// <param name="id">The argument.</param>
        /// <returns>The configured outcome.</returns>
        public Task<JournalSaveResult> DeleteAsync(int id)
        {
            return Record(nameof(DeleteAsync), new JournalSaveResult { Result = Outcome });
        }

        /// <summary>Records GetResourcesAsync.</summary>
        /// <returns>One link and one parish item.</returns>
        public Task<ResourcesResult> GetResourcesAsync()
        {
            return Record(nameof(GetResourcesAsync), new ResourcesResult { Links = [new ResourceItemResult { Id = 1 }], ParishResources = [new ResourceItemResult { Id = 2 }] });
        }

        /// <summary>Gets or sets the stored file GetResourceFileAsync answers, or null for none.</summary>
        public ResourceFileResult? ResourceFile { get; set; }

        /// <summary>Records GetResourceFileAsync.</summary>
        /// <param name="id">The argument.</param>
        /// <returns>The configured file row.</returns>
        public Task<ResourceFileResult?> GetResourceFileAsync(int id)
        {
            return Record(nameof(GetResourceFileAsync), ResourceFile);
        }
    }
}
