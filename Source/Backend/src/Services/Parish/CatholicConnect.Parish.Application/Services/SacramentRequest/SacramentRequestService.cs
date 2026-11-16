namespace CatholicConnect.Parish.Application.Services.SacramentRequest
{
    /// <summary>
    /// Business-logic implementation of ISacramentRequestService for the Parish microservice.
    /// Service Responsibility:
    /// - Owns the ResultArgs responses of the register requests, maps the typed procedure outcomes to catalog messages and explicit status codes, and logs failures;
    ///   the parish, the caller and the decider are the token's, never values of the request.
    /// </summary>
    public class SacramentRequestService(ISacramentRequestRepository repository, UserContextData userContext, ILogger<SacramentRequestService> logger): ISacramentRequestService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the requests of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Sacramental Requests tab of New Registrations.
        /// Request Flow: SacramentRequestController.GetSacramentRequests() -> SacramentRequestService.GetRequestsAsync() -> ISacramentRequestRepository.GetListAsync().
        /// Validation Details: SacramentRequestQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Passes the query on as given; the newest first (sortBy "requestedAt" ascending reverses it).
        /// Repository Interaction: Calls ISacramentRequestRepository.GetListAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The paging, the search and the filters.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetRequestsAsync(SacramentRequestQueryDTO query)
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
                AppLogger.LogError(logger, ex, ParishLogMessages.GetSacramentRequestsFailed, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one page of the signed-in user's own requests with the decision and the corrected entry.
        /// </summary>
        /// <remarks>
        /// Purpose: The My Requests page (decision P60: the requester sees the decision and, for an approved request, the corrected entry).
        /// Request Flow: MySacramentRequestController.GetMySacramentRequests() -> SacramentRequestService.GetMyRequestsAsync() -> ISacramentRequestRepository.GetMyListAsync().
        /// Validation Details: SacramentRequestQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: The rows are the caller's own (the user of the token), so no menu right is asked; the newest first (sortBy "requestedAt" ascending reverses it).
        /// Repository Interaction: Calls ISacramentRequestRepository.GetMyListAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The paging, the search and the filters.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetMyRequestsAsync(SacramentRequestQueryDTO query)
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
                    result.ResultData = await repository.GetMyListAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetMySacramentRequestsFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Saves a request of the caller about an entry of a register.
        /// </summary>
        /// <remarks>
        /// Purpose: The Request action of a register list (a user without write access asks the pastor for a certificate or a correction).
        /// Request Flow: SacramentRequestController.Request{Register}Entry() -> SacramentRequestService.AddRequestAsync() -> ISacramentRequestRepository.AddAsync().
        /// Validation Details: SacramentRequestDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Maps the procedure outcome: Created with the new id; Conflict when a request for the entry is already open; NotFound for an entry of
        /// another parish or, for a parishioner, of another family. The pastor is notified (P38); the legacy sent the request with the user id of the browser.
        /// Repository Interaction: Calls ISacramentRequestRepository.AddAsync().
        /// Response Details: Created with "Request Sent Successfully." and the new id; UnAuthorized; NotFound; Conflict; InternalServerError (logged).
        /// </remarks>
        /// <param name="kind">The register.</param>
        /// <param name="input">The entry, what is asked and the reason.</param>
        /// <returns>ResultArgs with the outcome and the new identifier.</returns>
        public async Task<ResultArgs> AddRequestAsync(SacramentRequestKind kind, SacramentRequestDTO input)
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
                    var saved = await repository.AddAsync(kind, input);
                    if (saved.Result > 0)
                    {
                        result.StatusCode = ErrorCodes.Created;
                        result.StatusMessage = ParishMessages.SacramentRequestSent;
                        result.ResultData = saved.Result;
                    }
                    else
                    {
                        (result.StatusCode, result.StatusMessage) = MapRefusal((SacramentRequestSaveStatus)saved.Result, ErrorMessages.SaveFailed);
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.SaveSacramentRequestFailed, input.EntryId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Approves an open request.
        /// </summary>
        /// <remarks>
        /// Purpose: The Approve action of the Sacramental Requests tab.
        /// Request Flow: SacramentRequestController.ApproveSacramentRequest() -> SacramentRequestService.ApproveAsync() -> ISacramentRequestRepository.DecideAsync().
        /// Validation Details: SacramentRequestDecisionDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Maps the procedure outcome: NotFound for a request of another parish, Conflict when it was already decided; the requester is notified.
        /// Repository Interaction: Calls ISacramentRequestRepository.DecideAsync() with SacramentRequestState.Approved.
        /// Response Details: Success with "Request Approved Successfully."; UnAuthorized; NotFound; Conflict; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The request and an optional note.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> ApproveAsync(SacramentRequestDecisionDTO input)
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
                    var saved = await repository.DecideAsync(input, SacramentRequestState.Approved);
                    (result.StatusCode, result.StatusMessage) = (SacramentRequestSaveStatus)saved.Result == SacramentRequestSaveStatus.Done
                        ? (ErrorCodes.Success, ParishMessages.SacramentRequestApproved)
                        : MapRefusal((SacramentRequestSaveStatus)saved.Result, ErrorMessages.SaveFailed);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.DecideSacramentRequestFailed, input.Id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Rejects an open request.
        /// </summary>
        /// <remarks>
        /// Purpose: The Reject action of the Sacramental Requests tab.
        /// Request Flow: SacramentRequestController.RejectSacramentRequest() -> SacramentRequestService.RejectAsync() -> ISacramentRequestRepository.DecideAsync().
        /// Validation Details: SacramentRequestRejectDTOValidator ran before the action (the reason is required); the request must carry a user.
        /// Business Logic: As for an approval; the requester is notified with the reason.
        /// Repository Interaction: Calls ISacramentRequestRepository.DecideAsync() with SacramentRequestState.Rejected.
        /// Response Details: Success with "Request Rejected Successfully."; UnAuthorized; NotFound; Conflict; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The request and the reason of the rejection.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> RejectAsync(SacramentRequestRejectDTO input)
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
                    var saved = await repository.DecideAsync(input, SacramentRequestState.Rejected);
                    (result.StatusCode, result.StatusMessage) = (SacramentRequestSaveStatus)saved.Result == SacramentRequestSaveStatus.Done
                        ? (ErrorCodes.Success, ParishMessages.SacramentRequestRejected)
                        : MapRefusal((SacramentRequestSaveStatus)saved.Result, ErrorMessages.SaveFailed);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.DecideSacramentRequestFailed, input.Id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion PUT Methods

        #region Helpers

        /// <summary>
        /// Maps a refused outcome of the request procedure to its status code and catalog message.
        /// </summary>
        /// <param name="status">The procedure outcome.</param>
        /// <param name="fallback">The message of an unexpected outcome.</param>
        /// <returns>The status code and message.</returns>
        public static (int StatusCode, string StatusMessage) MapRefusal(SacramentRequestSaveStatus status, string fallback)
        {
            return status switch
            {
                SacramentRequestSaveStatus.AlreadyDecided => (ErrorCodes.Conflict, ParishMessages.SacramentRequestDecided),
                SacramentRequestSaveStatus.OpenExists => (ErrorCodes.Conflict, ParishMessages.SacramentRequestOpen),
                SacramentRequestSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                SacramentRequestSaveStatus.Done => (ErrorCodes.InternalServerError, fallback),
                _ => (ErrorCodes.InternalServerError, fallback)
            };
        }

        #endregion Helpers
    }
}
