namespace CatholicConnect.DPCommon.Application.Services.CongregationAbsence
{
    /// <summary>
    /// Business-logic implementation of ICongregationAbsenceService for the DPCommon library (the absences of the members of a congregation present in a diocese, RC8,
    /// record only per owner answer Q2).
    /// Service Responsibility:
    /// - Owns the ResultArgs answers of the Away And Abroad tabs of both menus, maps the typed procedure outcomes to catalog messages and explicit status codes, and logs
    ///   failures; the diocese and the user come from the token, the type from the calling controller.
    /// </summary>
    public class CongregationAbsenceService(ICongregationAbsenceRepository repository, UserContextData userContext, ILogger<CongregationAbsenceService> logger, ICongregationPortalGuard portalGuard): ICongregationAbsenceService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the absences of a presence or of a member.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Away And Abroad tab of Congregation Details or of Member Details (server-side paging, search, sort and the status filter).
        /// Request Flow: {Men|Women}CongregationAbsenceController.GetAbsences() -> CongregationAbsenceService.GetListAsync() -> ICongregationAbsenceRepository.GetListAsync().
        /// Validation Details: CongregationAbsenceQueryDTOValidator ran before the action; the request must carry a user of a diocese.
        /// Business Logic: Passes the query on as given; a presence or member of another diocese or type gives an empty page.
        /// Repository Interaction: Calls ICongregationAbsenceRepository.GetListAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="type">The type of the menu.</param>
        /// <param name="query">The presence or the member, paging, search, sort and the status filter.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetListAsync(CongregationType type, CongregationAbsenceQueryDTO query)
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
                AppLogger.LogError(logger, ex, DPCommonLogMessages.GetCongregationAbsencesFailed, query.PresenceId, query.MemberId, type);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one absence.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Edit Absence dialog.
        /// Request Flow: {Men|Women}CongregationAbsenceController.GetAbsence() -> CongregationAbsenceService.GetByIdAsync() -> ICongregationAbsenceRepository.GetByIdAsync().
        /// Validation Details: The request must carry a user of a diocese.
        /// Business Logic: An absence of another diocese or type answers NotFound (RC3).
        /// Repository Interaction: Calls ICongregationAbsenceRepository.GetByIdAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the absence; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="type">The type of the menu.</param>
        /// <param name="id">The absence identifier.</param>
        /// <returns>ResultArgs containing the absence.</returns>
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
                    var absence = await repository.GetByIdAsync(type, id);
                    result.StatusCode = absence is null ? ErrorCodes.NotFound : ErrorCodes.Success;
                    result.StatusMessage = absence is null ? ErrorMessages.NoRecordFound : ErrorMessages.DataRetrievedSuccessfully;
                    result.ResultData = absence;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DPCommonLogMessages.GetCongregationAbsenceFailed, id, type);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the purposes, the countries and the diocese's country.
        /// </summary>
        /// <remarks>
        /// Purpose: The Purpose and Country selects of the absence dialog (the diocese's country is the default).
        /// Request Flow: {Men|Women}CongregationAbsenceController.GetAbsenceOptions() -> CongregationAbsenceService.GetOptionsAsync() -> ICongregationAbsenceRepository.GetOptionsAsync().
        /// Validation Details: The request must carry a user of a diocese.
        /// Business Logic: The active lookup rows; the same for both types.
        /// Repository Interaction: Calls ICongregationAbsenceRepository.GetOptionsAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the options; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="type">The type of the menu.</param>
        /// <returns>ResultArgs containing the options.</returns>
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
                AppLogger.LogError(logger, ex, DPCommonLogMessages.GetCongregationAbsenceOptionsFailed, type, userContext.DioceseId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds an absence to a member.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the Add Absence dialog.
        /// Request Flow: {Men|Women}CongregationAbsenceController.SaveAbsence() -> CongregationAbsenceService.AddAsync() -> ICongregationAbsenceRepository.AddAsync().
        /// Validation Details: CongregationAbsenceDTOValidator ran before the action; the request must carry a user of a diocese.
        /// Business Logic: A new identifier is Created; a refusal is mapped by MapRefusal.
        /// Repository Interaction: Calls ICongregationAbsenceRepository.AddAsync().
        /// Response Details: Created with "Saved Successfully." and the new identifier; UnAuthorized; BadRequest; NotFound; Conflict; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="type">The type of the menu.</param>
        /// <param name="input">The member and the absence fields.</param>
        /// <returns>ResultArgs with the outcome and the new identifier.</returns>
        public async Task<ResultArgs> AddAsync(CongregationType type, CongregationAbsenceDTO input)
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
                else if (await portalGuard.IsPortalManagedAsync(type, CongregationPortalItemKind.Member, input.MemberId))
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
                        (result.StatusCode, result.StatusMessage) = MapRefusal((CongregationAbsenceOutcome)saved);
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DPCommonLogMessages.SaveCongregationAbsenceFailed, input.MemberId, type, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates an absence.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the Edit Absence dialog.
        /// Request Flow: {Men|Women}CongregationAbsenceController.UpdateAbsence() -> CongregationAbsenceService.UpdateAsync() -> ICongregationAbsenceRepository.UpdateAsync().
        /// Validation Details: CongregationAbsenceUpdateDTOValidator ran before the action; the request must carry a user of a diocese.
        /// Business Logic: 1 is Updated; a refusal is mapped by MapRefusal.
        /// Repository Interaction: Calls ICongregationAbsenceRepository.UpdateAsync().
        /// Response Details: Success with "Updated Successfully."; UnAuthorized; BadRequest; NotFound; Conflict; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="type">The type of the menu.</param>
        /// <param name="input">The absence and its fields.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> UpdateAsync(CongregationType type, CongregationAbsenceUpdateDTO input)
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
                else if (await portalGuard.IsPortalManagedAsync(type, CongregationPortalItemKind.Absence, input.Id))
                {
                    result.StatusCode = ErrorCodes.Conflict;
                    result.StatusMessage = DPCommonMessages.PortalManagesRecords;
                }
                else
                {
                    input.Notes = ConversionHelper.ToSafeRichText(input.Notes);
                    var outcome = (CongregationAbsenceOutcome)await repository.UpdateAsync(type, input);
                    (result.StatusCode, result.StatusMessage) = outcome == CongregationAbsenceOutcome.Done ? (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully) : MapRefusal(outcome);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DPCommonLogMessages.UpdateCongregationAbsenceFailed, input.Id, type, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Records the return of an absence.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the Record Return dialog.
        /// Request Flow: {Men|Women}CongregationAbsenceController.RecordReturn() -> CongregationAbsenceService.RecordReturnAsync() -> ICongregationAbsenceRepository.RecordReturnAsync().
        /// Validation Details: CongregationAbsenceReturnDTOValidator ran before the action; the request must carry a user of a diocese.
        /// Business Logic: 1 is Recorded; a return before the start is BadRequest ("Return Date Cannot Be Before Start Date."); a return already recorded or an overlap is
        /// Conflict; an absence of another diocese or type is NotFound.
        /// Repository Interaction: Calls ICongregationAbsenceRepository.RecordReturnAsync().
        /// Response Details: Success with "Return Recorded Successfully."; UnAuthorized; BadRequest; NotFound; Conflict; InternalServerError (logged).
        /// </remarks>
        /// <param name="type">The type of the menu.</param>
        /// <param name="input">The absence and its return date.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> RecordReturnAsync(CongregationType type, CongregationAbsenceReturnDTO input)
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
                else if (await portalGuard.IsPortalManagedAsync(type, CongregationPortalItemKind.Absence, input.Id))
                {
                    result.StatusCode = ErrorCodes.Conflict;
                    result.StatusMessage = DPCommonMessages.PortalManagesRecords;
                }
                else
                {
                    var outcome = (CongregationAbsenceOutcome)await repository.RecordReturnAsync(type, input);
                    (result.StatusCode, result.StatusMessage) = outcome == CongregationAbsenceOutcome.Done ? (ErrorCodes.Success, DPCommonMessages.ReturnRecorded) : MapRefusal(outcome);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DPCommonLogMessages.RecordCongregationReturnFailed, input.Id, type, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes an absence.
        /// </summary>
        /// <remarks>
        /// Purpose: The Delete action of the Away And Abroad tabs (an absence entered by mistake).
        /// Request Flow: {Men|Women}CongregationAbsenceController.DeleteAbsence() -> CongregationAbsenceService.DeleteAsync() -> ICongregationAbsenceRepository.DeleteAsync().
        /// Validation Details: The request must carry a user of a diocese.
        /// Business Logic: An absence of another diocese or type answers NotFound (RC3).
        /// Repository Interaction: Calls ICongregationAbsenceRepository.DeleteAsync().
        /// Response Details: Success with "Deleted Successfully."; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="type">The type of the menu.</param>
        /// <param name="id">The absence identifier.</param>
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
                else if (await portalGuard.IsPortalManagedAsync(type, CongregationPortalItemKind.Absence, id))
                {
                    result.StatusCode = ErrorCodes.Conflict;
                    result.StatusMessage = DPCommonMessages.PortalManagesRecords;
                }
                else
                {
                    var outcome = (CongregationAbsenceOutcome)await repository.DeleteAsync(type, id);
                    (result.StatusCode, result.StatusMessage) = outcome == CongregationAbsenceOutcome.Done ? (ErrorCodes.Success, ErrorMessages.DeleteSuccess) : MapRefusal(outcome);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DPCommonLogMessages.DeleteCongregationAbsenceFailed, id, type, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion DELETE Methods

        #region Helpers

        /// <summary>
        /// Maps a refused outcome of the absence procedure to its status code and catalog message.
        /// </summary>
        /// <param name="outcome">The procedure outcome.</param>
        /// <returns>The status code and message.</returns>
        public static (int StatusCode, string StatusMessage) MapRefusal(CongregationAbsenceOutcome outcome)
        {
            return outcome switch
            {
                CongregationAbsenceOutcome.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                CongregationAbsenceOutcome.CountryInvalid => (ErrorCodes.UnprocessableEntity, DPCommonMessages.CountryInvalid),
                CongregationAbsenceOutcome.PurposeInvalid => (ErrorCodes.UnprocessableEntity, DPCommonMessages.PurposeInvalid),
                CongregationAbsenceOutcome.DatesInvalid => (ErrorCodes.BadRequest, DPCommonMessages.ReturnBeforeStart),
                CongregationAbsenceOutcome.AlreadyReturned => (ErrorCodes.Conflict, DPCommonMessages.AbsenceAlreadyReturned),
                CongregationAbsenceOutcome.Overlaps => (ErrorCodes.Conflict, DPCommonMessages.AbsenceOverlaps),
                CongregationAbsenceOutcome.Done => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
            };
        }

        #endregion Helpers
    }
}
