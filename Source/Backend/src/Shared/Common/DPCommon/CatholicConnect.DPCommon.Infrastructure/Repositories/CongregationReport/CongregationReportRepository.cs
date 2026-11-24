namespace CatholicConnect.DPCommon.Infrastructure.Repositories.CongregationReport
{
    /// <summary>
    /// Dapper (SQL Server) implementation of ICongregationReportRepository for the DPCommon library (Diocese and Congregation services).
    /// Infrastructure Responsibility:
    /// - Calls dbo.usp_CongregationReport_Get through IDapperHandler with the scope of the token (UserContextData): the diocese for the Diocese methods, the congregation, province and
    ///   house for the Portal methods; only Result DTOs leave this layer. Nothing is written.
    /// </summary>
    public class CongregationReportRepository(IDapperHandler dapperHandler, UserContextData userContext): ICongregationReportRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the summary report of the signed-in user's diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: The Summary tab of the Congregation Report.
        /// Request Flow: CongregationReportService.GetSummaryListAsync() -> CongregationReportRepository.GetSummaryListAsync() -> SQL Server.
        /// Validation Details: None; CongregationSummaryQueryDTOValidator ran before the action.
        /// Business Logic: The diocese of the token, the type, presence and presence status filters as given.
        /// Repository Interaction: Runs StoredProcedure.CongregationReportGet with ActionId DefaultNumber.One through IDapperHandler.QueryMultipleAsync (the page, then the total count).
        /// Response Details: A PagedResult of CongregationSummaryResult.
        /// </remarks>
        /// <param name="query">The paging, search, sort and filters.</param>
        /// <returns>The page and the total count.</returns>
        public async Task<PagedResult<CongregationSummaryResult>> GetSummaryListAsync(CongregationSummaryQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = CongregationReportParameters.ForDiocese(query, (int)DefaultNumber.One, userContext);
            parameters.Add(Params.Common.Status, query.Status, DbType.Byte);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.CongregationReportGet, parameters, async grid => new PagedResult<CongregationSummaryResult>
            {
                Items = [.. await grid.ReadAsync<CongregationSummaryResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

        /// <summary>
        /// Reads one page of the members of the signed-in user's diocese who are away now or overdue.
        /// </summary>
        /// <remarks>
        /// Purpose: The Away &amp; Overdue tab of the Congregation Report.
        /// Request Flow: CongregationReportService.GetAwayMemberListAsync() -> CongregationReportRepository.GetAwayMemberListAsync() -> SQL Server.
        /// Validation Details: None; CongregationAwayQueryDTOValidator ran before the action.
        /// Business Logic: The diocese of the token, the type, presence, status and abroad filters as given.
        /// Repository Interaction: Runs StoredProcedure.CongregationReportGet with ActionId DefaultNumber.Two through IDapperHandler.QueryMultipleAsync (the page, then the total count).
        /// Response Details: A PagedResult of CongregationAwayMemberResult.
        /// </remarks>
        /// <param name="query">The paging, search, sort and filters.</param>
        /// <returns>The page and the total count.</returns>
        public async Task<PagedResult<CongregationAwayMemberResult>> GetAwayMemberListAsync(CongregationAwayQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = CongregationReportParameters.ForDiocese(query, (int)DefaultNumber.Two, userContext);
            parameters.Add(Params.Common.Status, query.Status, DbType.Byte);
            parameters.Add(Params.CongregationReport.IsAbroad, query.IsAbroad, DbType.Boolean);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.CongregationReportGet, parameters, async grid => new PagedResult<CongregationAwayMemberResult>
            {
                Items = [.. await grid.ReadAsync<CongregationAwayMemberResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

        /// <summary>
        /// Reads one page of the temporary assignments of the signed-in user's diocese that end within the window or are overdue.
        /// </summary>
        /// <remarks>
        /// Purpose: The Assignments Ending tab of the Congregation Report.
        /// Request Flow: CongregationReportService.GetAssignmentEndingListAsync() -> CongregationReportRepository.GetAssignmentEndingListAsync() -> SQL Server.
        /// Validation Details: None; CongregationAssignmentEndingQueryDTOValidator ran before the action.
        /// Business Logic: The diocese of the token, the type, presence, status and window as given.
        /// Repository Interaction: Runs StoredProcedure.CongregationReportGet with ActionId DefaultNumber.Three through IDapperHandler.QueryMultipleAsync (the page, then the total count).
        /// Response Details: A PagedResult of CongregationAssignmentEndingResult.
        /// </remarks>
        /// <param name="query">The paging, search, sort, status and window.</param>
        /// <returns>The page and the total count.</returns>
        public async Task<PagedResult<CongregationAssignmentEndingResult>> GetAssignmentEndingListAsync(CongregationAssignmentEndingQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = CongregationReportParameters.ForDiocese(query, (int)DefaultNumber.Three, userContext);
            parameters.Add(Params.Common.Status, query.Status, DbType.Byte);
            parameters.Add(Params.CongregationReport.Days, query.Days, DbType.Int32);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.CongregationReportGet, parameters, async grid => new PagedResult<CongregationAssignmentEndingResult>
            {
                Items = [.. await grid.ReadAsync<CongregationAssignmentEndingResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

        /// <summary>
        /// Reads one page of the houses of the congregations of the signed-in user's diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: The Houses tab of the Congregation Report.
        /// Request Flow: CongregationReportService.GetHouseListAsync() -> CongregationReportRepository.GetHouseListAsync() -> SQL Server.
        /// Validation Details: None; CongregationPlaceQueryDTOValidator ran before the action.
        /// Business Logic: The diocese of the token, the type, presence and active filters as given.
        /// Repository Interaction: Runs StoredProcedure.CongregationReportGet with ActionId DefaultNumber.Four through IDapperHandler.QueryMultipleAsync (the page, then the total count).
        /// Response Details: A PagedResult of CongregationHouseReportResult.
        /// </remarks>
        /// <param name="query">The paging, search, sort and filters.</param>
        /// <returns>The page and the total count.</returns>
        public async Task<PagedResult<CongregationHouseReportResult>> GetHouseListAsync(CongregationPlaceQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = CongregationReportParameters.ForDiocese(query, (int)DefaultNumber.Four, userContext);
            parameters.Add(Params.Common.IsActive, query.IsActive, DbType.Boolean);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.CongregationReportGet, parameters, async grid => new PagedResult<CongregationHouseReportResult>
            {
                Items = [.. await grid.ReadAsync<CongregationHouseReportResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

        /// <summary>
        /// Reads one page of the works of the congregations of the signed-in user's diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: The Works tab of the Congregation Report.
        /// Request Flow: CongregationReportService.GetWorkListAsync() -> CongregationReportRepository.GetWorkListAsync() -> SQL Server.
        /// Validation Details: None; CongregationPlaceQueryDTOValidator ran before the action.
        /// Business Logic: The diocese of the token, the type, presence and active filters as given.
        /// Repository Interaction: Runs StoredProcedure.CongregationReportGet with ActionId DefaultNumber.Five through IDapperHandler.QueryMultipleAsync (the page, then the total count).
        /// Response Details: A PagedResult of CongregationWorkReportResult.
        /// </remarks>
        /// <param name="query">The paging, search, sort and filters.</param>
        /// <returns>The page and the total count.</returns>
        public async Task<PagedResult<CongregationWorkReportResult>> GetWorkListAsync(CongregationPlaceQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = CongregationReportParameters.ForDiocese(query, (int)DefaultNumber.Five, userContext);
            parameters.Add(Params.Common.IsActive, query.IsActive, DbType.Boolean);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.CongregationReportGet, parameters, async grid => new PagedResult<CongregationWorkReportResult>
            {
                Items = [.. await grid.ReadAsync<CongregationWorkReportResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

        /// <summary>
        /// Reads one page of the summary report in the scope of the signed-in Congregation portal account.
        /// </summary>
        /// <remarks>
        /// Purpose: The summary report of the Congregation portal.
        /// Request Flow: PortalReportService.GetSummaryListAsync() -> CongregationReportRepository.GetPortalSummaryListAsync() -> SQL Server.
        /// Validation Details: None; PortalSummaryQueryDTOValidator ran before the action.
        /// Business Logic: The congregation, province and house of the token; the presence and presence status filters as given.
        /// Repository Interaction: Runs StoredProcedure.CongregationReportGet with ActionId DefaultNumber.One through IDapperHandler.QueryMultipleAsync (the page, then the total count).
        /// Response Details: A PagedResult of CongregationSummaryResult.
        /// </remarks>
        /// <param name="query">The paging, search, sort and filters.</param>
        /// <returns>The page and the total count.</returns>
        public async Task<PagedResult<CongregationSummaryResult>> GetPortalSummaryListAsync(CongregationSummaryQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = CongregationReportParameters.ForPortal(query, (int)DefaultNumber.One, userContext);
            parameters.Add(Params.Common.Status, query.Status, DbType.Byte);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.CongregationReportGet, parameters, async grid => new PagedResult<CongregationSummaryResult>
            {
                Items = [.. await grid.ReadAsync<CongregationSummaryResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

        /// <summary>
        /// Reads one page of the members away now or overdue in the scope of the signed-in Congregation portal account.
        /// </summary>
        /// <remarks>
        /// Purpose: The away members report of the Congregation portal.
        /// Request Flow: PortalReportService.GetAwayMemberListAsync() -> CongregationReportRepository.GetPortalAwayMemberListAsync() -> SQL Server.
        /// Validation Details: None; PortalAwayQueryDTOValidator ran before the action.
        /// Business Logic: The congregation, province and house of the token; the presence, status and abroad filters as given.
        /// Repository Interaction: Runs StoredProcedure.CongregationReportGet with ActionId DefaultNumber.Two through IDapperHandler.QueryMultipleAsync (the page, then the total count).
        /// Response Details: A PagedResult of CongregationAwayMemberResult.
        /// </remarks>
        /// <param name="query">The paging, search, sort and filters.</param>
        /// <returns>The page and the total count.</returns>
        public async Task<PagedResult<CongregationAwayMemberResult>> GetPortalAwayMemberListAsync(CongregationAwayQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = CongregationReportParameters.ForPortal(query, (int)DefaultNumber.Two, userContext);
            parameters.Add(Params.Common.Status, query.Status, DbType.Byte);
            parameters.Add(Params.CongregationReport.IsAbroad, query.IsAbroad, DbType.Boolean);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.CongregationReportGet, parameters, async grid => new PagedResult<CongregationAwayMemberResult>
            {
                Items = [.. await grid.ReadAsync<CongregationAwayMemberResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

        /// <summary>
        /// Reads one page of the temporary assignments ending or overdue in the scope of the signed-in Congregation portal account.
        /// </summary>
        /// <remarks>
        /// Purpose: The assignments ending report of the Congregation portal.
        /// Request Flow: PortalReportService.GetAssignmentEndingListAsync() -> CongregationReportRepository.GetPortalAssignmentEndingListAsync() -> SQL Server.
        /// Validation Details: None; PortalAssignmentEndingQueryDTOValidator ran before the action.
        /// Business Logic: The congregation, province and house of the token; the presence, status and window as given.
        /// Repository Interaction: Runs StoredProcedure.CongregationReportGet with ActionId DefaultNumber.Three through IDapperHandler.QueryMultipleAsync (the page, then the total count).
        /// Response Details: A PagedResult of CongregationAssignmentEndingResult.
        /// </remarks>
        /// <param name="query">The paging, search, sort, status and window.</param>
        /// <returns>The page and the total count.</returns>
        public async Task<PagedResult<CongregationAssignmentEndingResult>> GetPortalAssignmentEndingListAsync(CongregationAssignmentEndingQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = CongregationReportParameters.ForPortal(query, (int)DefaultNumber.Three, userContext);
            parameters.Add(Params.Common.Status, query.Status, DbType.Byte);
            parameters.Add(Params.CongregationReport.Days, query.Days, DbType.Int32);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.CongregationReportGet, parameters, async grid => new PagedResult<CongregationAssignmentEndingResult>
            {
                Items = [.. await grid.ReadAsync<CongregationAssignmentEndingResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

        #endregion GET Methods
    }
}
