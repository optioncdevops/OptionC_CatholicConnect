namespace CatholicConnect.ParishAcutis.Application.Tests.Services
{
    /// <summary>
    /// Hand-written fake of ILiturgyReadingRepository: answers with the values a test sets and records what it was asked.
    /// </summary>
    public sealed class FakeLiturgyReadingRepository: ILiturgyReadingRepository
    {
        /// <summary>Gets or sets the page answered by GetReadingListAsync.</summary>
        public PagedResult<LiturgyReadingListResult> Page { get; set; } = new();

        /// <summary>Gets or sets the events answered by GetCalendarAsync.</summary>
        public List<LiturgyReadingCalendarResult> Events { get; set; } = [];

        /// <summary>Gets or sets the reading answered by GetReadingByIdAsync, or null for no reading.</summary>
        public LiturgyReadingResult? Reading { get; set; } = new() { LiturgyId = 3, LiturgyDate = new DateOnly(2027, 12, 25), LiturgyTitle = "Christmas Day", FirstReading = "Isaiah", Alleluia = "Alleluia", Gospel = "John" };

        /// <summary>Gets or sets the outcome answered by the add, update and delete methods.</summary>
        public LiturgyReadingSaveResult Outcome { get; set; } = new() { Result = 11 };

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the number of calls of any method.</summary>
        public int Calls { get; private set; }

        /// <summary>Gets the last query, input or identifier received.</summary>
        public object? ReceivedArgument { get; private set; }

        /// <summary>Records the query and returns the configured page.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured page.</returns>
        public Task<PagedResult<LiturgyReadingListResult>> GetReadingListAsync(LiturgyReadingQueryDTO query)
        {
            Calls++;
            ReceivedArgument = query;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Page);
        }

        /// <summary>Records the query and returns the configured events.</summary>
        /// <param name="query">The window.</param>
        /// <returns>The configured events.</returns>
        public Task<List<LiturgyReadingCalendarResult>> GetCalendarAsync(LiturgyCalendarQueryDTO query)
        {
            Calls++;
            ReceivedArgument = query;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Events);
        }

        /// <summary>Records the identifier and returns the configured reading.</summary>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured reading.</returns>
        public Task<LiturgyReadingResult?> GetReadingByIdAsync(int id)
        {
            Calls++;
            ReceivedArgument = id;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Reading);
        }

        /// <summary>Records the input and returns the configured outcome.</summary>
        /// <param name="input">The new reading.</param>
        /// <returns>The configured outcome.</returns>
        public Task<LiturgyReadingSaveResult> AddReadingAsync(LiturgyReadingDTO input)
        {
            Calls++;
            ReceivedArgument = input;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Records the input and returns the configured outcome.</summary>
        /// <param name="input">The changed reading.</param>
        /// <returns>The configured outcome.</returns>
        public Task<LiturgyReadingSaveResult> UpdateReadingAsync(LiturgyReadingUpdateDTO input)
        {
            Calls++;
            ReceivedArgument = input;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Records the identifier and returns the configured outcome.</summary>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured outcome.</returns>
        public Task<LiturgyReadingSaveResult> DeleteReadingAsync(int id)
        {
            Calls++;
            ReceivedArgument = id;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }
    }
}
