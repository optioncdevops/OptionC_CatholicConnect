namespace CatholicConnect.DPCommon.Application.Services.CongregationHouse
{
    /// <summary>
    /// Business-logic implementation of ICongregationHouseService for the DPCommon library (the houses of a congregation present in a diocese).
    /// Service Responsibility:
    /// - Owns the ResultArgs answers of the Houses tab of both menus, maps the typed procedure outcomes to catalog messages and explicit status codes, and logs failures;
    ///   the diocese and the user come from the token, the type from the calling controller.
    /// </summary>
    public class CongregationHouseService(ICongregationHouseRepository repository, UserContextData userContext, ILogger<CongregationHouseService> logger, ICongregationPortalGuard portalGuard): ICongregationHouseService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the houses of a presence.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Houses tab (server-side paging, search, sort and active filter).
        /// Request Flow: {Men|Women}CongregationHouseController.GetHouses() -> CongregationHouseService.GetListAsync() -> ICongregationHouseRepository.GetListAsync().
        /// Validation Details: CongregationHouseQueryDTOValidator ran before the action; the request must carry a user of a diocese.
        /// Business Logic: Passes the query on as given; a presence of another diocese or type gives an empty page.
        /// Repository Interaction: Calls ICongregationHouseRepository.GetListAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="type">The type of the menu.</param>
        /// <param name="query">The presence, paging, search, sort and active filter.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetListAsync(CongregationType type, CongregationHouseQueryDTO query)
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
                AppLogger.LogError(logger, ex, DPCommonLogMessages.GetCongregationHousesFailed, query.PresenceId, type);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one house.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Edit House dialog.
        /// Request Flow: {Men|Women}CongregationHouseController.GetHouse() -> CongregationHouseService.GetByIdAsync() -> ICongregationHouseRepository.GetByIdAsync().
        /// Validation Details: The request must carry a user of a diocese.
        /// Business Logic: A house of another diocese or type answers NotFound (RC3).
        /// Repository Interaction: Calls ICongregationHouseRepository.GetByIdAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the house; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="type">The type of the menu.</param>
        /// <param name="id">The house identifier.</param>
        /// <returns>ResultArgs containing the house.</returns>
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
                    var house = await repository.GetByIdAsync(type, id);
                    result.StatusCode = house is null ? ErrorCodes.NotFound : ErrorCodes.Success;
                    result.StatusMessage = house is null ? ErrorMessages.NoRecordFound : ErrorMessages.DataRetrievedSuccessfully;
                    result.ResultData = house;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DPCommonLogMessages.GetCongregationHouseFailed, id, type);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the active house types and the active houses of a presence.
        /// </summary>
        /// <remarks>
        /// Purpose: The House Type select of the house form and the House select of the document form.
        /// Request Flow: {Men|Women}CongregationHouseController.GetHouseOptions() -> CongregationHouseService.GetOptionsAsync() -> ICongregationHouseRepository.GetOptionsAsync().
        /// Validation Details: The request must carry a user of a diocese.
        /// Business Logic: The houses of a presence of another diocese or type are not returned.
        /// Repository Interaction: Calls ICongregationHouseRepository.GetOptionsAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the two lists; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="type">The type of the menu.</param>
        /// <param name="presenceId">The presence.</param>
        /// <returns>ResultArgs containing the two lists.</returns>
        public async Task<ResultArgs> GetOptionsAsync(CongregationType type, int presenceId)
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
                    result.ResultData = await repository.GetOptionsAsync(type, presenceId);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DPCommonLogMessages.GetCongregationHouseOptionsFailed, presenceId, type);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a house to a presence.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the Add House dialog.
        /// Request Flow: {Men|Women}CongregationHouseController.SaveHouse() -> CongregationHouseService.AddAsync() -> ICongregationHouseRepository.AddAsync().
        /// Validation Details: CongregationHouseDTOValidator ran before the action; the request must carry a user of a diocese.
        /// Business Logic: A new identifier is Created; a refusal is mapped by MapRefusal (NotFound, UnprocessableEntity, BadRequest, Conflict).
        /// Repository Interaction: Calls ICongregationHouseRepository.AddAsync().
        /// Response Details: Created with "Saved Successfully." and the new identifier; UnAuthorized; BadRequest; NotFound; Conflict; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="type">The type of the menu.</param>
        /// <param name="input">The presence and the house fields.</param>
        /// <returns>ResultArgs with the outcome and the new identifier.</returns>
        public async Task<ResultArgs> AddAsync(CongregationType type, CongregationHouseDTO input)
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
                    input.Notes = ConversionHelper.ToSafeRichText(input.Notes);
                    int saved = await repository.AddAsync(type, input);
                    if (saved > 0)
                    {
                        result.StatusCode = ErrorCodes.Created;
                        result.StatusMessage = ErrorMessages.SavedSuccessfully;
                        result.ResultData = saved;
                    }
                    else
                    {
                        (result.StatusCode, result.StatusMessage) = MapRefusal((CongregationHouseOutcome)saved);
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DPCommonLogMessages.SaveCongregationHouseFailed, input.PresenceId, type, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a house.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the Edit House dialog.
        /// Request Flow: {Men|Women}CongregationHouseController.UpdateHouse() -> CongregationHouseService.UpdateAsync() -> ICongregationHouseRepository.UpdateAsync().
        /// Validation Details: CongregationHouseUpdateDTOValidator ran before the action; the request must carry a user of a diocese.
        /// Business Logic: 1 is Updated; a refusal is mapped by MapRefusal.
        /// Repository Interaction: Calls ICongregationHouseRepository.UpdateAsync().
        /// Response Details: Success with "Updated Successfully."; UnAuthorized; BadRequest; NotFound; Conflict; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="type">The type of the menu.</param>
        /// <param name="input">The house and its fields.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> UpdateAsync(CongregationType type, CongregationHouseUpdateDTO input)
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
                else if (await portalGuard.IsPortalManagedAsync(type, CongregationPortalItemKind.House, input.Id))
                {
                    result.StatusCode = ErrorCodes.Conflict;
                    result.StatusMessage = DPCommonMessages.PortalManagesRecords;
                }
                else
                {
                    input.Notes = ConversionHelper.ToSafeRichText(input.Notes);
                    var outcome = (CongregationHouseOutcome)await repository.UpdateAsync(type, input);
                    (result.StatusCode, result.StatusMessage) = outcome == CongregationHouseOutcome.Done ? (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully) : MapRefusal(outcome);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DPCommonLogMessages.UpdateCongregationHouseFailed, input.Id, type, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a house.
        /// </summary>
        /// <remarks>
        /// Purpose: The Delete action of the Houses tab.
        /// Request Flow: {Men|Women}CongregationHouseController.DeleteHouse() -> CongregationHouseService.DeleteAsync() -> ICongregationHouseRepository.DeleteAsync().
        /// Validation Details: The request must carry a user of a diocese.
        /// Business Logic: A house of another diocese or type answers NotFound (RC3); a house with current residents is Conflict (procedure -4, version 2, script 304).
        /// Repository Interaction: Calls ICongregationHouseRepository.DeleteAsync().
        /// Response Details: Success with "Deleted Successfully."; UnAuthorized; NotFound; Conflict; InternalServerError (logged).
        /// </remarks>
        /// <param name="type">The type of the menu.</param>
        /// <param name="id">The house identifier.</param>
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
                else if (await portalGuard.IsPortalManagedAsync(type, CongregationPortalItemKind.House, id))
                {
                    result.StatusCode = ErrorCodes.Conflict;
                    result.StatusMessage = DPCommonMessages.PortalManagesRecords;
                }
                else
                {
                    var outcome = (CongregationHouseOutcome)await repository.DeleteAsync(type, id);
                    (result.StatusCode, result.StatusMessage) = outcome == CongregationHouseOutcome.Done ? (ErrorCodes.Success, ErrorMessages.DeleteSuccess) : MapRefusal(outcome);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DPCommonLogMessages.DeleteCongregationHouseFailed, id, type, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion DELETE Methods

        #region Helpers

        /// <summary>
        /// Maps a refused outcome of the house procedure to its status code and catalog message.
        /// </summary>
        /// <param name="outcome">The procedure outcome.</param>
        /// <returns>The status code and message.</returns>
        public static (int StatusCode, string StatusMessage) MapRefusal(CongregationHouseOutcome outcome)
        {
            return outcome switch
            {
                CongregationHouseOutcome.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                CongregationHouseOutcome.ParishInvalid => (ErrorCodes.UnprocessableEntity, DPCommonMessages.ParishNotInDiocese),
                CongregationHouseOutcome.HouseTypeInvalid => (ErrorCodes.UnprocessableEntity, DPCommonMessages.HouseTypeInvalid),
                CongregationHouseOutcome.DatesInvalid => (ErrorCodes.BadRequest, DPCommonMessages.HouseClosedBeforeEstablished),
                CongregationHouseOutcome.NameExists => (ErrorCodes.Conflict, DPCommonMessages.HouseNameExists),
                CongregationHouseOutcome.InUse => (ErrorCodes.Conflict, DPCommonMessages.HouseHasResidents),
                CongregationHouseOutcome.Done => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
            };
        }

        #endregion Helpers
    }
}
