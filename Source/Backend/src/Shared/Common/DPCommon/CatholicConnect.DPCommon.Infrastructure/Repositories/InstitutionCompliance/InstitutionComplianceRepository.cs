namespace CatholicConnect.DPCommon.Infrastructure.Repositories.InstitutionCompliance
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IInstitutionComplianceRepository for the DPCommon library (Safe Environment Compliance report, Institutions phase IN5).
    /// Infrastructure Responsibility:
    /// - Calls dbo.usp_InstitutionCompliance_Get through IDapperHandler; the scope (diocese, parish, congregation, province, house) comes from UserContextData, never from the
    ///   request, as in InstitutionReportRepository.
    /// </summary>
    public class InstitutionComplianceRepository(IDapperHandler dapperHandler, UserContextData userContext): IInstitutionComplianceRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the report.
        /// </summary>
        /// <remarks>
        /// Purpose: The Safe Environment Compliance report page.
        /// Request Flow: InstitutionComplianceService.GetReportAsync() -> InstitutionComplianceRepository.GetReportAsync() -> SQL Server.
        /// Validation Details: InstitutionComplianceQueryDTOValidator ran before the action.
        /// Business Logic: The scope of the token (Scope); the filters, search, sort and paging are applied in the procedure.
        /// Repository Interaction: Runs StoredProcedure.InstitutionComplianceGet with ActionId DefaultNumber.One through IDapperHandler.QueryMultipleAsync (the page, then the count).
        /// Response Details: The page with the total count.
        /// </remarks>
        /// <param name="query">The paging, search, sort and filters.</param>
        /// <returns>The page with the total count.</returns>
        public async Task<PagedResult<InstitutionComplianceRowResult>> GetReportAsync(InstitutionComplianceQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = Scope(DefaultNumber.One);
            parameters.Add(Params.Common.SponsorKind, query.SponsorKind, DbType.Byte);
            parameters.Add(Params.Common.InstitutionTypeId, query.InstitutionTypeId, DbType.Int32);
            parameters.Add(Params.InstitutionCompliance.ComplianceStatus, query.ComplianceStatus, DbType.Byte);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.String, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.SortDescending, query.SortDescending, DbType.Boolean);
            return await dapperHandler.QueryMultipleAsync(StoredProcedure.InstitutionComplianceGet, parameters, async grid => new PagedResult<InstitutionComplianceRowResult> { Items = [.. await grid.ReadAsync<InstitutionComplianceRowResult>()], TotalCount = await grid.ReadSingleAsync<int>(), PageNumber = query.PageNumber, PageSize = query.PageSize }, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Reads the totals of the caller's whole scope.
        /// </summary>
        /// <remarks>
        /// Purpose: The totals above the Safe Environment Compliance report.
        /// Request Flow: InstitutionComplianceService.GetSummaryAsync() -> InstitutionComplianceRepository.GetSummaryAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The scope of the token, no filter.
        /// Repository Interaction: Runs StoredProcedure.InstitutionComplianceGet with ActionId DefaultNumber.Two through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The totals (zeros when the procedure answers no row).
        /// </remarks>
        /// <returns>The totals.</returns>
        public async Task<InstitutionComplianceSummaryResult> GetSummaryAsync()
        {
            return await dapperHandler.QueryFirstOrDefaultAsync<InstitutionComplianceSummaryResult>(StoredProcedure.InstitutionComplianceGet, Scope(DefaultNumber.Two), CommandType.StoredProcedure) ?? new InstitutionComplianceSummaryResult();
        }

        #endregion GET Methods

        #region Helpers

        /// <summary>
        /// Builds the ActionId and the scope parameters of the token, as InstitutionReportRepository.Scope (the rule of dbo.usp_Institution_Manage v3).
        /// </summary>
        /// <param name="action">The ActionId.</param>
        /// <returns>The parameters.</returns>
        public DynamicParameters Scope(DefaultNumber action)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)action, DbType.Int32);
            parameters.Add(Params.Common.DioceseId, ConversionHelper.ToPositiveIdOrNull(userContext.DioceseId), DbType.Int32);
            parameters.Add(Params.Common.ParishId, ConversionHelper.ToPositiveIdOrNull(userContext.ParishId), DbType.Int32);
            parameters.Add(Params.Common.CongregationId, ConversionHelper.ToPositiveIdOrNull(userContext.CongregationId), DbType.Int32);
            parameters.Add(Params.Common.ProvinceId, ConversionHelper.ToPositiveIdOrNull(userContext.ProvinceId), DbType.Int32);
            parameters.Add(Params.Common.HouseId, ConversionHelper.ToPositiveIdOrNull(userContext.HouseId), DbType.Int32);
            return parameters;
        }

        #endregion Helpers
    }
}
