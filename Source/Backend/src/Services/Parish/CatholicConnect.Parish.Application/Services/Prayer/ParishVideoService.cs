namespace CatholicConnect.Parish.Application.Services.Prayer
{
    /// <summary>
    /// Business service of the staff videos of the Parish microservice (Prayer Content, feature 132).
    /// Service Responsibility:
    /// - Answers UnAuthorized without a signed-in user, maps the outcomes of the procedure to a status code and a catalog message, and logs and hides any exception. The right to read or change
    ///   is checked by FeatureAccessFilter before the action runs.
    /// </summary>
    public class ParishVideoService(IParishVideoRepository repository, UserContextData userContext, ILogger<ParishVideoService> logger): IParishVideoService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the videos of the caller's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The staff list of videos on the Prayer Content tab.
        /// Request Flow: ParishVideoController.GetParishVideos() -> IParishVideoService.GetParishVideosAsync() -> IParishVideoRepository.GetParishVideosAsync().
        /// Validation Details: ParishVideoQueryDTOValidator ran before the action.
        /// Business Logic: A caller without a user is refused; the page is passed on as it arrived.
        /// Repository Interaction: Calls IParishVideoRepository.GetParishVideosAsync().
        /// Response Details: Status 200 with a PagedResult, 401 or 500.
        /// </remarks>
        /// <param name="query">The paging, search and sort values.</param>
        /// <returns>A ResultArgs holding a PagedResult of ParishVideoListResult.</returns>
        public async Task<ResultArgs> GetParishVideosAsync(ParishVideoQueryDTO query)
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
                    result.ResultData = await repository.GetParishVideosAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetParishVideosFailed, userContext.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds or changes videos.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the Prayer Content form.
        /// Request Flow: ParishVideoController.SaveParishVideo() -> IParishVideoService.SaveParishVideoAsync() -> IParishVideoRepository.SaveParishVideoAsync().
        /// Validation Details: ParishVideoDTOValidator ran before the action.
        /// Business Logic: A caller without a user is refused; an identifier of 0 adds, above 0 changes and answers 404 when the row is not in the caller's parish.
        /// Repository Interaction: Calls IParishVideoRepository.SaveParishVideoAsync().
        /// Response Details: Status 201 with the new id and "Saved successfully.", 200 with "Updated successfully.", 404, 401 or 500.
        /// </remarks>
        /// <param name="input">The values; Id 0 adds.</param>
        /// <returns>A ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> SaveParishVideoAsync(ParishVideoDTO input)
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
                    int outcome = (await repository.SaveParishVideoAsync(input)).Result;
                    if (input.Id == 0)
                    {
                        result.ResultData = outcome;
                        (result.StatusCode, result.StatusMessage) = (ErrorCodes.Created, ErrorMessages.SavedSuccessfully);
                    }
                    else
                    {
                        (result.StatusCode, result.StatusMessage) = outcome > 0 ? (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully) : (ErrorCodes.NotFound, ParishMessages.ParishVideoNotFound);
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.SaveParishVideoFailed, input.Id, userContext.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes one of the videos.
        /// </summary>
        /// <remarks>
        /// Purpose: The Delete button of the Prayer Content list.
        /// Request Flow: ParishVideoController.DeleteParishVideo() -> IParishVideoService.DeleteParishVideoAsync() -> IParishVideoRepository.DeleteParishVideoAsync().
        /// Validation Details: None; an identifier below 1 answers 404 without reaching the repository.
        /// Business Logic: A caller without a user is refused; a row that is not in the caller's parish answers 404.
        /// Repository Interaction: Calls IParishVideoRepository.DeleteParishVideoAsync().
        /// Response Details: Status 200 with "Deleted successfully.", 404, 401 or 500.
        /// </remarks>
        /// <param name="id">The identifier.</param>
        /// <returns>A ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> DeleteParishVideoAsync(int id)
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
                    bool deleted = id > 0 && (await repository.DeleteParishVideoAsync(id)).Result > 0;
                    (result.StatusCode, result.StatusMessage) = deleted ? (ErrorCodes.Success, ErrorMessages.DeleteSuccess) : (ErrorCodes.NotFound, ParishMessages.ParishVideoNotFound);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.DeleteParishVideoFailed, id, userContext.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion DELETE Methods
    }
}
