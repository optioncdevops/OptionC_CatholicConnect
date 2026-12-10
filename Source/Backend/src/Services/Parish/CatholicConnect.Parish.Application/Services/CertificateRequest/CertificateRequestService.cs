namespace CatholicConnect.Parish.Application.Services.CertificateRequest
{
    /// <summary>
    /// Business-logic implementation of ICertificateRequestService for the Parish microservice.
    /// Service Responsibility:
    /// - Owns the ResultArgs responses of the Certificate Requests and Certificate Approvals pages, maps the typed procedure outcomes to catalog messages and
    ///   explicit status codes, and logs failures; the parish, the user and the role are the signed-in user's, and a Member (role 10) never decides a certificate.
    /// </summary>
    public class CertificateRequestService(ICertificateRequestRepository repository, UserContextData userContext, ILogger<CertificateRequestService> logger): ICertificateRequestService
    {
        #region GET Methods

        /// <summary>
        /// Returns the register entries the signed-in member may ask a certificate for.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the certificates table of the New Request form.
        /// Request Flow: CertificateRequestController.GetCertificateEntries() -> CertificateRequestService.GetEntriesAsync() -> ICertificateRequestRepository.GetEntriesAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: F4 and G9 are applied by the procedure; an account without a member row gets an empty list.
        /// Repository Interaction: Calls ICertificateRequestRepository.GetEntriesAsync().
        /// Response Details: Success with "Data retrieved successfully." and the data; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing the eligible entries.</returns>
        public async Task<ResultArgs> GetEntriesAsync()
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
                    result.ResultData = await repository.GetEntriesAsync();
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetCertificateEntriesFailed, userContext.UserId, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one page of the certificates of the signed-in user's requests.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the grid of the member's Certificate Requests page.
        /// Request Flow: CertificateRequestController.GetMyCertificateRequests() -> CertificateRequestService.GetMyItemsAsync() -> ICertificateRequestRepository.GetMyItemsAsync().
        /// Validation Details: CertificateRequestQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: The paging, search, sort and status filter are passed on as validated.
        /// Repository Interaction: Calls ICertificateRequestRepository.GetMyItemsAsync().
        /// Response Details: Success with "Data retrieved successfully." and the data; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The paging, search, sort and status filter.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetMyItemsAsync(CertificateRequestQueryDTO query)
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
                    result.ResultData = await repository.GetMyItemsAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetMyCertificateRequestsFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one page of the certificates the signed-in user's parish issues.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the grid of the Certificate Approvals page.
        /// Request Flow: CertificateApprovalController.GetCertificateApprovals() -> CertificateRequestService.GetParishItemsAsync() -> ICertificateRequestRepository.GetParishItemsAsync().
        /// Validation Details: CertificateRequestQueryDTOValidator ran before the action; the request must carry a user, and a Member (role 10) is refused whatever right the parish gave the role (the list shows requesters, purposes and notes).
        /// Business Logic: Only the items whose issuing parish is the signed-in user's (G10).
        /// Repository Interaction: Calls ICertificateRequestRepository.GetParishItemsAsync().
        /// Response Details: Success with "Data retrieved successfully." and the data; UnAuthorized; Forbidden (role 10); InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The paging, search, sort and status filter.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetParishItemsAsync(CertificateRequestQueryDTO query)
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
                else if (userContext.RoleId == ParishRoleIds.Member)
                {
                    result.StatusCode = ErrorCodes.Forbidden;
                    result.StatusMessage = ErrorMessages.Forbidden;
                }
                else
                {
                    result.ResultData = await repository.GetParishItemsAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetCertificateApprovalsFailed, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the history of a certificate.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the History dialog of both pages.
        /// Request Flow: CertificateRequestController.GetMyCertificateRequestHistory() / CertificateApprovalController.GetCertificateApprovalHistory() -> CertificateRequestService.GetHistoryAsync() -> ICertificateRequestRepository.GetHistoryAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Every certificate has at least its "requested" row, so an empty answer means the certificate does not exist or the caller may not see it (NotFound).
        /// Repository Interaction: Calls ICertificateRequestRepository.GetHistoryAsync().
        /// Response Details: Success with "Data retrieved successfully." and the data; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="itemId">The certificate.</param>
        /// <returns>ResultArgs containing the actions.</returns>
        public async Task<ResultArgs> GetHistoryAsync(int itemId)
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
                    var history = await repository.GetHistoryAsync(itemId);
                    result.StatusCode = history.Count == 0 ? ErrorCodes.NotFound : ErrorCodes.Success;
                    result.StatusMessage = history.Count == 0 ? ErrorMessages.NoRecordFound : ErrorMessages.DataRetrievedSuccessfully;
                    result.ResultData = history.Count == 0 ? null : history;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetCertificateHistoryFailed, itemId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a certificate request of the signed-in member.
        /// </summary>
        /// <remarks>
        /// Purpose: The Submit button of the New Request form.
        /// Request Flow: CertificateRequestController.SaveCertificateRequest() -> CertificateRequestService.AddRequestAsync() -> ICertificateRequestRepository.AddRequestAsync().
        /// Validation Details: CertificateRequestDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Maps the procedure outcome; every entry must be eligible (F4, G9) and have no open request; the issuing parishes are notified (F11). The new request identifier is the ResultData.
        /// Repository Interaction: Calls ICertificateRequestRepository.AddRequestAsync().
        /// Response Details: Created "Saved successfully." with the identifier; UnAuthorized; UnprocessableEntity; Conflict; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The purpose, the remarks and the certificates.</param>
        /// <returns>ResultArgs with the outcome and the request identifier.</returns>
        public async Task<ResultArgs> AddRequestAsync(CertificateRequestDTO input)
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
                    var saved = await repository.AddRequestAsync(input);
                    (result.StatusCode, result.StatusMessage) = (CertificateRequestSaveStatus)saved.Result switch
                    {
                        CertificateRequestSaveStatus.Done => (ErrorCodes.Created, ErrorMessages.SavedSuccessfully),
                        CertificateRequestSaveStatus.NotEligible => (ErrorCodes.UnprocessableEntity, ParishMessages.CertificateNotEligible),
                        CertificateRequestSaveStatus.AlreadyOpen => (ErrorCodes.Conflict, ParishMessages.CertificateAlreadyRequested),
                        CertificateRequestSaveStatus.NotFound or CertificateRequestSaveStatus.NotPending or CertificateRequestSaveStatus.NotAllowed or CertificateRequestSaveStatus.NotViewed or CertificateRequestSaveStatus.NotApproved or CertificateRequestSaveStatus.NotReturned => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                    };
                    result.ResultData = saved.Result == (int)CertificateRequestSaveStatus.Done ? saved.Id : null;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.SaveCertificateRequestFailed, userContext.UserId, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Issues a single-use view ticket for an approved certificate of the signed-in user's request.
        /// </summary>
        /// <remarks>
        /// Purpose: The View Certificate action of the member's page (F9): the page opens the Report viewer with the ticket.
        /// Request Flow: CertificateRequestController.IssueCertificateTicket() -> CertificateRequestService.IssueTicketAsync() -> ICertificateRequestRepository.IssueTicketAsync().
        /// Validation Details: CertificateItemDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Only an Approved item of the caller's own request gets a ticket (2 minutes, single use); a viewed one answers "already downloaded".
        /// Repository Interaction: Calls ICertificateRequestRepository.IssueTicketAsync().
        /// Response Details: Success with "Data retrieved successfully." and the ticket, kind and layout code; UnAuthorized; NotFound; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The certificate.</param>
        /// <returns>ResultArgs with the ticket.</returns>
        public async Task<ResultArgs> IssueTicketAsync(CertificateItemDTO input)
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
                    var ticket = await repository.IssueTicketAsync(input.ItemId);
                    (result.StatusCode, result.StatusMessage) = (CertificateRequestSaveStatus)ticket.Result switch
                    {
                        CertificateRequestSaveStatus.Done => (ErrorCodes.Success, ErrorMessages.DataRetrievedSuccessfully),
                        CertificateRequestSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        CertificateRequestSaveStatus.NotApproved => (ErrorCodes.UnprocessableEntity, ParishMessages.CertificateNotApproved),
                        CertificateRequestSaveStatus.NotEligible or CertificateRequestSaveStatus.AlreadyOpen or CertificateRequestSaveStatus.NotPending or CertificateRequestSaveStatus.NotAllowed or CertificateRequestSaveStatus.NotViewed or CertificateRequestSaveStatus.NotReturned => (ErrorCodes.InternalServerError, ErrorMessages.InternalServerError),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.InternalServerError)
                    };
                    result.ResultData = ticket.Result == (int)CertificateRequestSaveStatus.Done ? ticket : null;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.IssueCertificateTicketFailed, input.ItemId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Cancels a pending certificate of the signed-in user's request.
        /// </summary>
        /// <remarks>
        /// Purpose: The Cancel action of the member's page.
        /// Request Flow: CertificateRequestController.CancelCertificateRequestItem() -> CertificateRequestService.CancelItemAsync() -> ICertificateRequestRepository.CancelItemAsync().
        /// Validation Details: CertificateItemDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Maps the procedure outcome; only the requester, only while Pending.
        /// Repository Interaction: Calls ICertificateRequestRepository.CancelItemAsync().
        /// Response Details: Success "Updated successfully."; UnAuthorized; NotFound; Conflict; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The certificate.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> CancelItemAsync(CertificateItemDTO input)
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
                    var saved = await repository.CancelItemAsync(input.ItemId);
                    (result.StatusCode, result.StatusMessage) = (CertificateRequestSaveStatus)saved.Result switch
                    {
                        CertificateRequestSaveStatus.Done => (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully),
                        CertificateRequestSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        CertificateRequestSaveStatus.NotPending => (ErrorCodes.Conflict, ParishMessages.CertificateNotPending),
                        CertificateRequestSaveStatus.NotEligible or CertificateRequestSaveStatus.AlreadyOpen or CertificateRequestSaveStatus.NotAllowed or CertificateRequestSaveStatus.NotViewed or CertificateRequestSaveStatus.NotApproved or CertificateRequestSaveStatus.NotReturned => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                    };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.CancelCertificateRequestFailed, input.ItemId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Approves a pending certificate issued by the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Approve action of the Certificate Approvals page.
        /// Request Flow: CertificateApprovalController.ApproveCertificateRequestItem() -> CertificateRequestService.ApproveItemAsync() -> ICertificateRequestRepository.ApproveItemAsync().
        /// Validation Details: CertificateItemDecisionDTOValidator ran before the action; the request must carry a user, and a Member (role 10) is refused whatever right the parish gave the role.
        /// Business Logic: Maps the procedure outcome; only the issuing parish (G10), only while Pending; the requester is notified (F11).
        /// Repository Interaction: Calls ICertificateRequestRepository.ApproveItemAsync().
        /// Response Details: Success "Updated successfully."; UnAuthorized; Forbidden (role 10); NotFound; Conflict; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The certificate and the optional note.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> ApproveItemAsync(CertificateItemDecisionDTO input)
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
                else if (userContext.RoleId == ParishRoleIds.Member)
                {
                    result.StatusCode = ErrorCodes.Forbidden;
                    result.StatusMessage = ErrorMessages.Forbidden;
                }
                else
                {
                    var saved = await repository.ApproveItemAsync(input);
                    (result.StatusCode, result.StatusMessage) = (CertificateRequestSaveStatus)saved.Result switch
                    {
                        CertificateRequestSaveStatus.Done => (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully),
                        CertificateRequestSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        CertificateRequestSaveStatus.NotPending => (ErrorCodes.Conflict, ParishMessages.CertificateNotPending),
                        CertificateRequestSaveStatus.NotAllowed => (ErrorCodes.Forbidden, ErrorMessages.Forbidden),
                        CertificateRequestSaveStatus.NotEligible or CertificateRequestSaveStatus.AlreadyOpen or CertificateRequestSaveStatus.NotViewed or CertificateRequestSaveStatus.NotApproved or CertificateRequestSaveStatus.NotReturned => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                    };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.DecideCertificateRequestFailed, input.ItemId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Rejects a pending certificate issued by the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Reject action of the Certificate Approvals page.
        /// Request Flow: CertificateApprovalController.RejectCertificateRequestItem() -> CertificateRequestService.RejectItemAsync() -> ICertificateRequestRepository.RejectItemAsync().
        /// Validation Details: CertificateItemReasonDTOValidator ran before the action (the reason is required); the request must carry a user, and a Member (role 10) is refused.
        /// Business Logic: Maps the procedure outcome; only the issuing parish, only while Pending; the requester is notified with the reason.
        /// Repository Interaction: Calls ICertificateRequestRepository.RejectItemAsync().
        /// Response Details: Success "Updated successfully."; UnAuthorized; Forbidden (role 10); NotFound; Conflict; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The certificate and the reason.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> RejectItemAsync(CertificateItemReasonDTO input)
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
                else if (userContext.RoleId == ParishRoleIds.Member)
                {
                    result.StatusCode = ErrorCodes.Forbidden;
                    result.StatusMessage = ErrorMessages.Forbidden;
                }
                else
                {
                    var saved = await repository.RejectItemAsync(input);
                    (result.StatusCode, result.StatusMessage) = (CertificateRequestSaveStatus)saved.Result switch
                    {
                        CertificateRequestSaveStatus.Done => (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully),
                        CertificateRequestSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        CertificateRequestSaveStatus.NotPending => (ErrorCodes.Conflict, ParishMessages.CertificateNotPending),
                        CertificateRequestSaveStatus.NotAllowed => (ErrorCodes.Forbidden, ErrorMessages.Forbidden),
                        CertificateRequestSaveStatus.NotEligible or CertificateRequestSaveStatus.AlreadyOpen or CertificateRequestSaveStatus.NotViewed or CertificateRequestSaveStatus.NotApproved or CertificateRequestSaveStatus.NotReturned => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                    };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.DecideCertificateRequestFailed, input.ItemId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Reissues a viewed certificate issued by the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Reissue action of the Certificate Approvals page (F10).
        /// Request Flow: CertificateApprovalController.ReissueCertificateRequestItem() -> CertificateRequestService.ReissueItemAsync() -> ICertificateRequestRepository.ReissueItemAsync().
        /// Validation Details: CertificateItemReasonDTOValidator ran before the action (the reason is required); the request must carry a user, and a Member (role 10) is refused.
        /// Business Logic: Maps the procedure outcome; only an Admin (1) or Pastor (6) of the issuing parish (checked by the procedure on the token's role), only a Viewed item; the requester is notified.
        /// Repository Interaction: Calls ICertificateRequestRepository.ReissueItemAsync().
        /// Response Details: Success "Updated successfully."; UnAuthorized; Forbidden (role 10, or not an Admin or Pastor); NotFound; Conflict (not viewed, or the entry has another open request); InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The certificate and the reason.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> ReissueItemAsync(CertificateItemReasonDTO input)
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
                else if (userContext.RoleId == ParishRoleIds.Member)
                {
                    result.StatusCode = ErrorCodes.Forbidden;
                    result.StatusMessage = ErrorMessages.Forbidden;
                }
                else
                {
                    var saved = await repository.ReissueItemAsync(input);
                    (result.StatusCode, result.StatusMessage) = (CertificateRequestSaveStatus)saved.Result switch
                    {
                        CertificateRequestSaveStatus.Done => (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully),
                        CertificateRequestSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        CertificateRequestSaveStatus.NotAllowed => (ErrorCodes.Forbidden, ParishMessages.CertificateReissueNotAllowed),
                        CertificateRequestSaveStatus.NotViewed => (ErrorCodes.Conflict, ParishMessages.CertificateNotViewed),
                        CertificateRequestSaveStatus.AlreadyOpen => (ErrorCodes.Conflict, ParishMessages.CertificateAlreadyRequested),
                        CertificateRequestSaveStatus.NotEligible or CertificateRequestSaveStatus.NotPending or CertificateRequestSaveStatus.NotApproved or CertificateRequestSaveStatus.NotReturned => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                    };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.DecideCertificateRequestFailed, input.ItemId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns a pending certificate issued by the signed-in user's parish for correction.
        /// </summary>
        /// <remarks>
        /// Purpose: The Return action of the Certificate Approvals page.
        /// Request Flow: CertificateApprovalController.ReturnCertificateRequestItem() -> CertificateRequestService.ReturnItemAsync() -> ICertificateRequestRepository.ReturnItemAsync().
        /// Validation Details: CertificateItemReasonDTOValidator ran before the action (the reason is required); the request must carry a user, and a Member (role 10) is refused.
        /// Business Logic: Maps the procedure outcome; only the issuing parish, only while Pending; the item goes to Returned For Correction and the requester is notified with the reason (script 859).
        /// Repository Interaction: Calls ICertificateRequestRepository.ReturnItemAsync().
        /// Response Details: Success "Updated successfully."; UnAuthorized; Forbidden (role 10); NotFound; Conflict; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The certificate and the reason.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> ReturnItemAsync(CertificateItemReasonDTO input)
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
                else if (userContext.RoleId == ParishRoleIds.Member)
                {
                    result.StatusCode = ErrorCodes.Forbidden;
                    result.StatusMessage = ErrorMessages.Forbidden;
                }
                else
                {
                    var saved = await repository.ReturnItemAsync(input);
                    (result.StatusCode, result.StatusMessage) = (CertificateRequestSaveStatus)saved.Result switch
                    {
                        CertificateRequestSaveStatus.Done => (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully),
                        CertificateRequestSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        CertificateRequestSaveStatus.NotPending => (ErrorCodes.Conflict, ParishMessages.CertificateNotPending),
                        CertificateRequestSaveStatus.NotAllowed => (ErrorCodes.Forbidden, ErrorMessages.Forbidden),
                        CertificateRequestSaveStatus.NotEligible or CertificateRequestSaveStatus.AlreadyOpen or CertificateRequestSaveStatus.NotViewed or CertificateRequestSaveStatus.NotApproved or CertificateRequestSaveStatus.NotReturned => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                    };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.DecideCertificateRequestFailed, input.ItemId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Resubmits a certificate of the signed-in user's request that was returned for correction.
        /// </summary>
        /// <remarks>
        /// Purpose: The Correct And Resubmit action of the member's Certificate Requests page.
        /// Request Flow: CertificateRequestController.ResubmitCertificateRequestItem() -> CertificateRequestService.ResubmitItemAsync() -> ICertificateRequestRepository.ResubmitItemAsync().
        /// Validation Details: CertificateResubmitDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Maps the procedure outcome; only the requester, only while Returned For Correction; the purpose and remarks of the request are corrected,
        /// the item goes back to Pending and the issuing parish is notified (script 859).
        /// Repository Interaction: Calls ICertificateRequestRepository.ResubmitItemAsync().
        /// Response Details: Success "Updated successfully."; UnAuthorized; NotFound; Conflict (not returned); InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The certificate, the corrected purpose and remarks.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> ResubmitItemAsync(CertificateResubmitDTO input)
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
                    var saved = await repository.ResubmitItemAsync(input);
                    (result.StatusCode, result.StatusMessage) = (CertificateRequestSaveStatus)saved.Result switch
                    {
                        CertificateRequestSaveStatus.Done => (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully),
                        CertificateRequestSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                        CertificateRequestSaveStatus.NotReturned => (ErrorCodes.Conflict, ParishMessages.CertificateNotReturned),
                        CertificateRequestSaveStatus.NotEligible or CertificateRequestSaveStatus.AlreadyOpen or CertificateRequestSaveStatus.NotAllowed or CertificateRequestSaveStatus.NotViewed or CertificateRequestSaveStatus.NotApproved or CertificateRequestSaveStatus.NotPending => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                        _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
                    };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.ResubmitCertificateRequestFailed, input.ItemId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion PUT Methods
    }
}
