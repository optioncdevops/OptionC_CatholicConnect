namespace CatholicConnect.DPCommon.Application.Services.CongregationWork
{
    /// <summary>
    /// Business-logic implementation of ICongregationWorkService for the DPCommon library (the works of a congregation present in a diocese, phase RC5).
    /// Service Responsibility:
    /// - Owns the ResultArgs answers of the Works tab of both menus, maps the typed procedure outcomes to catalog messages and explicit status codes, and logs failures;
    ///   the diocese and the user come from the token, the type from the calling controller.
    /// </summary>
    public class CongregationWorkService(ICongregationWorkRepository repository, UserContextData userContext, ILogger<CongregationWorkService> logger, ICongregationPortalGuard portalGuard): ICongregationWorkService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the works of a presence.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Works tab (server-side paging, search, sort, active and work type filters).
        /// Request Flow: {Men|Women}CongregationWorkController.GetWorks() -> CongregationWorkService.GetListAsync() -> ICongregationWorkRepository.GetListAsync().
        /// Validation Details: CongregationWorkQueryDTOValidator ran before the action; the request must carry a user of a diocese.
        /// Business Logic: Passes the query on as given; a presence of another diocese or type gives an empty page.
        /// Repository Interaction: Calls ICongregationWorkRepository.GetListAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="type">The type of the menu.</param>
        /// <param name="query">The presence, paging, search, sort, active and work type filters.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetListAsync(CongregationType type, CongregationWorkQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.DioceseId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    result.ResultData = await repository.GetListAsync(type, query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DPCommonLogMessages.GetCongregationWorksFailed, query.PresenceId, type);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one work.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Edit Work dialog.
        /// Request Flow: {Men|Women}CongregationWorkController.GetWork() -> CongregationWorkService.GetByIdAsync() -> ICongregationWorkRepository.GetByIdAsync().
        /// Validation Details: The request must carry a user of a diocese.
        /// Business Logic: A work of another diocese or type answers NotFound (RC3).
        /// Repository Interaction: Calls ICongregationWorkRepository.GetByIdAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the work; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="type">The type of the menu.</param>
        /// <param name="id">The work identifier.</param>
        /// <returns>ResultArgs containing the work.</returns>
        public async Task<ResultArgs> GetByIdAsync(CongregationType type, int id)
        {
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.DioceseId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    var work = await repository.GetByIdAsync(type, id);
                    result.StatusCode = work is null ? ErrorCodes.NotFound : ErrorCodes.Success;
                    result.StatusMessage = work is null ? ErrorMessages.NoRecordFound : ErrorMessages.DataRetrievedSuccessfully;
                    result.ResultData = work;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DPCommonLogMessages.GetCongregationWorkFailed, id, type);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the active work types and the active works of every congregation in the diocese matching the search.
        /// </summary>
        /// <remarks>
        /// Purpose: The Work Type select of the work form and the Type filter of the Works tab; the works of the diocese for a work select (RC7).
        /// Request Flow: {Men|Women}CongregationWorkController.GetWorkOptions() -> CongregationWorkService.GetOptionsAsync() -> ICongregationWorkRepository.GetOptionsAsync().
        /// Validation Details: The request must carry a user of a diocese.
        /// Business Logic: The works are those of every live presence of the diocese, of both types (an assignment may point at a work of any congregation in the diocese).
        /// Repository Interaction: Calls ICongregationWorkRepository.GetOptionsAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the two lists; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="type">The type of the menu.</param>
        /// <param name="query">The prefix of the work name.</param>
        /// <returns>ResultArgs containing the two lists.</returns>
        public async Task<ResultArgs> GetOptionsAsync(CongregationType type, CongregationWorkOptionsQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.DioceseId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    result.ResultData = await repository.GetOptionsAsync(type, query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DPCommonLogMessages.GetCongregationWorkOptionsFailed, type);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a work to a presence.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the Add Work dialog.
        /// Request Flow: {Men|Women}CongregationWorkController.SaveWork() -> CongregationWorkService.AddAsync() -> ICongregationWorkRepository.AddAsync().
        /// Validation Details: CongregationWorkDTOValidator ran before the action; the request must carry a user of a diocese.
        /// Business Logic: A new identifier is Created; a refusal is mapped by MapRefusal (NotFound, UnprocessableEntity, BadRequest, Conflict).
        /// Repository Interaction: Calls ICongregationWorkRepository.AddAsync().
        /// Response Details: Created with "Saved Successfully." and the new identifier; UnAuthorized; BadRequest; NotFound; Conflict; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="type">The type of the menu.</param>
        /// <param name="input">The presence and the work fields.</param>
        /// <returns>ResultArgs with the outcome and the new identifier.</returns>
        public async Task<ResultArgs> AddAsync(CongregationType type, CongregationWorkDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.DioceseId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else if (await portalGuard.IsPortalManagedAsync(type, CongregationPortalItemKind.Presence, input.PresenceId))
                {
                    result.StatusCode = ErrorCodes.Conflict;
                    result.StatusMessage = DPCommonMessages.PortalManagesRecords;
                }
                else
                {
                    int saved = await repository.AddAsync(type, input);
                    if (saved > 0)
                    {
                        result.StatusCode = ErrorCodes.Created;
                        result.StatusMessage = ErrorMessages.SavedSuccessfully;
                        result.ResultData = saved;
                    }
                    else
                    {
                        (result.StatusCode, result.StatusMessage) = MapRefusal((CongregationWorkOutcome)saved);
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DPCommonLogMessages.SaveCongregationWorkFailed, input.PresenceId, type, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a work.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the Edit Work dialog.
        /// Request Flow: {Men|Women}CongregationWorkController.UpdateWork() -> CongregationWorkService.UpdateAsync() -> ICongregationWorkRepository.UpdateAsync().
        /// Validation Details: CongregationWorkUpdateDTOValidator ran before the action; the request must carry a user of a diocese.
        /// Business Logic: 1 is Updated; a refusal is mapped by MapRefusal.
        /// Repository Interaction: Calls ICongregationWorkRepository.UpdateAsync().
        /// Response Details: Success with "Updated Successfully."; UnAuthorized; BadRequest; NotFound; Conflict; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="type">The type of the menu.</param>
        /// <param name="input">The work and its fields.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> UpdateAsync(CongregationType type, CongregationWorkUpdateDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.DioceseId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else if (await portalGuard.IsPortalManagedAsync(type, CongregationPortalItemKind.Work, input.Id))
                {
                    result.StatusCode = ErrorCodes.Conflict;
                    result.StatusMessage = DPCommonMessages.PortalManagesRecords;
                }
                else
                {
                    var outcome = (CongregationWorkOutcome)await repository.UpdateAsync(type, input);
                    (result.StatusCode, result.StatusMessage) = outcome == CongregationWorkOutcome.Done ? (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully) : MapRefusal(outcome);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DPCommonLogMessages.UpdateCongregationWorkFailed, input.Id, type, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a work.
        /// </summary>
        /// <remarks>
        /// Purpose: The Delete action of the Works tab.
        /// Request Flow: {Men|Women}CongregationWorkController.DeleteWork() -> CongregationWorkService.DeleteAsync() -> ICongregationWorkRepository.DeleteAsync().
        /// Validation Details: The request must carry a user of a diocese.
        /// Business Logic: A work of another diocese or type answers NotFound (RC3); a work with current assignments is Conflict (procedure -4, script 331).
        /// Repository Interaction: Calls ICongregationWorkRepository.DeleteAsync().
        /// Response Details: Success with "Deleted Successfully."; UnAuthorized; NotFound; Conflict; InternalServerError (logged).
        /// </remarks>
        /// <param name="type">The type of the menu.</param>
        /// <param name="id">The work identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> DeleteAsync(CongregationType type, int id)
        {
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.DioceseId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else if (await portalGuard.IsPortalManagedAsync(type, CongregationPortalItemKind.Work, id))
                {
                    result.StatusCode = ErrorCodes.Conflict;
                    result.StatusMessage = DPCommonMessages.PortalManagesRecords;
                }
                else
                {
                    var outcome = (CongregationWorkOutcome)await repository.DeleteAsync(type, id);
                    (result.StatusCode, result.StatusMessage) = outcome == CongregationWorkOutcome.Done ? (ErrorCodes.Success, ErrorMessages.DeleteSuccess) : MapRefusal(outcome);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DPCommonLogMessages.DeleteCongregationWorkFailed, id, type, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion DELETE Methods

        #region Helpers

        /// <summary>
        /// Maps a refused outcome of the work procedure to its status code and catalog message.
        /// </summary>
        /// <param name="outcome">The procedure outcome.</param>
        /// <returns>The status code and message.</returns>
        public static (int StatusCode, string StatusMessage) MapRefusal(CongregationWorkOutcome outcome)
        {
            return outcome switch
            {
                CongregationWorkOutcome.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                CongregationWorkOutcome.ParishInvalid => (ErrorCodes.UnprocessableEntity, DPCommonMessages.WorkParishInvalid),
                CongregationWorkOutcome.WorkTypeInvalid => (ErrorCodes.UnprocessableEntity, DPCommonMessages.WorkTypeInvalid),
                CongregationWorkOutcome.DatesInvalid => (ErrorCodes.BadRequest, DPCommonMessages.WorkEndedBeforeStarted),
                CongregationWorkOutcome.NameExists => (ErrorCodes.Conflict, DPCommonMessages.WorkNameExists),
                CongregationWorkOutcome.InUse => (ErrorCodes.Conflict, DPCommonMessages.WorkHasAssignments),
                CongregationWorkOutcome.Done => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
            };
        }

        #endregion Helpers
    }
}
