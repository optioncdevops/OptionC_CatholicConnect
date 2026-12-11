namespace CatholicConnect.Parish.Application.Services.Prayer
{
    /// <summary>
    /// Business service of the adoration hours of the Parish microservice (Prayer page, feature 131).
    /// Service Responsibility:
    /// - Answers UnAuthorized without a signed-in user, maps the outcomes of the procedure to a status code and a catalog message, and logs and hides any exception.
    /// </summary>
    public class AdorationService(IAdorationRepository repository, UserContextData userContext, ILogger<AdorationService> logger): IAdorationService
    {
        #region GET Methods

        /// <summary>
        /// Returns a day of adoration with its hours.
        /// </summary>
        /// <remarks>
        /// Purpose: The adoration hours grid.
        /// Request Flow: AdorationController.GetAdoration() -> IAdorationService.GetAdorationAsync() -> IAdorationRepository.GetAdorationAsync().
        /// Validation Details: None.
        /// Business Logic: A caller without a user is refused; without a date the procedure takes the next day with hours.
        /// Repository Interaction: Calls IAdorationRepository.GetAdorationAsync().
        /// Response Details: Status 200 with the AdorationResult, 401 or 500.
        /// </remarks>
        /// <param name="query">The day, or none.</param>
        /// <returns>A ResultArgs holding an AdorationResult.</returns>
        public async Task<ResultArgs> GetAdorationAsync(AdorationQueryDTO query)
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
                    result.ResultData = await repository.GetAdorationAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetAdorationFailed, userContext.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Signs the caller up for an hour.
        /// </summary>
        /// <remarks>
        /// Purpose: The Sign Up button of an adoration hour.
        /// Request Flow: AdorationController.SignUpAdoration() -> IAdorationService.SignUpAsync() -> IAdorationRepository.SignUpAsync().
        /// Validation Details: AdorationDTOValidator ran before the action.
        /// Business Logic: A caller without a user is refused; a gone hour answers 404; a second sign-up answers 409.
        /// Repository Interaction: Calls IAdorationRepository.SignUpAsync().
        /// Response Details: Status 201 with "Saved successfully.", 404, 409, 401 or 500.
        /// </remarks>
        /// <param name="input">The hour.</param>
        /// <returns>A ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> SignUpAsync(AdorationDTO input)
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
                    var outcome = (AdorationOutcome)(await repository.SignUpAsync(input)).Result;
                    (result.StatusCode, result.StatusMessage) = outcome switch
                    {
                        AdorationOutcome.SignedUp => (ErrorCodes.Created, ErrorMessages.SavedSuccessfully),
                        AdorationOutcome.AlreadySignedUp => (ErrorCodes.Conflict, ParishMessages.AdorationAlreadySignedUp),
                        AdorationOutcome.NotFound => (ErrorCodes.NotFound, ParishMessages.AdorationHourNotFound),
                        _ => (ErrorCodes.NotFound, ParishMessages.AdorationHourNotFound)
                    };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.ChangeAdorationFailed, input.Id, userContext.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods

        #region DELETE Methods

        /// <summary>
        /// Cancels the caller's sign-up for an hour.
        /// </summary>
        /// <remarks>
        /// Purpose: The Cancel Sign Up button of an adoration hour.
        /// Request Flow: AdorationController.CancelAdoration() -> IAdorationService.CancelAsync() -> IAdorationRepository.CancelAsync().
        /// Validation Details: None; an identifier below 1 answers 404 without reaching the repository.
        /// Business Logic: A caller without a user is refused; a caller who was not signed up answers 404.
        /// Repository Interaction: Calls IAdorationRepository.CancelAsync().
        /// Response Details: Status 200 with "Deleted successfully.", 404, 401 or 500.
        /// </remarks>
        /// <param name="id">The adoration hour identifier.</param>
        /// <returns>A ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> CancelAsync(int id)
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
                    bool cancelled = id > 0 && (await repository.CancelAsync(id)).Result > 0;
                    (result.StatusCode, result.StatusMessage) = cancelled ? (ErrorCodes.Success, ErrorMessages.DeleteSuccess) : (ErrorCodes.NotFound, ParishMessages.AdorationNotSignedUp);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.ChangeAdorationFailed, id, userContext.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion DELETE Methods
    }
}
