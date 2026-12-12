namespace CatholicConnect.Parish.Application.Services.Prayer
{
    /// <summary>
    /// Business service of the staff adoration hours of the Parish microservice (Prayer Content, feature 132).
    /// Service Responsibility:
    /// - Answers UnAuthorized without a signed-in user, maps the outcomes of the procedure to a status code and a catalog message, and logs and hides any exception. The right to read or change
    ///   is checked by FeatureAccessFilter before the action runs.
    /// </summary>
    public class AdorationHourService(IAdorationHourRepository repository, UserContextData userContext, ILogger<AdorationHourService> logger): IAdorationHourService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the adoration hours of the caller's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The staff list of adoration hours on the Prayer Content tab.
        /// Request Flow: AdorationHourController.GetAdorationHours() -> IAdorationHourService.GetAdorationHoursAsync() -> IAdorationHourRepository.GetAdorationHoursAsync().
        /// Validation Details: AdorationHourQueryDTOValidator ran before the action.
        /// Business Logic: A caller without a user is refused; the page is passed on as it arrived.
        /// Repository Interaction: Calls IAdorationHourRepository.GetAdorationHoursAsync().
        /// Response Details: Status 200 with a PagedResult, 401 or 500.
        /// </remarks>
        /// <param name="query">The paging, search and sort values.</param>
        /// <returns>A ResultArgs holding a PagedResult of AdorationHourListResult.</returns>
        public async Task<ResultArgs> GetAdorationHoursAsync(AdorationHourQueryDTO query)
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
                    result.ResultData = await repository.GetAdorationHoursAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetAdorationHoursFailed, userContext.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds or changes adoration hours.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the Prayer Content form.
        /// Request Flow: AdorationHourController.SaveAdorationHour() -> IAdorationHourService.SaveAdorationHourAsync() -> IAdorationHourRepository.SaveAdorationHourAsync().
        /// Validation Details: AdorationHourDTOValidator ran before the action.
        /// Business Logic: A caller without a user is refused; an identifier of 0 adds every missing hour of the range (409 when all of them exist), above 0 moves or renames one hour
        /// (404 when it is not in the caller's parish, 409 when another hour holds the slot).
        /// Repository Interaction: Calls IAdorationHourRepository.SaveAdorationHourAsync().
        /// Response Details: Status 201 with the number of hours added and "Saved successfully.", 200 with "Updated successfully.", 404, 409, 401 or 500.
        /// </remarks>
        /// <param name="input">The values; Id 0 adds.</param>
        /// <returns>A ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> SaveAdorationHourAsync(AdorationHourDTO input)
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
                    int outcome = (await repository.SaveAdorationHourAsync(input)).Result;
                    if (input.Id == 0)
                    {
                        result.ResultData = outcome;
                        (result.StatusCode, result.StatusMessage) = outcome > 0 ? (ErrorCodes.Created, ErrorMessages.SavedSuccessfully) : (ErrorCodes.Conflict, ParishMessages.AdorationHoursExist);
                    }
                    else
                    {
                        (result.StatusCode, result.StatusMessage) = outcome switch
                        {
                            > 0 => (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully),
                            < 0 => (ErrorCodes.Conflict, ParishMessages.AdorationSlotTaken),
                            _ => (ErrorCodes.NotFound, ParishMessages.AdorationHourNotFound)
                        };
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.SaveAdorationHourFailed, input.Id, userContext.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes one of the adoration hours.
        /// </summary>
        /// <remarks>
        /// Purpose: The Delete button of the Prayer Content list.
        /// Request Flow: AdorationHourController.DeleteAdorationHour() -> IAdorationHourService.DeleteAdorationHourAsync() -> IAdorationHourRepository.DeleteAdorationHourAsync().
        /// Validation Details: None; an identifier below 1 answers 404 without reaching the repository.
        /// Business Logic: A caller without a user is refused; a row that is not in the caller's parish answers 404.
        /// Repository Interaction: Calls IAdorationHourRepository.DeleteAdorationHourAsync().
        /// Response Details: Status 200 with "Deleted successfully.", 404, 401 or 500.
        /// </remarks>
        /// <param name="id">The identifier.</param>
        /// <returns>A ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> DeleteAdorationHourAsync(int id)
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
                    bool deleted = id > 0 && (await repository.DeleteAdorationHourAsync(id)).Result > 0;
                    (result.StatusCode, result.StatusMessage) = deleted ? (ErrorCodes.Success, ErrorMessages.DeleteSuccess) : (ErrorCodes.NotFound, ParishMessages.AdorationHourNotFound);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.DeleteAdorationHourFailed, id, userContext.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion DELETE Methods
    }
}
