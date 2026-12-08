namespace CatholicConnect.ParishAcutis.Infrastructure.Repositories.Institution
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IInstitutionRepository for the ParishAcutis microservice.
    /// Infrastructure Responsibility:
    /// - Calls ParishAcutis.usp_Institution_Get (actions 1 to 4) through IDapperHandler; read only; only Result DTOs leave this layer.
    /// </summary>
    public class InstitutionRepository(IDapperHandler dapperHandler): IInstitutionRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the institutions of every diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Institutions list of the Acutis portal.
        /// Request Flow: IInstitutionService.GetInstitutionListAsync() -> IInstitutionRepository.GetInstitutionListAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: Passes paging, search, sort and the diocese, owner kind, type and status filters as given (no diocese = every diocese); page and total count in one round trip.
        /// Repository Interaction: Runs StoredProcedure.InstitutionGet with ActionId DefaultNumber.One (list) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of InstitutionListResult.
        /// </remarks>
        /// <param name="query">Paging, search, sort and filter values.</param>
        /// <returns>The page and the total count.</returns>
        public async Task<PagedResult<InstitutionListResult>> GetInstitutionListAsync(InstitutionQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.DioceseId, query.DioceseId, DbType.Int32);
            parameters.Add(Params.Institution.SponsorKind, query.SponsorKind, DbType.Byte);
            parameters.Add(Params.Institution.InstitutionTypeId, query.InstitutionTypeId, DbType.Int32);
            parameters.Add(Params.Common.IsActive, query.IsActive, DbType.Boolean);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.String, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.SortDescending, query.SortDescending, DbType.Boolean);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.InstitutionGet, parameters, async grid => new PagedResult<InstitutionListResult>
            {
                Items = [.. await grid.ReadAsync<InstitutionListResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

        /// <summary>
        /// Reads one institution and its open supporting parishes.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the read-only details page.
        /// Request Flow: IInstitutionService.GetInstitutionByIdAsync() -> IInstitutionRepository.GetInstitutionByIdAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: No diocese scope (the platform admin reads every diocese); an unknown or deleted institution gives null.
        /// Repository Interaction: Runs StoredProcedure.InstitutionGet with ActionId DefaultNumber.Two (get) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The institution and its supporting parishes, or null.
        /// </remarks>
        /// <param name="id">The institution identifier.</param>
        /// <returns>The details or null.</returns>
        public async Task<InstitutionViewResult?> GetInstitutionByIdAsync(int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            var detail = await dapperHandler.QueryMultipleAsync<InstitutionViewResult?>(StoredProcedure.InstitutionGet, parameters, async grid =>
            {
                var institution = await grid.ReadFirstOrDefaultAsync<InstitutionDetailResult>();
                var parishes = await grid.ReadAsync<InstitutionSupportingParishResult>();
                return institution is null ? null : new InstitutionViewResult { Institution = institution, SupportingParishes = [.. parishes] };
            }, CommandType.StoredProcedure);
            return detail;
        }

        /// <summary>
        /// Reads the filter choices of the list: dioceses, institution types, owner kinds.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the filters of the Institutions list.
        /// Request Flow: IInstitutionService.GetInstitutionOptionsAsync() -> IInstitutionRepository.GetInstitutionOptionsAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The live dioceses, the active types, the four owner kinds.
        /// Repository Interaction: Runs StoredProcedure.InstitutionGet with ActionId DefaultNumber.Three (options) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: An InstitutionOptionsResult.
        /// </remarks>
        /// <returns>The filter choices.</returns>
        public async Task<InstitutionOptionsResult> GetInstitutionOptionsAsync()
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Three, DbType.Int32);
            var options = await dapperHandler.QueryMultipleAsync(StoredProcedure.InstitutionGet, parameters, async grid => new InstitutionOptionsResult
            {
                Dioceses = [.. await grid.ReadAsync<InstitutionOptionResult>()],
                InstitutionTypes = [.. await grid.ReadAsync<InstitutionOptionResult>()],
                OwnerKinds = [.. await grid.ReadAsync<InstitutionOptionResult>()]
            }, CommandType.StoredProcedure);
            return options;
        }

        /// <summary>
        /// Reads the dashboard figures of the register across every diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Institutions card of the Acutis dashboard.
        /// Request Flow: IInstitutionService.GetInstitutionSummaryAsync() -> IInstitutionRepository.GetInstitutionSummaryAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Totals, the count per owner kind and the InstitutionLimits.SummaryTopDioceseCount dioceses with the most institutions.
        /// Repository Interaction: Runs StoredProcedure.InstitutionGet with ActionId DefaultNumber.Four (summary) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: An InstitutionSummaryResult.
        /// </remarks>
        /// <returns>The dashboard figures.</returns>
        public async Task<InstitutionSummaryResult> GetInstitutionSummaryAsync()
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Four, DbType.Int32);
            parameters.Add(Params.Institution.TopCount, InstitutionLimits.SummaryTopDioceseCount, DbType.Int32);
            var summary = await dapperHandler.QueryMultipleAsync(StoredProcedure.InstitutionGet, parameters, async grid =>
            {
                var totals = await grid.ReadSingleAsync<InstitutionTotalsResult>();
                var kinds = await grid.ReadAsync<InstitutionOwnerKindCountResult>();
                var dioceses = await grid.ReadAsync<InstitutionDioceseCountResult>();
                return new InstitutionSummaryResult
                {
                    TotalCount = totals.TotalCount,
                    ActiveCount = totals.ActiveCount,
                    ClosedCount = totals.ClosedCount,
                    DioceseCount = totals.DioceseCount,
                    OwnerKinds = [.. kinds],
                    TopDioceses = [.. dioceses]
                };
            }, CommandType.StoredProcedure);
            return summary;
        }

        #endregion GET Methods
    }
}
