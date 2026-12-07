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

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds an AI Customer.
        /// </summary>
        /// <param name="input">The customer and its settings.</param>
        /// <returns>ResultArgs with the new id (Created), or Conflict, or NotFound.</returns>
        Task<ResultArgs> AddAICustomerAsync(AICustomerDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates the settings of an AI Customer.
        /// </summary>
        /// <param name="input">The identifier and the new settings.</param>
        /// <returns>ResultArgs with the outcome (Success, or NotFound).</returns>
        Task<ResultArgs> UpdateAICustomerAsync(AICustomerUpdateDTO input);

        #endregion PUT Methods
    }
}
