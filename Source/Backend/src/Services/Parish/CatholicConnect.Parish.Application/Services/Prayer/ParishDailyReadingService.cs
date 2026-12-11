namespace CatholicConnect.Parish.Application.Services.Prayer
{
    /// <summary>
    /// Business service of the staff daily readings of the Parish microservice (Prayer Content, feature 132).
    /// Service Responsibility:
    /// - Answers UnAuthorized without a signed-in user, maps the outcomes of the procedure to a status code and a catalog message, and logs and hides any exception. The right to read or change
    ///   is checked by FeatureAccessFilter before the action runs.
    /// </summary>
    public class ParishDailyReadingService(IParishDailyReadingRepository repository, UserContextData userContext, ILogger<ParishDailyReadingService> logger): IParishDailyReadingService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the parish's own daily readings.
        /// </summary>
        /// <remarks>
        /// Purpose: The staff list of daily readings on the Prayer Content tab.
        /// Request Flow: ParishDailyReadingController.GetParishDailyReadings() -> IParishDailyReadingService.GetParishDailyReadingsAsync() -> IParishDailyReadingRepository.GetParishDailyReadingsAsync().
        /// Validation Details: ParishDailyReadingQueryDTOValidator ran before the action.
        /// Business Logic: A caller without a user is refused; the page is passed on as it arrived.
        /// Repository Interaction: Calls IParishDailyReadingRepository.GetParishDailyReadingsAsync().
        /// Response Details: Status 200 with a PagedResult, 401 or 500.
        /// </remarks>
        /// <param name="query">The paging, search and sort values.</param>
        /// <returns>A ResultArgs holding a PagedResult of ParishDailyReadingListResult.</returns>
        public async Task<ResultArgs> GetParishDailyReadingsAsync(ParishDailyReadingQueryDTO query)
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
                    result.ResultData = await repository.GetParishDailyReadingsAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetParishDailyReadingsFailed, userContext.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds or changes one of the daily readings.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the Prayer Content form.
        /// Request Flow: ParishDailyReadingController.SaveParishDailyReading() -> IParishDailyReadingService.SaveParishDailyReadingAsync() -> IParishDailyReadingRepository.SaveParishDailyReadingAsync().
        /// Validation Details: ParishDailyReadingDTOValidator ran before the action.
        /// Business Logic: A caller without a user is refused; an identifier of 0 adds, above 0 changes; 404 when the row is not in the caller's parish and 409 when it would duplicate another row.
        /// Repository Interaction: Calls IParishDailyReadingRepository.SaveParishDailyReadingAsync().
        /// Response Details: Status 201 with the new id and "Saved successfully.", 200 with "Updated successfully.", 404, 409, 401 or 500.
        /// </remarks>
        /// <param name="input">The values; Id 0 adds.</param>
        /// <returns>A ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> SaveParishDailyReadingAsync(ParishDailyReadingDTO input)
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
                    int outcome = (await repository.SaveParishDailyReadingAsync(input)).Result;
                    if (input.Id == 0)
                    {
                        result.ResultData = outcome;
                        (result.StatusCode, result.StatusMessage) = outcome > 0 ? (ErrorCodes.Created, ErrorMessages.SavedSuccessfully) : (ErrorCodes.Conflict, ParishMessages.ParishDailyReadingExists);
                    }
                    else
                    {
                        (result.StatusCode, result.StatusMessage) = outcome switch
                        {
                            > 0 => (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully),
                            < 0 => (ErrorCodes.Conflict, ParishMessages.ParishDailyReadingExists),
                            _ => (ErrorCodes.NotFound, ParishMessages.ParishDailyReadingNotFound)
                        };
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.SaveParishDailyReadingFailed, input.Id, userContext.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes one of the daily readings.
        /// </summary>
        /// <remarks>
        /// Purpose: The Delete button of the Prayer Content list.
        /// Request Flow: ParishDailyReadingController.DeleteParishDailyReading() -> IParishDailyReadingService.DeleteParishDailyReadingAsync() -> IParishDailyReadingRepository.DeleteParishDailyReadingAsync().
        /// Validation Details: None; an identifier below 1 answers 404 without reaching the repository.
        /// Business Logic: A caller without a user is refused; a row that is not in the caller's parish answers 404.
        /// Repository Interaction: Calls IParishDailyReadingRepository.DeleteParishDailyReadingAsync().
        /// Response Details: Status 200 with "Deleted successfully.", 404, 401 or 500.
        /// </remarks>
        /// <param name="id">The identifier.</param>
        /// <returns>A ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> DeleteParishDailyReadingAsync(int id)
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
                    bool deleted = id > 0 && (await repository.DeleteParishDailyReadingAsync(id)).Result > 0;
                    (result.StatusCode, result.StatusMessage) = deleted ? (ErrorCodes.Success, ErrorMessages.DeleteSuccess) : (ErrorCodes.NotFound, ParishMessages.ParishDailyReadingNotFound);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.DeleteParishDailyReadingFailed, id, userContext.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion DELETE Methods
    }
}
