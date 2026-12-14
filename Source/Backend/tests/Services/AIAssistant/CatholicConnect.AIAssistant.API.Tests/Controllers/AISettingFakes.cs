namespace CatholicConnect.AIAssistant.API.Tests.Controllers
{
    /// <summary>
    /// A fake IAISettingService for the controller tests.
    /// </summary>
    public sealed class FakeAISettingService: FakeServiceBase, IAISettingService
    {
        /// <summary>Records a settings read.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetAISettingListAsync()
        {
            return Record(nameof(GetAISettingListAsync), null);
        }

        /// <summary>Records a save.</summary>
        /// <param name="input">The input.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UpdateAISettingListAsync(AISettingUpdateDTO input)
        {
            return Record(nameof(UpdateAISettingListAsync), input);
        }

        /// <summary>Records a single reset.</summary>
        /// <param name="input">The input.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> ResetAISettingAsync(AISettingCodeDTO input)
        {
            return Record(nameof(ResetAISettingAsync), input);
        }

        /// <summary>Records a reset of every setting.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> ResetAISettingListAsync()
        {
            return Record(nameof(ResetAISettingListAsync), null);
        }
    }

    /// <summary>
    /// A hand-written IAISettingStore for the hosted service tests: it counts the refreshes and can be told to fail.
    /// </summary>
    public sealed class CountingAISettingStore: IAISettingStore
    {
        /// <summary>The number of refreshes so far.</summary>
        public int Refreshes;

        /// <summary>Gets or sets the answer of a refresh.</summary>
        public bool Succeeds { get; set; } = true;

        /// <summary>Gets the AIChat settings.</summary>
        public AIChatSetting Chat { get; } = new();

        /// <summary>Gets the AIRetention settings.</summary>
        public AIRetentionSetting Retention { get; } = new();

        /// <summary>
        /// Gives the code default of the setting.
        /// </summary>
        /// <param name="definition">The setting.</param>
        /// <returns>The default as text.</returns>
        public string GetBaseValue(AISettingDefinition definition)
        {
            ArgumentNullException.ThrowIfNull(definition);
            return definition.DefaultValue;
        }

        /// <summary>
        /// Counts the refresh.
        /// </summary>
        /// <returns>The configured answer.</returns>
        public Task<bool> RefreshAsync()
        {
            Interlocked.Increment(ref Refreshes);
            return Task.FromResult(Succeeds);
        }
    }
}
