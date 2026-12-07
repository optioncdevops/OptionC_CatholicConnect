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
        /// Returns one AI Customer with its consent, keys, budgets and allowed-user count (ActionId 4, five result sets).
        /// </summary>
        /// <param name="key">The account identifier.</param>
        /// <returns>The customer, or null when the account does not exist.</returns>
        Task<AICustomerDetailResult?> GetAICustomerByIdAsync(AICustomerKeyDTO key);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds an AI Customer (ActionId 1) created by the signed-in user.
        /// </summary>
        /// <param name="input">The customer and its settings.</param>
        /// <returns>The outcome: the new id, or a negative AICustomerOutcome (-1 diocese or parish missing, -2 invalid platform key, -3 already has an account).</returns>
        Task<AICustomerSaveResult> AddAICustomerAsync(AICustomerDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates the settings of an AI Customer (ActionId 2) updated by the signed-in user.
        /// </summary>
        /// <param name="input">The identifier and the new settings.</param>
        /// <returns>The outcome: how many rows changed.</returns>
        Task<AICustomerUpdateResult> UpdateAICustomerAsync(AICustomerUpdateDTO input);

        #endregion PUT Methods
    }
}
