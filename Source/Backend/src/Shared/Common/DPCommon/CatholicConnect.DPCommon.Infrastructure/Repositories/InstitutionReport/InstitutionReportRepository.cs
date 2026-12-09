namespace CatholicConnect.DPCommon.Infrastructure.Repositories.InstitutionReport
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IInstitutionReportRepository for the DPCommon library (Diocese, Parish and Congregation services, Institutions phase IN4).
    /// Infrastructure Responsibility:
    /// - Calls dbo.usp_InstitutionReport_Get through IDapperHandler with the scope of the token (UserContextData); only Result DTOs leave this layer. Nothing is written.
    /// </summary>
    public class InstitutionReportRepository(IDapperHandler dapperHandler, UserContextData userContext): IInstitutionReportRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the Institutions report in the signed-in user's scope.
        /// </summary>
        /// <remarks>
        /// Purpose: The Institutions report page of the Diocese, Parish and Congregation portals.
        /// Request Flow: InstitutionReportService.GetReportAsync() -> InstitutionReportRepository.GetReportAsync() -> SQL Server.
        /// Validation Details: None; InstitutionReportQueryDTOValidator ran before the action.
        /// Business Logic: The scope of the token, the owner kind, type, located-in parish, status and parish relation filters as given.
        /// Repository Interaction: Runs StoredProcedure.InstitutionReportGet with ActionId DefaultNumber.One through IDapperHandler.QueryMultipleAsync (the page, then the total count).
        /// Response Details: A PagedResult of InstitutionReportRowResult.
        /// </remarks>
        /// <param name="query">The paging, search, sort and filters.</param>
        /// <returns>The page and the total count.</returns>
        public async Task<PagedResult<InstitutionReportRowResult>> GetReportAsync(InstitutionReportQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = Scope(DefaultNumber.One);
            parameters.Add(Params.Common.SponsorKind, query.SponsorKind, DbType.Byte);
            parameters.Add(Params.Common.InstitutionTypeId, query.InstitutionTypeId, DbType.Int32);
            parameters.Add(Params.Common.LocatedInParishId, query.LocatedInParishId, DbType.Int32);
            parameters.Add(Params.Common.IsActive, query.IsActive, DbType.Boolean);
            parameters.Add(Params.Common.ParishRelation, query.ParishRelation, DbType.Byte);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.String, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.SortDescending, query.SortDescending, DbType.Boolean);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.InstitutionReportGet, parameters, async grid => new PagedResult<InstitutionReportRowResult>
            {
                Items = [.. await grid.ReadAsync<InstitutionReportRowResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

        /// <summary>
        /// Reads the counts of the Institutions card of the dashboard in the signed-in user's scope.
        /// </summary>
        /// <remarks>
        /// Purpose: The Institutions card of the Diocese, Parish and Congregation dashboards.
        /// Request Flow: InstitutionReportService.GetSummaryAsync() -> InstitutionReportRepository.GetSummaryAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The whole scope of the token, no filter.
        /// Repository Interaction: Runs StoredProcedure.InstitutionReportGet with ActionId DefaultNumber.Two through IDapperHandler.QueryMultipleAsync (the counts, then the types).
        /// Response Details: An InstitutionReportSummaryResult.
        /// </remarks>
        /// <returns>The counts and the types.</returns>
        public async Task<InstitutionReportSummaryResult> GetSummaryAsync()
        {
            var summary = await dapperHandler.QueryMultipleAsync(StoredProcedure.InstitutionReportGet, Scope(DefaultNumber.Two), async grid =>
            {
                var counts = await grid.ReadSingleAsync<InstitutionReportSummaryResult>();
                counts.Types = [.. await grid.ReadAsync<InstitutionReportTypeCountResult>()];
                return counts;
            }, CommandType.StoredProcedure);
            return summary;
        }

        #endregion GET Methods

        #region Helpers

        /// <summary>
        /// Starts the parameter set of a call: the action and the portal of the signed-in user (the diocese; the parish on the Parish portal; the congregation, province and
        /// house on the Congregation portal), all from the token.
        /// </summary>
        /// <param name="action">The action.</param>
        /// <returns>The parameter set.</returns>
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
