namespace CatholicConnect.Diocese.Infrastructure.Interfaces.Report
{
    /// <summary>
    /// Repository interface for the general reports of the Diocese microservice (the directory, the institute report and the pastor transfer report).
    /// Repository Responsibility:
    /// - Declares the Diocese.usp_Report_Manage calls used by ReportService; the diocese comes from UserContextData, never from a request.
    /// </summary>
    public interface IReportRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the parishes of the directory.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Parishes tab of the Directory report.
        /// Request Flow: IReportService.GetDirectoryParishListAsync() -> IReportRepository.GetDirectoryParishListAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: Passes the paging, the search and the sort as given and the diocese of the token; sort columns: name (default), code, city, vicariate.
        /// Repository Interaction: Runs StoredProcedure.ReportManage with ActionId DefaultNumber.One through IDapperHandler.QueryMultipleAsync (the page, then the total count).
        /// Response Details: A PagedResult of DirectoryParishResult.
        /// </remarks>
        /// <param name="query">The paging, search, sort.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<DirectoryParishResult>> GetDirectoryParishListAsync(ReportQueryDTO query);

        /// <summary>
        /// Reads one page of the mission parishes of the directory.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Mission Parishes tab of the Directory report.
        /// Request Flow: IReportService.GetDirectoryMissionParishListAsync() -> IReportRepository.GetDirectoryMissionParishListAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: Passes the paging, the search and the sort as given and the diocese of the token; sort columns: name (default), parish, city.
        /// Repository Interaction: Runs StoredProcedure.ReportManage with ActionId DefaultNumber.Two through IDapperHandler.QueryMultipleAsync (the page, then the total count).
        /// Response Details: A PagedResult of DirectoryMissionParishResult.
        /// </remarks>
        /// <param name="query">The paging, search, sort.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<DirectoryMissionParishResult>> GetDirectoryMissionParishListAsync(ReportQueryDTO query);

        /// <summary>
        /// Reads one page of the active associations of the directory.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Associations tab of the Directory report.
        /// Request Flow: IReportService.GetDirectoryAssociationListAsync() -> IReportRepository.GetDirectoryAssociationListAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: Passes the paging, the search and the sort as given and the diocese of the token; sort columns: name (default).
        /// Repository Interaction: Runs StoredProcedure.ReportManage with ActionId DefaultNumber.Three through IDapperHandler.QueryMultipleAsync (the page, then the total count).
        /// Response Details: A PagedResult of DirectoryAssociationResult.
        /// </remarks>
        /// <param name="query">The paging, search, sort.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<DirectoryAssociationResult>> GetDirectoryAssociationListAsync(ReportQueryDTO query);

        /// <summary>
        /// Reads one page of the active communities of the directory.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Communities tab of the Directory report.
        /// Request Flow: IReportService.GetDirectoryCommunityListAsync() -> IReportRepository.GetDirectoryCommunityListAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: Passes the paging, the search and the sort as given and the diocese of the token; sort columns: name (default).
        /// Repository Interaction: Runs StoredProcedure.ReportManage with ActionId DefaultNumber.Four through IDapperHandler.QueryMultipleAsync (the page, then the total count).
        /// Response Details: A PagedResult of DirectoryCommunityResult.
        /// </remarks>
        /// <param name="query">The paging, search, sort.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<DirectoryCommunityResult>> GetDirectoryCommunityListAsync(ReportQueryDTO query);

        /// <summary>
        /// Reads one page of the institutes of the report.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Institutes tab of the Institute report.
        /// Request Flow: IReportService.GetInstituteReportListAsync() -> IReportRepository.GetInstituteReportListAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: Passes the paging, the search and the sort as given and the diocese of the token; sort columns: name (default), code, manageBy, isActive.
        /// Repository Interaction: Runs StoredProcedure.ReportManage with ActionId DefaultNumber.Five through IDapperHandler.QueryMultipleAsync (the page, then the total count).
        /// Response Details: A PagedResult of InstituteReportResult.
        /// </remarks>
        /// <param name="query">The paging, search, sort.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<InstituteReportResult>> GetInstituteReportListAsync(ReportQueryDTO query);

        /// <summary>
        /// Reads one page of the institute members of the report.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Members tab of the Institute report.
        /// Request Flow: IReportService.GetInstituteMemberReportListAsync() -> IReportRepository.GetInstituteMemberReportListAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: Passes the paging, the search and the sort as given and the diocese of the token; sort columns: name (default), institute.
        /// Repository Interaction: Runs StoredProcedure.ReportManage with ActionId DefaultNumber.Six through IDapperHandler.QueryMultipleAsync (the page, then the total count).
        /// Response Details: A PagedResult of InstituteMemberReportResult.
        /// </remarks>
        /// <param name="query">The paging, search, sort and filters.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<InstituteMemberReportResult>> GetInstituteMemberReportListAsync(InstituteMemberReportQueryDTO query);

        /// <summary>
        /// Reads one page of the institutions of the report.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Institutions tab of the Institute report.
        /// Request Flow: IReportService.GetInstitutionReportListAsync() -> IReportRepository.GetInstitutionReportListAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: Passes the paging, the search and the sort as given and the diocese of the token; sort columns: name (default), parish.
        /// Repository Interaction: Runs StoredProcedure.ReportManage with ActionId DefaultNumber.Seven through IDapperHandler.QueryMultipleAsync (the page, then the total count).
        /// Response Details: A PagedResult of InstitutionReportResult.
        /// </remarks>
        /// <param name="query">The paging, search, sort.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<InstitutionReportResult>> GetInstitutionReportListAsync(ReportQueryDTO query);

        /// <summary>
        /// Reads one page of the postings of the pastor transfer report.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Pastor Transfer report.
        /// Request Flow: IReportService.GetPastorTransferReportListAsync() -> IReportRepository.GetPastorTransferReportListAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: Passes the paging, the search and the sort as given and the diocese of the token; sort columns: dateFrom (default, newest first), pastor, role, parish, dateTo.
        /// Repository Interaction: Runs StoredProcedure.ReportManage with ActionId DefaultNumber.Eight through IDapperHandler.QueryMultipleAsync (the page, then the total count).
        /// Response Details: A PagedResult of PastorTransferReportResult.
        /// </remarks>
        /// <param name="query">The paging, search, sort and filters.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<PastorTransferReportResult>> GetPastorTransferReportListAsync(PastorTransferReportQueryDTO query);

        /// <summary>
        /// Reads the parishes of the Parish filter of the pastor transfer report.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Parish filter of the Pastor Transfer report.
        /// Request Flow: IReportService.GetPastorTransferReportOptionsAsync() -> IReportRepository.GetPastorTransferReportOptionsAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Passes the diocese of the token; the list is the diocese's main parishes by name (the same bounded list the Pastor Transfer page uses) and is returned whole.
        /// Repository Interaction: Runs StoredProcedure.ReportManage with ActionId DefaultNumber.Nine through IDapperHandler.QueryAsync.
        /// Response Details: The parishes as id and "Name, City".
        /// </remarks>
        /// <returns>The parish options.</returns>
        Task<List<ReportParishOptionResult>> GetPastorTransferReportOptionsAsync();

        #endregion GET Methods
    }
}
