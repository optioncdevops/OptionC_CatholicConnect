namespace CatholicConnect.ParishAcutis.Application.Contracts.CongregationRequest
{
    /// <summary>
    /// Service contract of the Acutis review of the dioceses' requests for a new congregation (Religious Congregations, decision RC2).
    /// Service Responsibility:
    /// - Owns the ResultArgs answers of the Congregation Requests screens and maps the procedure outcomes of the approval and the rejection to the catalog messages.
    /// </summary>
    public interface ICongregationRequestService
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
        Task<ResultArgs> GetRequestListAsync(CongregationRequestQueryDTO query);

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
        Task<ResultArgs> GetRequestByIdAsync(int id);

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
        Task<ResultArgs> ApproveRequestAsync(CongregationRequestApproveDTO input);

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
        Task<ResultArgs> RejectRequestAsync(CongregationRequestRejectDTO input);

        #endregion PUT Methods
    }
}
