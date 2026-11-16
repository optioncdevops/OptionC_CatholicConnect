namespace CatholicConnect.Diocese.Infrastructure.Repositories.Report
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IReportRepository for the Diocese microservice.
    /// Infrastructure Responsibility:
    /// - Calls Diocese.usp_Report_Manage through IDapperHandler, limited to UserContextData.DioceseId; only Result DTOs leave this layer. Nothing is written anywhere.
    /// </summary>
    public class ReportRepository(IDapperHandler dapperHandler, UserContextData userContext): IReportRepository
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
        public async Task<PagedResult<DirectoryParishResult>> GetDirectoryParishListAsync(ReportQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = ReportParameters.ForPage(query, (int)DefaultNumber.One, userContext);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.ReportManage, parameters, async grid => new PagedResult<DirectoryParishResult>
            {
                Items = [.. await grid.ReadAsync<DirectoryParishResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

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
        public async Task<PagedResult<DirectoryMissionParishResult>> GetDirectoryMissionParishListAsync(ReportQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = ReportParameters.ForPage(query, (int)DefaultNumber.Two, userContext);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.ReportManage, parameters, async grid => new PagedResult<DirectoryMissionParishResult>
            {
                Items = [.. await grid.ReadAsync<DirectoryMissionParishResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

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
        public async Task<PagedResult<DirectoryAssociationResult>> GetDirectoryAssociationListAsync(ReportQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = ReportParameters.ForPage(query, (int)DefaultNumber.Three, userContext);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.ReportManage, parameters, async grid => new PagedResult<DirectoryAssociationResult>
            {
                Items = [.. await grid.ReadAsync<DirectoryAssociationResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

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
        public async Task<PagedResult<DirectoryCommunityResult>> GetDirectoryCommunityListAsync(ReportQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = ReportParameters.ForPage(query, (int)DefaultNumber.Four, userContext);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.ReportManage, parameters, async grid => new PagedResult<DirectoryCommunityResult>
            {
                Items = [.. await grid.ReadAsync<DirectoryCommunityResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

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
        public async Task<PagedResult<InstituteReportResult>> GetInstituteReportListAsync(ReportQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = ReportParameters.ForPage(query, (int)DefaultNumber.Five, userContext);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.ReportManage, parameters, async grid => new PagedResult<InstituteReportResult>
            {
                Items = [.. await grid.ReadAsync<InstituteReportResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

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
        public async Task<PagedResult<InstituteMemberReportResult>> GetInstituteMemberReportListAsync(InstituteMemberReportQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = ReportParameters.ForPage(query, (int)DefaultNumber.Six, userContext);
            parameters.Add(Params.Report.InstituteId, query.InstituteId, DbType.Int32);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.ReportManage, parameters, async grid => new PagedResult<InstituteMemberReportResult>
            {
                Items = [.. await grid.ReadAsync<InstituteMemberReportResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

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
        public async Task<PagedResult<InstitutionReportResult>> GetInstitutionReportListAsync(ReportQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = ReportParameters.ForPage(query, (int)DefaultNumber.Seven, userContext);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.ReportManage, parameters, async grid => new PagedResult<InstitutionReportResult>
            {
                Items = [.. await grid.ReadAsync<InstitutionReportResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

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
        public async Task<PagedResult<PastorTransferReportResult>> GetPastorTransferReportListAsync(PastorTransferReportQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = ReportParameters.ForPage(query, (int)DefaultNumber.Eight, userContext);
            parameters.Add(Params.Common.ParishId, query.ParishId, DbType.Int32);
            parameters.Add(Params.Common.FromDate, query.FromDate, DbType.Date);
            parameters.Add(Params.Common.ToDate, query.ToDate, DbType.Date);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.ReportManage, parameters, async grid => new PagedResult<PastorTransferReportResult>
            {
                Items = [.. await grid.ReadAsync<PastorTransferReportResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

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
        public async Task<List<ReportParishOptionResult>> GetPastorTransferReportOptionsAsync()
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Nine, DbType.Int32);
            parameters.Add(Params.Common.DioceseId, userContext.DioceseId, DbType.Int32);
            var options = await dapperHandler.QueryAsync<ReportParishOptionResult>(StoredProcedure.ReportManage, parameters, CommandType.StoredProcedure);
            return [.. options];
        }

        #endregion GET Methods
    }
}
