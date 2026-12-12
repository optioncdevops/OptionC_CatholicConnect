namespace CatholicConnect.Parish.Application.Services.Prayer
{
    /// <summary>
    /// Business service of the staff reading plans of the Parish microservice (Prayer Content, feature 132).
    /// Service Responsibility:
    /// - Answers UnAuthorized without a signed-in user, maps the outcomes of the procedure to a status code and a catalog message, and logs and hides any exception. The right to read or change
    ///   is checked by FeatureAccessFilter before the action runs.
    /// </summary>
    public class ParishReadingPlanService(IParishReadingPlanRepository repository, UserContextData userContext, ILogger<ParishReadingPlanService> logger): IParishReadingPlanService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the parish's own reading plans.
        /// </summary>
        /// <remarks>
        /// Purpose: The staff list of reading plans on the Prayer Content tab.
        /// Request Flow: ParishReadingPlanController.GetParishReadingPlans() -> IParishReadingPlanService.GetParishReadingPlansAsync() -> IParishReadingPlanRepository.GetParishReadingPlansAsync().
        /// Validation Details: ParishReadingPlanQueryDTOValidator ran before the action.
        /// Business Logic: A caller without a user is refused; the page is passed on as it arrived.
        /// Repository Interaction: Calls IParishReadingPlanRepository.GetParishReadingPlansAsync().
        /// Response Details: Status 200 with a PagedResult, 401 or 500.
        /// </remarks>
        /// <param name="query">The paging, search and sort values.</param>
        /// <returns>A ResultArgs holding a PagedResult of ParishReadingPlanListResult.</returns>
        public async Task<ResultArgs> GetParishReadingPlansAsync(ParishReadingPlanQueryDTO query)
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
                    result.ResultData = await repository.GetParishReadingPlansAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetParishReadingPlansFailed, userContext.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one reading plan of the parish with its passages.
        /// </summary>
        /// <remarks>
        /// Purpose: The Edit button of the reading plans list loads the passages.
        /// Request Flow: ParishReadingPlanController.GetParishReadingPlan() -> IParishReadingPlanService.GetParishReadingPlanAsync() -> IParishReadingPlanRepository.GetParishReadingPlanAsync().
        /// Validation Details: None; an identifier below 1 answers 404 without reaching the repository.
        /// Business Logic: A caller without a user is refused; a plan that is not in the caller's parish answers 404.
        /// Repository Interaction: Calls IParishReadingPlanRepository.GetParishReadingPlanAsync().
        /// Response Details: Status 200 with the plan, 404, 401 or 500.
        /// </remarks>
        /// <param name="id">The plan identifier.</param>
        /// <returns>A ResultArgs holding a ParishReadingPlanDetailResult.</returns>
        public async Task<ResultArgs> GetParishReadingPlanAsync(int id)
        {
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
                    var plan = id > 0 ? await repository.GetParishReadingPlanAsync(id) : null;
                    result.ResultData = plan;
                    (result.StatusCode, result.StatusMessage) = plan is null ? (ErrorCodes.NotFound, ParishMessages.ParishReadingPlanNotFound) : (ErrorCodes.Success, ErrorMessages.DataRetrievedSuccessfully);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetParishReadingPlanFailed, id, userContext.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds or changes one of the reading plans.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the Prayer Content form.
        /// Request Flow: ParishReadingPlanController.SaveParishReadingPlan() -> IParishReadingPlanService.SaveParishReadingPlanAsync() -> IParishReadingPlanRepository.SaveParishReadingPlanAsync().
        /// Validation Details: ParishReadingPlanDTOValidator ran before the action.
        /// Business Logic: A caller without a user is refused; an identifier of 0 adds, above 0 changes; 404 when the row is not in the caller's parish.
        /// Repository Interaction: Calls IParishReadingPlanRepository.SaveParishReadingPlanAsync().
        /// Response Details: Status 201 with the new id and "Saved successfully.", 200 with "Updated successfully.", 404, 401 or 500.
        /// </remarks>
        /// <param name="input">The values; Id 0 adds.</param>
        /// <returns>A ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> SaveParishReadingPlanAsync(ParishReadingPlanDTO input)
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
                    int outcome = (await repository.SaveParishReadingPlanAsync(input)).Result;
                    if (input.Id == 0)
                    {
                        result.ResultData = outcome;
                        (result.StatusCode, result.StatusMessage) = (ErrorCodes.Created, ErrorMessages.SavedSuccessfully);
                    }
                    else
                    {
                        (result.StatusCode, result.StatusMessage) = outcome > 0 ? (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully) : (ErrorCodes.NotFound, ParishMessages.ParishReadingPlanNotFound);
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.SaveParishReadingPlanFailed, input.Id, userContext.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes one of the reading plans.
        /// </summary>
        /// <remarks>
        /// Purpose: The Delete button of the Prayer Content list.
        /// Request Flow: ParishReadingPlanController.DeleteParishReadingPlan() -> IParishReadingPlanService.DeleteParishReadingPlanAsync() -> IParishReadingPlanRepository.DeleteParishReadingPlanAsync().
        /// Validation Details: None; an identifier below 1 answers 404 without reaching the repository.
        /// Business Logic: A caller without a user is refused; a row that is not in the caller's parish answers 404.
        /// Repository Interaction: Calls IParishReadingPlanRepository.DeleteParishReadingPlanAsync().
        /// Response Details: Status 200 with "Deleted successfully.", 404, 401 or 500.
        /// </remarks>
        /// <param name="id">The identifier.</param>
        /// <returns>A ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> DeleteParishReadingPlanAsync(int id)
        {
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
                    bool deleted = id > 0 && (await repository.DeleteParishReadingPlanAsync(id)).Result > 0;
                    (result.StatusCode, result.StatusMessage) = deleted ? (ErrorCodes.Success, ErrorMessages.DeleteSuccess) : (ErrorCodes.NotFound, ParishMessages.ParishReadingPlanNotFound);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.DeleteParishReadingPlanFailed, id, userContext.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion DELETE Methods
    }
}
