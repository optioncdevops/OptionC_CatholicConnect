namespace CatholicConnect.Parish.API.Tests.Controllers
{
    /// <summary>
    /// Hand-written fake of IPrayerWallService: every method answers with the same configured ResultArgs and records its name and argument.
    /// </summary>
    public sealed class FakePrayerWallService: IPrayerWallService
    {
        /// <summary>Gets or sets the answer of every method.</summary>
        public ResultArgs Answer { get; set; } = new() { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.Success };

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the last argument received, or null for the reads that take none.</summary>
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

        /// <summary>Records GetWallAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetWallAsync(PrayerWallQueryDTO query)
        {
            return Record(nameof(GetWallAsync), query);
        }

        /// <summary>Records GetSummaryAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetSummaryAsync()
        {
            return Record(nameof(GetSummaryAsync), null);
        }

        /// <summary>Records GetMineAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetMineAsync(PrayerMineQueryDTO query)
        {
            return Record(nameof(GetMineAsync), query);
        }

        /// <summary>Records AddAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> AddAsync(PrayerWallRequestDTO input)
        {
            return Record(nameof(AddAsync), input);
        }

        /// <summary>Records PrayAsync.</summary>
        /// <param name="id">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> PrayAsync(int id)
        {
            return Record(nameof(PrayAsync), id);
        }

        /// <summary>Records CloseAsync.</summary>
        /// <param name="id">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> CloseAsync(int id)
        {
            return Record(nameof(CloseAsync), id);
        }

        /// <summary>Records DeleteAsync.</summary>
        /// <param name="id">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> DeleteAsync(int id)
        {
            return Record(nameof(DeleteAsync), id);
        }
    }

    /// <summary>
    /// Hand-written fake of IPrayerRequestService: every method answers with the same configured ResultArgs and records its name and argument.
    /// </summary>
    public sealed class FakePrayerRequestService: IPrayerRequestService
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

        /// <summary>Records GetListAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetListAsync(PrayerRequestQueryDTO query)
        {
            return Record(nameof(GetListAsync), query);
        }

        /// <summary>Records GetByIdAsync.</summary>
        /// <param name="id">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetByIdAsync(int id)
        {
            return Record(nameof(GetByIdAsync), id);
        }

        /// <summary>Records GetChainAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetChainAsync(PrayerChainQueryDTO query)
        {
            return Record(nameof(GetChainAsync), query);
        }

        /// <summary>Records AddChainMemberAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> AddChainMemberAsync(PrayerChainMemberDTO input)
        {
            return Record(nameof(AddChainMemberAsync), input);
        }

        /// <summary>Records SetStatusAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> SetStatusAsync(PrayerRequestStatusDTO input)
        {
            return Record(nameof(SetStatusAsync), input);
        }

        /// <summary>Records SetMassIntentionAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> SetMassIntentionAsync(PrayerRequestMassIntentionDTO input)
        {
            return Record(nameof(SetMassIntentionAsync), input);
        }

        /// <summary>Records DeleteAsync.</summary>
        /// <param name="id">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> DeleteAsync(int id)
        {
            return Record(nameof(DeleteAsync), id);
        }

        /// <summary>Records RemoveChainMemberAsync.</summary>
        /// <param name="id">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> RemoveChainMemberAsync(int id)
        {
            return Record(nameof(RemoveChainMemberAsync), id);
        }
    }
}
