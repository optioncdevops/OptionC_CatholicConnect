namespace CatholicConnect.Diocese.Application.Contracts.Report
{
    /// <summary>
    /// Service contract for the general reports of the Diocese microservice: the directory, the institute report and the pastor transfer report. Each report is a paged read of the signed-in
    /// user's diocese (nothing is written anywhere); the page prints it and exports it.
    /// Service Responsibility:
    /// - Declares the report operations that return ResultArgs.
    /// </summary>
    public interface IReportService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the parishes of the directory.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Parishes tab of the Directory report.
        /// Request Flow: ReportController.GetDirectoryParishes() -> IReportService.GetDirectoryParishListAsync().
        /// Validation Details: The query validator ran before the action.
        /// Business Logic: Delegates to the repository.
        /// Response Details: Success with a PagedResult of DirectoryParishResult; UnAuthorized; InternalServerError.
        /// </remarks>
        /// <param name="query">The paging, search, sort.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetDirectoryParishListAsync(ReportQueryDTO query);

        /// <summary>
        /// Returns one page of the mission parishes of the directory.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Mission Parishes tab of the Directory report.
        /// Request Flow: ReportController.GetDirectoryMissionParishes() -> IReportService.GetDirectoryMissionParishListAsync().
        /// Validation Details: The query validator ran before the action.
        /// Business Logic: Delegates to the repository.
        /// Response Details: Success with a PagedResult of DirectoryMissionParishResult; UnAuthorized; InternalServerError.
        /// </remarks>
        /// <param name="query">The paging, search, sort.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetDirectoryMissionParishListAsync(ReportQueryDTO query);

        /// <summary>
        /// Returns one page of the active associations of the directory.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Associations tab of the Directory report.
        /// Request Flow: ReportController.GetDirectoryAssociations() -> IReportService.GetDirectoryAssociationListAsync().
        /// Validation Details: The query validator ran before the action.
        /// Business Logic: Delegates to the repository.
        /// Response Details: Success with a PagedResult of DirectoryAssociationResult; UnAuthorized; InternalServerError.
        /// </remarks>
        /// <param name="query">The paging, search, sort.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetDirectoryAssociationListAsync(ReportQueryDTO query);

        /// <summary>
        /// Returns one page of the active communities of the directory.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Communities tab of the Directory report.
        /// Request Flow: ReportController.GetDirectoryCommunities() -> IReportService.GetDirectoryCommunityListAsync().
        /// Validation Details: The query validator ran before the action.
        /// Business Logic: Delegates to the repository.
        /// Response Details: Success with a PagedResult of DirectoryCommunityResult; UnAuthorized; InternalServerError.
        /// </remarks>
        /// <param name="query">The paging, search, sort.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetDirectoryCommunityListAsync(ReportQueryDTO query);

        /// <summary>
        /// Returns one page of the institutes of the report.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Institutes tab of the Institute report.
        /// Request Flow: ReportController.GetInstituteReport() -> IReportService.GetInstituteReportListAsync().
        /// Validation Details: The query validator ran before the action.
        /// Business Logic: Delegates to the repository.
        /// Response Details: Success with a PagedResult of InstituteReportResult; UnAuthorized; InternalServerError.
        /// </remarks>
        /// <param name="query">The paging, search, sort.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetInstituteReportListAsync(ReportQueryDTO query);

        /// <summary>
        /// Returns one page of the institute members of the report.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Members tab of the Institute report.
        /// Request Flow: ReportController.GetInstituteMemberReport() -> IReportService.GetInstituteMemberReportListAsync().
        /// Validation Details: The query validator ran before the action.
        /// Business Logic: Delegates to the repository.
        /// Response Details: Success with a PagedResult of InstituteMemberReportResult; UnAuthorized; InternalServerError.
        /// </remarks>
        /// <param name="query">The paging, search, sort and filters.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetInstituteMemberReportListAsync(InstituteMemberReportQueryDTO query);

        /// <summary>
        /// Returns one page of the institutions of the report.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Institutions tab of the Institute report.
        /// Request Flow: ReportController.GetInstitutionReport() -> IReportService.GetInstitutionReportListAsync().
        /// Validation Details: The query validator ran before the action.
        /// Business Logic: Delegates to the repository.
        /// Response Details: Success with a PagedResult of InstitutionReportResult; UnAuthorized; InternalServerError.
        /// </remarks>
        /// <param name="query">The paging, search, sort.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetInstitutionReportListAsync(ReportQueryDTO query);

        /// <summary>
        /// Returns one page of the postings of the pastor transfer report.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Pastor Transfer report.
        /// Request Flow: ReportController.GetPastorTransferReport() -> IReportService.GetPastorTransferReportListAsync().
        /// Validation Details: The query validator ran before the action.
        /// Business Logic: Delegates to the repository.
        /// Response Details: Success with a PagedResult of PastorTransferReportResult; UnAuthorized; InternalServerError.
        /// </remarks>
        /// <param name="query">The paging, search, sort and filters.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetPastorTransferReportListAsync(PastorTransferReportQueryDTO query);

        /// <summary>
        /// Returns the parishes of the Parish filter of the pastor transfer report.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Parish filter of the Pastor Transfer report.
        /// Request Flow: ReportController.GetPastorTransferReportOptions() -> IReportService.GetPastorTransferReportOptionsAsync().
        /// Validation Details: None.
        /// Business Logic: Delegates to the repository; the bounded list is returned whole.
        /// Response Details: Success with the parishes (id and "Name, City"); UnAuthorized; InternalServerError.
        /// </remarks>
        /// <returns>ResultArgs containing the parish options.</returns>
        Task<ResultArgs> GetPastorTransferReportOptionsAsync();

        #endregion GET Methods
    }
}
