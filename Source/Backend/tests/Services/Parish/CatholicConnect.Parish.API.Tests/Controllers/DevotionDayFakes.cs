namespace CatholicConnect.Parish.API.Tests.Controllers
{
    /// <summary>
    /// Hand-written fakes of ITodayService, ICandleService, IJournalService and IResourceService: every method answers with the same configured ResultArgs and records its name and argument.
    /// </summary>
    public sealed class FakePrayerDayServices: ITodayService, ICandleService, IJournalService, IResourceService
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

        /// <summary>Records GetTodayAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetTodayAsync()
        {
            return Record(nameof(GetTodayAsync), null);
        }

        /// <summary>Records LightAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> LightAsync(CandleDTO input)
        {
            return Record(nameof(LightAsync), input);
        }

        /// <summary>Records GetEntriesAsync.</summary>
        /// <param name="query">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetEntriesAsync(JournalQueryDTO query)
        {
            return Record(nameof(GetEntriesAsync), query);
        }

        /// <summary>Records AddAsync.</summary>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> AddAsync(JournalEntryDTO input)
        {
            return Record(nameof(AddAsync), input);
        }

        /// <summary>Records DeleteAsync.</summary>
        /// <param name="id">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> DeleteAsync(int id)
        {
            return Record(nameof(DeleteAsync), id);
        }

        /// <summary>Records GetResourcesAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetResourcesAsync()
        {
            return Record(nameof(GetResourcesAsync), null);
        }

        /// <summary>Records GetResourceFileAsync.</summary>
        /// <param name="id">The argument.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetResourceFileAsync(int id)
        {
            return Record(nameof(GetResourceFileAsync), id);
        }
    }
}
