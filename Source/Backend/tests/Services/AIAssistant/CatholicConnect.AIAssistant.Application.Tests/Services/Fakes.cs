namespace CatholicConnect.AIAssistant.Application.Tests.Services
{
    /// <summary>
    /// A fake IAICustomerRepository: it counts the calls, remembers the last argument and answers with configured values; it throws when told to.
    /// </summary>
    public sealed class FakeAICustomerRepository: IAICustomerRepository
    {
        /// <summary>Gets or sets the page the list returns.</summary>
        public PagedResult<AICustomerItemResult> Page { get; set; } = new();

        /// <summary>Gets or sets the customer the read returns; null means no such account.</summary>
        public AICustomerDetailResult? Detail { get; set; }

        /// <summary>Gets or sets the outcome of the add.</summary>
        public AICustomerSaveResult Saved { get; set; } = new() { Id = 1 };

        /// <summary>Gets or sets the outcome of the update.</summary>
        public AICustomerUpdateResult Updated { get; set; } = new() { RowsAffected = 1 };

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the number of calls.</summary>
        public int Calls { get; private set; }

        /// <summary>Gets the argument of the last call.</summary>
        public object? ReceivedArgument { get; private set; }

        /// <summary>
        /// Records one call and throws when configured to.
        /// </summary>
        /// <param name="argument">The argument of the call.</param>
        public void Record(object argument)
        {
            Calls++;
            ReceivedArgument = argument;
            if (Throws)
            {
                throw new InvalidOperationException("fake failure");
            }
        }

        /// <summary>
        /// Returns the configured page.
        /// </summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured page.</returns>
        public Task<PagedResult<AICustomerItemResult>> GetAICustomerListAsync(AICustomerQueryDTO query)
        {
            Record(query);
            return Task.FromResult(Page);
        }

        /// <summary>
        /// Returns the configured customer.
        /// </summary>
        /// <param name="key">The key.</param>
        /// <returns>The configured customer.</returns>
        public Task<AICustomerDetailResult?> GetAICustomerByIdAsync(AICustomerKeyDTO key)
        {
            Record(key);
            return Task.FromResult(Detail);
        }

        /// <summary>
        /// Returns the configured add outcome.
        /// </summary>
        /// <param name="input">The input.</param>
        /// <returns>The configured outcome.</returns>
        public Task<AICustomerSaveResult> AddAICustomerAsync(AICustomerDTO input)
        {
            Record(input);
            return Task.FromResult(Saved);
        }

        /// <summary>
        /// Returns the configured update outcome.
        /// </summary>
        /// <param name="input">The input.</param>
        /// <returns>The configured outcome.</returns>
        public Task<AICustomerUpdateResult> UpdateAICustomerAsync(AICustomerUpdateDTO input)
        {
            Record(input);
            return Task.FromResult(Updated);
        }

        /// <summary>Gets or sets the keys the key list returns.</summary>
        public List<AIAccountKeyResult> Keys { get; set; } = [new AIAccountKeyResult { KeyId = 7, Source = 2, ProviderId = 1, ProviderName = "Gemini", IsLinkActive = true, UsedForProvider = true }];

        /// <summary>Gets or sets the outcome of the platform key link (ActionId 8).</summary>
        public AIRowsAffectedResult Linked { get; set; } = new() { RowsAffected = 1 };

        /// <summary>Gets or sets the outcome of the platform key switch (ActionId 9).</summary>
        public AIRowsAffectedResult Switched { get; set; } = new() { RowsAffected = 1 };

        /// <summary>
        /// Returns the configured keys.
        /// </summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured keys.</returns>
        public Task<List<AIAccountKeyResult>> GetAIAccountKeyListAsync(AIAccountKeyQueryDTO query)
        {
            Record(query);
            return Task.FromResult(Keys);
        }

        /// <summary>
        /// Returns the configured link outcome.
        /// </summary>
        /// <param name="input">The input.</param>
        /// <returns>The configured outcome.</returns>
        public Task<AIRowsAffectedResult> AddAIAccountPlatformKeyAsync(AIAccountPlatformKeyDTO input)
        {
            Record(input);
            return Task.FromResult(Linked);
        }

        /// <summary>
        /// Returns the configured switch outcome.
        /// </summary>
        /// <param name="input">The input.</param>
        /// <returns>The configured outcome.</returns>
        public Task<AIRowsAffectedResult> UpdateAIAccountPlatformKeyAsync(AIAccountPlatformKeyUpdateDTO input)
        {
            Record(input);
            return Task.FromResult(Switched);
        }

        /// <summary>Gets or sets the model options the picker returns.</summary>
        public List<AIAccountModelOptionResult> ModelOptions { get; set; } = [new AIAccountModelOptionResult { Id = 1, DisplayName = "Small model", ModelCode = "small", SizeTier = 1, ProviderId = 1 }];

        /// <summary>
        /// Returns the configured model options.
        /// </summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured options.</returns>
        public Task<List<AIAccountModelOptionResult>> GetAIAccountModelOptionListAsync(AIAccountModelOptionQueryDTO query)
        {
            Record(query);
            return Task.FromResult(ModelOptions);
        }
    }

    /// <summary>
    /// A fake IAICustomerUserRepository: it counts the calls, remembers the last argument and answers with configured values; it throws when told to.
    /// </summary>
    public sealed class FakeAICustomerUserRepository: IAICustomerUserRepository
    {
        /// <summary>Gets or sets the page the list returns.</summary>
        public PagedResult<AICustomerUserResult> Page { get; set; } = new();

        /// <summary>Gets or sets the outcome of the set and of the single update.</summary>
        public AICustomerUpdateResult Updated { get; set; } = new() { RowsAffected = 1 };

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the number of calls.</summary>
        public int Calls { get; private set; }

        /// <summary>Gets the argument of the last call.</summary>
        public object? ReceivedArgument { get; private set; }

        /// <summary>
        /// Records one call and throws when configured to.
        /// </summary>
        /// <param name="argument">The argument of the call.</param>
        public void Record(object argument)
        {
            Calls++;
            ReceivedArgument = argument;
            if (Throws)
            {
                throw new InvalidOperationException("fake failure");
            }
        }

        /// <summary>
        /// Returns the configured page.
        /// </summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured page.</returns>
        public Task<PagedResult<AICustomerUserResult>> GetAICustomerUserListAsync(AICustomerUserQueryDTO query)
        {
            Record(query);
            return Task.FromResult(Page);
        }

        /// <summary>
        /// Returns the configured outcome.
        /// </summary>
        /// <param name="input">The input.</param>
        /// <returns>The configured outcome.</returns>
        public Task<AICustomerUpdateResult> SaveAICustomerUsersAsync(AICustomerUserSetDTO input)
        {
            Record(input);
            return Task.FromResult(Updated);
        }

        /// <summary>
        /// Returns the configured outcome.
        /// </summary>
        /// <param name="input">The input.</param>
        /// <returns>The configured outcome.</returns>
        public Task<AICustomerUpdateResult> UpdateAICustomerUserAsync(AICustomerUserDTO input)
        {
            Record(input);
            return Task.FromResult(Updated);
        }
    }

    /// <summary>
    /// A fake IStaffAccessRepository: it answers with a configured right and throws when told to.
    /// </summary>
    public sealed class FakeStaffAccessRepository: IStaffAccessRepository
    {
        /// <summary>Gets or sets the right every call returns: 0 none, 1 Read/Write, 2 Read only.</summary>
        public int Right { get; set; }

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the number of calls.</summary>
        public int Calls { get; private set; }

        /// <summary>Gets the feature of the last call.</summary>
        public int LastFeatureId { get; private set; }

        /// <summary>
        /// Returns the configured right.
        /// </summary>
        /// <param name="featureId">The feature.</param>
        /// <returns>The configured right.</returns>
        public Task<int> GetStaffAccessRightAsync(int featureId)
        {
            Calls++;
            LastFeatureId = featureId;
            return Throws ? throw new InvalidOperationException("fake failure") : Task.FromResult(Right);
        }
    }

    /// <summary>
    /// The user contexts the service tests use.
    /// </summary>
    public static class TestUsers
    {
        /// <summary>A signed-in staff user.</summary>
        /// <returns>The user context.</returns>
        public static UserContextData SignedIn()
        {
            return new UserContextData { UserId = 7, RoleId = 1 };
        }

        /// <summary>A request without a user.</summary>
        /// <returns>An empty user context.</returns>
        public static UserContextData Anonymous()
        {
            return new UserContextData();
        }
    }
}
