namespace CatholicConnect.AIAssistant.Application.Services.AICustomer
{
    /// <summary>
    /// Business-logic implementation of IAICustomerUserService for the AIAssistant microservice.
    /// Service Responsibility:
    /// - Owns the ResultArgs responses of the Users tab of an AI Customer, maps the procedure outcomes to catalog messages and explicit status codes, and logs failures;
    ///   the user who grants or revokes is the signed-in user (in the repository), never a value of the request.
    /// </summary>
    public class AICustomerUserService(IAICustomerUserRepository repository, IAICustomerRepository customerRepository, UserContextData userContext, ILogger<AICustomerUserService> logger): IAICustomerUserService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the candidate users of an AI Customer.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the users grid of an AI Customer (server-side paging, search, sort and filters).
        /// Request Flow: AICustomerUserController.GetAICustomerUserList() -> AICustomerUserService.GetAICustomerUserListAsync() -> IAICustomerUserRepository.GetAICustomerUserListAsync().
        /// Validation Details: AICustomerUserQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: The candidates are the users inside the customer's scope; an unknown account gives an empty page.
        /// Repository Interaction: Calls IAICustomerUserRepository.GetAICustomerUserListAsync() (AIAssistant.usp_TenantUser_Manage ActionId 5).
        /// Response Details: Success with "Data retrieved successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The account, paging, search, sort and filters.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetAICustomerUserListAsync(AICustomerUserQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    result.ResultData = await repository.GetAICustomerUserListAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, AICustomerLogMessages.GetUsersFailed, query.AccountId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Replaces the set of allowed users of an AI Customer.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the users picked on the Add or Edit AI Customer page.
        /// Request Flow: AICustomerUserController.SaveAICustomerUsers() -> AICustomerUserService.SaveAICustomerUsersAsync() -> IAICustomerRepository.GetAICustomerByIdAsync() and IAICustomerUserRepository.SaveAICustomerUsersAsync().
        /// Validation Details: AICustomerUserSetDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: The account must exist (NotFound otherwise); a user outside the customer's scope is ignored by the procedure, a user left out of the list is stopped (the row and its dates are kept).
        /// Repository Interaction: Calls IAICustomerRepository.GetAICustomerByIdAsync() and IAICustomerUserRepository.SaveAICustomerUsersAsync() (AIAssistant.usp_TenantUser_Manage ActionId 2).
        /// Response Details: Success with "Saved successfully."; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The account and the users that are allowed afterwards.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> SaveAICustomerUsersAsync(AICustomerUserSetDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else if (await customerRepository.GetAICustomerByIdAsync(new AICustomerKeyDTO { Id = input.AccountId }) is null)
                {
                    result.StatusCode = ErrorCodes.NotFound;
                    result.StatusMessage = ErrorMessages.NoRecordFound;
                }
                else
                {
                    var saved = await repository.SaveAICustomerUsersAsync(input);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.SavedSuccessfully;
                    result.ResultData = saved.RowsAffected;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, AICustomerLogMessages.SaveUsersFailed, input.AccountId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Allows or stops one user of an AI Customer.
        /// </summary>
        /// <remarks>
        /// Purpose: The switch beside a user on the users grid of an AI Customer.
        /// Request Flow: AICustomerUserController.UpdateAICustomerUser() -> AICustomerUserService.UpdateAICustomerUserAsync() -> IAICustomerUserRepository.UpdateAICustomerUserAsync().
        /// Validation Details: AICustomerUserDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: A user outside the customer's scope, or an account that does not exist, changes no row and answers NotFound.
        /// Repository Interaction: Calls IAICustomerUserRepository.UpdateAICustomerUserAsync() (AIAssistant.usp_TenantUser_Manage ActionId 1).
        /// Response Details: Success with "Updated successfully."; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The account, the user and whether the user is allowed.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> UpdateAICustomerUserAsync(AICustomerUserDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    var updated = await repository.UpdateAICustomerUserAsync(input);
                    (result.StatusCode, result.StatusMessage) = updated.RowsAffected > 0 ? (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully) : (ErrorCodes.NotFound, AICustomerMessages.UserNotInScope);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, AICustomerLogMessages.UpdateUserFailed, input.AccountId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion PUT Methods
    }
}
