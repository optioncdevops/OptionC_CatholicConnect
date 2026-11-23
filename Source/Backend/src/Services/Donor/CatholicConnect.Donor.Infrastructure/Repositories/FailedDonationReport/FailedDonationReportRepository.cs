namespace CatholicConnect.Donor.Infrastructure.Repositories.FailedDonationReport
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IFailedDonationReportRepository for the Donor microservice.
    /// Infrastructure Responsibility:
    /// - Runs Donor.usp_FailedDonationReport_Manage through IDapperHandler with the names of Params; the organisation is the token's (legacy
    ///   get-faileddonation-report and get-failed-cheque took it from the query string, defect 1).
    /// </summary>
    public class FailedDonationReportRepository(IDapperHandler dapperHandler, UserContextData userContext): IFailedDonationReportRepository
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the Online Donations or Check Donations tab (or the export rows) with the count and the Grand Total.
        /// </summary>
        /// <remarks>
        /// Purpose: The Failed Donations report and its export (owner Q2: the legacy online rule, completed and neither Funded nor Pending).
        /// Request Flow: FailedDonationReportService -> FailedDonationReportRepository.GetListAsync() -> Donor.usp_FailedDonationReport_Manage.
        /// Validation Details: None; FailedDonationReportQueryDTOValidator ran before the action.
        /// Business Logic: ListKind 2 (Check Donations) is ActionId 2 (DefaultNumber.Two), else ActionId 1 (DefaultNumber.One); an export reads
        /// page 1 with ReportLimits.ExportMaxRows.
        /// Repository Interaction: Donor.usp_FailedDonationReport_Manage ActionId 1 or 2 through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A DonationPagedResult of FailedDonationReportRowResult (TotalAmount = Grand Total).
        /// </remarks>
        /// <param name="query">The tab, the dates, paging, search and sort.</param>
        /// <param name="isExport">True for the export rows.</param>
        /// <returns>The page.</returns>
        public async Task<DonationPagedResult<FailedDonationReportRowResult>> GetListAsync(FailedDonationReportQueryDTO query, bool isExport)
        {
            ArgumentNullException.ThrowIfNull(query);
            int pageNumber = isExport ? Constant.Paging.DefaultPageNumber : query.PageNumber;
            int pageSize = isExport ? ReportLimits.ExportMaxRows : query.PageSize;
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, query.ListKind == ReportLimits.ListCheque ? (int)DefaultNumber.Two : (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.OrgId, userContext.OrganizationId, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.DateFrom, query.DateFrom?.Date, DbType.Date);
            parameters.Add(Params.Common.DateTo, query.DateTo?.Date, DbType.Date);
            parameters.Add(Params.Common.PageNumber, pageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, pageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, string.IsNullOrWhiteSpace(query.Search) ? null : query.Search.Trim(), DbType.String, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.AnsiString, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.SortDescending, query.SortDescending, DbType.Boolean);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.FailedDonationReportManage, parameters, async grid =>
            {
                List<FailedDonationReportRowResult> items = [.. await grid.ReadAsync<FailedDonationReportRowResult>()];
                var total = await grid.ReadSingleAsync<DonationTotalResult>();
                return new DonationPagedResult<FailedDonationReportRowResult> { Items = items, TotalCount = total.TotalCount, TotalAmount = total.TotalAmount, PageNumber = pageNumber, PageSize = pageSize };
            }, CommandType.StoredProcedure);
            return page;
        }

        #endregion GET Methods
    }
}
