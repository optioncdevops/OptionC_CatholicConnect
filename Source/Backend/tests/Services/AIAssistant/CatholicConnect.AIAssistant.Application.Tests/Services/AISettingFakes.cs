namespace CatholicConnect.AIAssistant.Application.Tests.Services
{
    /// <summary>
    /// A hand-written IAISettingRepository for the service and store tests: it keeps the stored overrides in memory, records the calls and can be told to throw.
    /// </summary>
    public sealed class FakeAISettingRepository: IAISettingRepository
    {
        /// <summary>Gets the stored overrides by code.</summary>
        public Dictionary<string, string> Stored { get; } = [];

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the argument of the last save.</summary>
        public AISettingUpdateDTO? LastSave { get; private set; }

        /// <summary>Gets the argument of the last single reset.</summary>
        public AISettingCodeDTO? LastReset { get; private set; }

        /// <summary>
        /// Returns the stored overrides by code.
        /// </summary>
        /// <returns>The overrides.</returns>
        public Task<List<AISettingOverrideResult>> GetAISettingOverrideListAsync()
        {
            Calls.Add(nameof(GetAISettingOverrideListAsync));
            if (Throws)
            {
                throw new InvalidOperationException("The database is not reachable.");
            }

            return Task.FromResult(Stored.OrderBy(item => item.Key, StringComparer.Ordinal).Select(item => new AISettingOverrideResult { Code = item.Key, Value = item.Value, UpdatedAt = new DateTime(2026, 12, 10, 0, 0, 0, DateTimeKind.Utc) }).ToList());
        }

        /// <summary>
        /// Stores the given values.
        /// </summary>
        /// <param name="input">The codes and values.</param>
        /// <returns>The number of settings saved.</returns>
        public Task<AIRowsAffectedResult> UpdateAISettingListAsync(AISettingUpdateDTO input)
        {
            Calls.Add(nameof(UpdateAISettingListAsync));
            ArgumentNullException.ThrowIfNull(input);
            if (Throws)
            {
                throw new InvalidOperationException("The database is not reachable.");
            }

            LastSave = input;
            foreach (var item in input.Settings)
            {
                Stored[item.Code] = item.Value;
            }

            return Task.FromResult(new AIRowsAffectedResult { RowsAffected = input.Settings.Count });
        }

        /// <summary>
        /// Removes one stored value.
        /// </summary>
        /// <param name="input">The setting code.</param>
        /// <returns>1 when a value was removed, else 0.</returns>
        public Task<AIRowsAffectedResult> ResetAISettingAsync(AISettingCodeDTO input)
        {
            Calls.Add(nameof(ResetAISettingAsync));
            ArgumentNullException.ThrowIfNull(input);
            if (Throws)
            {
                throw new InvalidOperationException("The database is not reachable.");
            }

            LastReset = input;
            return Task.FromResult(new AIRowsAffectedResult { RowsAffected = Stored.Remove(input.Code) ? 1 : 0 });
        }

        /// <summary>
        /// Removes every stored value.
        /// </summary>
        /// <returns>The number of values removed.</returns>
        public Task<AIRowsAffectedResult> ResetAISettingListAsync()
        {
            Calls.Add(nameof(ResetAISettingListAsync));
            if (Throws)
            {
                throw new InvalidOperationException("The database is not reachable.");
            }

            int count = Stored.Count;
            Stored.Clear();
            return Task.FromResult(new AIRowsAffectedResult { RowsAffected = count });
        }
    }

    /// <summary>
    /// A hand-written IAISettingStore for the service tests: it answers the code defaults as the base values and counts the refreshes.
    /// </summary>
    public sealed class FakeAISettingStore: IAISettingStore
    {
        /// <summary>Gets or sets the AIChat settings.</summary>
        public AIChatSetting Chat { get; set; } = new();

        /// <summary>Gets or sets the AIRetention settings.</summary>
        public AIRetentionSetting Retention { get; set; } = new();

        /// <summary>Gets or sets the base values by code that differ from the code default (the appsettings values).</summary>
        public Dictionary<string, string> BaseValues { get; } = [];

        /// <summary>Gets the number of refreshes asked for.</summary>
        public int Refreshes { get; private set; }

        /// <summary>
        /// Answers the configured base value, else the code default.
        /// </summary>
        /// <param name="definition">The setting.</param>
        /// <returns>The value as text.</returns>
        public string GetBaseValue(AISettingDefinition definition)
        {
            ArgumentNullException.ThrowIfNull(definition);
            return BaseValues.TryGetValue(definition.Code, out string? value) ? value : definition.DefaultValue;
        }

        /// <summary>
        /// Counts the refresh.
        /// </summary>
        /// <returns>Always true.</returns>
        public Task<bool> RefreshAsync()
        {
            Refreshes++;
            return Task.FromResult(true);
        }
    }

    /// <summary>
    /// A hand-written IServiceScopeFactory that gives every scope a provider holding the one repository the store reads.
    /// </summary>
    /// <param name="repository">The repository every scope resolves.</param>
    public sealed class FakeScopeFactory(IAISettingRepository repository): IServiceScopeFactory
    {
        private readonly ServiceProvider _provider = new ServiceCollection().AddSingleton(repository).BuildServiceProvider();

        /// <summary>
        /// Creates a scope of the provider that resolves the repository.
        /// </summary>
        /// <returns>The scope.</returns>
        public IServiceScope CreateScope()
        {
            return _provider.CreateScope();
        }
    }
}
