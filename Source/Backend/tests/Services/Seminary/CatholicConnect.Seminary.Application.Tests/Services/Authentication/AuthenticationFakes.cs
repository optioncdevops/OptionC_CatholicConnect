namespace CatholicConnect.Seminary.Application.Tests.Services.Authentication
{
    /// <summary>
    /// Hand-written fake of IAuthenticationRepository for the AuthenticationService tests: answers what a test sets and records what the service asked.
    /// </summary>
    public sealed class FakeAuthenticationRepository: IAuthenticationRepository
    {
        /// <summary>Gets or sets the account every account look-up answers (null = unknown).</summary>
        public AccountCredentialResult? Account { get; set; }

        /// <summary>Gets or sets the seminaries GetMembershipsAsync answers.</summary>
        public List<SeminaryChoiceResult> Seminaries { get; set; } = [];

        /// <summary>Gets or sets the memberships GetAccessAsync answers, by seminary (missing = no membership).</summary>
        public Dictionary<int, MembershipAccessResult> Access { get; } = [];

        /// <summary>Gets or sets the menu GetMenuAsync answers.</summary>
        public List<MenuEntryResult> Menu { get; set; } = [];

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throw { get; set; }

        /// <summary>Gets the e-mail the last e-mail look-up used.</summary>
        public string? LookedUpEmail { get; private set; }

        /// <summary>Gets the feature the last access look-up asked for.</summary>
        public int? AskedFeature { get; private set; }

        /// <summary>Gets the seminaries a sign-in was recorded in.</summary>
        public List<int> RecordedSignIns { get; } = [];

        /// <summary>
        /// Answers Account, or throws when Throw is set.
        /// </summary>
        /// <param name="email">The e-mail asked for.</param>
        /// <param name="password">The password (ignored).</param>
        /// <returns>The account.</returns>
        public Task<AccountCredentialResult?> GetAccountByEmailAsync(string email, string password)
        {
            if (Throw)
            {
                throw new InvalidOperationException("Test failure.");
            }

            LookedUpEmail = email;
            return Task.FromResult(Account);
        }

        /// <summary>
        /// Answers Account when its id matches, or throws when Throw is set.
        /// </summary>
        /// <param name="userId">The account asked for.</param>
        /// <returns>The account, or null.</returns>
        public Task<AccountCredentialResult?> GetAccountByIdAsync(int userId)
        {
            if (Throw)
            {
                throw new InvalidOperationException("Test failure.");
            }

            return Task.FromResult(Account?.UserId == userId ? Account : null);
        }

        /// <summary>
        /// Answers Seminaries.
        /// </summary>
        /// <param name="userId">The account (ignored).</param>
        /// <returns>The seminaries.</returns>
        public Task<List<SeminaryChoiceResult>> GetMembershipsAsync(int userId)
        {
            return Task.FromResult(Seminaries);
        }

        /// <summary>
        /// Answers the membership of the seminary from Access and records the feature.
        /// </summary>
        /// <param name="userId">The account (ignored).</param>
        /// <param name="seminaryId">The seminary.</param>
        /// <param name="featureId">The feature.</param>
        /// <returns>The membership, or null.</returns>
        public Task<MembershipAccessResult?> GetAccessAsync(int userId, int seminaryId, int? featureId)
        {
            AskedFeature = featureId;
            return Task.FromResult(Access.TryGetValue(seminaryId, out var membership) ? membership : null);
        }

        /// <summary>
        /// Answers Menu.
        /// </summary>
        /// <param name="userId">The account (ignored).</param>
        /// <param name="seminaryId">The seminary (ignored).</param>
        /// <returns>The menu.</returns>
        public Task<List<MenuEntryResult>> GetMenuAsync(int userId, int seminaryId)
        {
            return Task.FromResult(Menu);
        }

        /// <summary>
        /// Records the seminary of a sign-in.
        /// </summary>
        /// <param name="userId">The account (ignored).</param>
        /// <param name="seminaryId">The seminary.</param>
        /// <returns>1.</returns>
        public Task<int> RecordSignInAsync(int userId, int seminaryId)
        {
            RecordedSignIns.Add(seminaryId);
            return Task.FromResult(1);
        }
    }

    /// <summary>
    /// Hand-written fake of IJwtTokenGenerator: records the user it signed and answers a fixed token.
    /// </summary>
    public sealed class FakeTokenGenerator: IJwtTokenGenerator
    {
        /// <summary>The token every call answers.</summary>
        public const string Token = "test-token";

        /// <summary>Gets the user of the last token, or null when none was signed.</summary>
        public SessionUserResult? SignedUser { get; private set; }

        /// <summary>
        /// Records the user and answers the fixed token.
        /// </summary>
        /// <param name="user">The user to sign.</param>
        /// <returns>The fixed token.</returns>
        public TokenResult CreateToken(SessionUserResult user)
        {
            SignedUser = user;
            return new TokenResult { Token = Token, ExpiresAt = new DateTime(2030, 1, 1, 0, 0, 0, DateTimeKind.Utc) };
        }
    }
}
