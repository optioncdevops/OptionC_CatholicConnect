namespace CatholicConnect.Donor.Infrastructure.Repositories.GroupReport
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IGroupReportRepository for the Donor microservice.
    /// Infrastructure Responsibility:
    /// - Runs Donor.usp_GroupReport_Manage through IDapperHandler with the names of Params; the organisation is the token's (legacy
    ///   getgroupreport-details took it from the query string and listed other organisations' groups, defects 1 and 4).
    /// </summary>
    public class GroupReportRepository(IDapperHandler dapperHandler, UserContextData userContext): IGroupReportRepository
    {
        #region GET Methods

        /// <summary>
        /// Returns the groups of the report picker.
        /// </summary>
        /// <remarks>
        /// Purpose: The Group filter (legacy: groups with a member among the organisation's donors, any organisation's, defect 4).
        /// Request Flow: GroupReportService -> GroupReportRepository.GetGroupsAsync() -> Donor.usp_GroupReport_Manage.
        /// Validation Details: None.
        /// Business Logic: Passes the token's organisation.
        /// Repository Interaction: Donor.usp_GroupReport_Manage ActionId 1 (DefaultNumber.One).
        /// Response Details: The groups by name.
        /// </remarks>
        /// <returns>The groups.</returns>
        public async Task<List<GroupReportPickerResult>> GetGroupsAsync()
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.OrgId, userContext.OrganizationId, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            var rows = await dapperHandler.QueryAsync<GroupReportPickerResult>(StoredProcedure.GroupReportManage, parameters, CommandType.StoredProcedure);
            return [.. rows];
        }

        /// <summary>
        /// Returns one page of the Donor Groups report (or the export rows), or null when the group is not one of the picker's.
        /// </summary>
        /// <remarks>
        /// Purpose: The Donor Groups report and its export (legacy: no paging, defect 8).
        /// Request Flow: GroupReportService -> GroupReportRepository.GetListAsync() -> Donor.usp_GroupReport_Manage.
        /// Validation Details: None; GroupReportQueryDTOValidator ran before the action.
        /// Business Logic: Result set 1 Found, 2 the page, 3 TotalCount; an export reads page 1 with ReportLimits.ExportMaxRows.
        /// Repository Interaction: Donor.usp_GroupReport_Manage ActionId 2 (DefaultNumber.Two) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of GroupReportRowResult, or null when Found is 0.
        /// </remarks>
        /// <param name="query">The group, paging, search and sort.</param>
        /// <param name="isExport">True for the export rows.</param>
        /// <returns>The page, or null.</returns>
        public async Task<PagedResult<GroupReportRowResult>?> GetListAsync(GroupReportQueryDTO query, bool isExport)
        {
            ArgumentNullException.ThrowIfNull(query);
            int pageNumber = isExport ? Constant.Paging.DefaultPageNumber : query.PageNumber;
            int pageSize = isExport ? ReportLimits.ExportMaxRows : query.PageSize;
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Common.OrgId, userContext.OrganizationId, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.GroupId, query.GroupId, DbType.Int32);
            parameters.Add(Params.Common.PageNumber, pageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, pageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, string.IsNullOrWhiteSpace(query.Search) ? null : query.Search.Trim(), DbType.String, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.AnsiString, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.SortDescending, query.SortDescending, DbType.Boolean);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.GroupReportManage, parameters, async grid =>
            {
                bool found = await grid.ReadSingleAsync<bool>();
                List<GroupReportRowResult> items = [.. await grid.ReadAsync<GroupReportRowResult>()];
                int total = await grid.ReadSingleAsync<int>();
                return found ? new PagedResult<GroupReportRowResult> { Items = items, TotalCount = total, PageNumber = pageNumber, PageSize = pageSize } : null;
            }, CommandType.StoredProcedure);
            return page;
        }

        #endregion GET Methods
    }
}
