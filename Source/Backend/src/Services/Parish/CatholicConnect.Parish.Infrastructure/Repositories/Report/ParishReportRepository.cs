namespace CatholicConnect.Parish.Infrastructure.Repositories.Report
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IParishReportRepository for the Parish microservice.
    /// Infrastructure Responsibility:
    /// - Calls Parish.usp_Report_FamilyStatistics and Parish.usp_Report_Ministry through IDapperHandler for the parish of UserContextData; only Result DTOs leave
    ///   this layer.
    /// </summary>
    public class ParishReportRepository(IDapperHandler dapperHandler, UserContextData userContext): IParishReportRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads the lists of the family statistics filters of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Year and Parish Or Mission Parish selects of the Family Statistics (feature 73).
        /// Request Flow: IParishReportService.GetFamilyStatisticsOptionsAsync() -> IParishReportRepository.GetFamilyStatisticsOptionsAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The years run from the earliest of the parish's start date, establishment date and first family registration to this year; the parish
        /// comes before its mission parishes.
        /// Repository Interaction: Runs StoredProcedure.ReportFamilyStatistics with ActionId DefaultNumber.One through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The years, latest first, and the churches.
        /// </remarks>
        /// <returns>The lists.</returns>
        public async Task<FamilyStatisticsOptionsResult> GetFamilyStatisticsOptionsAsync()
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            var options = await dapperHandler.QueryMultipleAsync(StoredProcedure.ReportFamilyStatistics, parameters, async grid => new FamilyStatisticsOptionsResult
            {
                Years = [.. await grid.ReadAsync<int>()],
                Churches = [.. await grid.ReadAsync<LookupResult>()]
            }, CommandType.StoredProcedure);
            return options;
        }

        /// <summary>
        /// Reads the family statistics of a year of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Family Statistics (feature 73), its print and its export.
        /// Request Flow: IParishReportService.GetFamilyStatisticsAsync() (and Print, Export) -> IParishReportRepository.GetFamilyStatisticsAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran (the year in range).
        /// Business Logic: One row per month that has started: new, active at the month's end, made inactive, deleted and transferred families; the church
        /// narrows the families to the parish's own or to one mission parish.
        /// Repository Interaction: Runs StoredProcedure.ReportFamilyStatistics with ActionId DefaultNumber.Two through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The church name and the months, or null when the church is not of the parish.
        /// </remarks>
        /// <param name="query">The year and the church.</param>
        /// <returns>The statistics, or null.</returns>
        public async Task<FamilyStatisticsResult?> GetFamilyStatisticsAsync(FamilyStatisticsQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Report.Year, query.Year, DbType.Int32);
            parameters.Add(Params.Report.ChurchId, query.ChurchId, DbType.Int32);
            var statistics = await dapperHandler.QueryMultipleAsync(StoredProcedure.ReportFamilyStatistics, parameters, async grid =>
            {
                var church = await grid.ReadFirstOrDefaultAsync<FamilyStatisticsResult>();
                var months = await grid.ReadAsync<FamilyStatisticsMonthResult>();
                if (church is not null)
                {
                    church.Year = query.Year;
                    church.Months = [.. months];
                }

                return church;
            }, CommandType.StoredProcedure);
            return statistics;
        }

        /// <summary>
        /// Reads the live ministries of a kind of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Ministry select of the ministry members report (feature 95).
        /// Request Flow: IParishReportService.GetMinistryOptionsAsync() (and the print and export filter line) -> IParishReportRepository.GetMinistryOptionsAsync() -> SQL Server.
        /// Validation Details: None; the kind is the enum of the request.
        /// Business Logic: The live ministries of the kind, by name.
        /// Repository Interaction: Runs StoredProcedure.ReportMinistry with ActionId DefaultNumber.One through IDapperHandler.QueryAsync.
        /// Response Details: The ministries (identifier and name).
        /// </remarks>
        /// <param name="kind">The ministry kind.</param>
        /// <returns>The ministries.</returns>
        public async Task<List<LookupResult>> GetMinistryOptionsAsync(MinistryKind kind)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Ministry.Kind, (byte)kind, DbType.Byte);
            var ministries = await dapperHandler.QueryAsync<LookupResult>(StoredProcedure.ReportMinistry, parameters, CommandType.StoredProcedure);
            return [.. ministries];
        }

        /// <summary>
        /// Reads one page of the members of the ministries of a kind of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The ministry members report (feature 95, the legacy "Tags"), its print and its export.
        /// Request Flow: IParishReportService.GetMinistryMembersAsync() (and Print, Export) -> IParishReportRepository.GetMinistryMembersAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: The live members of the live ministries of the kind, every ministry or one; a ministry of another parish lists nothing.
        /// Repository Interaction: Runs StoredProcedure.ReportMinistry with ActionId DefaultNumber.Two through IDapperHandler.QueryMultipleAsync.
        /// Response Details: One page of rows and the total count.
        /// </remarks>
        /// <param name="query">The kind, the ministry, the paging, the search and the sort.</param>
        /// <returns>The page.</returns>
        public async Task<PagedResult<MinistryMemberReportResult>> GetMinistryMembersAsync(MinistryMemberReportQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Ministry.Kind, (byte)query.Kind, DbType.Byte);
            parameters.Add(Params.Ministry.MinistryId, query.MinistryId, DbType.Int32);
            ReportParameters.AddPaging(parameters, query);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.ReportMinistry, parameters, async grid => new PagedResult<MinistryMemberReportResult>
            {
                Items = [.. await grid.ReadAsync<MinistryMemberReportResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

        /// <summary>
        /// Reads one page of the ministries of the signed-in user's parish with their heads.
        /// </summary>
        /// <remarks>
        /// Purpose: The Parish Ministries report (feature 97), its print and its export.
        /// Request Flow: IParishReportService.GetMinistriesAsync() (and Print, Export) -> IParishReportRepository.GetMinistriesAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: The live ministries of one kind or of every kind, with the active directors, the status and the active member count.
        /// Repository Interaction: Runs StoredProcedure.ReportMinistry with ActionId DefaultNumber.Three through IDapperHandler.QueryMultipleAsync.
        /// Response Details: One page of rows and the total count.
        /// </remarks>
        /// <param name="query">The kind, the paging, the search and the sort.</param>
        /// <returns>The page.</returns>
        public async Task<PagedResult<MinistryReportResult>> GetMinistriesAsync(MinistryReportQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Three, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Ministry.Kind, query.Kind is null ? null : (byte)query.Kind, DbType.Byte);
            ReportParameters.AddPaging(parameters, query);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.ReportMinistry, parameters, async grid => new PagedResult<MinistryReportResult>
            {
                Items = [.. await grid.ReadAsync<MinistryReportResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

        #endregion GET Methods
    }
}
