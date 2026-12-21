namespace CatholicConnect.DPCommon.Application.Services.CongregationRequest
{
    /// <summary>
    /// Business-logic implementation of ICongregationRequestService for the DPCommon library (a diocese's requests for a new congregation).
    /// Service Responsibility:
    /// - Owns the ResultArgs answers of the My Requests tab of both menus, maps the typed procedure outcomes to catalog messages and explicit status codes, and
    ///   logs failures; the diocese and the user come from the token, the type from the calling controller.
    /// </summary>
    public class CongregationRequestService(ICongregationRequestRepository repository, UserContextData userContext, ILogger<CongregationRequestService> logger): ICongregationRequestService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the diocese's requests of the type.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the My Requests tab (server-side paging, search, sort and status filter).
        /// Request Flow: {Men|Women}CongregationRequestController.GetRequests() -> CongregationRequestService.GetListAsync() -> ICongregationRequestRepository.GetListAsync().
        /// Validation Details: CongregationRequestQueryDTOValidator ran before the action; the request must carry a user of a diocese.
        /// Business Logic: Passes the query on as given; the diocese and type are the server's.
        /// Repository Interaction: Calls ICongregationRequestRepository.GetListAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="type">The type of the menu.</param>
        /// <param name="query">The paging, search, sort and status values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetListAsync(CongregationType type, CongregationRequestQueryDTO query)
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
                AppLogger.LogError(logger, ex, DPCommonLogMessages.GetCongregationRequestsFailed, type, userContext.DioceseId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Sends a request for a new congregation of the type.
        /// </summary>
        /// <remarks>
        /// Purpose: The Send button of the Request New Congregation dialog.
        /// Request Flow: {Men|Women}CongregationRequestController.SaveRequest() -> CongregationRequestService.AddAsync() -> ICongregationRequestRepository.AddAsync().
        /// Validation Details: CongregationRequestDTOValidator ran before the action (name, texts, canonical right, form); the request must carry a user of a diocese.
        /// Clerical Or Lay depends on the type of the menu, so it is checked here: required for men, not allowed for women (BadRequest, no data is touched).
        /// Business Logic: Cleans the notes (rich text from the editor) with ConversionHelper.ToSafeRichText before they are stored; maps the procedure outcome: a new identifier is Created; a pending request of the same name, or a congregation of that name already present
        /// in the diocese, is Conflict; Clerical Or Lay on a women's request (-93) is BadRequest.
        /// Repository Interaction: Calls ICongregationRequestRepository.AddAsync().
        /// Response Details: Created with "Request Sent Successfully." and the new identifier; UnAuthorized; BadRequest; Conflict; InternalServerError (logged).
        /// </remarks>
        /// <param name="type">The type of the menu.</param>
        /// <param name="input">The request.</param>
        /// <returns>ResultArgs with the outcome and the new identifier.</returns>
        public async Task<ResultArgs> AddAsync(CongregationType type, CongregationRequestDTO input)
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
                else if (type == CongregationType.Men && input.IsClerical is null)
                {
                    result.StatusCode = ErrorCodes.BadRequest;
                    result.StatusMessage = DPCommonMessages.IsClericalRequired;
                }
                else if (type == CongregationType.Women && input.IsClerical is not null)
                {
                    result.StatusCode = ErrorCodes.BadRequest;
                    result.StatusMessage = DPCommonMessages.IsClericalNotForWomen;
                }
                else
                {
                    input.Notes = ConversionHelper.ToSafeRichText(input.Notes);
                    int saved = await repository.AddAsync(type, input);
                    if (saved > 0)
                    {
                        result.StatusCode = ErrorCodes.Created;
                        result.StatusMessage = DPCommonMessages.RequestSent;
                        result.ResultData = saved;
                    }
                    else
                    {
                        (result.StatusCode, result.StatusMessage) = MapRefusal((CongregationRequestOutcome)saved);
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DPCommonLogMessages.SaveCongregationRequestFailed, type, userContext.DioceseId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Withdraws a pending request of the diocese and type.
        /// </summary>
        /// <remarks>
        /// Purpose: The Withdraw action of the My Requests tab.
        /// Request Flow: {Men|Women}CongregationRequestController.WithdrawRequest() -> CongregationRequestService.WithdrawAsync() -> ICongregationRequestRepository.WithdrawAsync().
        /// Validation Details: CongregationRequestIdDTOValidator ran before the action; the request must carry a user of a diocese.
        /// Business Logic: A request of another diocese or type answers NotFound (RC3); one that is no longer pending is Conflict.
        /// Repository Interaction: Calls ICongregationRequestRepository.WithdrawAsync().
        /// Response Details: Success with "Request Withdrawn Successfully."; UnAuthorized; NotFound; Conflict; InternalServerError (logged).
        /// </remarks>
        /// <param name="type">The type of the menu.</param>
        /// <param name="input">The request identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> WithdrawAsync(CongregationType type, CongregationRequestIdDTO input)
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
                    var outcome = (CongregationRequestOutcome)await repository.WithdrawAsync(type, input);
                    (result.StatusCode, result.StatusMessage) = outcome == CongregationRequestOutcome.Done ? (ErrorCodes.Success, DPCommonMessages.RequestWithdrawn) : MapRefusal(outcome);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DPCommonLogMessages.WithdrawCongregationRequestFailed, input.Id, type, userContext.UserId);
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
        /// <param name="outcome">The procedure outcome.</param>
        /// <returns>The status code and message.</returns>
        public static (int StatusCode, string StatusMessage) MapRefusal(CongregationRequestOutcome outcome)
        {
            return outcome switch
            {
                CongregationRequestOutcome.AlreadyPending => (ErrorCodes.Conflict, DPCommonMessages.RequestAlreadyPending),
                CongregationRequestOutcome.AlreadyPresent => (ErrorCodes.Conflict, DPCommonMessages.CongregationAlreadyAdded),
                CongregationRequestOutcome.NotPending => (ErrorCodes.Conflict, DPCommonMessages.RequestNotPending),
                CongregationRequestOutcome.ClericalNotForWomen => (ErrorCodes.BadRequest, DPCommonMessages.IsClericalNotForWomen),
                CongregationRequestOutcome.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                CongregationRequestOutcome.Done => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
            };
        }

        #endregion Helpers
    }
}
