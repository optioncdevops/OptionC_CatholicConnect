namespace CatholicConnect.Parish.Infrastructure.Repositories.Report
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IDirectoryReportRepository for the Parish microservice.
    /// Infrastructure Responsibility:
    /// - Calls Parish.usp_Report_Directory through IDapperHandler for the parish of UserContextData; only Result DTOs leave this layer.
    /// </summary>
    public class DirectoryReportRepository(IDapperHandler dapperHandler, UserContextData userContext): IDirectoryReportRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of a directory type of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Member Directory (feature 76), its print and its export.
        /// Request Flow: IDirectoryReportService.GetDirectoryAsync() (and Print, Export) -> IDirectoryReportRepository.GetDirectoryAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran (a known type).
        /// Business Logic: Active or inactive members, religious men or women, the clergy, or the families with their member counts; one row shape for all.
        /// Repository Interaction: Runs StoredProcedure.ReportDirectory with ActionId DefaultNumber.One through IDapperHandler.QueryMultipleAsync.
        /// Response Details: One page of rows and the total count.
        /// </remarks>
        /// <param name="query">The type, the paging, the search and the sort.</param>
        /// <returns>The page.</returns>
        public async Task<PagedResult<DirectoryEntryResult>> GetDirectoryAsync(DirectoryQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Report.DirectoryType, (byte)query.Type, DbType.Byte);
            ReportParameters.AddPaging(parameters, query);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.ReportDirectory, parameters, async grid => new PagedResult<DirectoryEntryResult>
            {
                Items = [.. await grid.ReadAsync<DirectoryEntryResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

        /// <summary>
        /// Reads a family of the signed-in user's parish with its live members.
        /// </summary>
        /// <remarks>
        /// Purpose: The family drill-down of the Member Directory (legacy `familymember/:familyId`, which read any parish's family).
        /// Request Flow: IDirectoryReportService.GetFamilyAsync() -> IDirectoryReportRepository.GetFamilyAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: A family of another parish, or a deleted one, is not found; the members are the live ones, the head first.
        /// Repository Interaction: Runs StoredProcedure.ReportDirectory with ActionId DefaultNumber.Two through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The family with its members, or null.
        /// </remarks>
        /// <param name="familyId">The family identifier.</param>
        /// <returns>The family, or null.</returns>
        public async Task<DirectoryFamilyResult?> GetFamilyAsync(int familyId)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Common.FamilyId, familyId, DbType.Int32);
            var family = await dapperHandler.QueryMultipleAsync(StoredProcedure.ReportDirectory, parameters, async grid =>
            {
                var head = await grid.ReadFirstOrDefaultAsync<DirectoryFamilyResult>();
                var members = await grid.ReadAsync<DirectoryFamilyMemberResult>();
                head?.Members = [.. members];
                return head;
            }, CommandType.StoredProcedure);
            return family;
        }

        #endregion GET Methods
    }
}
