namespace CatholicConnect.Parish.Application.Tests.Services
{
    /// <summary>
    /// Hand-written fake of IPrayerWallRepository: answers with the configured values, records every call with its argument, and can throw.
    /// </summary>
    public sealed class FakePrayerWallRepository: IPrayerWallRepository
    {
        /// <summary>Gets or sets the outcome of the add, pray and close.</summary>
        public int SaveResult { get; set; } = 1;

        /// <summary>Gets or sets a value indicating whether every method throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the last argument received.</summary>
        public object? LastArgument { get; private set; }

        /// <summary>Records a call, throws when configured, otherwise returns the value.</summary>
        /// <typeparam name="T">The value type.</typeparam>
        /// <param name="name">The method name.</param>
        /// <param name="argument">The argument.</param>
        /// <param name="value">The value to return.</param>
        /// <returns>The value.</returns>
        public Task<T> Record<T>(string name, object? argument, T value)
        {
            Calls.Add(name);
            LastArgument = argument;
            return Throws ? throw new InvalidOperationException("boom") : Task.FromResult(value);
        }

        /// <summary>Records GetWallAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>One wall item.</returns>
        public Task<PagedResult<PrayerWallItemResult>> GetWallAsync(PrayerWallQueryDTO query)
        {
            return Record(nameof(GetWallAsync), query, new PagedResult<PrayerWallItemResult> { Items = [new PrayerWallItemResult { Id = 1, PostedBy = "Karen M." }], TotalCount = 1 });
        }

        /// <summary>Records GetSummaryAsync.</summary>
        /// <returns>The figures of the demo page.</returns>
        public Task<PrayerWallSummaryResult> GetSummaryAsync()
        {
            return Record(nameof(GetSummaryAsync), null, new PrayerWallSummaryResult { IntentionCount = 6, PrayerCount = 341, ChainMemberCount = 40 });
        }

        /// <summary>Records GetMineAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>One own request.</returns>
        public Task<PagedResult<MyPrayerRequestResult>> GetMineAsync(PrayerMineQueryDTO query)
        {
            return Record(nameof(GetMineAsync), query, new PagedResult<MyPrayerRequestResult> { Items = [new MyPrayerRequestResult { Id = 2 }], TotalCount = 1 });
        }

        /// <summary>Gets the status the last add was given.</summary>
        public PrayerStatus? LastAddStatus { get; private set; }

        /// <summary>Records AddAsync and the status it was given.</summary>
        /// <param name="input">The argument.</param>
        /// <param name="status">The first status of the request.</param>
        /// <returns>The configured outcome.</returns>
        public Task<PrayerSaveResult> AddAsync(PrayerWallRequestDTO input, PrayerStatus status)
        {
            LastAddStatus = status;
            return Record(nameof(AddAsync), input, new PrayerSaveResult { Result = SaveResult });
        }

        /// <summary>Records PrayAsync.</summary>
        /// <param name="id">The argument.</param>
        /// <returns>The configured outcome.</returns>
        public Task<PrayerSaveResult> PrayAsync(int id)
        {
            return Record(nameof(PrayAsync), id, new PrayerSaveResult { Result = SaveResult });
        }

        /// <summary>Records CloseAsync.</summary>
        /// <param name="id">The argument.</param>
        /// <returns>The configured outcome.</returns>
        public Task<PrayerSaveResult> CloseAsync(int id)
        {
            return Record(nameof(CloseAsync), id, new PrayerSaveResult { Result = SaveResult });
        }

        /// <summary>Records DeleteAsync.</summary>
        /// <param name="id">The argument.</param>
        /// <returns>The configured outcome.</returns>
        public Task<PrayerSaveResult> DeleteAsync(int id)
        {
            return Record(nameof(DeleteAsync), id, new PrayerSaveResult { Result = SaveResult });
        }
    }

    /// <summary>
    /// Hand-written fake of IPrayerRequestRepository: answers with the configured values, records every call with its argument, and can throw.
    /// </summary>
    public sealed class FakePrayerRequestRepository: IPrayerRequestRepository
    {
        /// <summary>Gets or sets the row of the get by id, or null for none.</summary>
        public PrayerWallRequestResult? Row { get; set; } = new() { Id = 3, RequesterName = "Karen Miller" };

        /// <summary>Gets or sets the outcome of the changes.</summary>
        public int SaveResult { get; set; } = 1;

        /// <summary>Gets or sets a value indicating whether every method throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the last argument received.</summary>
        public object? LastArgument { get; private set; }

        /// <summary>Records a call, throws when configured, otherwise returns the value.</summary>
        /// <typeparam name="T">The value type.</typeparam>
        /// <param name="name">The method name.</param>
        /// <param name="argument">The argument.</param>
        /// <param name="value">The value to return.</param>
        /// <returns>The value.</returns>
        public Task<T> Record<T>(string name, object? argument, T value)
        {
            Calls.Add(name);
            LastArgument = argument;
            return Throws ? throw new InvalidOperationException("boom") : Task.FromResult(value);
        }

        /// <summary>Records GetListAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>One list row.</returns>
        public Task<PagedResult<PrayerRequestListResult>> GetListAsync(PrayerRequestQueryDTO query)
        {
            return Record(nameof(GetListAsync), query, new PagedResult<PrayerRequestListResult> { Items = [new PrayerRequestListResult { Id = 1 }], TotalCount = 1 });
        }

        /// <summary>Records GetByIdAsync.</summary>
        /// <param name="id">The argument.</param>
        /// <returns>The configured row.</returns>
        public Task<PrayerWallRequestResult?> GetByIdAsync(int id)
        {
            return Record(nameof(GetByIdAsync), id, Row);
        }

        /// <summary>Records GetChainAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>One chain member.</returns>
        public Task<PagedResult<PrayerChainMemberResult>> GetChainAsync(PrayerChainQueryDTO query)
        {
            return Record(nameof(GetChainAsync), query, new PagedResult<PrayerChainMemberResult> { Items = [new PrayerChainMemberResult { Id = 1 }], TotalCount = 1 });
        }

        /// <summary>Records AddChainMemberAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured outcome.</returns>
        public Task<PrayerSaveResult> AddChainMemberAsync(PrayerChainMemberDTO input)
        {
            return Record(nameof(AddChainMemberAsync), input, new PrayerSaveResult { Result = SaveResult });
        }

        /// <summary>Records SetStatusAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured outcome.</returns>
        public Task<PrayerSaveResult> SetStatusAsync(PrayerRequestStatusDTO input)
        {
            return Record(nameof(SetStatusAsync), input, new PrayerSaveResult { Result = SaveResult });
        }

        /// <summary>Records SetMassIntentionAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured outcome.</returns>
        public Task<PrayerSaveResult> SetMassIntentionAsync(PrayerRequestMassIntentionDTO input)
        {
            return Record(nameof(SetMassIntentionAsync), input, new PrayerSaveResult { Result = SaveResult });
        }

        /// <summary>Records DeleteAsync.</summary>
        /// <param name="id">The argument.</param>
        /// <returns>The configured outcome.</returns>
        public Task<PrayerSaveResult> DeleteAsync(int id)
        {
            return Record(nameof(DeleteAsync), id, new PrayerSaveResult { Result = SaveResult });
        }

        /// <summary>Records RemoveChainMemberAsync.</summary>
        /// <param name="id">The argument.</param>
        /// <returns>The configured outcome.</returns>
        public Task<PrayerSaveResult> RemoveChainMemberAsync(int id)
        {
            return Record(nameof(RemoveChainMemberAsync), id, new PrayerSaveResult { Result = SaveResult });
        }
    }
}
