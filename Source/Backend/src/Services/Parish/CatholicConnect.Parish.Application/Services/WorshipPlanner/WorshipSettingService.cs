namespace CatholicConnect.Parish.Application.Services.WorshipPlanner
{
    /// <summary>
    /// Business-logic implementation of IWorshipSettingService for the Parish microservice.
    /// Service Responsibility:
    /// - Owns the ResultArgs responses of the worship settings (P48: the default times now prefill a new service and a new rehearsal; the legacy stored values
    ///   nothing read), maps the typed procedure outcome to catalog messages and explicit status codes, and logs failures; the parish and the user are the token's.
    /// </summary>
    public class WorshipSettingService(IWorshipSettingRepository repository, UserContextData userContext, ILogger<WorshipSettingService> logger): IWorshipSettingService
    {
        #region GET Methods

        /// <summary>
        /// Returns the default times and the office periods of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Worship Settings form.
        /// Request Flow: WorshipSettingController.GetWorshipSetting() -> WorshipSettingService.GetSettingAsync() -> IWorshipSettingRepository.GetAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: A parish that has saved no settings gets every time null and no office period.
        /// Repository Interaction: Calls IWorshipSettingRepository.GetAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the settings; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing the settings.</returns>
        public async Task<ResultArgs> GetSettingAsync()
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
                    result.ResultData = await repository.GetAsync() ?? new WorshipSettingResult();
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetWorshipPlannerFailed, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Saves the default times of the parish (insert on the first save, update afterwards) and replaces its office periods.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the Worship Settings form.
        /// Request Flow: WorshipSettingController.SaveWorshipSetting() -> WorshipSettingService.SaveSettingAsync() -> IWorshipSettingRepository.SaveAsync().
        /// Validation Details: WorshipSettingDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: One row per parish; maps the procedure outcome (MapRefusal).
        /// Repository Interaction: Calls IWorshipSettingRepository.SaveAsync().
        /// Response Details: Success with "Saved Successfully."; UnAuthorized; NotFound (the parish is gone); UnprocessableEntity (an office period the procedure refused,
        /// script 887); InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The twelve times and the office periods.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> SaveSettingAsync(WorshipSettingDTO input)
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
                    var status = (WorshipPlannerSaveStatus)(await repository.SaveAsync(input)).Result;
                    (result.StatusCode, result.StatusMessage) = status == WorshipPlannerSaveStatus.Done ? (ErrorCodes.Success, ErrorMessages.SavedSuccessfully) : MapRefusal(status);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.SaveWorshipPlannerFailed, userContext.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods

        #region Helpers

        /// <summary>
        /// Maps a refused outcome of Parish.usp_WorshipSetting_Manage (save) to its status code and catalog message.
        /// </summary>
        /// <param name="status">The procedure outcome.</param>
        /// <returns>The status code and message.</returns>
        public static (int StatusCode, string StatusMessage) MapRefusal(WorshipPlannerSaveStatus status)
        {
            return status switch
            {
                WorshipPlannerSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                WorshipPlannerSaveStatus.Exists => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                WorshipPlannerSaveStatus.StartTaken => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                WorshipPlannerSaveStatus.SongInvalid => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                WorshipPlannerSaveStatus.RoleInvalid => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                WorshipPlannerSaveStatus.ReferenceInvalid => (ErrorCodes.UnprocessableEntity, ParishMessages.OfficeTimingInvalid),
                WorshipPlannerSaveStatus.InUse => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                WorshipPlannerSaveStatus.Done => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
            };
        }

        #endregion Helpers
    }
}
