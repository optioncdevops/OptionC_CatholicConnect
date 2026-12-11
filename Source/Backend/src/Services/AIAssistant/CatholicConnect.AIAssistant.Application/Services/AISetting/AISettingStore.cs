namespace CatholicConnect.AIAssistant.Application.Services.AISetting
{
    /// <summary>
    /// The store of the values the running service uses for the AIChat and AIRetention settings (singleton). It holds two immutable snapshots: the base one (appsettings, else the code defaults) and the
    /// current one (the base with the values stored in AIAssistant.SettingOverride applied through the property setters). Precedence: database, then appsettings, then code default.
    /// Service Responsibility:
    /// - Builds both snapshots at start from the settings factories (a fresh instance each time, so a reload of appsettings is also picked up) and replaces them on every refresh: a timed refresh by
    ///   AISettingRefreshHostedService and an immediate one after a save or reset in this process. A read failure keeps the last good snapshot and logs a warning. The repository is scoped, so each
    ///   refresh opens its own scope.
    /// </summary>
    /// <param name="scopes">Creates the DI scope of one refresh.</param>
    /// <param name="chatFactory">Builds a fresh AIChat settings instance from appsettings.</param>
    /// <param name="retentionFactory">Builds a fresh AIRetention settings instance from appsettings.</param>
    /// <param name="logger">Logs a failed refresh and the stored values that were skipped.</param>
    public class AISettingStore(IServiceScopeFactory scopes, IOptionsFactory<AIChatSetting> chatFactory, IOptionsFactory<AIRetentionSetting> retentionFactory, ILogger<AISettingStore> logger): IAISettingStore
    {
        private AISettingSnapshot? _baseSnapshot;

        private AISettingSnapshot? _currentSnapshot;

        private int _ignoredCount;

        /// <summary>
        /// Gets the snapshot the service uses: appsettings with the stored values applied. Until the first refresh it holds appsettings only (the first read builds it).
        /// </summary>
        public AISettingSnapshot Current => Volatile.Read(ref _currentSnapshot) ?? Interlocked.CompareExchange(ref _currentSnapshot, AISettingSnapshot.Create(chatFactory.Create(Options.DefaultName), retentionFactory.Create(Options.DefaultName), []), null) ?? Volatile.Read(ref _currentSnapshot);

        /// <summary>
        /// Gets the snapshot of appsettings alone, with no stored value applied (the value a reset returns to). Until the first refresh the first read builds it.
        /// </summary>
        public AISettingSnapshot Base => Volatile.Read(ref _baseSnapshot) ?? Interlocked.CompareExchange(ref _baseSnapshot, AISettingSnapshot.Create(chatFactory.Create(Options.DefaultName), retentionFactory.Create(Options.DefaultName), []), null) ?? Volatile.Read(ref _baseSnapshot);

        /// <summary>
        /// Gets the current AIChat settings: appsettings with the stored values applied. The instance is never changed after it was built.
        /// </summary>
        public AIChatSetting Chat => Current.Chat;

        /// <summary>
        /// Gets the current AIRetention settings: appsettings with the stored values applied. The instance is never changed after it was built.
        /// </summary>
        public AIRetentionSetting Retention => Current.Retention;

        /// <summary>
        /// Gives the value a setting has when nothing is stored: read from the base snapshot (appsettings, else the code default).
        /// </summary>
        /// <param name="definition">The setting.</param>
        /// <returns>The value as text.</returns>
        public string GetBaseValue(AISettingDefinition definition)
        {
            ArgumentNullException.ThrowIfNull(definition);
            var baseline = Base;
            return AISettingCatalog.Read(baseline.Chat, baseline.Retention, definition);
        }

        /// <summary>
        /// Reads the stored values (AIAssistant.usp_SettingOverride_Manage ActionId 1 through IAISettingRepository) and replaces both snapshots.
        /// </summary>
        /// <remarks>
        /// Purpose: Make a saved change, or a change made on another instance, the value the running service uses.
        /// Business Logic: Builds a new base snapshot and a new current snapshot from fresh settings instances, applies every valid stored value to the current one and counts the invalid ones (an unknown code
        /// or a value outside the catalog, which only a hand edit of the table can produce): they are ignored and, when their number changes, logged once with the count only. A failed read changes nothing.
        /// Response Details: True when the snapshots were replaced; false when the read failed (a warning is logged and the last good values stay).
        /// </remarks>
        /// <returns>True when the values were refreshed, false when the read failed.</returns>
        public async Task<bool> RefreshAsync()
        {
            try
            {
                using var scope = scopes.CreateScope();
                var rows = await scope.ServiceProvider.GetRequiredService<IAISettingRepository>().GetAISettingOverrideListAsync();
                var baseline = AISettingSnapshot.Create(chatFactory.Create(Options.DefaultName), retentionFactory.Create(Options.DefaultName), []);
                var current = AISettingSnapshot.Create(chatFactory.Create(Options.DefaultName), retentionFactory.Create(Options.DefaultName), rows);
                Volatile.Write(ref _baseSnapshot, baseline);
                Volatile.Write(ref _currentSnapshot, current);
                if (current.IgnoredCount != Interlocked.Exchange(ref _ignoredCount, current.IgnoredCount) && current.IgnoredCount > 0)
                {
                    AppLogger.LogWarning(logger, null, AISettingLogMessages.StoredSettingsIgnored, current.IgnoredCount);
                }

                return true;
            }
            catch (Exception ex)
            {
                AppLogger.LogWarning(logger, ex, AISettingLogMessages.StoreRefreshFailed);
                return false;
            }
        }
    }

    /// <summary>
    /// The IOptions of AIChatSetting the consumers of the service receive: its value is the current AIChat snapshot of the store, so a consumer that reads the value at each use (every consumer of the
    /// service does) sees a stored change without a restart.
    /// </summary>
    /// <param name="store">The store that holds the current values.</param>
    public class AIChatSettingOptions(IAISettingStore store): IOptions<AIChatSetting>
    {
        /// <summary>
        /// Gets the current AIChat settings of the store.
        /// </summary>
        public AIChatSetting Value => store.Chat;
    }

    /// <summary>
    /// The IOptions of AIRetentionSetting the retention job and service receive: its value is the current AIRetention snapshot of the store.
    /// </summary>
    /// <param name="store">The store that holds the current values.</param>
    public class AIRetentionSettingOptions(IAISettingStore store): IOptions<AIRetentionSetting>
    {
        /// <summary>
        /// Gets the current AIRetention settings of the store.
        /// </summary>
        public AIRetentionSetting Value => store.Retention;
    }
}
