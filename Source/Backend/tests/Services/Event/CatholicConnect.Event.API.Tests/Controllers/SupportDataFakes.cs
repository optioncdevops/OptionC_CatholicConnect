namespace CatholicConnect.Event.API.Tests.Controllers
{
    /// <summary>
    /// Hand-written fake of ISupportDataService: every method answers with the same configured ResultArgs and records its name and argument.
    /// </summary>
    public sealed class FakeSupportDataService: ISupportDataService
    {
        /// <summary>Gets or sets the answer of every method.</summary>
        public ResultArgs Answer { get; set; } = new() { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.Success };

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the last argument received.</summary>
        public object? LastArgument { get; private set; }

        /// <summary>Gets the identifier received by the last update.</summary>
        public int LastId { get; private set; }

        /// <summary>Records GetSupportDataListAsync.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetSupportDataListAsync(SupportDataQueryDTO query)
        {
            Calls.Add(nameof(GetSupportDataListAsync));
            LastArgument = query;
            return Task.FromResult(Answer);
        }

        /// <summary>Records GetSupportDataByIdAsync.</summary>
        /// <param name="key">The key.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetSupportDataByIdAsync(SupportDataKeyDTO key)
        {
            Calls.Add(nameof(GetSupportDataByIdAsync));
            LastArgument = key;
            return Task.FromResult(Answer);
        }

        /// <summary>Records GetCountryListAsync.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetCountryListAsync(CountryQueryDTO query)
        {
            Calls.Add(nameof(GetCountryListAsync));
            LastArgument = query;
            return Task.FromResult(Answer);
        }

        /// <summary>Records GetStateListAsync.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetStateListAsync(StateQueryDTO query)
        {
            Calls.Add(nameof(GetStateListAsync));
            LastArgument = query;
            return Task.FromResult(Answer);
        }

        /// <summary>Records AddSupportDataAsync.</summary>
        /// <param name="input">The body.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> AddSupportDataAsync(SupportDataDTO input)
        {
            Calls.Add(nameof(AddSupportDataAsync));
            LastArgument = input;
            return Task.FromResult(Answer);
        }

        /// <summary>Records UpdateSupportDataAsync.</summary>
        /// <param name="id">The identifier.</param>
        /// <param name="input">The body.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UpdateSupportDataAsync(int id, SupportDataDTO input)
        {
            Calls.Add(nameof(UpdateSupportDataAsync));
            LastId = id;
            LastArgument = input;
            return Task.FromResult(Answer);
        }

        /// <summary>Records DeleteSupportDataAsync.</summary>
        /// <param name="key">The key.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> DeleteSupportDataAsync(SupportDataKeyDTO key)
        {
            Calls.Add(nameof(DeleteSupportDataAsync));
            LastArgument = key;
            return Task.FromResult(Answer);
        }
    }

    /// <summary>
    /// Hand-written fake of IAuthenticationRepository for the access tests: answers the right configured per feature (Deny when none) and records the
    /// features asked for.
    /// </summary>
    public sealed class FakeAccessRepository: IAuthenticationRepository
    {
        /// <summary>Gets the right of each feature id (a feature without an entry is Deny).</summary>
        public Dictionary<int, int> Rights { get; } = [];

        /// <summary>Gets the feature ids asked for, in order.</summary>
        public List<int> Asked { get; } = [];

        /// <summary>Not used by the access tests.</summary>
        /// <param name="email">Ignored.</param>
        /// <param name="password">Ignored.</param>
        /// <returns>An empty look-up.</returns>
        public Task<AccountLookupResult> GetAccountByEmailAsync(string email, string password)
        {
            return Task.FromResult(new AccountLookupResult());
        }

        /// <summary>Not used by the access tests.</summary>
        /// <param name="userId">Ignored.</param>
        /// <param name="roleId">Ignored.</param>
        /// <returns>An empty look-up.</returns>
        public Task<AccountLookupResult> GetAccountByIdAsync(int userId, int roleId)
        {
            return Task.FromResult(new AccountLookupResult());
        }

        /// <summary>Records the feature and answers its configured right.</summary>
        /// <param name="featureId">The feature.</param>
        /// <returns>The right, or Deny.</returns>
        public Task<int> GetAccessRightAsync(int featureId)
        {
            Asked.Add(featureId);
            return Task.FromResult(Rights.GetValueOrDefault(featureId, (int)AccessRight.Deny));
        }

        /// <summary>Not used by the access tests.</summary>
        /// <param name="input">Ignored.</param>
        /// <returns>Zero.</returns>
        public Task<int> ChangePasswordAsync(ChangePasswordDTO input)
        {
            return Task.FromResult(0);
        }
    }

    /// <summary>
    /// Hand-written fake of IJwtTokenGenerator for the access tests (never called).
    /// </summary>
    public sealed class FakeTokenGenerator: IJwtTokenGenerator
    {
        /// <summary>Returns a fixed token.</summary>
        /// <param name="account">Ignored.</param>
        /// <returns>The fixed token.</returns>
        public TokenResult CreateToken(AccountBaseResult account)
        {
            return new TokenResult { Token = "token", ExpiresAt = DateTime.UnixEpoch };
        }
    }
}
