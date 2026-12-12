namespace CatholicConnect.AIAssistant.Application.Tests.Services
{
    /// <summary>
    /// A fake IAICustomerKeyRepository: it counts the calls, remembers the stored key input and answers with configured values; it throws when told to.
    /// </summary>
    public sealed class FakeAICustomerKeyRepository: IAICustomerKeyRepository
    {
        /// <summary>Gets or sets the providers the list returns.</summary>
        public List<AIProviderResult> Providers { get; set; } = [new AIProviderResult { Id = 1, Code = "anthropic", Name = "Anthropic", Kind = 1 }];

        /// <summary>Gets or sets the platform keys the list returns.</summary>
        public List<AIPlatformKeyResult> PlatformKeys { get; set; } = [new AIPlatformKeyResult { Id = 4, Label = "OptionC platform key", ProviderId = 1, ProviderName = "Anthropic", Status = 1 }];

        /// <summary>Gets or sets the outcome of the add.</summary>
        public AICustomerApiKeySaveResult Saved { get; set; } = new() { Id = 15 };

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the number of calls.</summary>
        public int Calls { get; private set; }

        /// <summary>Gets the input of the last add.</summary>
        public AICustomerApiKeyStoreDTO? Stored { get; private set; }

        /// <summary>
        /// Returns the configured providers.
        /// </summary>
        /// <returns>The configured providers.</returns>
        public Task<List<AIProviderResult>> GetAIProviderListAsync()
        {
            Calls++;
            return Throws ? throw new InvalidOperationException("fake failure") : Task.FromResult(Providers);
        }

        /// <summary>
        /// Returns the configured platform keys.
        /// </summary>
        /// <returns>The configured platform keys.</returns>
        public Task<List<AIPlatformKeyResult>> GetAIPlatformKeyListAsync()
        {
            Calls++;
            return Throws ? throw new InvalidOperationException("fake failure") : Task.FromResult(PlatformKeys);
        }

        /// <summary>
        /// Remembers the input and returns the configured outcome.
        /// </summary>
        /// <param name="input">The input.</param>
        /// <returns>The configured outcome.</returns>
        public Task<AICustomerApiKeySaveResult> AddAICustomerKeyAsync(AICustomerApiKeyStoreDTO input)
        {
            Calls++;
            Stored = input;
            return Throws ? throw new InvalidOperationException("fake failure") : Task.FromResult(Saved);
        }

        /// <summary>Gets or sets the page the key list returns.</summary>
        public PagedResult<AIKeyItemResult> KeyPage { get; set; } = new() { Items = [new AIKeyItemResult { Id = 9, Label = "Label", ProviderName = "Anthropic", Status = 1 }], TotalCount = 1, PageNumber = 1, PageSize = 10 };

        /// <summary>Gets or sets the outcome of the status change.</summary>
        public AIRowsAffectedResult StatusChanged { get; set; } = new() { RowsAffected = 1 };

        /// <summary>Gets the query of the last key list call.</summary>
        public AIKeyQueryDTO? KeyQuery { get; private set; }

        /// <summary>Gets the input of the last status change.</summary>
        public AIKeyStatusDTO? StatusInput { get; private set; }

        /// <summary>
        /// Remembers the query and returns the configured page.
        /// </summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured page.</returns>
        public Task<PagedResult<AIKeyItemResult>> GetAIKeyListAsync(AIKeyQueryDTO query)
        {
            Calls++;
            KeyQuery = query;
            return Throws ? throw new InvalidOperationException("fake failure") : Task.FromResult(KeyPage);
        }

        /// <summary>
        /// Remembers the input and returns the configured outcome.
        /// </summary>
        /// <param name="input">The input.</param>
        /// <returns>The configured outcome.</returns>
        public Task<AIRowsAffectedResult> UpdateAIKeyStatusAsync(AIKeyStatusDTO input)
        {
            Calls++;
            StatusInput = input;
            return Throws ? throw new InvalidOperationException("fake failure") : Task.FromResult(StatusChanged);
        }

        /// <summary>Gets or sets the outcome of the limit and models change.</summary>
        public AIRowsAffectedResult KeyUpdated { get; set; } = new() { RowsAffected = 1 };

        /// <summary>Gets the input of the last key edit.</summary>
        public AIKeyUpdateStoreDTO? KeyUpdateInput { get; private set; }

        /// <summary>Gets or sets the header the edit reads first (a platform key by default); null means the key does not exist.</summary>
        public AIKeyEditTargetResult? EditTarget { get; set; } = new() { Id = 9, AccountId = null, ProviderId = 2, Source = AIKeyStatus.PlatformSource, Label = "Shared" };

        /// <summary>
        /// Returns the configured header.
        /// </summary>
        /// <param name="keyId">The key.</param>
        /// <returns>The configured header, or null.</returns>
        public Task<AIKeyEditTargetResult?> GetAIKeyEditTargetAsync(int keyId)
        {
            Calls++;
            return Throws ? throw new InvalidOperationException("fake failure") : Task.FromResult(EditTarget);
        }

        /// <summary>
        /// Remembers the input and returns the configured outcome.
        /// </summary>
        /// <param name="input">The input.</param>
        /// <returns>The configured outcome.</returns>
        public Task<AIRowsAffectedResult> UpdateAIKeyAsync(AIKeyUpdateStoreDTO input)
        {
            Calls++;
            KeyUpdateInput = input;
            return Throws ? throw new InvalidOperationException("fake failure") : Task.FromResult(KeyUpdated);
        }

        /// <summary>Gets the input of the last platform key add.</summary>
        public AIPlatformKeyStoreDTO? StoredPlatform { get; private set; }

        /// <summary>
        /// Remembers the input and returns the configured outcome.
        /// </summary>
        /// <param name="input">The input.</param>
        /// <returns>The configured outcome.</returns>
        public Task<AICustomerApiKeySaveResult> AddAIPlatformKeyAsync(AIPlatformKeyStoreDTO input)
        {
            Calls++;
            StoredPlatform = input;
            return Throws ? throw new InvalidOperationException("fake failure") : Task.FromResult(Saved);
        }
    }

    /// <summary>
    /// A fake IAIAssistantRepository: it counts the calls, remembers the last input and answers with a configured row; it throws when told to.
    /// </summary>
    public sealed class FakeAIAssistantRepository: IAIAssistantRepository
    {
        /// <summary>Gets or sets the row the resolve returns; null means no row.</summary>
        public AIAssistantResult? Resolved { get; set; }

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the number of calls.</summary>
        public int Calls { get; private set; }

        /// <summary>Gets the input of the last call.</summary>
        public AIAssistantDTO? Received { get; private set; }

        /// <summary>
        /// Remembers the input and returns the configured row.
        /// </summary>
        /// <param name="access">The diocese, parish and user.</param>
        /// <returns>The configured row.</returns>
        public Task<AIAssistantResult?> ResolveAccessAsync(AIAssistantDTO access)
        {
            Calls++;
            Received = access;
            return Throws ? throw new InvalidOperationException("fake failure") : Task.FromResult(Resolved);
        }
    }

    /// <summary>
    /// A logger that keeps the formatted text and the whole exception text of every entry, so a test can prove that a secret never reaches a log.
    /// </summary>
    /// <typeparam name="T">The category type.</typeparam>
    public sealed class CapturingLogger<T>: ILogger<T>
    {
        /// <summary>Gets everything that was logged, one text per entry (message, then the exception with its message and stack).</summary>
        public List<string> Entries { get; } = [];

        /// <summary>
        /// Starts a scope; this logger keeps none.
        /// </summary>
        /// <typeparam name="TState">The state type.</typeparam>
        /// <param name="state">The state.</param>
        /// <returns>Always null.</returns>
        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull
        {
            return null;
        }

        /// <summary>
        /// Every level is enabled.
        /// </summary>
        /// <param name="logLevel">The level.</param>
        /// <returns>Always true.</returns>
        public bool IsEnabled(LogLevel logLevel)
        {
            return true;
        }

        /// <summary>
        /// Keeps the formatted message and the exception text.
        /// </summary>
        /// <typeparam name="TState">The state type.</typeparam>
        /// <param name="logLevel">The level.</param>
        /// <param name="eventId">The event id.</param>
        /// <param name="state">The state.</param>
        /// <param name="exception">The exception, or null.</param>
        /// <param name="formatter">The formatter.</param>
        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            ArgumentNullException.ThrowIfNull(formatter);
            Entries.Add(formatter(state, exception) + " " + exception);
        }
    }

    /// <summary>
    /// Master key settings the key tests use.
    /// </summary>
    public static class TestSecurity
    {
        /// <summary>The identifier of the test master key.</summary>
        public const string MasterKeyId = "test-k1";

        /// <summary>
        /// The settings with a freshly generated valid master key.
        /// </summary>
        /// <returns>The options.</returns>
        public static IOptions<AIAssistantSecuritySetting> Configured()
        {
            return Options.Create(new AIAssistantSecuritySetting { MasterKey = HashEncryption.GenerateKey(), MasterKeyId = MasterKeyId });
        }

        /// <summary>
        /// The settings with the given master key text.
        /// </summary>
        /// <param name="masterKey">The master key text, valid or not.</param>
        /// <returns>The options.</returns>
        public static IOptions<AIAssistantSecuritySetting> With(string masterKey)
        {
            return Options.Create(new AIAssistantSecuritySetting { MasterKey = masterKey, MasterKeyId = MasterKeyId });
        }
    }
}
