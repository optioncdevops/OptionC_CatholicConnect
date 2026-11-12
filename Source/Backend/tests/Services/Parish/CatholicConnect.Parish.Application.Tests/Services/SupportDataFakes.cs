namespace CatholicConnect.Parish.Application.Tests.Services
{
    /// <summary>
    /// Hand-written fake of ISupportDataRepository: answers with the values a test sets and records what it was asked.
    /// </summary>
    public sealed class FakeSupportDataRepository: ISupportDataRepository
    {
        /// <summary>Gets or sets the page answered by GetSupportDataListAsync.</summary>
        public PagedResult<SupportDataResult> Page { get; set; } = new();

        /// <summary>Gets or sets the row answered by GetSupportDataByIdAsync.</summary>
        public SupportDataEditResult? Row { get; set; }

        /// <summary>Gets or sets the study levels answered by GetStudyLevelOptionListAsync.</summary>
        public List<SupportDataBaseResult> StudyLevels { get; set; } = [];

        /// <summary>Gets or sets the outcome answered by the add, update and delete methods.</summary>
        public SupportDataSaveResult Outcome { get; set; } = new() { Result = 1 };

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the number of calls of any method.</summary>
        public int Calls { get; private set; }

        /// <summary>Gets the last query, key or input received.</summary>
        public object? ReceivedArgument { get; private set; }

        /// <summary>Records the query and returns the configured page.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured page.</returns>
        public Task<PagedResult<SupportDataResult>> GetSupportDataListAsync(SupportDataQueryDTO query)
        {
            Calls++;
            ReceivedArgument = query;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Page);
        }

        /// <summary>Records the key and returns the configured row.</summary>
        /// <param name="key">The key.</param>
        /// <returns>The configured row.</returns>
        public Task<SupportDataEditResult?> GetSupportDataByIdAsync(SupportDataKeyDTO key)
        {
            Calls++;
            ReceivedArgument = key;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Row);
        }

        /// <summary>Counts the call and returns the configured study levels.</summary>
        /// <returns>The configured study levels.</returns>
        public Task<List<SupportDataBaseResult>> GetStudyLevelOptionListAsync()
        {
            Calls++;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(StudyLevels);
        }

        /// <summary>Records the input and returns the configured outcome.</summary>
        /// <param name="input">The new row.</param>
        /// <returns>The configured outcome.</returns>
        public Task<SupportDataSaveResult> AddSupportDataAsync(SupportDataDTO input)
        {
            Calls++;
            ReceivedArgument = input;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Records the input and returns the configured outcome.</summary>
        /// <param name="input">The changes.</param>
        /// <returns>The configured outcome.</returns>
        public Task<SupportDataSaveResult> UpdateSupportDataAsync(SupportDataUpdateDTO input)
        {
            Calls++;
            ReceivedArgument = input;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Records the key and returns the configured outcome.</summary>
        /// <param name="key">The key.</param>
        /// <returns>The configured outcome.</returns>
        public Task<SupportDataSaveResult> DeleteSupportDataAsync(SupportDataKeyDTO key)
        {
            Calls++;
            ReceivedArgument = key;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }
    }
}
