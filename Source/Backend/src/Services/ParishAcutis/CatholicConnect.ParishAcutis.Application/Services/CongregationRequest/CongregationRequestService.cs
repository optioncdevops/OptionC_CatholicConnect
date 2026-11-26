namespace CatholicConnect.ParishAcutis.Application.Services.CongregationRequest
{
    /// <summary>
    /// Business-logic implementation of ICongregationRequestService for the ParishAcutis microservice.
    /// Service Responsibility:
    /// - Owns the ResultArgs answers of the Congregation Requests screens, maps the outcomes of the approval and the rejection to the catalog messages, writes the
    ///   audit line of an approval and logs failures.
    /// </summary>
    public class CongregationRequestService(ICongregationRequestRepository repository, UserContextData userContext, ILogger<CongregationRequestService> logger): ICongregationRequestService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the requests of every diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: The Congregation Requests list (pending first by default; status, type and diocese filters).
        /// Request Flow: CongregationRequestController.GetRequests() -> ICongregationRequestService.GetRequestListAsync() -> ICongregationRequestRepository.GetRequestListAsync().
        /// Validation Details: CongregationRequestQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Passes the query on as given.
        /// Repository Interaction: Calls ICongregationRequestRepository.GetRequestListAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">Paging, search, sort and filter values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetRequestListAsync(CongregationRequestQueryDTO query)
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
                    result.ResultData = await repository.GetRequestListAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishAcutisLogMessages.GetCongregationRequestsFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one request and the similar congregations of the master.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the review page.
        /// Request Flow: CongregationRequestController.GetRequest() -> ICongregationRequestService.GetRequestByIdAsync() -> ICongregationRequestRepository.GetRequestByIdAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: An unknown request answers NotFound with "No Record Found.".
        /// Repository Interaction: Calls ICongregationRequestRepository.GetRequestByIdAsync().
        /// Response Details: Success with "Data Retrieved Successfully."; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The request identifier.</param>
        /// <returns>ResultArgs containing the review data.</returns>
        public async Task<ResultArgs> GetRequestByIdAsync(int id)
        {
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else if (id <= 0)
                {
                    result.StatusCode = ErrorCodes.BadRequest;
                    result.StatusMessage = ErrorMessages.BadRequest;
                }
                else
                {
                    var detail = await repository.GetRequestByIdAsync(id);
                    result.StatusCode = detail is null ? ErrorCodes.NotFound : ErrorCodes.Success;
                    result.StatusMessage = detail is null ? ErrorMessages.NoRecordFound : ErrorMessages.DataRetrievedSuccessfully;
                    result.ResultData = detail;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishAcutisLogMessages.GetCongregationRequestFailed, id);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region PUT Methods

        /// <summary>
        /// Approves a request as a new congregation or linked to an existing one.
        /// </summary>
        /// <remarks>
        /// Purpose: The Approve As New and Link To Existing buttons of the review page.
        /// Request Flow: CongregationRequestController.ApproveRequest() -> ICongregationRequestService.ApproveRequestAsync() -> ICongregationRequestRepository.ApproveRequestAsync().
        /// Validation Details: CongregationRequestApproveDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: One transaction in the procedure (master if new, province, presence of the requesting diocese, request). Maps the outcome: Success with
        /// "Request Approved Successfully." and the congregation and presence; NotFound; Conflict when not pending or when the new name exists; UnprocessableEntity for a
        /// linked congregation of the other type, missing or inactive. An approval is written to the log (audit line).
        /// Repository Interaction: Calls ICongregationRequestRepository.ApproveRequestAsync().
        /// Response Details: Success; UnAuthorized; NotFound; Conflict; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The request and the congregation it is linked to (null for a new one).</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> ApproveRequestAsync(CongregationRequestApproveDTO input)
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
                    var approved = await repository.ApproveRequestAsync(input);
                    (result.StatusCode, result.StatusMessage) = (CongregationRequestSaveStatus)approved.Result switch
                    {
                        CongregationRequestSaveStatus.Done => (ErrorCodes.Success, ParishAcutisMessages.RequestApproved),
                        CongregationRequestSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        CongregationRequestSaveStatus.NotPending => (ErrorCodes.Conflict, ParishAcutisMessages.RequestNotPending),
                        CongregationRequestSaveStatus.NameExists => (ErrorCodes.Conflict, ParishAcutisMessages.RequestNameExists),
                        CongregationRequestSaveStatus.TypeMismatch => (ErrorCodes.UnprocessableEntity, ParishAcutisMessages.RequestTypeMismatch),
                        CongregationRequestSaveStatus.CongregationNotValid => (ErrorCodes.UnprocessableEntity, ParishAcutisMessages.RequestCongregationNotValid),
                        CongregationRequestSaveStatus.NoteRequired => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                    };
                    if ((CongregationRequestSaveStatus)approved.Result == CongregationRequestSaveStatus.Done)
                    {
                        result.ResultData = approved;
                        AppLogger.LogInformation(logger, null, ParishAcutisLogMessages.CongregationRequestApproved, userContext.UserId, input.Id, approved.CongregationId);
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishAcutisLogMessages.ApproveCongregationRequestFailed, input.Id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Rejects a request with a note.
        /// </summary>
        /// <remarks>
        /// Purpose: The Reject button of the review page.
        /// Request Flow: CongregationRequestController.RejectRequest() -> ICongregationRequestService.RejectRequestAsync() -> ICongregationRequestRepository.RejectRequestAsync().
        /// Validation Details: CongregationRequestRejectDTOValidator ran before the action (the note is required); the request must carry a user.
        /// Business Logic: Maps the outcome: Success with "Request Rejected Successfully."; NotFound; Conflict when not pending; UnprocessableEntity without a note.
        /// Repository Interaction: Calls ICongregationRequestRepository.RejectRequestAsync().
        /// Response Details: Success; UnAuthorized; NotFound; Conflict; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The request and the note.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> RejectRequestAsync(CongregationRequestRejectDTO input)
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
                    int rejected = await repository.RejectRequestAsync(input);
                    (result.StatusCode, result.StatusMessage) = (CongregationRequestSaveStatus)rejected switch
                    {
                        CongregationRequestSaveStatus.Done => (ErrorCodes.Success, ParishAcutisMessages.RequestRejected),
                        CongregationRequestSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        CongregationRequestSaveStatus.NotPending => (ErrorCodes.Conflict, ParishAcutisMessages.RequestNotPending),
                        CongregationRequestSaveStatus.NoteRequired => (ErrorCodes.UnprocessableEntity, ParishAcutisMessages.ReviewNoteRequired),
                        CongregationRequestSaveStatus.NameExists or CongregationRequestSaveStatus.TypeMismatch or CongregationRequestSaveStatus.CongregationNotValid => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                    };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishAcutisLogMessages.RejectCongregationRequestFailed, input.Id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion PUT Methods
    }
}
