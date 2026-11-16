namespace CatholicConnect.Parish.Application.Services.WorshipPlanner
{
    /// <summary>
    /// Business-logic implementation of IWorshipTemplateService for the Parish microservice.
    /// Service Responsibility:
    /// - Owns the ResultArgs responses of the worship templates (P50: a template is a flagged worship service, so the data access is IWorshipServiceRepository),
    ///   maps the typed procedure outcomes to catalog messages and explicit status codes, and logs failures; the parish and the user are the token's.
    /// </summary>
    public class WorshipTemplateService(IWorshipServiceRepository repository, UserContextData userContext, ILogger<WorshipTemplateService> logger): IWorshipTemplateService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the worship templates.
        /// </summary>
        /// <remarks>
        /// Purpose: The Worship Templates grid.
        /// Request Flow: WorshipTemplateController.GetWorshipTemplates() -> WorshipTemplateService.GetTemplatesAsync() -> IWorshipServiceRepository.GetTemplatesAsync().
        /// Validation Details: WorshipTemplateQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Passes the query on as given (the repository sorts by templatedAt, latest first, when no sort column is given).
        /// Repository Interaction: Calls IWorshipServiceRepository.GetTemplatesAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The paging, search and sort values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetTemplatesAsync(WorshipTemplateQueryDTO query)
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
                    result.ResultData = await repository.GetTemplatesAsync(query);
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

        #region DELETE Methods

        /// <summary>
        /// Removes the template flag of a template; the service itself stays.
        /// </summary>
        /// <remarks>
        /// Purpose: The remove action of the templates grid.
        /// Request Flow: WorshipTemplateController.RemoveWorshipTemplate() -> WorshipTemplateService.RemoveTemplateAsync() -> IWorshipServiceRepository.RemoveTemplateAsync().
        /// Validation Details: A non-positive id is not found without a database call; the request must carry a user.
        /// Business Logic: Only a live template of the parish is changed.
        /// Repository Interaction: Calls IWorshipServiceRepository.RemoveTemplateAsync().
        /// Response Details: Success with "Deleted Successfully."; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The template identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> RemoveTemplateAsync(int id)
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
                    var status = id > 0 ? (WorshipPlannerSaveStatus)(await repository.RemoveTemplateAsync(id)).Result : WorshipPlannerSaveStatus.NotFound;
                    (result.StatusCode, result.StatusMessage) = status == WorshipPlannerSaveStatus.Done ? (ErrorCodes.Success, ErrorMessages.DeleteSuccess) : MapRefusal(status);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.DeleteWorshipPlannerFailed, id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion DELETE Methods

        #region Helpers

        /// <summary>
        /// Maps a refused outcome of Parish.usp_WorshipService_Manage (remove template) to its status code and catalog message.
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
                WorshipPlannerSaveStatus.ReferenceInvalid => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                WorshipPlannerSaveStatus.InUse => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                WorshipPlannerSaveStatus.Done => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
            };
        }

        #endregion Helpers
    }
}
