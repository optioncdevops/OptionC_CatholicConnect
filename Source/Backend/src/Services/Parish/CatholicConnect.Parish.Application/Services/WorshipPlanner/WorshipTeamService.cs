namespace CatholicConnect.Parish.Application.Services.WorshipPlanner
{
    /// <summary>
    /// Business-logic implementation of IWorshipTeamService for the Parish microservice.
    /// Service Responsibility:
    /// - Owns the ResultArgs responses of the worship teams in the scope the controller fixed (the parish-level teams of the Teams and Roles page, or the teams
    ///   of one service), maps the typed procedure outcomes to catalog messages and explicit status codes, and logs failures; the parish and the user are the
    ///   token's (the legacy re-inserted the members in a loop).
    /// </summary>
    public class WorshipTeamService(IWorshipTeamRepository repository, UserContextData userContext, ILogger<WorshipTeamService> logger): IWorshipTeamService
    {
        #region GET Methods

        /// <summary>
        /// Returns the teams of the scope with their member counts.
        /// </summary>
        /// <remarks>
        /// Purpose: The Teams grid.
        /// Request Flow: {Scope}TeamController.GetWorshipTeams() -> WorshipTeamService.GetTeamsAsync() -> IWorshipTeamRepository.GetListAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: A service of another parish has no teams.
        /// Repository Interaction: Calls IWorshipTeamRepository.GetListAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the teams; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="serviceId">The scope: null for the parish-level teams, else the worship service.</param>
        /// <returns>ResultArgs containing the teams.</returns>
        public async Task<ResultArgs> GetTeamsAsync(int? serviceId)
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
                    result.ResultData = await repository.GetListAsync(serviceId);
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

        /// <summary>
        /// Returns one team of the scope with its members.
        /// </summary>
        /// <remarks>
        /// Purpose: The team form.
        /// Request Flow: {Scope}TeamController.GetWorshipTeam() -> WorshipTeamService.GetTeamAsync() -> IWorshipTeamRepository.GetByIdAsync().
        /// Validation Details: A non-positive id is not found without a database call; the request must carry a user.
        /// Business Logic: A team of another parish or another scope is not found.
        /// Repository Interaction: Calls IWorshipTeamRepository.GetByIdAsync().
        /// Response Details: Success with the team; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="serviceId">The scope.</param>
        /// <param name="id">The team identifier.</param>
        /// <returns>ResultArgs containing the team.</returns>
        public async Task<ResultArgs> GetTeamAsync(int? serviceId, int id)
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
                    var team = id > 0 ? await repository.GetByIdAsync(serviceId, id) : null;
                    result.ResultData = team;
                    (result.StatusCode, result.StatusMessage) = team is null ? (ErrorCodes.NotFound, ErrorMessages.NoRecordFound) : (ErrorCodes.Success, ErrorMessages.DataRetrievedSuccessfully);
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

        /// <summary>
        /// Returns the lists of the team form.
        /// </summary>
        /// <remarks>
        /// Purpose: The Role select of a member row and the sign-in role filter of the user select.
        /// Request Flow: {Scope}TeamController.GetWorshipTeamOptions() -> WorshipTeamService.GetOptionsAsync() -> IWorshipTeamRepository.GetOptionsAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: The worship roles of the parish and the sign-in roles held by its active users.
        /// Repository Interaction: Calls IWorshipTeamRepository.GetOptionsAsync().
        /// Response Details: Success with the lists; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="serviceId">The scope.</param>
        /// <returns>ResultArgs containing the lists.</returns>
        public async Task<ResultArgs> GetOptionsAsync(int? serviceId)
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
                    result.ResultData = await repository.GetOptionsAsync(serviceId);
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

        /// <summary>
        /// Returns the active users of the parish, only those holding a sign-in role when one is given.
        /// </summary>
        /// <remarks>
        /// Purpose: The User select of a member row.
        /// Request Flow: {Scope}TeamController.GetWorshipTeamUsers() -> WorshipTeamService.GetUsersAsync() -> IWorshipTeamRepository.GetUsersAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: The active users of the parish by name.
        /// Repository Interaction: Calls IWorshipTeamRepository.GetUsersAsync().
        /// Response Details: Success with the users; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="serviceId">The scope.</param>
        /// <param name="roleId">The sign-in role, or null for every user.</param>
        /// <returns>ResultArgs containing the users.</returns>
        public async Task<ResultArgs> GetUsersAsync(int? serviceId, int? roleId)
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
                    result.ResultData = await repository.GetUsersAsync(serviceId, roleId);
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
        /// Adds a team with its members to the scope.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the team form in add mode.
        /// Request Flow: {Scope}TeamController.SaveWorshipTeam() -> WorshipTeamService.AddTeamAsync() -> IWorshipTeamRepository.AddAsync().
        /// Validation Details: WorshipTeamDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: The members are active users of the parish with worship roles of the parish, the name is free in the scope; maps the procedure outcome
        /// (MapRefusal).
        /// Repository Interaction: Calls IWorshipTeamRepository.AddAsync().
        /// Response Details: Created with "Saved Successfully." and the new id; UnAuthorized; NotFound; Conflict; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="serviceId">The scope.</param>
        /// <param name="input">The form.</param>
        /// <returns>ResultArgs with the outcome and the new identifier.</returns>
        public async Task<ResultArgs> AddTeamAsync(int? serviceId, WorshipTeamDTO input)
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
                    var saved = await repository.AddAsync(serviceId, input);
                    (result.StatusCode, result.StatusMessage) = saved.Result > 0 ? (ErrorCodes.Created, ErrorMessages.SavedSuccessfully) : MapRefusal((WorshipPlannerSaveStatus)saved.Result);
                    result.ResultData = saved.Result > 0 ? saved.Result : null;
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

        #region PUT Methods

        /// <summary>
        /// Updates a team of the scope and replaces its members.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the team form in edit mode.
        /// Request Flow: {Scope}TeamController.UpdateWorshipTeam() -> WorshipTeamService.UpdateTeamAsync() -> IWorshipTeamRepository.UpdateAsync().
        /// Validation Details: WorshipTeamUpdateDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: A team of another scope is not found; the same rules as the add; maps the procedure outcome (MapRefusal).
        /// Repository Interaction: Calls IWorshipTeamRepository.UpdateAsync().
        /// Response Details: Success with "Updated Successfully."; UnAuthorized; NotFound; Conflict; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="serviceId">The scope.</param>
        /// <param name="input">The form with the identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> UpdateTeamAsync(int? serviceId, WorshipTeamUpdateDTO input)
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
                    var status = (WorshipPlannerSaveStatus)(await repository.UpdateAsync(serviceId, input)).Result;
                    (result.StatusCode, result.StatusMessage) = status == WorshipPlannerSaveStatus.Done ? (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully) : MapRefusal(status);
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

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a team of the scope.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the Teams grid.
        /// Request Flow: {Scope}TeamController.DeleteWorshipTeam() -> WorshipTeamService.DeleteTeamAsync() -> IWorshipTeamRepository.DeleteAsync().
        /// Validation Details: A non-positive id is not found without a database call; the request must carry a user.
        /// Business Logic: Refused while a live schedule item of a live service uses the team.
        /// Repository Interaction: Calls IWorshipTeamRepository.DeleteAsync().
        /// Response Details: Success with "Deleted Successfully."; UnAuthorized; NotFound; Conflict; InternalServerError (logged).
        /// </remarks>
        /// <param name="serviceId">The scope.</param>
        /// <param name="id">The team identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> DeleteTeamAsync(int? serviceId, int id)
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
                    var status = id > 0 ? (WorshipPlannerSaveStatus)(await repository.DeleteAsync(serviceId, id)).Result : WorshipPlannerSaveStatus.NotFound;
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
        /// Maps a refused outcome of Parish.usp_WorshipTeam_Manage to its status code and catalog message.
        /// </summary>
        /// <param name="status">The procedure outcome.</param>
        /// <returns>The status code and message.</returns>
        public static (int StatusCode, string StatusMessage) MapRefusal(WorshipPlannerSaveStatus status)
        {
            return status switch
            {
                WorshipPlannerSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                WorshipPlannerSaveStatus.Exists => (ErrorCodes.Conflict, ParishMessages.WorshipTeamExists),
                WorshipPlannerSaveStatus.InUse => (ErrorCodes.Conflict, ParishMessages.WorshipTeamInUse),
                WorshipPlannerSaveStatus.ReferenceInvalid => (ErrorCodes.UnprocessableEntity, ParishMessages.WorshipTeamMemberInvalid),
                WorshipPlannerSaveStatus.RoleInvalid => (ErrorCodes.UnprocessableEntity, ParishMessages.WorshipTeamRoleInvalid),
                WorshipPlannerSaveStatus.StartTaken => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                WorshipPlannerSaveStatus.SongInvalid => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                WorshipPlannerSaveStatus.Done => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
            };
        }

        #endregion Helpers
    }
}
