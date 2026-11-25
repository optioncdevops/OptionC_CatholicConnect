namespace CatholicConnect.ParishAcutis.Infrastructure.Interfaces.CongregationRequest
{
    /// <summary>
    /// Repository interface for the Acutis review of the dioceses' requests for a new congregation (Religious Congregations, decision RC2).
    /// Repository Responsibility:
    /// - Declares the dbo.usp_CongregationRequest_Manage calls of the review (list, get, approve, reject) used by CongregationRequestService; only Result DTOs leave this layer.
    /// </summary>
    public interface ICongregationRequestRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the requests of every diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Congregation Requests list.
        /// Request Flow: ICongregationRequestService.GetRequestListAsync() -> ICongregationRequestRepository.GetRequestListAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: Passes paging, search, sort and the status, type and diocese filters as given (no diocese = every diocese); page and total count in one round trip.
        /// Repository Interaction: Runs StoredProcedure.CongregationRequestManage with ActionId DefaultNumber.Five (get list) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of CongregationRequestListResult.
        /// </remarks>
        /// <param name="query">Paging, search, sort and filter values.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<CongregationRequestListResult>> GetRequestListAsync(CongregationRequestQueryDTO query);

        /// <summary>
        /// Reads one request and the similar congregations of the master.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the review page.
        /// Request Flow: ICongregationRequestService.GetRequestByIdAsync() -> ICongregationRequestRepository.GetRequestByIdAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: No diocese or type scope (the Acutis review sees every request); an unknown request gives null.
        /// Repository Interaction: Runs StoredProcedure.CongregationRequestManage with ActionId DefaultNumber.Six (get by id) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The request and up to ten similar congregations, or null.
        /// </remarks>
        /// <param name="id">The request identifier.</param>
        /// <returns>The review data or null.</returns>
        Task<CongregationRequestDetailResult?> GetRequestByIdAsync(int id);

        #endregion GET Methods

        #region PUT Methods

        /// <summary>
        /// Approves a request: as a new congregation or linked to an existing one, with the presence of the requesting diocese, in one transaction.
        /// </summary>
        /// <remarks>
        /// Purpose: The Approve As New and Link To Existing buttons of the review page.
        /// Request Flow: ICongregationRequestService.ApproveRequestAsync() -> ICongregationRequestRepository.ApproveRequestAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes UserContextData.UserId as UpdatedBy (the reviewer); the procedure refuses a request that is not pending, a linked congregation of the
        /// other type or inactive, and a new congregation whose name exists in the type.
        /// Repository Interaction: Runs StoredProcedure.CongregationRequestManage with ActionId DefaultNumber.Three (approve) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: the result code, the congregation and the presence.
        /// </remarks>
        /// <param name="input">The request and the congregation it is linked to (null for a new one).</param>
        /// <returns>The outcome of the approval.</returns>
        Task<CongregationRequestApproveResult> ApproveRequestAsync(CongregationRequestApproveDTO input);

        /// <summary>
        /// Rejects a request with a note.
        /// </summary>
        /// <remarks>
        /// Purpose: The Reject button of the review page.
        /// Request Flow: ICongregationRequestService.RejectRequestAsync() -> ICongregationRequestRepository.RejectRequestAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes UserContextData.UserId as UpdatedBy (the reviewer); the procedure refuses a request that is not pending or a missing note.
        /// Repository Interaction: Runs StoredProcedure.CongregationRequestManage with ActionId DefaultNumber.Four (reject) through IDapperHandler.QuerySingleAsync.
        /// Response Details: A CongregationRequestSaveStatus.
        /// </remarks>
        /// <param name="input">The request and the note.</param>
        /// <returns>The outcome of the rejection.</returns>
        Task<int> RejectRequestAsync(CongregationRequestRejectDTO input);

        #endregion PUT Methods
    }
}
