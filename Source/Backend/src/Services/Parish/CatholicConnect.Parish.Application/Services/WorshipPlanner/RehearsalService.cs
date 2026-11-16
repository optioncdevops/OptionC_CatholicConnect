namespace CatholicConnect.Parish.Application.Services.WorshipPlanner
{
    /// <summary>
    /// Business-logic implementation of IRehearsalService for the Parish microservice.
    /// Service Responsibility:
    /// - Owns the ResultArgs responses of the rehearsals of the worship services, maps the typed procedure outcomes to catalog messages and explicit status
    ///   codes, and logs failures; the parish and the user are the token's, the service of an existing rehearsal is the rehearsal's.
    /// </summary>
    public class RehearsalService(IRehearsalRepository repository, UserContextData userContext, ILogger<RehearsalService> logger): IRehearsalService
    {
        #region GET Methods

        /// <summary>
        /// Returns the rehearsals of a worship service.
        /// </summary>
        /// <remarks>
        /// Purpose: The Rehearsals grid of a service.
        /// Request Flow: RehearsalController.GetRehearsals() -> RehearsalService.GetRehearsalsAsync() -> IRehearsalRepository.GetListAsync().
        /// Validation Details: A non-positive service gives an empty list without a database call; the request must carry a user.
        /// Business Logic: A service of another parish has no rehearsals.
        /// Repository Interaction: Calls IRehearsalRepository.GetListAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the rehearsals; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="serviceId">The worship service.</param>
        /// <returns>ResultArgs containing the rehearsals.</returns>
        public async Task<ResultArgs> GetRehearsalsAsync(int serviceId)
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
                    result.ResultData = serviceId > 0 ? await repository.GetListAsync(serviceId) : new List<RehearsalListResult>();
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
        /// Returns one rehearsal.
        /// </summary>
        /// <remarks>
        /// Purpose: The rehearsal form.
        /// Request Flow: RehearsalController.GetRehearsal() -> RehearsalService.GetRehearsalAsync() -> IRehearsalRepository.GetByIdAsync().
        /// Validation Details: A non-positive id is not found without a database call; the request must carry a user.
        /// Business Logic: A rehearsal of another parish is not found.
        /// Repository Interaction: Calls IRehearsalRepository.GetByIdAsync().
        /// Response Details: Success with the rehearsal; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The rehearsal identifier.</param>
        /// <returns>ResultArgs containing the rehearsal.</returns>
        public async Task<ResultArgs> GetRehearsalAsync(int id)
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
                    var rehearsal = id > 0 ? await repository.GetByIdAsync(id) : null;
                    result.ResultData = rehearsal;
                    (result.StatusCode, result.StatusMessage) = rehearsal is null ? (ErrorCodes.NotFound, ErrorMessages.NoRecordFound) : (ErrorCodes.Success, ErrorMessages.DataRetrievedSuccessfully);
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
        /// Returns the schedule items of a worship service for the Schedule select of the rehearsal form.
        /// </summary>
        /// <remarks>
        /// Purpose: The Schedule select.
        /// Request Flow: RehearsalController.GetRehearsalOptions() -> RehearsalService.GetOptionsAsync() -> IRehearsalRepository.GetOptionsAsync().
        /// Validation Details: A non-positive service gives an empty list without a database call; the request must carry a user.
        /// Business Logic: The live items of the service by order number.
        /// Repository Interaction: Calls IRehearsalRepository.GetOptionsAsync().
        /// Response Details: Success with the items; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="serviceId">The worship service.</param>
        /// <returns>ResultArgs containing the items.</returns>
        public async Task<ResultArgs> GetOptionsAsync(int serviceId)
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
                    result.ResultData = serviceId > 0 ? await repository.GetOptionsAsync(serviceId) : new List<WorshipItemOptionResult>();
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
        /// Adds a rehearsal.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the rehearsal form in add mode.
        /// Request Flow: RehearsalController.SaveRehearsal() -> RehearsalService.AddRehearsalAsync() -> IRehearsalRepository.AddAsync().
        /// Validation Details: RehearsalDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: The service must be a live service of the parish and the schedule item an item of it; maps the procedure outcome (MapRefusal).
        /// Repository Interaction: Calls IRehearsalRepository.AddAsync().
        /// Response Details: Created with "Saved Successfully." and the new id; UnAuthorized; NotFound; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The form with the service.</param>
        /// <returns>ResultArgs with the outcome and the new identifier.</returns>
        public async Task<ResultArgs> AddRehearsalAsync(RehearsalDTO input)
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
                    var saved = await repository.AddAsync(input);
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
        /// Updates a rehearsal.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the rehearsal form in edit mode.
        /// Request Flow: RehearsalController.UpdateRehearsal() -> RehearsalService.UpdateRehearsalAsync() -> IRehearsalRepository.UpdateAsync().
        /// Validation Details: RehearsalUpdateDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: The service is the rehearsal's, the schedule item must be of it; maps the procedure outcome (MapRefusal).
        /// Repository Interaction: Calls IRehearsalRepository.UpdateAsync().
        /// Response Details: Success with "Updated Successfully."; UnAuthorized; NotFound; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The form with the identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> UpdateRehearsalAsync(RehearsalUpdateDTO input)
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
                    var status = (WorshipPlannerSaveStatus)(await repository.UpdateAsync(input)).Result;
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
        /// Deletes a rehearsal.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the Rehearsals grid.
        /// Request Flow: RehearsalController.DeleteRehearsal() -> RehearsalService.DeleteRehearsalAsync() -> IRehearsalRepository.DeleteAsync().
        /// Validation Details: A non-positive id is not found without a database call; the request must carry a user.
        /// Business Logic: Only a live rehearsal of a live service of the parish is deleted (soft delete).
        /// Repository Interaction: Calls IRehearsalRepository.DeleteAsync().
        /// Response Details: Success with "Deleted Successfully."; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The rehearsal identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> DeleteRehearsalAsync(int id)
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
        /// Maps a refused outcome of Parish.usp_Rehearsal_Manage to its status code and catalog message.
        /// </summary>
        /// <param name="status">The procedure outcome.</param>
        /// <returns>The status code and message.</returns>
        public static (int StatusCode, string StatusMessage) MapRefusal(WorshipPlannerSaveStatus status)
        {
            return status switch
            {
                WorshipPlannerSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                WorshipPlannerSaveStatus.ReferenceInvalid => (ErrorCodes.UnprocessableEntity, ParishMessages.RehearsalItemInvalid),
                WorshipPlannerSaveStatus.Exists => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                WorshipPlannerSaveStatus.StartTaken => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                WorshipPlannerSaveStatus.SongInvalid => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                WorshipPlannerSaveStatus.RoleInvalid => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                WorshipPlannerSaveStatus.InUse => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                WorshipPlannerSaveStatus.Done => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
            };
        }

        #endregion Helpers
    }
}
