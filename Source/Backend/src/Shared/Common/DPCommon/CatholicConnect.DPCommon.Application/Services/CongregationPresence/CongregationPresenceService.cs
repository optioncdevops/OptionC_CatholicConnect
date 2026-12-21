namespace CatholicConnect.DPCommon.Application.Services.CongregationPresence
{
    /// <summary>
    /// Business-logic implementation of ICongregationPresenceService for the DPCommon library (the congregations present in a diocese).
    /// Service Responsibility:
    /// - Owns the ResultArgs answers of the Congregations tab of both menus, maps the typed procedure outcomes to catalog messages and explicit status codes, and
    ///   logs failures; the diocese and the user come from the token, the type from the calling controller.
    /// </summary>
    public class CongregationPresenceService(ICongregationPresenceRepository repository, UserContextData userContext, ILogger<CongregationPresenceService> logger): ICongregationPresenceService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the congregations of the type present in the diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Congregations tab (server-side paging, search, sort and status filter).
        /// Request Flow: {Men|Women}CongregationController.GetCongregations() -> CongregationPresenceService.GetListAsync() -> ICongregationPresenceRepository.GetListAsync().
        /// Validation Details: CongregationPresenceQueryDTOValidator ran before the action; the request must carry a user of a diocese.
        /// Business Logic: Passes the query on as given.
        /// Repository Interaction: Calls ICongregationPresenceRepository.GetListAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="type">The type of the menu.</param>
        /// <param name="query">The paging, search, sort and status values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetListAsync(CongregationType type, CongregationPresenceQueryDTO query)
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
                AppLogger.LogError(logger, ex, DPCommonLogMessages.GetCongregationsFailed, type, userContext.DioceseId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one congregation of the type present in the diocese with the master card and the tab counts.
        /// </summary>
        /// <remarks>
        /// Purpose: The Congregation Details page and the edit form.
        /// Request Flow: {Men|Women}CongregationController.GetCongregation() -> CongregationPresenceService.GetByIdAsync() -> ICongregationPresenceRepository.GetByIdAsync().
        /// Validation Details: The request must carry a user of a diocese.
        /// Business Logic: A presence of another diocese or type answers NotFound (RC3).
        /// Repository Interaction: Calls ICongregationPresenceRepository.GetByIdAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the presence; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="type">The type of the menu.</param>
        /// <param name="id">The presence identifier.</param>
        /// <returns>ResultArgs containing the presence.</returns>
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
                    var presence = await repository.GetByIdAsync(type, id);
                    result.StatusCode = presence is null ? ErrorCodes.NotFound : ErrorCodes.Success;
                    result.StatusMessage = presence is null ? ErrorMessages.NoRecordFound : ErrorMessages.DataRetrievedSuccessfully;
                    result.ResultData = presence;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DPCommonLogMessages.GetCongregationPresenceFailed, id, type, userContext.DioceseId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the active congregations of the type present in the diocese for a select.
        /// </summary>
        /// <remarks>
        /// Purpose: The congregation selects of the later tabs (works, assignments of RC4 and RC5).
        /// Request Flow: {Men|Women}CongregationController.GetCongregationOptions() -> CongregationPresenceService.GetOptionsAsync() -> ICongregationPresenceRepository.GetOptionsAsync().
        /// Validation Details: The request must carry a user of a diocese.
        /// Business Logic: Active presences of the diocese and type, bounded by the diocese.
        /// Repository Interaction: Calls ICongregationPresenceRepository.GetOptionsAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the presences; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="type">The type of the menu.</param>
        /// <returns>ResultArgs containing the presences.</returns>
        public async Task<ResultArgs> GetOptionsAsync(CongregationType type)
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
                    result.ResultData = await repository.GetOptionsAsync(type);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DPCommonLogMessages.GetCongregationOptionsFailed, type, userContext.DioceseId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the active congregations of the type not yet present in the diocese that match the search text.
        /// </summary>
        /// <remarks>
        /// Purpose: The searchable Congregation select of the Add Congregation dialog.
        /// Request Flow: {Men|Women}CongregationController.GetMasterOptions() -> CongregationPresenceService.GetMasterOptionsAsync() -> ICongregationPresenceRepository.GetMasterOptionsAsync().
        /// Validation Details: CongregationMasterQueryDTOValidator ran before the action; the request must carry a user of a diocese.
        /// Business Logic: At most CongregationLimits.MasterOptionsMaxRows rows, searched in SQL by prefix.
        /// Repository Interaction: Calls ICongregationPresenceRepository.GetMasterOptionsAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the congregations; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="type">The type of the menu.</param>
        /// <param name="query">The search text.</param>
        /// <returns>ResultArgs containing the congregations.</returns>
        public async Task<ResultArgs> GetMasterOptionsAsync(CongregationType type, CongregationMasterQueryDTO query)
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
                    result.ResultData = await repository.GetMasterOptionsAsync(type, query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DPCommonLogMessages.GetCongregationMasterOptionsFailed, type, userContext.DioceseId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the active provinces of a congregation of the type.
        /// </summary>
        /// <remarks>
        /// Purpose: The Province select of the Add Congregation dialog.
        /// Request Flow: {Men|Women}CongregationController.GetProvinceOptions() -> CongregationPresenceService.GetProvinceOptionsAsync() -> ICongregationPresenceRepository.GetProvinceOptionsAsync().
        /// Validation Details: The request must carry a user of a diocese.
        /// Business Logic: A congregation of the other type gives an empty list.
        /// Repository Interaction: Calls ICongregationPresenceRepository.GetProvinceOptionsAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the provinces; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="type">The type of the menu.</param>
        /// <param name="congregationId">The congregation of the master.</param>
        /// <returns>ResultArgs containing the provinces.</returns>
        public async Task<ResultArgs> GetProvinceOptionsAsync(CongregationType type, int congregationId)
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
                    result.ResultData = await repository.GetProvinceOptionsAsync(type, congregationId);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DPCommonLogMessages.GetCongregationProvinceOptionsFailed, congregationId, type);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a congregation of the type to the diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the Add Congregation dialog.
        /// Request Flow: {Men|Women}CongregationController.SaveCongregation() -> CongregationPresenceService.AddAsync() -> ICongregationPresenceRepository.AddAsync().
        /// Validation Details: CongregationPresenceDTOValidator ran before the action; the request must carry a user of a diocese.
        /// Business Logic: Maps the procedure outcome: a new identifier is Created; already present is Conflict; a master not available or a province of another
        /// congregation is UnprocessableEntity.
        /// Repository Interaction: Calls ICongregationPresenceRepository.AddAsync().
        /// Response Details: Created with "Saved Successfully." and the new identifier; UnAuthorized; Conflict; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="type">The type of the menu.</param>
        /// <param name="input">The congregation, province and arrival date.</param>
        /// <returns>ResultArgs with the outcome and the new identifier.</returns>
        public async Task<ResultArgs> AddAsync(CongregationType type, CongregationPresenceDTO input)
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
                        (result.StatusCode, result.StatusMessage) = MapRefusal((CongregationPresenceOutcome)saved);
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DPCommonLogMessages.SaveCongregationPresenceFailed, input.CongregationId, type, userContext.DioceseId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a congregation of the type present in the diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the edit form.
        /// Request Flow: {Men|Women}CongregationController.UpdateCongregation() -> CongregationPresenceService.UpdateAsync() -> ICongregationPresenceRepository.UpdateAsync().
        /// Validation Details: CongregationPresenceUpdateDTOValidator ran before the action; the request must carry a user of a diocese.
        /// Business Logic: Maps the procedure outcome: 1 is Updated; a presence of another diocese or type is NotFound; a province of another congregation is
        /// UnprocessableEntity; a withdrawn status without a date (also refused by the validator) is BadRequest.
        /// Repository Interaction: Calls ICongregationPresenceRepository.UpdateAsync().
        /// Response Details: Success with "Updated Successfully."; UnAuthorized; BadRequest; NotFound; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="type">The type of the menu.</param>
        /// <param name="input">The presence fields.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> UpdateAsync(CongregationType type, CongregationPresenceUpdateDTO input)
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
                else
                {
                    input.Notes = ConversionHelper.ToSafeRichText(input.Notes);
                    var outcome = (CongregationPresenceOutcome)await repository.UpdateAsync(type, input);
                    (result.StatusCode, result.StatusMessage) = outcome == CongregationPresenceOutcome.Done ? (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully) : MapRefusal(outcome);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DPCommonLogMessages.UpdateCongregationPresenceFailed, input.Id, type, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a congregation of the type from the diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: The Delete action of the Congregations tab.
        /// Request Flow: {Men|Women}CongregationController.DeleteCongregation() -> CongregationPresenceService.DeleteAsync() -> ICongregationPresenceRepository.DeleteAsync().
        /// Validation Details: The request must carry a user of a diocese.
        /// Business Logic: A presence of another diocese or type answers NotFound (RC3); one with live houses, members, parish links, documents or works answers Conflict (-4, scripts 151, 155, 332).
        /// Repository Interaction: Calls ICongregationPresenceRepository.DeleteAsync().
        /// Response Details: Success with "Deleted Successfully."; UnAuthorized; NotFound; Conflict; InternalServerError (logged).
        /// </remarks>
        /// <param name="type">The type of the menu.</param>
        /// <param name="id">The presence identifier.</param>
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
                else
                {
                    var outcome = (CongregationPresenceOutcome)await repository.DeleteAsync(type, id);
                    (result.StatusCode, result.StatusMessage) = outcome == CongregationPresenceOutcome.Done ? (ErrorCodes.Success, ErrorMessages.DeleteSuccess) : MapRefusal(outcome);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DPCommonLogMessages.DeleteCongregationPresenceFailed, id, type, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion DELETE Methods

        #region Helpers

        /// <summary>
        /// Maps a refused outcome of the presence procedure to its status code and catalog message.
        /// </summary>
        /// <param name="outcome">The procedure outcome.</param>
        /// <returns>The status code and message.</returns>
        public static (int StatusCode, string StatusMessage) MapRefusal(CongregationPresenceOutcome outcome)
        {
            return outcome switch
            {
                CongregationPresenceOutcome.AlreadyPresent => (ErrorCodes.Conflict, DPCommonMessages.CongregationAlreadyAdded),
                CongregationPresenceOutcome.CongregationInvalid => (ErrorCodes.UnprocessableEntity, DPCommonMessages.CongregationNotAvailable),
                CongregationPresenceOutcome.ProvinceInvalid => (ErrorCodes.UnprocessableEntity, DPCommonMessages.CongregationProvinceInvalid),
                CongregationPresenceOutcome.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                CongregationPresenceOutcome.InUse => (ErrorCodes.Conflict, DPCommonMessages.CongregationInUse),
                CongregationPresenceOutcome.WithdrawnOnRequired => (ErrorCodes.BadRequest, DPCommonMessages.WithdrawnOnRequired),
                CongregationPresenceOutcome.Done => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
            };
        }

        #endregion Helpers
    }
}
