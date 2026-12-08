namespace CatholicConnect.AIAssistant.Application.Contracts.AICustomer
{
    /// <summary>
    /// Service contract of the users of an AI Customer (the users Acutis staff allow to use the assistant). Acts as the business-logic layer between
    /// AICustomerUserController and IAICustomerUserRepository.
    /// Responsibility:
    /// - Checks the customer exists, applies the scope rule (a user outside the customer's diocese or parish is never allowed) and returns ResultArgs.
    /// </summary>
    public interface IAICustomerUserService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the candidate users of an AI Customer.
        /// </summary>
        /// <param name="query">The account, paging, search, sort and filters.</param>
        /// <returns>ResultArgs containing the page and the total count, or NotFound when the account does not exist.</returns>
        Task<ResultArgs> GetAICustomerUserListAsync(AICustomerUserQueryDTO query);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Replaces the set of allowed users of an AI Customer.
        /// </summary>
        /// <param name="input">The account and the users that are allowed afterwards.</param>
        /// <returns>ResultArgs with the outcome (Success), or NotFound when the account does not exist.</returns>
        Task<ResultArgs> SaveAICustomerUsersAsync(AICustomerUserSetDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Allows or stops one user of an AI Customer.
        /// </summary>
        /// <param name="input">The account, the user and whether the user is allowed.</param>
        /// <returns>ResultArgs with the outcome (Success), or NotFound when the account does not exist or the user is outside its scope.</returns>
        Task<ResultArgs> UpdateAICustomerUserAsync(AICustomerUserDTO input);

        #endregion PUT Methods
    }
}
