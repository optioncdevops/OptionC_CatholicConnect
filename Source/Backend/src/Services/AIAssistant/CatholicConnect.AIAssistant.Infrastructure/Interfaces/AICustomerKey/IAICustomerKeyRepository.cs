namespace CatholicConnect.AIAssistant.Infrastructure.Interfaces.AICustomerKey
{
    /// <summary>
    /// Repository interface of the AI Keys page: the provider and platform key pickers and adding the client key of an AI Customer.
    /// Repository Responsibility:
    /// - Declares the SQL Server calls used by AICustomerKeyService; it never sees a plain key, only the cipher text.
    /// </summary>
    public interface IAICustomerKeyRepository
    {
        #region GET Methods

        /// <summary>
        /// Returns the active providers.
        /// </summary>
        /// <returns>The active providers ordered by name.</returns>
        Task<List<AIProviderResult>> GetAIProviderListAsync();

        /// <summary>
        /// Returns the platform keys, without any key value.
        /// </summary>
        /// <returns>The platform keys.</returns>
        Task<List<AIPlatformKeyResult>> GetAIPlatformKeyListAsync();

        /// <summary>
        /// Returns one page of all keys, platform and client, and the total count (usp_ApiCredential_Manage ActionId 6, one round trip). No key value, cipher text or master key id.
        /// </summary>
        /// <param name="query">The filters and the paging columns.</param>
        /// <returns>The page with the total count.</returns>
        Task<PagedResult<AIKeyItemResult>> GetAIKeyListAsync(AIKeyQueryDTO query);

        /// <summary>
        /// Returns the header of one key for the edit: its owner, provider, source and label, never the cipher text (usp_ApiCredential_Manage ActionId 9).
        /// </summary>
        /// <param name="keyId">The key.</param>
        /// <returns>The header, or null when the key does not exist.</returns>
        Task<AIKeyEditTargetResult?> GetAIKeyEditTargetAsync(int keyId);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds the client key of an AI Customer.
        /// </summary>
        /// <param name="input">The account, provider, label, cipher text, master key id and last four characters.</param>
        /// <returns>The outcome: the new key id, or a negative AICustomerApiKeyOutcome.</returns>
        Task<AICustomerApiKeySaveResult> AddAICustomerKeyAsync(AICustomerApiKeyStoreDTO input);

        /// <summary>
        /// Adds a platform key stored as cipher text (AIAssistant.usp_ApiCredential_Manage ActionId 7).
        /// </summary>
        /// <param name="input">The provider, label, cipher text, master key id and last four characters.</param>
        /// <returns>The new key id, or -1 the provider is not active, -2 the label already exists for the provider.</returns>
        Task<AICustomerApiKeySaveResult> AddAIPlatformKeyAsync(AIPlatformKeyStoreDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Enables or disables a key as the signed-in staff user (usp_ApiCredential_Manage ActionId 2 with no connection test).
        /// </summary>
        /// <param name="input">The key and the new status, 1 Active or 3 Disabled.</param>
        /// <returns>The number of rows changed: 0 when the key does not exist.</returns>
        Task<AIRowsAffectedResult> UpdateAIKeyStatusAsync(AIKeyStatusDTO input);

        /// <summary>
        /// Edits a key in one transaction: the label, optionally the key value as cipher text, and the token limit and the model set as a full replacement (usp_ApiCredential_Manage ActionId 8).
        /// </summary>
        /// <param name="input">The key, the label (null keeps it), the new cipher text with its master key id and last characters (null keeps the key), the limit and period, the chosen model ids and the optional new model codes.</param>
        /// <returns>RowsAffected: 1 done, 0 the key does not exist, -2 a platform key of the provider has the label, -3 a model is invalid, -4 the limit is invalid, -5 the label is blank, -6 the key value is incomplete.</returns>
        Task<AIRowsAffectedResult> UpdateAIKeyAsync(AIKeyUpdateStoreDTO input);

        #endregion PUT Methods
    }
}
