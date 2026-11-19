namespace CatholicConnect.Donor.Infrastructure.Repositories.DonationReport
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IDonationReportRepository for the Donor microservice.
    /// Infrastructure Responsibility:
    /// - Runs Donor.usp_DonationReport_Manage through IDapperHandler with the names of Params; the organisation is the token's (the legacy report
    ///   routes took it from the query string, defect 1). Result set 1 Found, 2 the page, 3 TotalCount and TotalAmount.
    /// </summary>
    public class DonationReportRepository(IDapperHandler dapperHandler, UserContextData userContext): IDonationReportRepository
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of Event Based Donation report (or the export rows), or null when the event is not the organisation's.
        /// </summary>
        /// <remarks>
        /// Purpose: Event Based Donation report: the event donations grouped by event (and group), legacy: the members' donations to any organisation's events, defect 4.
        /// Request Flow: DonationReportService -> DonationReportRepository.GetEventBasedAsync() -> Donor.usp_DonationReport_Manage.
        /// Validation Details: None; EventBasedReportQueryDTOValidator ran before the action.
        /// Business Logic: Passes the token's organisation, the tab and the filters; an export reads page 1 with ReportLimits.ExportMaxRows.
        /// Repository Interaction: Donor.usp_DonationReport_Manage ActionId 1 (DefaultNumber.One) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A DonationPagedResult of EventBasedReportRowResult, or null when Found is 0.
        /// </remarks>
        /// <param name="query">The tab, the filters, paging, search and sort.</param>
        /// <param name="isExport">True for the export rows.</param>
        /// <returns>The page, or null.</returns>
        public async Task<DonationPagedResult<EventBasedReportRowResult>?> GetEventBasedAsync(EventBasedReportQueryDTO query, bool isExport)
        {
            ArgumentNullException.ThrowIfNull(query);
            int pageNumber = isExport ? Constant.Paging.DefaultPageNumber : query.PageNumber;
            int pageSize = isExport ? ReportLimits.ExportMaxRows : query.PageSize;
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.OrgId, userContext.OrganizationId, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.DonationReport.Kind, query.Kind, DbType.Int32);
            parameters.Add(Params.Common.DonorTypeId, query.DonorTypeId, DbType.Int32);
            parameters.Add(Params.Common.EventId, query.EventId, DbType.Int32);
            parameters.Add(Params.Common.EventStatusId, query.EventStatusId, DbType.Int32);
            parameters.Add(Params.Common.DateFrom, query.DateFrom?.Date, DbType.Date);
            parameters.Add(Params.Common.DateTo, query.DateTo?.Date, DbType.Date);
            parameters.Add(Params.Common.PageNumber, pageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, pageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, string.IsNullOrWhiteSpace(query.Search) ? null : query.Search.Trim(), DbType.String, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.AnsiString, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.SortDescending, query.SortDescending, DbType.Boolean);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.DonationReportManage, parameters, async grid =>
            {
                bool found = await grid.ReadSingleAsync<bool>();
                List<EventBasedReportRowResult> items = [.. await grid.ReadAsync<EventBasedReportRowResult>()];
                var total = await grid.ReadSingleAsync<DonationTotalResult>();
                return found ? new DonationPagedResult<EventBasedReportRowResult> { Items = items, TotalCount = total.TotalCount, TotalAmount = total.TotalAmount, PageNumber = pageNumber, PageSize = pageSize } : null;
            }, CommandType.StoredProcedure);
            return page;
        }

        /// <summary>
        /// Returns one page of Organization Based Donation report (or the export rows), or null when the category is not the organisation's.
        /// </summary>
        /// <remarks>
        /// Purpose: Organization Based Donation report: the organisation donations grouped by category (and group), legacy: every group of every organisation read, defect 4.
        /// Request Flow: DonationReportService -> DonationReportRepository.GetOrganizationBasedAsync() -> Donor.usp_DonationReport_Manage.
        /// Validation Details: None; OrganizationBasedReportQueryDTOValidator ran before the action.
        /// Business Logic: Passes the token's organisation, the tab and the filters; an export reads page 1 with ReportLimits.ExportMaxRows.
        /// Repository Interaction: Donor.usp_DonationReport_Manage ActionId 2 (DefaultNumber.Two) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A DonationPagedResult of OrganizationBasedReportRowResult, or null when Found is 0.
        /// </remarks>
        /// <param name="query">The tab, the filters, paging, search and sort.</param>
        /// <param name="isExport">True for the export rows.</param>
        /// <returns>The page, or null.</returns>
        public async Task<DonationPagedResult<OrganizationBasedReportRowResult>?> GetOrganizationBasedAsync(OrganizationBasedReportQueryDTO query, bool isExport)
        {
            ArgumentNullException.ThrowIfNull(query);
            int pageNumber = isExport ? Constant.Paging.DefaultPageNumber : query.PageNumber;
            int pageSize = isExport ? ReportLimits.ExportMaxRows : query.PageSize;
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Common.OrgId, userContext.OrganizationId, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.DonationReport.Kind, query.Kind, DbType.Int32);
            parameters.Add(Params.Common.DonorTypeId, query.DonorTypeId, DbType.Int32);
            parameters.Add(Params.Common.CategoryId, query.CategoryId, DbType.Int32);
            parameters.Add(Params.Common.DateFrom, query.DateFrom?.Date, DbType.Date);
            parameters.Add(Params.Common.DateTo, query.DateTo?.Date, DbType.Date);
            parameters.Add(Params.Common.PageNumber, pageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, pageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, string.IsNullOrWhiteSpace(query.Search) ? null : query.Search.Trim(), DbType.String, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.AnsiString, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.SortDescending, query.SortDescending, DbType.Boolean);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.DonationReportManage, parameters, async grid =>
            {
                bool found = await grid.ReadSingleAsync<bool>();
                List<OrganizationBasedReportRowResult> items = [.. await grid.ReadAsync<OrganizationBasedReportRowResult>()];
                var total = await grid.ReadSingleAsync<DonationTotalResult>();
                return found ? new DonationPagedResult<OrganizationBasedReportRowResult> { Items = items, TotalCount = total.TotalCount, TotalAmount = total.TotalAmount, PageNumber = pageNumber, PageSize = pageSize } : null;
            }, CommandType.StoredProcedure);
            return page;
        }

        /// <summary>
        /// Returns one page of Donation By Family (or the export rows), or null when the family group is not the organisation's.
        /// </summary>
        /// <remarks>
        /// Purpose: Donation By Family: the donations made as the group with the member's relation, legacy: the group's donations to any organisation, defect 4.
        /// Request Flow: DonationReportService -> DonationReportRepository.GetFamilyAsync() -> Donor.usp_DonationReport_Manage.
        /// Validation Details: None; FamilyReportQueryDTOValidator ran before the action.
        /// Business Logic: Passes the token's organisation, the tab and the filters; an export reads page 1 with ReportLimits.ExportMaxRows.
        /// Repository Interaction: Donor.usp_DonationReport_Manage ActionId 3 (DefaultNumber.Three) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A DonationPagedResult of FamilyReportRowResult, or null when Found is 0.
        /// </remarks>
        /// <param name="query">The tab, the filters, paging, search and sort.</param>
        /// <param name="isExport">True for the export rows.</param>
        /// <returns>The page, or null.</returns>
        public async Task<DonationPagedResult<FamilyReportRowResult>?> GetFamilyAsync(FamilyReportQueryDTO query, bool isExport)
        {
            ArgumentNullException.ThrowIfNull(query);
            int pageNumber = isExport ? Constant.Paging.DefaultPageNumber : query.PageNumber;
            int pageSize = isExport ? ReportLimits.ExportMaxRows : query.PageSize;
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Three, DbType.Int32);
            parameters.Add(Params.Common.OrgId, userContext.OrganizationId, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.DonationReport.Kind, query.Kind, DbType.Int32);
            parameters.Add(Params.Common.GroupId, query.GroupId, DbType.Int32);
            parameters.Add(Params.Common.DateFrom, query.DateFrom?.Date, DbType.Date);
            parameters.Add(Params.Common.DateTo, query.DateTo?.Date, DbType.Date);
            parameters.Add(Params.Common.PageNumber, pageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, pageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, string.IsNullOrWhiteSpace(query.Search) ? null : query.Search.Trim(), DbType.String, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.AnsiString, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.SortDescending, query.SortDescending, DbType.Boolean);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.DonationReportManage, parameters, async grid =>
            {
                bool found = await grid.ReadSingleAsync<bool>();
                List<FamilyReportRowResult> items = [.. await grid.ReadAsync<FamilyReportRowResult>()];
                var total = await grid.ReadSingleAsync<DonationTotalResult>();
                return found ? new DonationPagedResult<FamilyReportRowResult> { Items = items, TotalCount = total.TotalCount, TotalAmount = total.TotalAmount, PageNumber = pageNumber, PageSize = pageSize } : null;
            }, CommandType.StoredProcedure);
            return page;
        }

        /// <summary>
        /// Returns one page of Donation By Individuals (or the export rows), or null when the donor is not the organisation's.
        /// </summary>
        /// <remarks>
        /// Purpose: Donation By Individuals: the donor's donations, individual or as a group, legacy: his gifts to any organisation, defect 4.
        /// Request Flow: DonationReportService -> DonationReportRepository.GetIndividualAsync() -> Donor.usp_DonationReport_Manage.
        /// Validation Details: None; IndividualReportQueryDTOValidator ran before the action.
        /// Business Logic: Passes the token's organisation, the tab and the filters; an export reads page 1 with ReportLimits.ExportMaxRows.
        /// Repository Interaction: Donor.usp_DonationReport_Manage ActionId 4 (DefaultNumber.Four) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A DonationPagedResult of DonationReportRowResult, or null when Found is 0.
        /// </remarks>
        /// <param name="query">The tab, the filters, paging, search and sort.</param>
        /// <param name="isExport">True for the export rows.</param>
        /// <returns>The page, or null.</returns>
        public async Task<DonationPagedResult<DonationReportRowResult>?> GetIndividualAsync(IndividualReportQueryDTO query, bool isExport)
        {
            ArgumentNullException.ThrowIfNull(query);
            int pageNumber = isExport ? Constant.Paging.DefaultPageNumber : query.PageNumber;
            int pageSize = isExport ? ReportLimits.ExportMaxRows : query.PageSize;
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Four, DbType.Int32);
            parameters.Add(Params.Common.OrgId, userContext.OrganizationId, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.DonationReport.Kind, query.Kind, DbType.Int32);
            parameters.Add(Params.Common.DonorId, query.DonorId, DbType.Int32);
            parameters.Add(Params.Common.DateFrom, query.DateFrom?.Date, DbType.Date);
            parameters.Add(Params.Common.DateTo, query.DateTo?.Date, DbType.Date);
            parameters.Add(Params.Common.PageNumber, pageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, pageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, string.IsNullOrWhiteSpace(query.Search) ? null : query.Search.Trim(), DbType.String, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.AnsiString, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.SortDescending, query.SortDescending, DbType.Boolean);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.DonationReportManage, parameters, async grid =>
            {
                bool found = await grid.ReadSingleAsync<bool>();
                List<DonationReportRowResult> items = [.. await grid.ReadAsync<DonationReportRowResult>()];
                var total = await grid.ReadSingleAsync<DonationTotalResult>();
                return found ? new DonationPagedResult<DonationReportRowResult> { Items = items, TotalCount = total.TotalCount, TotalAmount = total.TotalAmount, PageNumber = pageNumber, PageSize = pageSize } : null;
            }, CommandType.StoredProcedure);
            return page;
        }

        #endregion GET Methods
    }
}
