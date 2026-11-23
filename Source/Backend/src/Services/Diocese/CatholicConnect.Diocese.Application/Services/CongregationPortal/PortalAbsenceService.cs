namespace CatholicConnect.Diocese.Application.Services.CongregationPortal
{
    /// <summary>
    /// Business-logic implementation of IPortalAbsenceService for the Diocese microservice (Congregation portal, RC7): the away and abroad records.
    /// Service Responsibility:
    /// - Owns the ResultArgs of the absences; the scope is the token's (a Local Superior: the current residents); the refusals are mapped by CongregationAbsenceService.MapRefusal.
    /// </summary>
    public class PortalAbsenceService(IPortalAbsenceRepository repository, UserContextData userContext, ILogger<PortalAbsenceService> logger): IPortalAbsenceService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the absences in the token's scope.
        /// </summary>
        /// <remarks>
        /// Purpose: The Away And Abroad page and the tab of Member Details.
        /// Request Flow: PortalAbsenceController.GetAbsences() -> PortalAbsenceService.GetAbsenceListAsync() -> IPortalAbsenceRepository.GetListAsync().
        /// Validation Details: PortalAbsenceQueryDTOValidator ran before the action; the request must carry a congregation account.
        /// Business Logic: A Local Superior sees the current residents' absences.
        /// Repository Interaction: Calls IPortalAbsenceRepository.GetListAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The paging, search, sort and filter values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetAbsenceListAsync(PortalAbsenceQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.CongregationId <= 0)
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
                AppLogger.LogError(logger, ex, CongregationPortalLogMessages.GetPortalListFailed, nameof(GetAbsenceListAsync), userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one absence in the token's scope.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Edit Absence dialog.
        /// Request Flow: PortalAbsenceController.GetAbsence() -> PortalAbsenceService.GetAbsenceByIdAsync() -> IPortalAbsenceRepository.GetByIdAsync().
        /// Validation Details: The request must carry a congregation account.
        /// Business Logic: An absence outside the scope answers NotFound with "No Record Found.".
        /// Repository Interaction: Calls IPortalAbsenceRepository.GetByIdAsync().
        /// Response Details: Success with "Data Retrieved Successfully."; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The absence identifier.</param>
        /// <returns>ResultArgs containing the absence.</returns>
        public async Task<ResultArgs> GetAbsenceByIdAsync(int id)
        {
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.CongregationId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    var found = await repository.GetByIdAsync(id);
                    result.StatusCode = found is null ? ErrorCodes.NotFound : ErrorCodes.Success;
                    result.StatusMessage = found is null ? ErrorMessages.NoRecordFound : ErrorMessages.DataRetrievedSuccessfully;
                    result.ResultData = found;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, CongregationPortalLogMessages.GetPortalItemFailed, nameof(GetAbsenceByIdAsync), id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the purposes, the countries and the country of a presence's diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: The selects of the absence dialog.
        /// Request Flow: PortalAbsenceController.GetAbsenceOptions() -> PortalAbsenceService.GetAbsenceOptionsAsync() -> IPortalAbsenceRepository.GetOptionsAsync().
        /// Validation Details: PortalAbsenceOptionQueryDTOValidator ran before the action; the request must carry a congregation account.
        /// Business Logic: No diocese country without a presence in scope.
        /// Repository Interaction: Calls IPortalAbsenceRepository.GetOptionsAsync().
        /// Response Details: Success with "Data Retrieved Successfully."; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The optional presence.</param>
        /// <returns>ResultArgs containing the options.</returns>
        public async Task<ResultArgs> GetAbsenceOptionsAsync(PortalAbsenceOptionQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.CongregationId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    result.ResultData = await repository.GetOptionsAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, CongregationPortalLogMessages.GetPortalListFailed, nameof(GetAbsenceOptionsAsync), userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Records an absence of a member in the token's scope.
        /// </summary>
        /// <remarks>
        /// Purpose: The Add Absence dialog.
        /// Request Flow: PortalAbsenceController.SaveAbsence() -> PortalAbsenceService.AddAbsenceAsync() -> IPortalAbsenceRepository.AddAsync().
        /// Validation Details: CongregationAbsenceDTOValidator ran before the action; the request must carry a congregation account.
        /// Business Logic: The Diocese rules (overlap, dates, purpose, country).
        /// Repository Interaction: Calls IPortalAbsenceRepository.AddAsync().
        /// Response Details: Created with "Saved Successfully." and the new id; the mapped refusal; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The member and the absence fields.</param>
        /// <returns>ResultArgs with the new id.</returns>
        public async Task<ResultArgs> AddAbsenceAsync(CongregationAbsenceDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.CongregationId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    int saved = await repository.AddAsync(input);
                    (result.StatusCode, result.StatusMessage) = saved > 0 ? (ErrorCodes.Created, ErrorMessages.SavedSuccessfully) : CongregationAbsenceService.MapRefusal((CongregationAbsenceOutcome)saved);
                    result.ResultData = saved > 0 ? saved : null;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, CongregationPortalLogMessages.SavePortalItemFailed, nameof(AddAbsenceAsync), input.MemberId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates an absence in the token's scope.
        /// </summary>
        /// <remarks>
        /// Purpose: The Edit Absence dialog.
        /// Request Flow: PortalAbsenceController.UpdateAbsence() -> PortalAbsenceService.UpdateAbsenceAsync() -> IPortalAbsenceRepository.UpdateAsync().
        /// Validation Details: CongregationAbsenceUpdateDTOValidator ran before the action; the request must carry a congregation account.
        /// Business Logic: The Diocese rules; an absence outside the scope answers NotFound.
        /// Repository Interaction: Calls IPortalAbsenceRepository.UpdateAsync().
        /// Response Details: Success with "Updated Successfully."; the mapped refusal; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The absence and its new fields.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> UpdateAbsenceAsync(CongregationAbsenceUpdateDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.CongregationId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    var outcome = (CongregationAbsenceOutcome)await repository.UpdateAsync(input);
                    (result.StatusCode, result.StatusMessage) = outcome == CongregationAbsenceOutcome.Done ? (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully) : CongregationAbsenceService.MapRefusal(outcome);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, CongregationPortalLogMessages.SavePortalItemFailed, nameof(UpdateAbsenceAsync), input.Id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Records the return of an absence in the token's scope.
        /// </summary>
        /// <remarks>
        /// Purpose: The Record Return dialog.
        /// Request Flow: PortalAbsenceController.RecordReturn() -> PortalAbsenceService.RecordReturnAsync() -> IPortalAbsenceRepository.RecordReturnAsync().
        /// Validation Details: CongregationAbsenceReturnDTOValidator ran before the action; the request must carry a congregation account.
        /// Business Logic: The Diocese rules (not before the start, not twice, no overlap).
        /// Repository Interaction: Calls IPortalAbsenceRepository.RecordReturnAsync().
        /// Response Details: Success with "Return Recorded Successfully."; the mapped refusal; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The absence and the return date.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> RecordReturnAsync(CongregationAbsenceReturnDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.CongregationId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    var outcome = (CongregationAbsenceOutcome)await repository.RecordReturnAsync(input);
                    (result.StatusCode, result.StatusMessage) = outcome == CongregationAbsenceOutcome.Done ? (ErrorCodes.Success, DPCommonMessages.ReturnRecorded) : CongregationAbsenceService.MapRefusal(outcome);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, CongregationPortalLogMessages.SavePortalItemFailed, nameof(RecordReturnAsync), input.Id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes an absence in the token's scope.
        /// </summary>
        /// <remarks>
        /// Purpose: The Delete action of the absence rows.
        /// Request Flow: PortalAbsenceController.DeleteAbsence() -> PortalAbsenceService.DeleteAbsenceAsync() -> IPortalAbsenceRepository.DeleteAsync().
        /// Validation Details: The request must carry a congregation account.
        /// Business Logic: An absence outside the scope answers NotFound.
        /// Repository Interaction: Calls IPortalAbsenceRepository.DeleteAsync().
        /// Response Details: Success with "Deleted Successfully."; NotFound; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The absence identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> DeleteAbsenceAsync(int id)
        {
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.CongregationId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    var outcome = (CongregationAbsenceOutcome)await repository.DeleteAsync(id);
                    (result.StatusCode, result.StatusMessage) = outcome == CongregationAbsenceOutcome.Done ? (ErrorCodes.Success, ErrorMessages.DeleteSuccess) : CongregationAbsenceService.MapRefusal(outcome);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, CongregationPortalLogMessages.SavePortalItemFailed, nameof(DeleteAbsenceAsync), id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion DELETE Methods
    }
}
