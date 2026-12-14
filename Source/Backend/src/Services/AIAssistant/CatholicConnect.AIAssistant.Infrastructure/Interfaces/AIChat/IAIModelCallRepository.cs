namespace CatholicConnect.AIAssistant.Infrastructure.Interfaces.AIChat
{
    /// <summary>
    /// Repository contract of a call to the model provider: the key read for use, the account access without a user (the staff test), the model of a key test, the key status after
    /// a test and the usage record. Dapper through IDapperHandler only.
    /// </summary>
    public interface IAIModelCallRepository
    {
        #region GET Methods

        /// <summary>
        /// Resolves the access chain of one AI account with no user check.
        /// </summary>
        /// <param name="accountId">The AI account.</param>
        /// <returns>The first row of AIAssistant.usp_Access_ResolveAccount.</returns>
        Task<AIChatAccessResult?> ResolveAccountAccessAsync(int accountId);

        /// <summary>
        /// Reads one key for use by the service, including its cipher text.
        /// </summary>
        /// <param name="keyId">The key.</param>
        /// <returns>The key, or null when there is none.</returns>
        Task<AIChatKeyUseResult?> GetKeyForUseAsync(int keyId);

        /// <summary>
        /// Finds the model a connection test of a key uses.
        /// </summary>
        /// <param name="keyId">The key.</param>
        /// <param name="providerId">The provider of the key.</param>
        /// <returns>The model, or null when the provider has no usable model.</returns>
        Task<AIKeyTestModelResult?> GetKeyTestModelAsync(int keyId, int providerId);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Records one model call and debits the budgets.
        /// </summary>
        /// <param name="input">The call.</param>
        /// <returns>The usage row, or null when the procedure returns none.</returns>
        Task<AIChatUsageSavedResult?> RecordUsageAsync(AIChatUsageDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Sets the status of a key after a connection test or a provider refusal (it stamps the validation time).
        /// </summary>
        /// <param name="input">The key, the status and the staff user, or null for the system.</param>
        /// <returns>The rows changed.</returns>
        Task<AIRowsAffectedResult> SetKeyTestStatusAsync(AIKeyTestStatusDTO input);

        #endregion PUT Methods
    }
}
