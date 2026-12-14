namespace CatholicConnect.Parish.API.Tests.Controllers
{
    /// <summary>
    /// Hand-written fake of the six services of slice 6 (rosary gatherings, going-live notice, Go Live, novena members, adorers): every method answers with the same configured ResultArgs and records its name and argument.
    /// </summary>
    public sealed class FakeGatheringServices: IParishRosaryGatheringService, IRosaryGatheringService, ILivestreamReminderService, ILivestreamGoLiveService, INovenaMemberService, IAdorationAdorerService
    {
        /// <summary>Gets or sets the answer of every method.</summary>
        public ResultArgs Answer { get; set; } = new() { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.Success };

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the last argument received.</summary>
        public object? LastArgument { get; private set; }

        /// <summary>Records a call and returns the configured answer.</summary>
        /// <param name="name">The method name.</param>
        /// <param name="argument">The argument received.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> Record(string name, object? argument)
        {
            Calls.Add(name);
            LastArgument = argument;
            return Task.FromResult(Answer);
        }

        /// <summary>Records GetParishRosaryGatheringsAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetParishRosaryGatheringsAsync(ParishRosaryGatheringQueryDTO query)
        {
            return Record(nameof(GetParishRosaryGatheringsAsync), query);
        }

        /// <summary>Records SaveParishRosaryGatheringAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> SaveParishRosaryGatheringAsync(ParishRosaryGatheringDTO input)
        {
            return Record(nameof(SaveParishRosaryGatheringAsync), input);
        }

        /// <summary>Records DeleteParishRosaryGatheringAsync.</summary>
        /// <param name="id">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> DeleteParishRosaryGatheringAsync(int id)
        {
            return Record(nameof(DeleteParishRosaryGatheringAsync), id);
        }

        /// <summary>Records GetRosaryGatheringsAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetRosaryGatheringsAsync()
        {
            return Record(nameof(GetRosaryGatheringsAsync), null);
        }

        /// <summary>Records GetLivestreamReminderAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetLivestreamReminderAsync()
        {
            return Record(nameof(GetLivestreamReminderAsync), null);
        }

        /// <summary>Records SaveLivestreamReminderAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> SaveLivestreamReminderAsync(LivestreamReminderDTO input)
        {
            return Record(nameof(SaveLivestreamReminderAsync), input);
        }

        /// <summary>Records GoLiveLivestreamAsync.</summary>
        /// <param name="id">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GoLiveLivestreamAsync(int id)
        {
            return Record(nameof(GoLiveLivestreamAsync), id);
        }

        /// <summary>Records GetNovenaMembersAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetNovenaMembersAsync(NovenaMemberQueryDTO query)
        {
            return Record(nameof(GetNovenaMembersAsync), query);
        }

        /// <summary>Records GetAdorationAdorersAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetAdorationAdorersAsync(AdorationAdorerQueryDTO query)
        {
            return Record(nameof(GetAdorationAdorersAsync), query);
        }
    }
}
