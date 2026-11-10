namespace CatholicConnect.ParishAcutis.Application.Tests.Services
{
    /// <summary>
    /// Hand-written fake of IDioceseRepository: answers with the values a test sets and records what it was asked.
    /// </summary>
    public sealed class FakeDioceseRepository: IDioceseRepository
    {
        /// <summary>Gets or sets the page answered by GetDioceseListAsync.</summary>
        public PagedResult<DioceseListResult> Page { get; set; } = new();

        /// <summary>Gets or sets the diocese answered by GetDioceseByIdAsync.</summary>
        public DioceseResult? Diocese { get; set; }

        /// <summary>Gets or sets the lists answered by GetDioceseOptionsAsync.</summary>
        public DioceseOptionsResult Options { get; set; } = new();

        /// <summary>Gets or sets the user page answered by GetDioceseUsersAsync.</summary>
        public DioceseUserPageResult? UserPage { get; set; }

        /// <summary>Gets or sets the file name answered by GetLogoFileNameAsync.</summary>
        public string? LogoFileName { get; set; }

        /// <summary>Gets or sets the outcome answered by the add, update and delete methods.</summary>
        public DioceseSaveResult Outcome { get; set; } = new() { Result = 1 };

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the number of calls of any method.</summary>
        public int Calls { get; private set; }

        /// <summary>Gets the password hash received by the last AddDioceseAsync or UpdateDioceseAsync call.</summary>
        public string? ReceivedHash { get; private set; }

        /// <summary>Gets the logo file name received by the last AddDioceseAsync or UpdateDioceseAsync call.</summary>
        public string? ReceivedLogoFileName { get; private set; }

        /// <summary>Gets the identifier received by the last GetDioceseByIdAsync, GetLogoFileNameAsync or DeleteDioceseAsync call.</summary>
        public int ReceivedId { get; private set; }

        /// <summary>Gets the query received by the last GetDioceseUsersAsync call.</summary>
        public DioceseUserQueryDTO? ReceivedUserQuery { get; private set; }

        /// <summary>Counts the call and returns the configured page.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured page.</returns>
        public Task<PagedResult<DioceseListResult>> GetDioceseListAsync(DioceseQueryDTO query)
        {
            Calls++;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Page);
        }

        /// <summary>Records the identifier and returns the configured diocese.</summary>
        /// <param name="id">The diocese identifier.</param>
        /// <returns>The configured diocese.</returns>
        public Task<DioceseResult?> GetDioceseByIdAsync(int id)
        {
            Calls++;
            ReceivedId = id;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Diocese);
        }

        /// <summary>Counts the call and returns the configured lists.</summary>
        /// <returns>The configured lists.</returns>
        public Task<DioceseOptionsResult> GetDioceseOptionsAsync()
        {
            Calls++;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Options);
        }

        /// <summary>Records the query and returns the configured user page.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured user page.</returns>
        public Task<DioceseUserPageResult?> GetDioceseUsersAsync(DioceseUserQueryDTO query)
        {
            Calls++;
            ReceivedUserQuery = query;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(UserPage);
        }

        /// <summary>Records the identifier and returns the configured file name.</summary>
        /// <param name="id">The diocese identifier.</param>
        /// <returns>The configured file name.</returns>
        public Task<string?> GetLogoFileNameAsync(int id)
        {
            Calls++;
            ReceivedId = id;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(LogoFileName);
        }

        /// <summary>Records the hash and logo name and returns the configured outcome.</summary>
        /// <param name="input">The new diocese.</param>
        /// <param name="passwordHash">The hash.</param>
        /// <param name="logoFileName">The logo name.</param>
        /// <returns>The configured outcome.</returns>
        public Task<DioceseSaveResult> AddDioceseAsync(DioceseDTO input, string passwordHash, string? logoFileName)
        {
            Calls++;
            ReceivedHash = passwordHash;
            ReceivedLogoFileName = logoFileName;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Records the hash and logo name and returns the configured outcome.</summary>
        /// <param name="input">The changes.</param>
        /// <param name="passwordHash">The hash, or null.</param>
        /// <param name="logoFileName">The logo name.</param>
        /// <returns>The configured outcome.</returns>
        public Task<DioceseSaveResult> UpdateDioceseAsync(DioceseUpdateDTO input, string? passwordHash, string? logoFileName)
        {
            Calls++;
            ReceivedHash = passwordHash;
            ReceivedLogoFileName = logoFileName;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }

        /// <summary>Records the identifier and returns the configured outcome.</summary>
        /// <param name="id">The diocese identifier.</param>
        /// <returns>The configured outcome.</returns>
        public Task<DioceseSaveResult> DeleteDioceseAsync(int id)
        {
            Calls++;
            ReceivedId = id;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }
    }
}
