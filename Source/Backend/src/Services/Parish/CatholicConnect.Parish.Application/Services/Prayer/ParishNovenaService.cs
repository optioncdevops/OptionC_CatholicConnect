namespace CatholicConnect.Parish.Application.Services.Prayer
{
    /// <summary>
    /// Business service of the staff novenas of the Parish microservice (Prayer Content, feature 132).
    /// Service Responsibility:
    /// - Answers UnAuthorized without a signed-in user, maps the outcomes of the procedure to a status code and a catalog message, and logs and hides any exception. The right to read or change
    ///   is checked by FeatureAccessFilter before the action runs.
    /// </summary>
    public class ParishNovenaService(IParishNovenaRepository repository, UserContextData userContext, ILogger<ParishNovenaService> logger): IParishNovenaService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the parish's own novenas.
        /// </summary>
        /// <remarks>
        /// Purpose: The staff list of novenas on the Prayer Content tab.
        /// Request Flow: ParishNovenaController.GetParishNovenas() -> IParishNovenaService.GetParishNovenasAsync() -> IParishNovenaRepository.GetParishNovenasAsync().
        /// Validation Details: ParishNovenaQueryDTOValidator ran before the action.
        /// Business Logic: A caller without a user is refused; the page is passed on as it arrived.
        /// Repository Interaction: Calls IParishNovenaRepository.GetParishNovenasAsync().
        /// Response Details: Status 200 with a PagedResult, 401 or 500.
        /// </remarks>
        /// <param name="query">The paging, search and sort values.</param>
        /// <returns>A ResultArgs holding a PagedResult of ParishNovenaListResult.</returns>
        public async Task<ResultArgs> GetParishNovenasAsync(ParishNovenaQueryDTO query)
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
                    result.ResultData = await repository.GetParishNovenasAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetParishNovenasFailed, userContext.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds or changes one of the novenas.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the Prayer Content form.
        /// Request Flow: ParishNovenaController.SaveParishNovena() -> IParishNovenaService.SaveParishNovenaAsync() -> IParishNovenaRepository.SaveParishNovenaAsync().
        /// Validation Details: ParishNovenaDTOValidator ran before the action.
        /// Business Logic: A caller without a user is refused; an identifier of 0 adds, above 0 changes; 404 when the row is not in the caller's parish.
        /// Repository Interaction: Calls IParishNovenaRepository.SaveParishNovenaAsync().
        /// Response Details: Status 201 with the new id and "Saved successfully.", 200 with "Updated successfully.", 404, 401 or 500.
        /// </remarks>
        /// <param name="input">The values; Id 0 adds.</param>
        /// <returns>A ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> SaveParishNovenaAsync(ParishNovenaDTO input)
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
                    int outcome = (await repository.SaveParishNovenaAsync(input)).Result;
                    if (input.Id == 0)
                    {
                        result.ResultData = outcome;
                        (result.StatusCode, result.StatusMessage) = (ErrorCodes.Created, ErrorMessages.SavedSuccessfully);
                    }
                    else
                    {
                        (result.StatusCode, result.StatusMessage) = outcome > 0 ? (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully) : (ErrorCodes.NotFound, ParishMessages.ParishNovenaNotFound);
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.SaveParishNovenaFailed, input.Id, userContext.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes one of the novenas.
        /// </summary>
        /// <remarks>
        /// Purpose: The Delete button of the Prayer Content list.
        /// Request Flow: ParishNovenaController.DeleteParishNovena() -> IParishNovenaService.DeleteParishNovenaAsync() -> IParishNovenaRepository.DeleteParishNovenaAsync().
        /// Validation Details: None; an identifier below 1 answers 404 without reaching the repository.
        /// Business Logic: A caller without a user is refused; a row that is not in the caller's parish answers 404.
        /// Repository Interaction: Calls IParishNovenaRepository.DeleteParishNovenaAsync().
        /// Response Details: Status 200 with "Deleted successfully.", 404, 401 or 500.
        /// </remarks>
        /// <param name="id">The identifier.</param>
        /// <returns>A ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> DeleteParishNovenaAsync(int id)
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
                    bool deleted = id > 0 && (await repository.DeleteParishNovenaAsync(id)).Result > 0;
                    (result.StatusCode, result.StatusMessage) = deleted ? (ErrorCodes.Success, ErrorMessages.DeleteSuccess) : (ErrorCodes.NotFound, ParishMessages.ParishNovenaNotFound);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.DeleteParishNovenaFailed, id, userContext.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion DELETE Methods
    }
}
