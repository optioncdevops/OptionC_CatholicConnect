namespace CatholicConnect.Parish.Application.Contracts.MassRequest
{
    /// <summary>
    /// Business contract of the mass requests of the Parish microservice (menu Mass Requests, feature 62, and the Mass Request report, feature 75). Every method
    /// answers a ResultArgs with an explicit status code and a catalog message; the parish, the caller and the role are the token's: a parishioner of role 10
    /// asks for the own member only, sees and changes the own requests only, and never decides.
    /// </summary>
    public interface IMassRequestService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the requests of the parish (role 10: the own requests).
        /// </summary>
        /// <param name="query">The paging, the search, the sort and the filters.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetMassRequestsAsync(MassRequestQueryDTO query);

        /// <summary>
        /// Returns one request of the parish (role 10: an own request only).
        /// </summary>
        /// <param name="id">The identifier of the request.</param>
        /// <returns>ResultArgs containing the request, or NoRecordFound.</returns>
        Task<ResultArgs> GetMassRequestAsync(int id);

        /// <summary>
        /// Returns the lists of the form: the churches, whether the caller has the member view and the caller's own member.
        /// </summary>
        /// <returns>ResultArgs containing the options.</returns>
        Task<ResultArgs> GetOptionsAsync();

        /// <summary>
        /// Returns one page of the members a request can be made for (staff only).
        /// </summary>
        /// <param name="query">The paging and the search.</param>
        /// <returns>ResultArgs containing the page, or Forbidden for role 10.</returns>
        Task<ResultArgs> SearchMembersAsync(MassRequestMemberQueryDTO query);

        /// <summary>
        /// Returns one page of the mass request report (feature 75).
        /// </summary>
        /// <param name="query">The paging, the search, the sort and the filters.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetReportAsync(MassRequestQueryDTO query);

        /// <summary>
        /// Returns every row of the mass request report with the parish letterhead, for printing.
        /// </summary>
        /// <param name="query">The search, the sort and the filters (the paging is ignored).</param>
        /// <returns>ResultArgs containing the print payload, or UnprocessableEntity when there are too many rows.</returns>
        Task<ResultArgs> PrintReportAsync(MassRequestQueryDTO query);

        /// <summary>
        /// Returns the mass request report as an Excel workbook.
        /// </summary>
        /// <param name="query">The search, the sort and the filters (the paging is ignored).</param>
        /// <returns>ResultArgs containing the file, or UnprocessableEntity when there are too many rows.</returns>
        Task<ResultArgs> ExportReportAsync(MassRequestQueryDTO query);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Saves a new request.
        /// </summary>
        /// <param name="input">The request.</param>
        /// <returns>ResultArgs with the new identifier, or the refusal.</returns>
        Task<ResultArgs> AddMassRequestAsync(MassRequestDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a request while it is Requested.
        /// </summary>
        /// <param name="input">The request and its identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> UpdateMassRequestAsync(MassRequestUpdateDTO input);

        /// <summary>
        /// Approves a request with the amount (staff only) and sends the decision mail.
        /// </summary>
        /// <param name="input">The request and the amount.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> ApproveMassRequestAsync(MassRequestApproveDTO input);

        /// <summary>
        /// Rejects a request with the reason (staff only) and sends the decision mail.
        /// </summary>
        /// <param name="input">The request and the reason.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> RejectMassRequestAsync(MassRequestRejectDTO input);

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a request while it is Requested.
        /// </summary>
        /// <param name="id">The identifier of the request.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> DeleteMassRequestAsync(int id);

        #endregion DELETE Methods
    }
}
