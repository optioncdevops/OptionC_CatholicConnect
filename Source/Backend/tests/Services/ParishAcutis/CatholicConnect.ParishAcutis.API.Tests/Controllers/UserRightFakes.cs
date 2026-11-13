namespace CatholicConnect.ParishAcutis.API.Tests.Controllers
{
    /// <summary>
    /// Hand-written fake of IUserRightService: every method answers with the same configured ResultArgs and records its name and argument.
    /// </summary>
    public sealed class FakeUserRightService: IUserRightService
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
        public Task<ResultArgs> Record(string name, object? argument = null)
        {
            Calls.Add(name);
            LastArgument = argument;
            return Task.FromResult(Answer);
        }

        /// <summary>Records GetRightRoleListAsync.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetRightRoleListAsync(UserRightPortalDTO query)
        {
            return Record(nameof(GetRightRoleListAsync), query);
        }

        /// <summary>Records GetRightDioceseListAsync.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetRightDioceseListAsync(UserRightDioceseQueryDTO query)
        {
            return Record(nameof(GetRightDioceseListAsync), query);
        }

        /// <summary>Records GetRightParishListAsync.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetRightParishListAsync(UserRightParishQueryDTO query)
        {
            return Record(nameof(GetRightParishListAsync), query);
        }

        /// <summary>Records GetRightsAsync.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetRightsAsync(UserRightScopeDTO query)
        {
            return Record(nameof(GetRightsAsync), query);
        }

        /// <summary>Records SaveRightsAsync.</summary>
        /// <param name="input">The body.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> SaveRightsAsync(UserRightDTO input)
        {
            return Record(nameof(SaveRightsAsync), input);
        }
    }
}
