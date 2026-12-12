namespace CatholicConnect.AIAssistant.Infrastructure.Interfaces.AICustomer
{
    /// <summary>
    /// Data access of the AI Customers page of the Acutis portal: AIAssistant.usp_TenantAccount_Manage through Dapper.
    /// </summary>
    public interface IAICustomerRepository
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the AI Customers and the total count (ActionId 5, one round trip).
        /// </summary>
        /// <param name="query">Paging, search, sort and filters.</param>
        /// <returns>The page with the total count.</returns>
        Task<PagedResult<AICustomerItemResult>> GetAICustomerListAsync(AICustomerQueryDTO query);

        /// <summary>
        /// Returns one AI Customer with its consent, keys, budgets and allowed-user count (ActionId 4, six result sets: the keys are the rows of GetAIAccountKeyList).
        /// </summary>
        /// <param name="key">The account identifier.</param>
        /// <returns>The customer, or null when the account does not exist.</returns>
        Task<AICustomerDetailResult?> GetAICustomerByIdAsync(AICustomerKeyDTO key);

        /// <summary>
        /// Returns the active models staff can pick for a customer (AIAssistant.usp_Model_Manage ActionId 6).
        /// </summary>
        /// <param name="query">The provider, or the account whose key providers decide the models.</param>
        /// <returns>The active models, smallest first.</returns>
        Task<List<AIAccountModelOptionResult>> GetAIAccountModelOptionListAsync(AIAccountModelOptionQueryDTO query);

        /// <summary>
        /// Returns the keys of one AI Customer: its own client keys and the platform keys linked to it (AIAssistant.usp_TenantAccount_Manage ActionId 7).
        /// </summary>
        /// <param name="query">The account whose keys are listed.</param>
        /// <returns>The keys ordered by provider name, own keys before platform keys, newest first.</returns>
        Task<List<AIAccountKeyResult>> GetAIAccountKeyListAsync(AIAccountKeyQueryDTO query);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds an AI Customer (ActionId 1) created by the signed-in user.
        /// </summary>
        /// <param name="input">The customer and its settings.</param>
        /// <returns>The outcome: the new id, or a negative AICustomerOutcome (-1 diocese or parish missing, -3 already has an account, -4 a model is unknown or inactive, -6 the default is not among the models).</returns>
        Task<AICustomerSaveResult> AddAICustomerAsync(AICustomerDTO input);

        /// <summary>
        /// Links a platform key to an AI Customer (ActionId 8) created by the signed-in staff user.
        /// </summary>
        /// <param name="input">The account and the platform key.</param>
        /// <returns>The outcome: 1 linked, 0 already linked and active, or a negative AIAccountKeyOutcome.</returns>
        Task<AIRowsAffectedResult> AddAIAccountPlatformKeyAsync(AIAccountPlatformKeyDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates the settings of an AI Customer (ActionId 2) updated by the signed-in user.
        /// </summary>
        /// <param name="input">The identifier and the new settings.</param>
        /// <returns>The outcome: how many rows changed.</returns>
        Task<AICustomerUpdateResult> UpdateAICustomerAsync(AICustomerUpdateDTO input);

        /// <summary>
        /// Switches the link of a platform key on or off (ActionId 9) updated by the signed-in staff user.
        /// </summary>
        /// <param name="input">The account, the platform key and the new value of the link.</param>
        /// <returns>The outcome: 1 done, 0 no such link, or a negative AIAccountKeyOutcome.</returns>
        Task<AIRowsAffectedResult> UpdateAIAccountPlatformKeyAsync(AIAccountPlatformKeyUpdateDTO input);

        #endregion PUT Methods
    }
}
