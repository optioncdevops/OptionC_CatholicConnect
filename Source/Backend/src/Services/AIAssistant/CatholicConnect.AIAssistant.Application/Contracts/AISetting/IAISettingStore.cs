namespace CatholicConnect.AIAssistant.Application.Contracts.AISetting
{
    /// <summary>
    /// The values the running service uses for the AIChat and AIRetention settings: appsettings (or the code defaults) with the values stored in the database applied. It is registered as a singleton and
    /// stands behind IOptions of AIChatSetting and of AIRetentionSetting, so a consumer that reads the options value at each use sees a change without a restart.
    /// </summary>
    public interface IAISettingStore
    {
        /// <summary>
        /// Gets the current AIChat settings (an instance that is never changed after it was built).
        /// </summary>
        AIChatSetting Chat { get; }

        /// <summary>
        /// Gets the current AIRetention settings (an instance that is never changed after it was built).
        /// </summary>
        AIRetentionSetting Retention { get; }

        /// <summary>
        /// Gives the value a setting has when nothing is stored in the database: the appsettings value, else the code default.
        /// </summary>
        /// <param name="definition">The setting.</param>
        /// <returns>The value as text.</returns>
        string GetBaseValue(AISettingDefinition definition);

        /// <summary>
        /// Reads the stored values from the database and replaces the current values. A failed read keeps the last good values and logs a warning.
        /// </summary>
        /// <returns>True when the values were refreshed, false when the read failed.</returns>
        Task<bool> RefreshAsync();
    }
}
