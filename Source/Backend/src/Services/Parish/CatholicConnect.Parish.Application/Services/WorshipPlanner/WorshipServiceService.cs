namespace CatholicConnect.Parish.Application.Services.WorshipPlanner
{
    /// <summary>
    /// Business-logic implementation of IWorshipServiceService for the Parish microservice.
    /// Service Responsibility:
    /// - Owns the ResultArgs responses of the worship services, maps the typed procedure outcomes to catalog messages and explicit status codes, and logs
    ///   failures; the parish and the user are the token's (the legacy checked the title and the date across every parish and cloned without a transaction).
    /// </summary>
    public class WorshipServiceService(IWorshipServiceRepository repository, IWorshipSettingRepository settingRepository, UserContextData userContext, ILogger<WorshipServiceService> logger): IWorshipServiceService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the worship services.
        /// </summary>
        /// <remarks>
        /// Purpose: The Worship Services grid.
        /// Request Flow: WorshipServiceController.GetWorshipServices() -> WorshipServiceService.GetServicesAsync() -> IWorshipServiceRepository.GetListAsync().
        /// Validation Details: WorshipServiceQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Passes the query on as given.
        /// Repository Interaction: Calls IWorshipServiceRepository.GetListAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The paging, search and sort values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetServicesAsync(WorshipServiceQueryDTO query)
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
                    result.ResultData = await repository.GetListAsync(query);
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
        /// Returns one worship service.
        /// </summary>
        /// <remarks>
        /// Purpose: The service form.
        /// Request Flow: WorshipServiceController.GetWorshipService() -> WorshipServiceService.GetServiceAsync() -> IWorshipServiceRepository.GetByIdAsync().
        /// Validation Details: A non-positive id is not found without a database call; the request must carry a user.
        /// Business Logic: A service of another parish is not found.
        /// Repository Interaction: Calls IWorshipServiceRepository.GetByIdAsync().
        /// Response Details: Success with the service; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The service identifier.</param>
        /// <returns>ResultArgs containing the service.</returns>
        public async Task<ResultArgs> GetServiceAsync(int id)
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
                    var service = id > 0 ? await repository.GetByIdAsync(id) : null;
                    result.ResultData = service;
                    (result.StatusCode, result.StatusMessage) = service is null ? (ErrorCodes.NotFound, ErrorMessages.NoRecordFound) : (ErrorCodes.Success, ErrorMessages.DataRetrievedSuccessfully);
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
        /// Returns the default times that prefill a new service (the worship settings of the parish).
        /// </summary>
        /// <remarks>
        /// Purpose: Prefill the start and end of a new service from the weekday, Sunday or special default (P48).
        /// Request Flow: WorshipServiceController.GetWorshipServiceOptions() -> WorshipServiceService.GetOptionsAsync() -> IWorshipSettingRepository.GetAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: A parish that has saved no settings gets every time null.
        /// Repository Interaction: Calls IWorshipSettingRepository.GetAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the settings; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing the settings.</returns>
        public async Task<ResultArgs> GetOptionsAsync()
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
                    result.ResultData = await settingRepository.GetAsync() ?? new WorshipSettingResult();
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
        /// Adds a worship service.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the service form in add mode.
        /// Request Flow: WorshipServiceController.SaveWorshipService() -> WorshipServiceService.AddServiceAsync() -> IWorshipServiceRepository.AddAsync().
        /// Validation Details: WorshipServiceDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: The title is unique and the start is free among the live services of the parish (P52); maps the procedure outcome (MapRefusal).
        /// Repository Interaction: Calls IWorshipServiceRepository.AddAsync().
        /// Response Details: Created with "Saved Successfully." and the new id; UnAuthorized; NotFound; Conflict; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The form.</param>
        /// <returns>ResultArgs with the outcome and the new identifier.</returns>
        public async Task<ResultArgs> AddServiceAsync(WorshipServiceDTO input)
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

        /// <summary>
        /// Clones a worship service with its teams, members, schedule items, songs and rehearsals.
        /// </summary>
        /// <remarks>
        /// Purpose: The Clone action of the services and templates grids (P53).
        /// Request Flow: WorshipServiceController.CloneWorshipService() -> WorshipServiceService.CloneServiceAsync() -> IWorshipServiceRepository.CloneAsync().
        /// Validation Details: WorshipServiceCloneDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: The source must be a live service of the parish; the new title is unique and the new start free; the copy is one transaction in the
        /// procedure; maps the procedure outcome (MapRefusal).
        /// Repository Interaction: Calls IWorshipServiceRepository.CloneAsync().
        /// Response Details: Created with "Saved Successfully." and the new id; UnAuthorized; NotFound; Conflict; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The new service and the source.</param>
        /// <returns>ResultArgs with the outcome and the new identifier.</returns>
        public async Task<ResultArgs> CloneServiceAsync(WorshipServiceCloneDTO input)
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
                    var saved = await repository.CloneAsync(input);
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
        /// Updates a worship service and its template flag.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the service form in edit mode (the Save As Template switch included, P50).
        /// Request Flow: WorshipServiceController.UpdateWorshipService() -> WorshipServiceService.UpdateServiceAsync() -> IWorshipServiceRepository.UpdateAsync().
        /// Validation Details: WorshipServiceUpdateDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: The title and the start are checked without the row itself; maps the procedure outcome (MapRefusal).
        /// Repository Interaction: Calls IWorshipServiceRepository.UpdateAsync().
        /// Response Details: Success with "Updated Successfully."; UnAuthorized; NotFound; Conflict; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The form with the identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> UpdateServiceAsync(WorshipServiceUpdateDTO input)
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
        /// Deletes a worship service.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the services grid.
        /// Request Flow: WorshipServiceController.DeleteWorshipService() -> WorshipServiceService.DeleteServiceAsync() -> IWorshipServiceRepository.DeleteAsync().
        /// Validation Details: A non-positive id is not found without a database call; the request must carry a user.
        /// Business Logic: Only a live service of the parish is deleted (soft delete).
        /// Repository Interaction: Calls IWorshipServiceRepository.DeleteAsync().
        /// Response Details: Success with "Deleted Successfully."; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The service identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> DeleteServiceAsync(int id)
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
        /// Maps a refused outcome of Parish.usp_WorshipService_Manage (insert, update, delete, clone) to its status code and catalog message.
        /// </summary>
        /// <param name="status">The procedure outcome.</param>
        /// <returns>The status code and message.</returns>
        public static (int StatusCode, string StatusMessage) MapRefusal(WorshipPlannerSaveStatus status)
        {
            return status switch
            {
                WorshipPlannerSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                WorshipPlannerSaveStatus.Exists => (ErrorCodes.Conflict, ParishMessages.WorshipServiceTitleExists),
                WorshipPlannerSaveStatus.StartTaken => (ErrorCodes.Conflict, ParishMessages.WorshipServiceStartTaken),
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
