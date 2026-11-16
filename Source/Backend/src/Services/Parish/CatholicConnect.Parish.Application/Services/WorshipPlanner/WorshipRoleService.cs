namespace CatholicConnect.Parish.Application.Services.WorshipPlanner
{
    /// <summary>
    /// Business-logic implementation of IWorshipRoleService for the Parish microservice.
    /// Service Responsibility:
    /// - Owns the ResultArgs responses of the worship roles, maps the typed procedure outcomes to catalog messages and explicit status codes, and logs failures;
    ///   the parish and the user are the token's (the legacy checked the role name across every parish, T-1).
    /// </summary>
    public class WorshipRoleService(IWorshipRoleRepository repository, UserContextData userContext, ILogger<WorshipRoleService> logger): IWorshipRoleService
    {
        #region GET Methods

        /// <summary>
        /// Returns the worship roles of the parish with their usage.
        /// </summary>
        /// <remarks>
        /// Purpose: The Roles grid of the Teams and Roles page.
        /// Request Flow: WorshipRoleController.GetWorshipRoles() -> WorshipRoleService.GetRolesAsync() -> IWorshipRoleRepository.GetListAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: The live roles of the parish with InUse.
        /// Repository Interaction: Calls IWorshipRoleRepository.GetListAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the roles; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing the roles.</returns>
        public async Task<ResultArgs> GetRolesAsync()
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
                    result.ResultData = await repository.GetListAsync();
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
        /// Adds (Id 0) or renames a worship role.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the role dialog.
        /// Request Flow: WorshipRoleController.SaveWorshipRole() -> WorshipRoleService.SaveRoleAsync() -> IWorshipRoleRepository.SaveAsync().
        /// Validation Details: WorshipRoleDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: An add answers Created with the new id, a rename Success; the name is unique in the parish.
        /// Repository Interaction: Calls IWorshipRoleRepository.SaveAsync().
        /// Response Details: Created / Success; UnAuthorized; NotFound; Conflict "Role Already Exists."; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The role.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> SaveRoleAsync(WorshipRoleDTO input)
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
                    var saved = await repository.SaveAsync(input);
                    var status = (WorshipPlannerSaveStatus)saved.Result;
                    (result.StatusCode, result.StatusMessage) = saved.Result > 0 && input.Id <= 0
                        ? (ErrorCodes.Created, ErrorMessages.SavedSuccessfully)
                        : status == WorshipPlannerSaveStatus.Done ? (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully) : MapRefusal(status);
                    result.ResultData = saved.Result > 0 && input.Id <= 0 ? saved.Result : null;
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

        #region DELETE Methods

        /// <summary>
        /// Deletes a worship role.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the Roles grid.
        /// Request Flow: WorshipRoleController.DeleteWorshipRole() -> WorshipRoleService.DeleteRoleAsync() -> IWorshipRoleRepository.DeleteAsync().
        /// Validation Details: A non-positive id is not found without a database call; the request must carry a user.
        /// Business Logic: Refused while a member of a live team uses the role.
        /// Repository Interaction: Calls IWorshipRoleRepository.DeleteAsync().
        /// Response Details: Success with "Deleted Successfully."; UnAuthorized; NotFound; Conflict; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The role identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> DeleteRoleAsync(int id)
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
                    var status = id > 0 ? (WorshipPlannerSaveStatus)(await repository.DeleteAsync(id)).Result : WorshipPlannerSaveStatus.NotFound;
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
        /// Maps a refused outcome of Parish.usp_WorshipRole_Manage to its status code and catalog message.
        /// </summary>
        /// <param name="status">The procedure outcome.</param>
        /// <returns>The status code and message.</returns>
        public static (int StatusCode, string StatusMessage) MapRefusal(WorshipPlannerSaveStatus status)
        {
            return status switch
            {
                WorshipPlannerSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                WorshipPlannerSaveStatus.Exists => (ErrorCodes.Conflict, ParishMessages.WorshipRoleExists),
                WorshipPlannerSaveStatus.InUse => (ErrorCodes.Conflict, ParishMessages.WorshipRoleInUse),
                WorshipPlannerSaveStatus.StartTaken => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                WorshipPlannerSaveStatus.SongInvalid => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                WorshipPlannerSaveStatus.RoleInvalid => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                WorshipPlannerSaveStatus.ReferenceInvalid => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                WorshipPlannerSaveStatus.Done => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
            };
        }

        #endregion Helpers
    }
}
