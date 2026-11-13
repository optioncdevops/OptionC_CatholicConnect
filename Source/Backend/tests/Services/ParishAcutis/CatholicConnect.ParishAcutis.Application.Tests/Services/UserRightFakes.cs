namespace CatholicConnect.ParishAcutis.Application.Tests.Services
{
    /// <summary>
    /// Hand-written fake of IUserRightRepository: answers with the values a test sets and records what it was asked.
    /// </summary>
    public sealed class FakeUserRightRepository: IUserRightRepository
    {
        /// <summary>Gets or sets the roles answered by GetRightRoleListAsync.</summary>
        public List<UserRightOptionResult> Roles { get; set; } = [];

        /// <summary>Gets or sets the page answered by GetRightDioceseListAsync.</summary>
        public PagedResult<UserRightDioceseResult> Page { get; set; } = new();

        /// <summary>Gets or sets the page answered by GetRightParishListAsync.</summary>
        public PagedResult<UserRightParishResult> ParishPage { get; set; } = new();

        /// <summary>Gets or sets the read answered by GetRightsAsync.</summary>
        public UserRightsReadResult Read { get; set; } = new() { Result = (int)UserRightStatus.Done, RoleName = "Member Service" };

        /// <summary>Gets or sets the outcome answered by SaveRightsAsync.</summary>
        public UserRightSaveResult Outcome { get; set; } = new() { Result = (int)UserRightStatus.Done, Changed = 2 };

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the number of calls of any method.</summary>
        public int Calls { get; private set; }

        /// <summary>Gets the last query or input received.</summary>
        public object? ReceivedArgument { get; private set; }

        /// <summary>Records the query and returns the configured roles.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured roles.</returns>
        public Task<List<UserRightOptionResult>> GetRightRoleListAsync(UserRightPortalDTO query)
        {
            Calls++;
            ReceivedArgument = query;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Roles);
        }

        /// <summary>Records the query and returns the configured page.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured page.</returns>
        public Task<PagedResult<UserRightDioceseResult>> GetRightDioceseListAsync(UserRightDioceseQueryDTO query)
        {
            Calls++;
            ReceivedArgument = query;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Page);
        }

        /// <summary>Records the query and returns the configured parish page.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured parish page.</returns>
        public Task<PagedResult<UserRightParishResult>> GetRightParishListAsync(UserRightParishQueryDTO query)
        {
            Calls++;
            ReceivedArgument = query;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(ParishPage);
        }

        /// <summary>Records the query and returns the configured read.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured read.</returns>
        public Task<UserRightsReadResult> GetRightsAsync(UserRightScopeDTO query)
        {
            Calls++;
            ReceivedArgument = query;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Read);
        }

        /// <summary>Records the input and returns the configured outcome.</summary>
        /// <param name="input">The rights to save.</param>
        /// <returns>The configured outcome.</returns>
        public Task<UserRightSaveResult> SaveRightsAsync(UserRightDTO input)
        {
            Calls++;
            ReceivedArgument = input;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Outcome);
        }
    }
}
