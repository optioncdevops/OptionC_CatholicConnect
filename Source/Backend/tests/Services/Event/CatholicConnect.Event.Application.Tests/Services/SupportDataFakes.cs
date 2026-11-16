namespace CatholicConnect.Event.Application.Tests.Services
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

        /// <summary>Gets or sets the page answered by GetCountryListAsync.</summary>
        public PagedResult<CountryResult> Countries { get; set; } = new();

        /// <summary>Gets or sets the page answered by GetStateListAsync.</summary>
        public PagedResult<StateResult> States { get; set; } = new();

        /// <summary>Gets or sets the outcome answered by the add, update and delete methods.</summary>
        public SupportDataSaveResult Outcome { get; set; } = new() { Result = 1 };

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the number of calls of any method.</summary>
        public int Calls { get; private set; }

        /// <summary>Gets the last query, key or input received.</summary>
        public object? ReceivedArgument { get; private set; }

        /// <summary>Gets the identifier received by the last update.</summary>
        public int ReceivedId { get; private set; }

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

        /// <summary>Records the query and returns the configured countries.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured page.</returns>
        public Task<PagedResult<CountryResult>> GetCountryListAsync(CountryQueryDTO query)
        {
            Calls++;
            ReceivedArgument = query;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Countries);
        }

        /// <summary>Records the query and returns the configured states.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured page.</returns>
        public Task<PagedResult<StateResult>> GetStateListAsync(StateQueryDTO query)
        {
            Calls++;
            ReceivedArgument = query;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(States);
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

        /// <summary>Records the identifier and input and returns the configured outcome.</summary>
        /// <param name="id">The row identifier.</param>
        /// <param name="input">The changes.</param>
        /// <returns>The configured outcome.</returns>
        public Task<SupportDataSaveResult> UpdateSupportDataAsync(int id, SupportDataDTO input)
        {
            Calls++;
            ReceivedId = id;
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
