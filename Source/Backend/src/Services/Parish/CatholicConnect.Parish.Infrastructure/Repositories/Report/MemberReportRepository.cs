namespace CatholicConnect.Parish.Infrastructure.Repositories.Report
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IMemberReportRepository for the Parish microservice.
    /// Infrastructure Responsibility:
    /// - Calls Parish.usp_Report_Member through IDapperHandler for the parish of UserContextData; only Result DTOs leave this layer.
    /// </summary>
    public class MemberReportRepository(IDapperHandler dapperHandler, UserContextData userContext): IMemberReportRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the active members of the signed-in user's parish whose birthday falls in the range.
        /// </summary>
        /// <remarks>
        /// Purpose: The Birthday Report (feature 72), its print and its export.
        /// Request Flow: IMemberReportService.GetBirthdaysAsync() (and Print, Export) -> IMemberReportRepository.GetBirthdaysAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran (both days given, the last not before the first).
        /// Business Logic: The month and day are compared, so the range may cross the new year; a range of a year or more lists every active member.
        /// Repository Interaction: Runs StoredProcedure.ReportMember with ActionId DefaultNumber.One through IDapperHandler.QueryMultipleAsync.
        /// Response Details: One page of rows and the total count.
        /// </remarks>
        /// <param name="query">The range, the paging, the search and the sort.</param>
        /// <returns>The page.</returns>
        public async Task<PagedResult<MemberReportRowResult>> GetBirthdaysAsync(ReportRangeQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            ReportParameters.AddRange(parameters, query);
            ReportParameters.AddPaging(parameters, query);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.ReportMember, parameters, async grid => new PagedResult<MemberReportRowResult>
            {
                Items = [.. await grid.ReadAsync<MemberReportRowResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

        /// <summary>
        /// Reads one page of the members of the signed-in user's parish added in the range.
        /// </summary>
        /// <remarks>
        /// Purpose: The Member Statistics report (feature 74), its print and its export.
        /// Request Flow: IMemberReportService.GetRegisteredMembersAsync() (and Print, Export) -> IMemberReportRepository.GetRegisteredMembersAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: The live members (not archived) whose row was added on the days of the range, latest first by default.
        /// Repository Interaction: Runs StoredProcedure.ReportMember with ActionId DefaultNumber.Two through IDapperHandler.QueryMultipleAsync.
        /// Response Details: One page of rows and the total count.
        /// </remarks>
        /// <param name="query">The range, the paging, the search and the sort.</param>
        /// <returns>The page.</returns>
        public async Task<PagedResult<MemberListReportResult>> GetRegisteredMembersAsync(ReportRangeQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            ReportParameters.AddRange(parameters, query);
            ReportParameters.AddPaging(parameters, query);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.ReportMember, parameters, async grid => new PagedResult<MemberListReportResult>
            {
                Items = [.. await grid.ReadAsync<MemberListReportResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

        /// <summary>
        /// Reads one page of the parish member report of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Parish Member report (feature 96), its print and its export.
        /// Request Flow: IMemberReportService.GetParishMembersAsync() (and Print, Export) -> IMemberReportRepository.GetParishMembersAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: Every filter is optional; a null one is not applied (the legacy sent "all genders" as male).
        /// Repository Interaction: Runs StoredProcedure.ReportMember with ActionId DefaultNumber.Three through IDapperHandler.QueryMultipleAsync.
        /// Response Details: One page of rows and the total count.
        /// </remarks>
        /// <param name="query">The filters, the paging, the search and the sort.</param>
        /// <returns>The page.</returns>
        public async Task<PagedResult<MemberListReportResult>> GetParishMembersAsync(ParishMemberReportQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Three, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            ReportParameters.AddRange(parameters, query);
            parameters.Add(Params.Report.BirthFromDate, query.BirthFromDate, DbType.Date);
            parameters.Add(Params.Report.BirthToDate, query.BirthToDate, DbType.Date);
            parameters.Add(Params.Member.Gender, query.Gender, DbType.Byte);
            parameters.Add(Params.Member.MaritalStatus, query.MaritalStatus, DbType.Byte);
            ReportParameters.AddPaging(parameters, query);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.ReportMember, parameters, async grid => new PagedResult<MemberListReportResult>
            {
                Items = [.. await grid.ReadAsync<MemberListReportResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

        /// <summary>
        /// Reads one page of the notes of the members of the signed-in user's parish dated in the range.
        /// </summary>
        /// <remarks>
        /// Purpose: The Member Notes report (feature 77), its print and its export.
        /// Request Flow: IMemberReportService.GetMemberNotesAsync() (and Print, Export) -> IMemberReportRepository.GetMemberNotesAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: The live notes of the live members; the search also matches the note title; latest note first by default.
        /// Repository Interaction: Runs StoredProcedure.ReportMember with ActionId DefaultNumber.Four through IDapperHandler.QueryMultipleAsync.
        /// Response Details: One page of rows and the total count.
        /// </remarks>
        /// <param name="query">The range, the paging, the search and the sort.</param>
        /// <returns>The page.</returns>
        public async Task<PagedResult<MemberNoteReportResult>> GetMemberNotesAsync(ReportRangeQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Four, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            ReportParameters.AddRange(parameters, query);
            ReportParameters.AddPaging(parameters, query);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.ReportMember, parameters, async grid => new PagedResult<MemberNoteReportResult>
            {
                Items = [.. await grid.ReadAsync<MemberNoteReportResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

        #endregion GET Methods
    }
}
