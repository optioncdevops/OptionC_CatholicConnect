namespace CatholicConnect.Diocese.Application.Services.CongregationPortal
{
    /// <summary>
    /// Business-logic implementation of IPortalWorkService for the Diocese microservice (Congregation portal, RC7): the works of the congregation (a Provincial).
    /// Service Responsibility:
    /// - Owns the ResultArgs of the works; the scope is the token's; the refusals are mapped by CongregationWorkService.MapRefusal (DPCommon).
    /// </summary>
    public class PortalWorkService(IPortalWorkRepository repository, UserContextData userContext, ILogger<PortalWorkService> logger): IPortalWorkService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the works in the token's scope.
        /// </summary>
        /// <remarks>
        /// Purpose: The Works page of the portal.
        /// Request Flow: PortalWorkController.GetWorks() -> PortalWorkService.GetWorkListAsync() -> IPortalWorkRepository.GetListAsync().
        /// Validation Details: PortalWorkQueryDTOValidator ran before the action; the request must carry a congregation account.
        /// Business Logic: Each row carries the diocese and the head of the work.
        /// Repository Interaction: Calls IPortalWorkRepository.GetListAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The paging, search, sort and filter values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetWorkListAsync(PortalWorkQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.CongregationId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    result.ResultData = await repository.GetListAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, CongregationPortalLogMessages.GetPortalListFailed, nameof(GetWorkListAsync), userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one work in the token's scope.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the work form.
        /// Request Flow: PortalWorkController.GetWork() -> PortalWorkService.GetWorkByIdAsync() -> IPortalWorkRepository.GetByIdAsync().
        /// Validation Details: The request must carry a congregation account.
        /// Business Logic: A work outside the scope answers NotFound with "No Record Found.".
        /// Repository Interaction: Calls IPortalWorkRepository.GetByIdAsync().
        /// Response Details: Success with "Data Retrieved Successfully."; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The work identifier.</param>
        /// <returns>ResultArgs containing the work.</returns>
        public async Task<ResultArgs> GetWorkByIdAsync(int id)
        {
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.CongregationId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    var found = await repository.GetByIdAsync(id);
                    result.StatusCode = found is null ? ErrorCodes.NotFound : ErrorCodes.Success;
                    result.StatusMessage = found is null ? ErrorMessages.NoRecordFound : ErrorMessages.DataRetrievedSuccessfully;
                    result.ResultData = found;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, CongregationPortalLogMessages.GetPortalItemFailed, nameof(GetWorkByIdAsync), id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the work types and the parishes of a presence's diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: The selects of the work form.
        /// Request Flow: PortalWorkController.GetWorkOptions() -> PortalWorkService.GetWorkOptionsAsync() -> IPortalWorkRepository.GetOptionsAsync().
        /// Validation Details: PortalWorkOptionQueryDTOValidator ran before the action; the request must carry a congregation account.
        /// Business Logic: No parish without a presence in scope.
        /// Repository Interaction: Calls IPortalWorkRepository.GetOptionsAsync().
        /// Response Details: Success with "Data Retrieved Successfully."; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The optional presence and the parish name prefix.</param>
        /// <returns>ResultArgs containing the options.</returns>
        public async Task<ResultArgs> GetWorkOptionsAsync(PortalWorkOptionQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.CongregationId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    result.ResultData = await repository.GetOptionsAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, CongregationPortalLogMessages.GetPortalListFailed, nameof(GetWorkOptionsAsync), userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a work to a presence in the token's scope.
        /// </summary>
        /// <remarks>
        /// Purpose: The Add Work form.
        /// Request Flow: PortalWorkController.SaveWork() -> PortalWorkService.AddWorkAsync() -> IPortalWorkRepository.AddAsync().
        /// Validation Details: CongregationWorkDTOValidator ran before the action; the request must carry a congregation account.
        /// Business Logic: The Diocese work rules.
        /// Repository Interaction: Calls IPortalWorkRepository.AddAsync().
        /// Response Details: Created with "Saved Successfully." and the new id; the mapped refusal; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The presence and the work fields.</param>
        /// <returns>ResultArgs with the new id.</returns>
        public async Task<ResultArgs> AddWorkAsync(CongregationWorkDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.CongregationId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    int saved = await repository.AddAsync(input);
                    (result.StatusCode, result.StatusMessage) = saved > 0 ? (ErrorCodes.Created, ErrorMessages.SavedSuccessfully) : CongregationWorkService.MapRefusal((CongregationWorkOutcome)saved);
                    result.ResultData = saved > 0 ? saved : null;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, CongregationPortalLogMessages.SavePortalItemFailed, nameof(AddWorkAsync), input.PresenceId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a work in the token's scope.
        /// </summary>
        /// <remarks>
        /// Purpose: The Edit Work form.
        /// Request Flow: PortalWorkController.UpdateWork() -> PortalWorkService.UpdateWorkAsync() -> IPortalWorkRepository.UpdateAsync().
        /// Validation Details: CongregationWorkUpdateDTOValidator ran before the action; the request must carry a congregation account.
        /// Business Logic: The Diocese work rules.
        /// Repository Interaction: Calls IPortalWorkRepository.UpdateAsync().
        /// Response Details: Success with "Updated Successfully."; the mapped refusal; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The work and its new fields.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> UpdateWorkAsync(CongregationWorkUpdateDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.CongregationId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    var outcome = (CongregationWorkOutcome)await repository.UpdateAsync(input);
                    (result.StatusCode, result.StatusMessage) = outcome == CongregationWorkOutcome.Done ? (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully) : CongregationWorkService.MapRefusal(outcome);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, CongregationPortalLogMessages.SavePortalItemFailed, nameof(UpdateWorkAsync), input.Id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a work in the token's scope.
        /// </summary>
        /// <remarks>
        /// Purpose: The Delete action of the Works page.
        /// Request Flow: PortalWorkController.DeleteWork() -> PortalWorkService.DeleteWorkAsync() -> IPortalWorkRepository.DeleteAsync().
        /// Validation Details: The request must carry a congregation account.
        /// Business Logic: Refused with current assignments (the Diocese rule).
        /// Repository Interaction: Calls IPortalWorkRepository.DeleteAsync().
        /// Response Details: Success with "Deleted Successfully."; the mapped refusal; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The work identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> DeleteWorkAsync(int id)
        {
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.CongregationId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    var outcome = (CongregationWorkOutcome)await repository.DeleteAsync(id);
                    (result.StatusCode, result.StatusMessage) = outcome == CongregationWorkOutcome.Done ? (ErrorCodes.Success, ErrorMessages.DeleteSuccess) : CongregationWorkService.MapRefusal(outcome);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, CongregationPortalLogMessages.SavePortalItemFailed, nameof(DeleteWorkAsync), id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion DELETE Methods
    }
}
