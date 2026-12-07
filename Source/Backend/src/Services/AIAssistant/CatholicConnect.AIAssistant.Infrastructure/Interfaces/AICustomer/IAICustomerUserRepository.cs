namespace CatholicConnect.AIAssistant.Infrastructure.Interfaces.AICustomer
{
    /// <summary>
    /// Data access of the users of an AI Customer: AIAssistant.usp_TenantUser_Manage through Dapper.
    /// </summary>
    public interface IAICustomerUserRepository
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the candidate users of an AI Customer and the total count (ActionId 5, one round trip).
        /// </summary>
        /// <param name="query">The account, paging, search, sort and filters.</param>
        /// <returns>The page with the total count.</returns>
        Task<PagedResult<AICustomerUserResult>> GetAICustomerUserListAsync(AICustomerUserQueryDTO query);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Replaces the set of allowed users of an AI Customer with the given list (ActionId 2) by the signed-in user.
        /// </summary>
        /// <param name="input">The account and the users that are allowed afterwards.</param>
        /// <returns>The outcome: how many users were allowed or stopped.</returns>
        Task<AICustomerUpdateResult> SaveAICustomerUsersAsync(AICustomerUserSetDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Allows or stops one user of an AI Customer (ActionId 1) by the signed-in user.
        /// </summary>
        /// <param name="input">The account, the user and whether the user is allowed.</param>
        /// <returns>The outcome: 1 row changed, or 0 when the account does not exist or the user is outside its scope.</returns>
        Task<AICustomerUpdateResult> UpdateAICustomerUserAsync(AICustomerUserDTO input);

        #endregion PUT Methods
    }
}
