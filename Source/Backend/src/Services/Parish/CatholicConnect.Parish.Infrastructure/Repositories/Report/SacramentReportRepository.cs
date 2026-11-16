namespace CatholicConnect.Parish.Infrastructure.Repositories.Report
{
    /// <summary>
    /// Dapper (SQL Server) implementation of ISacramentReportRepository for the Parish microservice.
    /// Infrastructure Responsibility:
    /// - Calls Parish.usp_Report_Sacrament through IDapperHandler for the parish of UserContextData; only Result DTOs leave this layer.
    /// </summary>
    public class SacramentReportRepository(IDapperHandler dapperHandler, UserContextData userContext): ISacramentReportRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the live baptism entries of the signed-in user's parish dated in the range.
        /// </summary>
        /// <remarks>
        /// Purpose: The Baptism Report (feature 79), its print and its export.
        /// Request Flow: ISacramentReportService.GetBaptismReportAsync() (and Print, Export) -> ISacramentReportRepository.GetBaptismReportAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran (both days given, the last not before the first).
        /// Business Logic: The entries of the token's parish only; sort code, name, baptismDate (default, oldest first), ministerName.
        /// Repository Interaction: Runs StoredProcedure.ReportSacrament with ActionId DefaultNumber.One through IDapperHandler.QueryMultipleAsync.
        /// Response Details: One page of rows and the total count.
        /// </remarks>
        /// <param name="query">The range, the paging, the search and the sort.</param>
        /// <returns>The page.</returns>
        public async Task<PagedResult<BaptismReportResult>> GetBaptismReportAsync(ReportRangeQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            ReportParameters.AddRange(parameters, query);
            ReportParameters.AddPaging(parameters, query);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.ReportSacrament, parameters, async grid => new PagedResult<BaptismReportResult>
            {
                Items = [.. await grid.ReadAsync<BaptismReportResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

        /// <summary>
        /// Reads one page of the live holy eucharist entries of the signed-in user's parish dated in the range.
        /// </summary>
        /// <remarks>
        /// Purpose: The Holy Eucharist Report (feature 80), its print and its export.
        /// Request Flow: ISacramentReportService.GetEucharistReportAsync() (and Print, Export) -> ISacramentReportRepository.GetEucharistReportAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran (both days given, the last not before the first).
        /// Business Logic: The entries of the token's parish only; sort code, name, eucharistDate (default, oldest first), ministerName.
        /// Repository Interaction: Runs StoredProcedure.ReportSacrament with ActionId DefaultNumber.Two through IDapperHandler.QueryMultipleAsync.
        /// Response Details: One page of rows and the total count.
        /// </remarks>
        /// <param name="query">The range, the paging, the search and the sort.</param>
        /// <returns>The page.</returns>
        public async Task<PagedResult<EucharistReportResult>> GetEucharistReportAsync(ReportRangeQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            ReportParameters.AddRange(parameters, query);
            ReportParameters.AddPaging(parameters, query);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.ReportSacrament, parameters, async grid => new PagedResult<EucharistReportResult>
            {
                Items = [.. await grid.ReadAsync<EucharistReportResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

        /// <summary>
        /// Reads one page of the live confirmation entries of the signed-in user's parish dated in the range.
        /// </summary>
        /// <remarks>
        /// Purpose: The Confirmation Report (feature 81), its print and its export.
        /// Request Flow: ISacramentReportService.GetConfirmationReportAsync() (and Print, Export) -> ISacramentReportRepository.GetConfirmationReportAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran (both days given, the last not before the first).
        /// Business Logic: The entries of the token's parish only; sort code, name, confirmationDate (default, oldest first), ministerName.
        /// Repository Interaction: Runs StoredProcedure.ReportSacrament with ActionId DefaultNumber.Three through IDapperHandler.QueryMultipleAsync.
        /// Response Details: One page of rows and the total count.
        /// </remarks>
        /// <param name="query">The range, the paging, the search and the sort.</param>
        /// <returns>The page.</returns>
        public async Task<PagedResult<ConfirmationReportResult>> GetConfirmationReportAsync(ReportRangeQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Three, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            ReportParameters.AddRange(parameters, query);
            ReportParameters.AddPaging(parameters, query);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.ReportSacrament, parameters, async grid => new PagedResult<ConfirmationReportResult>
            {
                Items = [.. await grid.ReadAsync<ConfirmationReportResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

        /// <summary>
        /// Reads one page of the live matrimony entries of the signed-in user's parish dated in the range.
        /// </summary>
        /// <remarks>
        /// Purpose: The Matrimony Report (feature 82), its print and its export.
        /// Request Flow: ISacramentReportService.GetMatrimonyReportAsync() (and Print, Export) -> ISacramentReportRepository.GetMatrimonyReportAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran (both days given, the last not before the first).
        /// Business Logic: The entries of the token's parish only; sort code, groomName, brideName, marriageDate (default, oldest first), ministerName.
        /// Repository Interaction: Runs StoredProcedure.ReportSacrament with ActionId DefaultNumber.Four through IDapperHandler.QueryMultipleAsync.
        /// Response Details: One page of rows and the total count.
        /// </remarks>
        /// <param name="query">The range, the paging, the search and the sort.</param>
        /// <returns>The page.</returns>
        public async Task<PagedResult<MatrimonyReportResult>> GetMatrimonyReportAsync(ReportRangeQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Four, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            ReportParameters.AddRange(parameters, query);
            ReportParameters.AddPaging(parameters, query);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.ReportSacrament, parameters, async grid => new PagedResult<MatrimonyReportResult>
            {
                Items = [.. await grid.ReadAsync<MatrimonyReportResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

        /// <summary>
        /// Reads one page of the live bereavement and funeral entries of the signed-in user's parish dated in the range.
        /// </summary>
        /// <remarks>
        /// Purpose: The Bereavement And Funeral Report (feature 83), its print and its export.
        /// Request Flow: ISacramentReportService.GetFuneralReportAsync() (and Print, Export) -> ISacramentReportRepository.GetFuneralReportAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran (both days given, the last not before the first).
        /// Business Logic: The entries of the token's parish only; sort code, name, dateOfDeath (default, oldest first), burialDate, ministerName.
        /// Repository Interaction: Runs StoredProcedure.ReportSacrament with ActionId DefaultNumber.Five through IDapperHandler.QueryMultipleAsync.
        /// Response Details: One page of rows and the total count.
        /// </remarks>
        /// <param name="query">The range, the paging, the search and the sort.</param>
        /// <returns>The page.</returns>
        public async Task<PagedResult<FuneralReportResult>> GetFuneralReportAsync(ReportRangeQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Five, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            ReportParameters.AddRange(parameters, query);
            ReportParameters.AddPaging(parameters, query);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.ReportSacrament, parameters, async grid => new PagedResult<FuneralReportResult>
            {
                Items = [.. await grid.ReadAsync<FuneralReportResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

        #endregion GET Methods
    }
}
