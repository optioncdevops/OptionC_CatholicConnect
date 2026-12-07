namespace CatholicConnect.Seminary.Application.Services.SeminaryProfile
{
    /// <summary>
    /// Business-logic implementation of ISeminaryProfileService for the Seminary microservice (Administration > Seminary Profile).
    /// Service Responsibility:
    /// - Refuses a caller without an entered seminary, maps the procedure outcomes to catalog messages with explicit status codes and logs failures.
    /// </summary>
    public class SeminaryProfileService(ISeminaryProfileRepository repository, UserContextData userContext, ILogger<SeminaryProfileService> logger): ISeminaryProfileService
    {
        #region GET Methods

        /// <summary>
        /// Returns the entered seminary.
        /// </summary>
        /// <remarks>
        /// Purpose: The Seminary Profile page.
        /// Request Flow: SeminaryProfileController.GetProfile() -> SeminaryProfileService.GetAsync() -> ISeminaryProfileRepository.GetAsync().
        /// Validation Details: The caller must have entered a seminary (UserContextData.UserId and SeminaryId greater than 0).
        /// Business Logic: A missing seminary answers NotFound.
        /// Repository Interaction: Calls ISeminaryProfileRepository.GetAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the seminary; NotFound "No Record Found."; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing a SeminaryProfileResult.</returns>
        public async Task<ResultArgs> GetAsync()
        {
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.SeminaryId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                    return result;
                }

                var seminary = await repository.GetAsync();
                result.StatusCode = seminary is null ? ErrorCodes.NotFound : ErrorCodes.Success;
                result.StatusMessage = seminary is null ? ErrorMessages.NoRecordFound : ErrorMessages.DataRetrievedSuccessfully;
                result.ResultData = seminary;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, SeminaryLogMessages.SetupFailed, nameof(GetAsync), userContext.UserId, userContext.SeminaryId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region PUT Methods

        /// <summary>
        /// Changes the details of the entered seminary.
        /// </summary>
        /// <remarks>
        /// Purpose: Seminary Profile > Save.
        /// Request Flow: SeminaryProfileController.UpdateProfile() -> SeminaryProfileService.UpdateAsync() -> ISeminaryProfileRepository.UpdateAsync().
        /// Validation Details: SeminaryProfileDTOValidator ran before the action; the caller must have entered a seminary.
        /// Business Logic: -1 answers Conflict "A Seminary With This Name Already Exists.", -3 UnprocessableEntity (stages), -4 NotFound; 1 is the update.
        /// Repository Interaction: Calls ISeminaryProfileRepository.UpdateAsync().
        /// Response Details: Success with "Updated Successfully."; Conflict; UnprocessableEntity; NotFound; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The details.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> UpdateAsync(SeminaryProfileDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.SeminaryId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                    return result;
                }

                int outcome = await repository.UpdateAsync(input);
                switch (outcome)
                {
                    case SetupLimits.ResultDuplicate:
                        result.StatusCode = ErrorCodes.Conflict;
                        result.StatusMessage = SeminaryMessages.SeminaryNameExists;
                        break;
                    case SetupLimits.ResultStagesInvalid:
                        result.StatusCode = ErrorCodes.UnprocessableEntity;
                        result.StatusMessage = SeminaryMessages.StagesInvalid;
                        break;
                    case SetupLimits.ResultSeminaryNotFound:
                        result.StatusCode = ErrorCodes.NotFound;
                        result.StatusMessage = ErrorMessages.NoRecordFound;
                        break;
                    case SetupLimits.ResultReligiousOwner:
                        result.StatusCode = ErrorCodes.UnprocessableEntity;
                        result.StatusMessage = SeminaryMessages.SeminaryReligiousOwner;
                        break;
                    default:
                        result.StatusCode = outcome > 0 ? ErrorCodes.Success : ErrorCodes.InternalServerError;
                        result.StatusMessage = outcome > 0 ? ErrorMessages.UpdatedSuccessfully : ErrorMessages.SaveFailed;
                        break;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, SeminaryLogMessages.SetupFailed, nameof(UpdateAsync), userContext.UserId, userContext.SeminaryId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion PUT Methods
    }
}
