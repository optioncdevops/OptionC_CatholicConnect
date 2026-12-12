namespace CatholicConnect.AIAssistant.Application.Contracts.AISetting
{
    /// <summary>
    /// Business-logic contract of the AI Settings page of the Acutis portal (menu feature "AI Settings", id 27): the tuning values of the AI chat that are kept in the database. Every method answers a ResultArgs
    /// with an explicit status code and message.
    /// </summary>
    public interface IAISettingService
    {
        #region GET Methods

        /// <summary>
        /// Returns every setting of the catalog with its current value, its default and whether it is overridden.
        /// </summary>
        /// <returns>ResultArgs containing the list of AISettingResult.</returns>
        Task<ResultArgs> GetAISettingListAsync();

        #endregion GET Methods

        #region PUT Methods

        /// <summary>
        /// Validates and saves a set of settings in one transaction, then refreshes the values this service uses.
        /// </summary>
        /// <param name="input">The codes and values to save.</param>
        /// <returns>ResultArgs with the standard saved message, or 400 with the reason.</returns>
        Task<ResultArgs> UpdateAISettingListAsync(AISettingUpdateDTO input);

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Removes the stored value of one setting, so it uses the appsettings value again.
        /// </summary>
        /// <param name="input">The setting code.</param>
        /// <returns>ResultArgs with the reset message, or 400 for an unknown code.</returns>
        Task<ResultArgs> ResetAISettingAsync(AISettingCodeDTO input);

        /// <summary>
        /// Removes every stored value.
        /// </summary>
        /// <returns>ResultArgs with the reset message.</returns>
        Task<ResultArgs> ResetAISettingListAsync();

        #endregion DELETE Methods
    }
}
