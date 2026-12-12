namespace CatholicConnect.AIAssistant.Application.Contracts.AICustomerKey
{
    /// <summary>
    /// Service contract of the AI Keys page of the Acutis portal: the provider and platform key pickers and adding the client key of an AI Customer.
    /// Acts as the business-logic layer between AICustomerKeyController and IAICustomerKeyRepository.
    /// </summary>
    public interface IAICustomerKeyService
    {
        #region GET Methods

        /// <summary>
        /// Returns the active providers.
        /// </summary>
        /// <returns>ResultArgs containing the list of AIProviderResult.</returns>
        Task<ResultArgs> GetAIProviderListAsync();

        /// <summary>
        /// Returns the platform keys, never a key value.
        /// </summary>
        /// <returns>ResultArgs containing the list of AIPlatformKeyResult.</returns>
        Task<ResultArgs> GetAIPlatformKeyListAsync();

        /// <summary>
        /// Returns one page of all keys, platform and client, never a key value.
        /// </summary>
        /// <param name="query">The filters and the paging columns.</param>
        /// <returns>ResultArgs containing the PagedResult of AIKeyItemResult.</returns>
        Task<ResultArgs> GetAIKeyListAsync(AIKeyQueryDTO query);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Encrypts and saves the client key of an AI Customer.
        /// </summary>
        /// <param name="input">The account, provider, label and the plain key.</param>
        /// <returns>ResultArgs with the outcome: Created with the new key id, or the refusal.</returns>
        Task<ResultArgs> SaveAICustomerKeyAsync(AICustomerApiKeyDTO input);

        /// <summary>
        /// Encrypts and saves a platform key (the key OptionC buys, shared by customers).
        /// </summary>
        /// <param name="input">The provider, label and the plain key.</param>
        /// <returns>ResultArgs with the new key identifier, or the refusal.</returns>
        Task<ResultArgs> AddAIPlatformKeyAsync(AIPlatformKeyDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Enables or disables a key as the signed-in staff user.
        /// </summary>
        /// <param name="input">The key and the new status, 1 Active or 3 Disabled.</param>
        /// <returns>ResultArgs with the outcome: Success, or NotFound for an unknown key, or BadRequest for another status.</returns>
        Task<ResultArgs> UpdateAIKeyStatusAsync(AIKeyStatusDTO input);

        /// <summary>
        /// Edits a key as the signed-in staff user: its label, optionally its key value (null or blank keeps the stored key), and its token limit and models (a full replacement of both). The provider, the account and the kind of key never change.
        /// </summary>
        /// <param name="input">The key, its label and optional new key value, its token limit and period, the model ids and the optional new model codes.</param>
        /// <returns>ResultArgs with the outcome: Success, NotFound for an unknown key, BadRequest for an invalid limit, label or key value, Conflict for a platform label the provider already has, UnprocessableEntity for an invalid model.</returns>
        Task<ResultArgs> UpdateAIKeyAsync(AIKeyUpdateDTO input);

        #endregion PUT Methods
    }
}
