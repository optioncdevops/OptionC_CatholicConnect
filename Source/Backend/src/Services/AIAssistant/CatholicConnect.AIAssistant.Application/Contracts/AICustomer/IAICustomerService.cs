namespace CatholicConnect.AIAssistant.Application.Contracts.AICustomer
{
    /// <summary>
    /// Service contract of the AI Customers page of the Acutis portal. Acts as the business-logic layer between AICustomerController and IAICustomerRepository.
    /// Responsibility:
    /// - Applies the business rules (one account per diocese or parish, the customer must exist) and returns ResultArgs with an explicit status code and message.
    /// </summary>
    public interface IAICustomerService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the AI Customers.
        /// </summary>
        /// <param name="query">Paging, search, sort and filters.</param>
        /// <returns>ResultArgs containing the page and the total count.</returns>
        Task<ResultArgs> GetAICustomerListAsync(AICustomerQueryDTO query);

        /// <summary>
        /// Returns one AI Customer for the edit form.
        /// </summary>
        /// <param name="key">The account identifier.</param>
        /// <returns>ResultArgs containing the customer, or NotFound.</returns>
        Task<ResultArgs> GetAICustomerByIdAsync(AICustomerKeyDTO key);

        /// <summary>
        /// Returns the active models staff can pick for a customer.
        /// </summary>
        /// <param name="query">The provider, or the account whose key providers decide the models.</param>
        /// <returns>ResultArgs containing the list of AIAccountModelOptionResult.</returns>
        Task<ResultArgs> GetAIAccountModelOptionListAsync(AIAccountModelOptionQueryDTO query);

        /// <summary>
        /// Returns the keys of one AI Customer: its own client keys and the platform keys linked to it.
        /// </summary>
        /// <param name="query">The account whose keys are listed.</param>
        /// <returns>ResultArgs containing the list of AIAccountKeyResult.</returns>
        Task<ResultArgs> GetAIAccountKeyListAsync(AIAccountKeyQueryDTO query);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds an AI Customer.
        /// </summary>
        /// <param name="input">The customer and its settings.</param>
        /// <returns>ResultArgs with the new id (Created), or Conflict, or NotFound.</returns>
        Task<ResultArgs> AddAICustomerAsync(AICustomerDTO input);

        /// <summary>
        /// Links a platform key to an AI Customer.
        /// </summary>
        /// <param name="input">The account and the platform key.</param>
        /// <returns>ResultArgs with the outcome (Created when linked, Success when it already was, or NotFound, BadRequest, UnprocessableEntity).</returns>
        Task<ResultArgs> AddAIAccountPlatformKeyAsync(AIAccountPlatformKeyDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates the settings of an AI Customer.
        /// </summary>
        /// <param name="input">The identifier and the new settings.</param>
        /// <returns>ResultArgs with the outcome (Success, or NotFound).</returns>
        Task<ResultArgs> UpdateAICustomerAsync(AICustomerUpdateDTO input);

        /// <summary>
        /// Switches the link of a platform key on or off for an AI Customer.
        /// </summary>
        /// <param name="input">The account, the platform key and the new value of the link.</param>
        /// <returns>ResultArgs with the outcome (Success, or NotFound, UnprocessableEntity).</returns>
        Task<ResultArgs> UpdateAIAccountPlatformKeyAsync(AIAccountPlatformKeyUpdateDTO input);

        #endregion PUT Methods
    }
}
