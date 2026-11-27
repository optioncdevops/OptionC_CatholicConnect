namespace CatholicConnect.Donor.Infrastructure.Repositories.DonorReport
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IDonorReportRepository for the Donor microservice.
    /// Infrastructure Responsibility:
    /// - Runs Donor.usp_DonorReport_Manage through IDapperHandler with the names of Params; the organisation is the token's (legacy
    ///   getdonor-report and get-top-donor-details took it from the query string, defect 1).
    /// </summary>
    public class DonorReportRepository(IDapperHandler dapperHandler, UserContextData userContext): IDonorReportRepository
    {
        #region GET Methods

        /// <summary>
        /// Returns the bounds of the Donor List range filters.
        /// </summary>
        /// <remarks>
        /// Purpose: The Donated Events Count, Funds Donated and Donor's Association options (legacy Onlyfilters 1).
        /// Request Flow: DonorReportService -> DonorReportRepository.GetFiltersAsync() -> Donor.usp_DonorReport_Manage.
        /// Validation Details: None.
        /// Business Logic: Passes the token's organisation.
        /// Repository Interaction: Donor.usp_DonorReport_Manage ActionId 1 (DefaultNumber.One).
        /// Response Details: The bounds.
        /// </remarks>
        /// <returns>The bounds.</returns>
        public async Task<DonorReportFilterResult> GetFiltersAsync()
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.OrgId, userContext.OrganizationId, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            var bounds = await dapperHandler.QueryFirstOrDefaultAsync<DonorReportFilterResult>(StoredProcedure.DonorReportManage, parameters, CommandType.StoredProcedure);
            return bounds ?? new DonorReportFilterResult();
        }

        /// <summary>
        /// Returns one page of the Donor List (or the export rows) with the count and the funds total.
        /// </summary>
        /// <remarks>
        /// Purpose: The Donor List report and its export (legacy: the whole set to the browser, CASE filters, defect 8).
        /// Request Flow: DonorReportService -> DonorReportRepository.GetListAsync() -> Donor.usp_DonorReport_Manage.
        /// Validation Details: None; DonorReportQueryDTOValidator ran before the action.
        /// Business Logic: Donor Status 0 / 1 becomes @IsDeleted; an export reads page 1 with ReportLimits.ExportMaxRows.
        /// Repository Interaction: Donor.usp_DonorReport_Manage ActionId 2 (DefaultNumber.Two) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A DonationPagedResult of DonorReportRowResult (TotalAmount = the sum of Funds Donated).
        /// </remarks>
        /// <param name="query">Paging, search, sort and the filters.</param>
        /// <param name="isExport">True for the export rows.</param>
        /// <returns>The page.</returns>
        public async Task<DonationPagedResult<DonorReportRowResult>> GetListAsync(DonorReportQueryDTO query, bool isExport)
        {
            ArgumentNullException.ThrowIfNull(query);
            int pageNumber = isExport ? Constant.Paging.DefaultPageNumber : query.PageNumber;
            int pageSize = isExport ? ReportLimits.ExportMaxRows : query.PageSize;
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Common.OrgId, userContext.OrganizationId, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.DonorReport.StateId, query.StateId, DbType.Int32);
            parameters.Add(Params.DonorReport.IsDeleted, query.DonorStatus.HasValue ? query.DonorStatus.Value == ReportLimits.DonorStatusInactive : null, DbType.Boolean);
            parameters.Add(Params.DonorReport.EventsFrom, query.EventsFrom, DbType.Int32);
            parameters.Add(Params.DonorReport.EventsTo, query.EventsTo, DbType.Int32);
            parameters.Add(Params.DonorReport.AmountFrom, query.AmountFrom, DbType.Decimal);
            parameters.Add(Params.DonorReport.AmountTo, query.AmountTo, DbType.Decimal);
            parameters.Add(Params.DonorReport.AssociationYears, query.AssociationYears, DbType.Int32);
            parameters.Add(Params.Common.DateFrom, query.DateFrom?.Date, DbType.Date);
            parameters.Add(Params.Common.DateTo, query.DateTo?.Date, DbType.Date);
            parameters.Add(Params.Common.PageNumber, pageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, pageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, string.IsNullOrWhiteSpace(query.Search) ? null : query.Search.Trim(), DbType.String, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.AnsiString, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.SortDescending, query.SortDescending, DbType.Boolean);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.DonorReportManage, parameters, async grid =>
            {
                List<DonorReportRowResult> items = [.. await grid.ReadAsync<DonorReportRowResult>()];
                var total = await grid.ReadSingleAsync<DonationTotalResult>();
                return new DonationPagedResult<DonorReportRowResult> { Items = items, TotalCount = total.TotalCount, TotalAmount = total.TotalAmount, PageNumber = pageNumber, PageSize = pageSize };
            }, CommandType.StoredProcedure);
            return page;
        }

        /// <summary>
        /// Returns one page of the Top Donor List (or the export rows) with the count and the two totals.
        /// </summary>
        /// <remarks>
        /// Purpose: The Top Donor List and its export (legacy: every donor to the browser, re-sorted there, defect 6).
        /// Request Flow: DonorReportService -> DonorReportRepository.GetTopDonorsAsync() -> Donor.usp_DonorReport_Manage.
        /// Validation Details: None; TopDonorQueryDTOValidator ran before the action.
        /// Business Logic: An export reads page 1 with ReportLimits.ExportMaxRows.
        /// Repository Interaction: Donor.usp_DonorReport_Manage ActionId 3 (DefaultNumber.Three) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A TopDonorPagedResult.
        /// </remarks>
        /// <param name="query">Paging, search and sort.</param>
        /// <param name="isExport">True for the export rows.</param>
        /// <returns>The page.</returns>
        public async Task<TopDonorPagedResult> GetTopDonorsAsync(TopDonorQueryDTO query, bool isExport)
        {
            ArgumentNullException.ThrowIfNull(query);
            int pageNumber = isExport ? Constant.Paging.DefaultPageNumber : query.PageNumber;
            int pageSize = isExport ? ReportLimits.ExportMaxRows : query.PageSize;
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Three, DbType.Int32);
            parameters.Add(Params.Common.OrgId, userContext.OrganizationId, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.PageNumber, pageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, pageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, string.IsNullOrWhiteSpace(query.Search) ? null : query.Search.Trim(), DbType.String, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.AnsiString, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.SortDescending, query.SortDescending, DbType.Boolean);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.DonorReportManage, parameters, async grid =>
            {
                List<TopDonorResult> items = [.. await grid.ReadAsync<TopDonorResult>()];
                var total = await grid.ReadSingleAsync<TopDonorTotalResult>();
                return new TopDonorPagedResult { Items = items, TotalCount = total.TotalCount, TotalFunds = total.TotalFunds, TotalGifts = total.TotalGifts, PageNumber = pageNumber, PageSize = pageSize };
            }, CommandType.StoredProcedure);
            return page;
        }

        #endregion GET Methods
    }
}
