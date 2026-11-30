namespace CatholicConnect.ParishAcutis.Application.Tests.Services
{
    /// <summary>
    /// Hand-written fake of IParishRepository: answers with the values a test sets and records what it was asked.
    /// </summary>
    public sealed class FakeParishRepository: IParishRepository
    {
        /// <summary>Gets or sets the page answered by GetParishListAsync.</summary>
        public PagedResult<ParishListResult> Page { get; set; } = new();

        /// <summary>Gets or sets the parish answered by GetParishByIdAsync.</summary>
        public ParishResult? Parish { get; set; }

        /// <summary>Gets or sets the lists answered by GetParishOptionsAsync.</summary>
        public ParishOptionsResult Options { get; set; } = new();

        /// <summary>Gets or sets the user page answered by GetParishUsersAsync.</summary>
        public ParishUserPageResult? UserPage { get; set; }

        /// <summary>Gets or sets the file name answered by GetLogoFileNameAsync.</summary>
        public string? LogoFileName { get; set; }

        /// <summary>Gets or sets the outcome answered by the add, update and delete methods.</summary>
        public ParishSaveResult Outcome { get; set; } = new() { Result = 1 };

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the number of calls of any method.</summary>
        public int Calls { get; private set; }

        /// <summary>Gets the password received by the last AddParishAsync or UpdateParishAsync call.</summary>
        public string? ReceivedPassword { get; private set; }

        /// <summary>Gets the parish received by the last AddParishAsync call.</summary>
        public ParishDTO? ReceivedAddInput { get; private set; }

        /// <summary>Gets the logo file name received by the last AddParishAsync or UpdateParishAsync call.</summary>
        public string? ReceivedLogoFileName { get; private set; }

        /// <summary>Gets the identifier received by the last GetParishByIdAsync, GetLogoFileNameAsync or DeleteParishAsync call.</summary>
        public int ReceivedId { get; private set; }

        /// <summary>Gets the diocese received by the last GetParishOptionsAsync call.</summary>
        public int? ReceivedDioceseId { get; private set; }

        /// <summary>Gets the query received by the last GetParishUsersAsync call.</summary>
        public ParishUserQueryDTO? ReceivedUserQuery { get; private set; }

        /// <summary>Counts the call and returns the configured page.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured page.</returns>
        public Task<PagedResult<ParishListResult>> GetParishListAsync(ParishQueryDTO query)
        {
            Calls++;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Page);
        }

        /// <summary>Records the identifier and returns the configured parish.</summary>
        /// <param name="id">The parish identifier.</param>
        /// <returns>The configured parish.</returns>
        public Task<ParishResult?> GetParishByIdAsync(int id)
        {
            Calls++;
            ReceivedId = id;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Parish);
        }

        /// <summary>Records the diocese and returns the configured lists.</summary>
        /// <param name="dioceseId">The diocese.</param>
        /// <returns>The configured lists.</returns>
        public Task<ParishOptionsResult> GetParishOptionsAsync(int? dioceseId)
        {
            Calls++;
            ReceivedDioceseId = dioceseId;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Options);
        }

        /// <summary>Records the query and returns the configured user page.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured user page.</returns>
        public Task<ParishUserPageResult?> GetParishUsersAsync(ParishUserQueryDTO query)
        {
            Calls++;
            ReceivedUserQuery = query;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(UserPage);
        }

        /// <summary>Records the identifier and returns the configured file name.</summary>
        /// <param name="id">The parish identifier.</param>
        /// <returns>The configured file name.</returns>
        public Task<string?> GetLogoFileNameAsync(int id)
        {
            Calls++;
            ReceivedId = id;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(LogoFileName);
        }

        /// <summary>Records the parish, the password and the logo name and returns the configured outcome.</summary>
        /// <param name="input">The new parish.</param>
        /// <param name="password">The password.</param>
        /// <param name="logoFileName">The logo name.</param>
        /// <returns>The configured outcome.</returns>
        public Task<ParishSaveResult> AddParishAsync(ParishDTO input, string password, string? logoFileName)
        {
            Calls++;
            ReceivedAddInput = input;
            ReceivedPassword = password;
            ReceivedLogoFileName = logoFileName;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Records the logo name and returns the configured outcome (an update carries no administrator password).</summary>
        /// <param name="input">The changes.</param>
        /// <param name="logoFileName">The logo name.</param>
        /// <returns>The configured outcome.</returns>
        public Task<ParishSaveResult> UpdateParishAsync(ParishUpdateDTO input, string? logoFileName)
        {
            Calls++;
            ReceivedLogoFileName = logoFileName;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Records the identifier and returns the configured outcome.</summary>
        /// <param name="id">The parish identifier.</param>
        /// <returns>The configured outcome.</returns>
        public Task<ParishSaveResult> DeleteParishAsync(int id)
        {
            Calls++;
            ReceivedId = id;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }
    }
}
