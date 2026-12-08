namespace CatholicConnect.Seminary.Infrastructure.Repositories.Seminarian
{
    /// <summary>
    /// Dapper (SQL Server) implementation of ISeminarianRepository for the Seminary microservice.
    /// Infrastructure Responsibility:
    /// - Calls Seminary.usp_Seminarian_Manage through IDapperHandler with the seminary and the caller of the token (UserContextData); only Result DTOs leave this layer.
    /// </summary>
    public class SeminarianRepository(IDapperHandler dapperHandler, UserContextData userContext): ISeminarianRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the seminarians the caller may see.
        /// </summary>
        /// <remarks>
        /// Purpose: The Seminarians list.
        /// Request Flow: SeminarianService.GetListAsync() -> SeminarianRepository.GetListAsync() -> SQL Server.
        /// Validation Details: SeminarianQueryDTOValidator ran before the action.
        /// Business Logic: The caller (who sees whom) and the seminary come from the token; the page values and the filters are passed as given.
        /// Repository Interaction: Runs StoredProcedure.SeminarianManage with ActionId DefaultNumber.One through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The page and the total count.
        /// </remarks>
        /// <param name="query">The paging, search, sort and filters.</param>
        /// <returns>The page.</returns>
        public async Task<PagedResult<SeminarianListResult>> GetListAsync(SeminarianQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.SeminaryId, userContext.SeminaryId, DbType.Int32);
            parameters.Add(Params.Common.Status, query.Status, DbType.Byte);
            parameters.Add(Params.Common.StageId, query.StageId, DbType.Byte);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.String, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.SortDescending, query.SortDescending, DbType.Boolean);
            return await dapperHandler.QueryMultipleAsync(StoredProcedure.SeminarianManage, parameters, async grid => new PagedResult<SeminarianListResult> { Items = [.. await grid.ReadAsync<SeminarianListResult>()], TotalCount = await grid.ReadSingleAsync<int>(), PageNumber = query.PageNumber, PageSize = query.PageSize }, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Reads the profile of one seminarian of the entered seminary.
        /// </summary>
        /// <remarks>
        /// Purpose: The profile page.
        /// Request Flow: SeminarianService.GetByIdAsync() -> SeminarianRepository.GetByIdAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: An empty first result set means not in the seminary (null); Access 0 is the only result set of a refusal, so the other grids are read only when the caller has access.
        /// Repository Interaction: Runs StoredProcedure.SeminarianManage with ActionId DefaultNumber.Two through IDapperHandler.QueryMultipleAsync (five result sets).
        /// Response Details: The profile, or null.
        /// </remarks>
        /// <param name="id">The seminarian.</param>
        /// <returns>The profile, or null.</returns>
        public async Task<SeminarianDetailResult?> GetByIdAsync(int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.SeminaryId, userContext.SeminaryId, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            return await dapperHandler.QueryMultipleAsync(StoredProcedure.SeminarianManage, parameters, async grid => await grid.ReadFirstOrDefaultAsync<SeminarianProfileResult>() is not { } profile ? null : profile.Access == SeminarianLimits.AccessNone ? new SeminarianDetailResult { Profile = profile } : new SeminarianDetailResult { Profile = profile, StageHistory = [.. await grid.ReadAsync<StageHistoryResult>()], Documents = [.. await grid.ReadAsync<SeminarianDocumentResult>()], History = [.. await grid.ReadAsync<SeminarianHistoryResult>()], Transition = await grid.ReadFirstOrDefaultAsync<MinorTransitionResult>() }, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Reads the lists of the Seminarians pages.
        /// </summary>
        /// <remarks>
        /// Purpose: The filters and the Change Status form.
        /// Request Flow: SeminarianService.GetLookupsAsync() -> SeminarianRepository.GetLookupsAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The stages for every seminary; the year levels, Formators and reasons of the entered seminary; the other active seminaries.
        /// Repository Interaction: Runs StoredProcedure.SeminarianManage with ActionId DefaultNumber.Three through IDapperHandler.QueryMultipleAsync (five result sets).
        /// Response Details: The lists.
        /// </remarks>
        /// <returns>The lists.</returns>
        public async Task<SeminarianLookupsResult> GetLookupsAsync()
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Three, DbType.Int32);
            parameters.Add(Params.Common.SeminaryId, userContext.SeminaryId, DbType.Int32);
            return await dapperHandler.QueryMultipleAsync(StoredProcedure.SeminarianManage, parameters, async grid => new SeminarianLookupsResult { Stages = [.. await grid.ReadAsync<AdmissionOptionResult>()], YearLevels = [.. await grid.ReadAsync<YearLevelOptionResult>()], Formators = [.. await grid.ReadAsync<AdmissionOptionResult>()], Reasons = [.. await grid.ReadAsync<ReasonOptionResult>()], Seminaries = [.. await grid.ReadAsync<AdmissionOptionResult>()] }, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Reads the stored file of a paper of a seminarian, after the access check.
        /// </summary>
        /// <remarks>
        /// Purpose: A paper download from the profile.
        /// Request Flow: SeminarianService.GetDocumentAsync() -> SeminarianRepository.GetDocumentAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The caller (access, Confidential Documents right, audit row) and the seminary come from the token.
        /// Repository Interaction: Runs StoredProcedure.SeminarianManage with ActionId DefaultNumber.Five through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The file names and the outcome (a missing row answers -6).
        /// </remarks>
        /// <param name="seminarianId">The seminarian.</param>
        /// <param name="documentId">The document.</param>
        /// <returns>The file names and the outcome.</returns>
        public async Task<DocumentFileResult> GetDocumentAsync(int seminarianId, int documentId)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Five, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.SeminaryId, userContext.SeminaryId, DbType.Int32);
            parameters.Add(Params.Common.Id, seminarianId, DbType.Int32);
            parameters.Add(Params.Common.DocumentId, documentId, DbType.Int32);
            return await dapperHandler.QueryFirstOrDefaultAsync<DocumentFileResult>(StoredProcedure.SeminarianManage, parameters, CommandType.StoredProcedure) ?? new DocumentFileResult { Result = AdmissionLimits.ResultNotFound };
        }

        #endregion GET Methods

        #region PUT Methods

        /// <summary>
        /// Records a change of status.
        /// </summary>
        /// <remarks>
        /// Purpose: Change Status.
        /// Request Flow: SeminarianService.ChangeStatusAsync() -> SeminarianRepository.ChangeStatusAsync() -> SQL Server.
        /// Validation Details: ChangeStatusDTOValidator ran before the action.
        /// Business Logic: The seminary and the deciding account come from the token; the texts are trimmed; the transition fields are sent only for a transition, and the reason a minor
        /// seminarian does not continue only when he does not continue (its presence tells the procedure the outcome).
        /// Repository Interaction: Runs StoredProcedure.SeminarianManage with ActionId DefaultNumber.Four through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: 1, or a negative result code.
        /// </remarks>
        /// <param name="input">The change.</param>
        /// <returns>1 or a negative result code.</returns>
        public async Task<int> ChangeStatusAsync(ChangeStatusDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            bool transition = input.ChangeType == SeminarianLimits.ChangeTransition;
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Four, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.SeminaryId, userContext.SeminaryId, DbType.Int32);
            parameters.Add(Params.Common.Id, input.Id, DbType.Int32);
            parameters.Add(Params.Seminarian.ChangeType, input.ChangeType, DbType.Byte);
            parameters.Add(Params.Common.EffectiveDate, input.EffectiveDate, DbType.Date);
            parameters.Add(Params.Seminarian.ExpectedReturnDate, input.ExpectedReturnDate, DbType.Date);
            parameters.Add(Params.Seminarian.ReasonId, input.ReasonId, DbType.Int32);
            parameters.Add(Params.Seminarian.Summary, input.Summary.Trim(), DbType.String, size: SeminarianLimits.SummaryMaxLength);
            parameters.Add(Params.Seminarian.ToSeminaryId, transition ? input.ToSeminaryId : null, DbType.Int32);
            parameters.Add(Params.Seminarian.ToSeminaryName, transition ? input.ToSeminaryName?.Trim() : null, DbType.String, size: SeminarianLimits.SeminaryNameMaxLength);
            parameters.Add(Params.Seminarian.IsCompleted, transition && input.IsCompleted, DbType.Boolean);
            parameters.Add(Params.Common.Recommendation, transition ? input.Recommendation?.Trim() : null, DbType.String, size: SeminarianLimits.SummaryMaxLength);
            parameters.Add(Params.Seminarian.NewPath, transition ? input.NewPath : null, DbType.Byte);
            parameters.Add(Params.Seminarian.NotContinuedReason, transition && input.NotContinuing ? input.NotContinuedReason?.Trim() : null, DbType.String, size: SeminarianLimits.NotContinuedReasonMaxLength);
            return await dapperHandler.ExecuteScalarAsync<int>(StoredProcedure.SeminarianManage, parameters, CommandType.StoredProcedure);
        }

        #endregion PUT Methods
    }
}
