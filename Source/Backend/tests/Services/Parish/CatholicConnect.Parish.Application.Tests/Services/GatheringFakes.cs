namespace CatholicConnect.Parish.Application.Tests.Services
{
    /// <summary>
    /// Hand-written fake of the six repositories of slice 6: records every call, answers the configured outcome and throws when configured.
    /// </summary>
    public sealed class FakeGatheringRepository: IParishRosaryGatheringRepository, IRosaryGatheringRepository, ILivestreamReminderRepository, ILivestreamGoLiveRepository, INovenaMemberRepository, IAdorationAdorerRepository
    {
        /// <summary>Gets or sets the Result of a save, a delete, a reminder and a Go Live.</summary>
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

        /// <summary>Records GetParishRosaryGatheringsAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>A page with one row.</returns>
        public Task<PagedResult<ParishRosaryGatheringListResult>> GetParishRosaryGatheringsAsync(ParishRosaryGatheringQueryDTO query)
        {
            return Record(nameof(GetParishRosaryGatheringsAsync), new PagedResult<ParishRosaryGatheringListResult> { Items = [new ParishRosaryGatheringListResult { Id = 1 }], TotalCount = 1 });
        }

        /// <summary>Records SaveParishRosaryGatheringAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured outcome.</returns>
        public Task<ContentSaveResult> SaveParishRosaryGatheringAsync(ParishRosaryGatheringDTO input)
        {
            return Record(nameof(SaveParishRosaryGatheringAsync), new ContentSaveResult { Result = Outcome });
        }

        /// <summary>Records DeleteParishRosaryGatheringAsync.</summary>
        /// <param name="id">The argument.</param>
        /// <returns>The configured outcome.</returns>
        public Task<ContentSaveResult> DeleteParishRosaryGatheringAsync(int id)
        {
            return Record(nameof(DeleteParishRosaryGatheringAsync), new ContentSaveResult { Result = Outcome });
        }

        /// <summary>Records GetRosaryGatheringsAsync.</summary>
        /// <returns>One gathering.</returns>
        public Task<List<RosaryGatheringResult>> GetRosaryGatheringsAsync()
        {
            return Record(nameof(GetRosaryGatheringsAsync), new List<RosaryGatheringResult> { new() { Id = 1, Title = "Rosary" } });
        }

        /// <summary>Records GetLivestreamReminderAsync.</summary>
        /// <returns>The configured outcome.</returns>
        public Task<ContentSaveResult> GetLivestreamReminderAsync()
        {
            return Record(nameof(GetLivestreamReminderAsync), new ContentSaveResult { Result = Outcome });
        }

        /// <summary>Records SaveLivestreamReminderAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured outcome.</returns>
        public Task<ContentSaveResult> SaveLivestreamReminderAsync(LivestreamReminderDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            return Record(nameof(SaveLivestreamReminderAsync), new ContentSaveResult { Result = input.IsOn ? 1 : 0 });
        }

        /// <summary>Records GoLiveLivestreamAsync.</summary>
        /// <param name="id">The argument.</param>
        /// <returns>The configured outcome.</returns>
        public Task<ContentSaveResult> GoLiveLivestreamAsync(int id)
        {
            return Record(nameof(GoLiveLivestreamAsync), new ContentSaveResult { Result = Outcome });
        }

        /// <summary>Records GetNovenaMembersAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>A page with one person.</returns>
        public Task<PagedResult<ContentPersonResult>> GetNovenaMembersAsync(NovenaMemberQueryDTO query)
        {
            return Record(nameof(GetNovenaMembersAsync), new PagedResult<ContentPersonResult> { Items = [new ContentPersonResult { Name = "Ann" }], TotalCount = 1 });
        }

        /// <summary>Records GetAdorationAdorersAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>A page with one person.</returns>
        public Task<PagedResult<ContentPersonResult>> GetAdorationAdorersAsync(AdorationAdorerQueryDTO query)
        {
            return Record(nameof(GetAdorationAdorersAsync), new PagedResult<ContentPersonResult> { Items = [new ContentPersonResult { Name = "Ann" }], TotalCount = 1 });
        }
    }
}
