namespace CatholicConnect.DPCommon.Application.Services.CongregationApproval
{
    /// <summary>
    /// Business-logic implementation of ICongregationApprovalService for the DPCommon library (the Diocese Approvals inbox and the read-only switch, phase RC8).
    /// Service Responsibility:
    /// - Owns the ResultArgs answers of the Approvals list and tab of both menus, maps the typed procedure outcomes to catalog messages and explicit status codes, and
    ///   logs failures; the diocese and the user come from the token, the type from the calling controller.
    /// </summary>
    public class CongregationApprovalService(ICongregationApprovalRepository repository, UserContextData userContext, ILogger<CongregationApprovalService> logger): ICongregationApprovalService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the inbox items.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Approvals list and tab (server-side paging, search, sort and filters).
        /// Request Flow: {Men|Women}CongregationApprovalController.GetApprovals() -> CongregationApprovalService.GetListAsync() -> ICongregationApprovalRepository.GetListAsync().
        /// Validation Details: CongregationApprovalQueryDTOValidator ran before the action; the request must carry a user of a diocese.
        /// Business Logic: Passes the query on as given; a presence of another diocese or type gives an empty page.
        /// Repository Interaction: Calls ICongregationApprovalRepository.GetListAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="type">The type of the menu.</param>
        /// <param name="query">The presence, paging, search, sort and filters.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetListAsync(CongregationType type, CongregationApprovalQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var result = new ResultArgs();
            try
            {
                if (!HasDioceseUser())
                {
                    SetUnauthorized(result);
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
                AppLogger.LogError(logger, ex, DPCommonLogMessages.GetCongregationApprovalsFailed, type, userContext.DioceseId);
                SetFailure(result);
            }

            return result;
        }

        /// <summary>
        /// Returns one inbox item.
        /// </summary>
        /// <remarks>
        /// Purpose: The Approve and Decline dialogs.
        /// Request Flow: {Men|Women}CongregationApprovalController.GetApproval() -> CongregationApprovalService.GetAsync() -> ICongregationApprovalRepository.GetAsync().
        /// Validation Details: CongregationApprovalItemDTOValidator ran before the action; the request must carry a user of a diocese.
        /// Business Logic: An item of another diocese or type, or without an approval status, is NotFound.
        /// Repository Interaction: Calls ICongregationApprovalRepository.GetAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the item; NotFound; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="type">The type of the menu.</param>
        /// <param name="item">The item kind and row.</param>
        /// <returns>ResultArgs containing the item.</returns>
        public async Task<ResultArgs> GetAsync(CongregationType type, CongregationApprovalItemDTO item)
        {
            ArgumentNullException.ThrowIfNull(item);
            var result = new ResultArgs();
            try
            {
                if (!HasDioceseUser())
                {
                    SetUnauthorized(result);
                }
                else
                {
                    var row = await repository.GetAsync(type, item);
                    if (row is null)
                    {
                        result.StatusCode = ErrorCodes.NotFound;
                        result.StatusMessage = ErrorMessages.NoRecordFound;
                    }
                    else
                    {
                        result.ResultData = row;
                        result.StatusCode = ErrorCodes.Success;
                        result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DPCommonLogMessages.GetCongregationApprovalFailed, item.ItemKind, item.Id, type);
                SetFailure(result);
            }

            return result;
        }

        /// <summary>
        /// Returns the number of Pending items of every presence of the type that has any.
        /// </summary>
        /// <remarks>
        /// Purpose: The Pending column of the two congregation lists.
        /// Request Flow: {Men|Women}CongregationApprovalController.GetPendingCounts() -> CongregationApprovalService.GetPendingCountsAsync() ->
        /// ICongregationApprovalRepository.GetPendingCountsAsync().
        /// Validation Details: The request must carry a user of a diocese.
        /// Business Logic: None beyond the scope.
        /// Repository Interaction: Calls ICongregationApprovalRepository.GetPendingCountsAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the counts; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="type">The type of the menu.</param>
        /// <returns>ResultArgs containing the counts.</returns>
        public async Task<ResultArgs> GetPendingCountsAsync(CongregationType type)
        {
            var result = new ResultArgs();
            try
            {
                if (!HasDioceseUser())
                {
                    SetUnauthorized(result);
                }
                else
                {
                    result.ResultData = await repository.GetPendingCountsAsync(type);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DPCommonLogMessages.GetCongregationPendingCountsFailed, type, userContext.DioceseId);
                SetFailure(result);
            }

            return result;
        }

        /// <summary>
        /// Returns whether the congregation manages the records of a presence in its portal (the read-only switch).
        /// </summary>
        /// <remarks>
        /// Purpose: The diocese app hides the write buttons of the Houses, Members, Assignments, Away And Abroad and Works tabs when the switch is on.
        /// Request Flow: {Men|Women}CongregationApprovalController.GetPortalManaged() -> CongregationApprovalService.GetPortalManagedAsync() ->
        /// ICongregationApprovalRepository.GetPortalManagedAsync().
        /// Validation Details: CongregationPortalManagedQueryDTOValidator ran before the action; the request must carry a user of a diocese.
        /// Business Logic: A presence of another diocese or type is NotFound.
        /// Repository Interaction: Calls ICongregationApprovalRepository.GetPortalManagedAsync() with the kind Presence.
        /// Response Details: Success with "Data Retrieved Successfully." and the switch; NotFound; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="type">The type of the menu.</param>
        /// <param name="presenceId">The presence.</param>
        /// <returns>ResultArgs containing the switch.</returns>
        public async Task<ResultArgs> GetPortalManagedAsync(CongregationType type, int presenceId)
        {
            var result = new ResultArgs();
            try
            {
                if (!HasDioceseUser())
                {
                    SetUnauthorized(result);
                }
                else
                {
                    var row = await repository.GetPortalManagedAsync(type, CongregationPortalItemKind.Presence, presenceId);
                    if (row.PresenceId is null)
                    {
                        result.StatusCode = ErrorCodes.NotFound;
                        result.StatusMessage = ErrorMessages.NoRecordFound;
                    }
                    else
                    {
                        result.ResultData = row;
                        result.StatusCode = ErrorCodes.Success;
                        result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DPCommonLogMessages.GetCongregationPortalManagedFailed, presenceId, type);
                SetFailure(result);
            }

            return result;
        }

        #endregion GET Methods

        #region PUT Methods

        /// <summary>
        /// Approves a Pending item.
        /// </summary>
        /// <remarks>
        /// Purpose: The Approve button of the inbox.
        /// Request Flow: {Men|Women}CongregationApprovalController.ApproveItem() -> CongregationApprovalService.ApproveAsync() -> ICongregationApprovalRepository.DecideAsync().
        /// Validation Details: CongregationApprovalDecisionDTOValidator ran before the action; the request must carry a user of a diocese.
        /// Business Logic: 1 is Approved; a refusal is mapped by MapRefusal.
        /// Repository Interaction: Calls ICongregationApprovalRepository.DecideAsync() with approve true.
        /// Response Details: Success with "Approved Successfully."; UnAuthorized; BadRequest; NotFound; Conflict; InternalServerError (logged).
        /// </remarks>
        /// <param name="type">The type of the menu.</param>
        /// <param name="input">The item and the optional note.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public Task<ResultArgs> ApproveAsync(CongregationType type, CongregationApprovalDecisionDTO input)
        {
            return DecideAsync(type, input, true);
        }

        /// <summary>
        /// Declines a Pending item with a note.
        /// </summary>
        /// <remarks>
        /// Purpose: The Decline button of the inbox.
        /// Request Flow: {Men|Women}CongregationApprovalController.DeclineItem() -> CongregationApprovalService.DeclineAsync() -> ICongregationApprovalRepository.DecideAsync().
        /// Validation Details: CongregationApprovalDeclineDTOValidator ran before the action (the note is required); the request must carry a user of a diocese.
        /// Business Logic: 1 is Declined; a refusal is mapped by MapRefusal.
        /// Repository Interaction: Calls ICongregationApprovalRepository.DecideAsync() with approve false.
        /// Response Details: Success with "Declined Successfully."; UnAuthorized; BadRequest; NotFound; Conflict; InternalServerError (logged).
        /// </remarks>
        /// <param name="type">The type of the menu.</param>
        /// <param name="input">The item and the note.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public Task<ResultArgs> DeclineAsync(CongregationType type, CongregationApprovalDecisionDTO input)
        {
            return DecideAsync(type, input, false);
        }

        #endregion PUT Methods

        #region Helpers

        /// <summary>
        /// Approves or declines an item and maps the outcome.
        /// </summary>
        /// <param name="type">The type of the menu.</param>
        /// <param name="input">The item and the note.</param>
        /// <param name="approve">True to approve, false to decline.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> DecideAsync(CongregationType type, CongregationApprovalDecisionDTO input, bool approve)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                if (!HasDioceseUser())
                {
                    SetUnauthorized(result);
                }
                else
                {
                    var outcome = (CongregationApprovalOutcome)await repository.DecideAsync(type, input, approve);
                    (result.StatusCode, result.StatusMessage) = outcome == CongregationApprovalOutcome.Done
                        ? (ErrorCodes.Success, approve ? DPCommonMessages.ApprovedSuccessfully : DPCommonMessages.DeclinedSuccessfully)
                        : MapRefusal(outcome);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DPCommonLogMessages.DecideCongregationApprovalFailed, input.ItemKind, input.Id, approve, type, userContext.UserId);
                SetFailure(result);
            }

            return result;
        }

        /// <summary>
        /// Maps a refused outcome of the approval procedure to its status code and catalog message.
        /// </summary>
        /// <param name="outcome">The procedure outcome.</param>
        /// <returns>The status code and message.</returns>
        public static (int StatusCode, string StatusMessage) MapRefusal(CongregationApprovalOutcome outcome)
        {
            return outcome switch
            {
                CongregationApprovalOutcome.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                CongregationApprovalOutcome.NotPending => (ErrorCodes.Conflict, DPCommonMessages.ApprovalNotPending),
                CongregationApprovalOutcome.NoteRequired => (ErrorCodes.BadRequest, DPCommonMessages.ApprovalNoteRequired),
                CongregationApprovalOutcome.JobRoleHeld => (ErrorCodes.Conflict, DPCommonMessages.AssignmentStaffExists),
                CongregationApprovalOutcome.Done => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
            };
        }

        /// <summary>
        /// Tells whether the request carries a user of a diocese.
        /// </summary>
        /// <returns>True when the user and the diocese are known.</returns>
        public bool HasDioceseUser()
        {
            return userContext.UserId > 0 && userContext.DioceseId > 0;
        }

        /// <summary>
        /// Sets the UnAuthorized answer.
        /// </summary>
        /// <param name="result">The answer.</param>
        public static void SetUnauthorized(ResultArgs result)
        {
            ArgumentNullException.ThrowIfNull(result);
            result.StatusCode = ErrorCodes.UnAuthorized;
            result.StatusMessage = ErrorMessages.UnAuthorized;
        }

        /// <summary>
        /// Sets the InternalServerError answer.
        /// </summary>
        /// <param name="result">The answer.</param>
        public static void SetFailure(ResultArgs result)
        {
            ArgumentNullException.ThrowIfNull(result);
            result.StatusCode = ErrorCodes.InternalServerError;
            result.StatusMessage = ErrorMessages.InternalServerError;
        }

        #endregion Helpers
    }

    /// <summary>
    /// Implementation of ICongregationPortalGuard (the read-only switch, decision RC20) over ICongregationApprovalRepository.GetPortalManagedAsync.
    /// Service Responsibility:
    /// - Answers whether an active portal user of the congregation covers the presence of a record; the caller answers 409 "This Congregation Manages These Records
    ///   In Its Portal." before its write. A record of another diocese or type answers false, so the caller's own procedure answers "not found".
    /// </summary>
    public class CongregationPortalGuard(ICongregationApprovalRepository repository): ICongregationPortalGuard
    {
        /// <summary>
        /// Tells whether the presence of a record is managed by its congregation in the portal.
        /// </summary>
        /// <param name="type">The type of the menu.</param>
        /// <param name="kind">The kind of the record.</param>
        /// <param name="id">The record (for an insert: the presence or the member it goes under).</param>
        /// <returns>True when the Diocese side may only read the record.</returns>
        public async Task<bool> IsPortalManagedAsync(CongregationType type, CongregationPortalItemKind kind, int id)
        {
            var row = await repository.GetPortalManagedAsync(type, kind, id);
            return row.IsPortalManaged;
        }
    }
}
