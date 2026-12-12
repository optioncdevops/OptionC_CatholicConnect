namespace CatholicConnect.AIAssistant.Infrastructure.Interfaces.AISetting
{
    /// <summary>
    /// Data access of the AI Settings page of the Acutis portal and of the snapshot the service keeps: AIAssistant.usp_SettingOverride_Manage through Dapper. The staff user of every change is the signed-in
    /// user, never a value of the request.
    /// </summary>
    public interface IAISettingRepository
    {
        #region GET Methods

        /// <summary>
        /// Returns every stored override (ActionId 1).
        /// </summary>
        /// <returns>The overrides by code; empty when nothing is overridden.</returns>
        Task<List<AISettingOverrideResult>> GetAISettingOverrideListAsync();

        #endregion GET Methods

        #region PUT Methods

        /// <summary>
        /// Saves a set of settings in one transaction (ActionId 2): each code is added or changed.
        /// </summary>
        /// <param name="input">The codes and the canonical values.</param>
        /// <returns>The number of settings saved.</returns>
        Task<AIRowsAffectedResult> UpdateAISettingListAsync(AISettingUpdateDTO input);

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Removes the override of one setting (ActionId 3), so it uses the appsettings value again.
        /// </summary>
        /// <param name="input">The setting code.</param>
        /// <returns>1 when an override was removed, 0 when the setting had none.</returns>
        Task<AIRowsAffectedResult> ResetAISettingAsync(AISettingCodeDTO input);

        /// <summary>
        /// Removes every override (ActionId 4).
        /// </summary>
        /// <returns>The number of overrides removed.</returns>
        Task<AIRowsAffectedResult> ResetAISettingListAsync();

        #endregion DELETE Methods
    }
}
