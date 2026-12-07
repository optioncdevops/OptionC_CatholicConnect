namespace CatholicConnect.AIAssistant.Application.Services.AICustomer
{
    /// <summary>
    /// Business-logic implementation of IAICustomerService for the AIAssistant microservice.
    /// Service Responsibility:
    /// - Owns the ResultArgs responses of the AI Customers page, maps the procedure outcomes to catalog messages and explicit status codes, and logs failures;
    ///   the creator and updater are the signed-in user (in the repository), never a value of the request.
    /// </summary>
    public class AICustomerService(IAICustomerRepository repository, UserContextData userContext, ILogger<AICustomerService> logger): IAICustomerService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the AI Customers.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the grid of the AI Customers page (server-side paging, search, sort and filters).
        /// Request Flow: AICustomerController.GetAICustomerList() -> AICustomerService.GetAICustomerListAsync() -> IAICustomerRepository.GetAICustomerListAsync().
        /// Validation Details: AICustomerQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Passes paging, search, sort and filters on as given (the validator owns the limits).
        /// Repository Interaction: Calls IAICustomerRepository.GetAICustomerListAsync() (AIAssistant.usp_TenantAccount_Manage ActionId 5).
        /// Response Details: Success with "Data retrieved successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">Paging, search, sort and filters.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetAICustomerListAsync(AICustomerQueryDTO query)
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
                    result.ResultData = await repository.GetAICustomerListAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, AICustomerLogMessages.GetListFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one AI Customer for the edit form.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Edit AI Customer form.
        /// Request Flow: AICustomerController.GetAICustomerById() -> AICustomerService.GetAICustomerByIdAsync() -> IAICustomerRepository.GetAICustomerByIdAsync().
        /// Validation Details: AICustomerKeyDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: An account that does not exist answers NotFound with "No record found.".
        /// Repository Interaction: Calls IAICustomerRepository.GetAICustomerByIdAsync() (AIAssistant.usp_TenantAccount_Manage ActionId 4).
        /// Response Details: Success with "Data retrieved successfully."; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="key">The account identifier.</param>
        /// <returns>ResultArgs containing the customer.</returns>
        public async Task<ResultArgs> GetAICustomerByIdAsync(AICustomerKeyDTO key)
        {
            ArgumentNullException.ThrowIfNull(key);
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
                    var detail = await repository.GetAICustomerByIdAsync(key);
                    result.StatusCode = detail is null ? ErrorCodes.NotFound : ErrorCodes.Success;
                    result.StatusMessage = detail is null ? ErrorMessages.NoRecordFound : ErrorMessages.DataRetrievedSuccessfully;
                    result.ResultData = detail;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, AICustomerLogMessages.GetByIdFailed, key.Id);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds an AI Customer.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the Add AI Customer form.
        /// Request Flow: AICustomerController.SaveAICustomer() -> AICustomerService.AddAICustomerAsync() -> IAICustomerRepository.AddAICustomerAsync().
        /// Validation Details: AICustomerDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: One account per diocese or parish, checked by the procedure inside the insert transaction: an existing account (-3) answers Conflict; a diocese or parish that does not exist (-1) answers NotFound; a platform key that is not a platform key (-2) answers BadRequest; otherwise Created with the new id.
        /// Repository Interaction: Calls IAICustomerRepository.AddAICustomerAsync() (AIAssistant.usp_TenantAccount_Manage ActionId 1).
        /// Response Details: Created with "Saved successfully." and the id; UnAuthorized; Conflict; NotFound; BadRequest; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The customer and its settings.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> AddAICustomerAsync(AICustomerDTO input)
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
                    var saved = await repository.AddAICustomerAsync(input);
                    (result.StatusCode, result.StatusMessage) = saved.Id switch
                    {
                        > 0 => (ErrorCodes.Created, ErrorMessages.SavedSuccessfully),
                        AICustomerOutcome.AddAlreadyExists => (ErrorCodes.Conflict, AICustomerMessages.AlreadyExists),
                        AICustomerOutcome.AddPlatformKeyInvalid => (ErrorCodes.BadRequest, AICustomerMessages.PlatformCredentialInvalid),
                        _ => (ErrorCodes.NotFound, AICustomerMessages.CustomerNotFound)
                    };
                    result.ResultData = saved.Id > 0 ? saved.Id : null;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, AICustomerLogMessages.SaveFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates the settings of an AI Customer.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the Edit AI Customer form.
        /// Request Flow: AICustomerController.UpdateAICustomer() -> AICustomerService.UpdateAICustomerAsync() -> IAICustomerRepository.UpdateAICustomerAsync().
        /// Validation Details: AICustomerUpdateDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: An account that does not exist (no row changed) answers NotFound; a platform key that is not a platform key answers BadRequest; otherwise Success.
        /// Repository Interaction: Calls IAICustomerRepository.UpdateAICustomerAsync() (AIAssistant.usp_TenantAccount_Manage ActionId 2).
        /// Response Details: Success with "Updated successfully."; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The identifier and the new settings.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> UpdateAICustomerAsync(AICustomerUpdateDTO input)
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
                    var updated = await repository.UpdateAICustomerAsync(input);
                    (result.StatusCode, result.StatusMessage) = updated.RowsAffected > 0 ? (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully) : updated.RowsAffected == AICustomerOutcome.UpdatePlatformKeyInvalid ? (ErrorCodes.BadRequest, AICustomerMessages.PlatformCredentialInvalid) : (ErrorCodes.NotFound, ErrorMessages.NoRecordFound);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, AICustomerLogMessages.UpdateFailed, input.Id);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion PUT Methods
    }
}
