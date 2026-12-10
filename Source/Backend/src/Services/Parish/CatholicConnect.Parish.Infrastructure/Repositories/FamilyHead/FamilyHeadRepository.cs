namespace CatholicConnect.Parish.Infrastructure.Repositories.FamilyHead
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IFamilyHeadRepository for the Parish microservice.
    /// Infrastructure Responsibility:
    /// - Calls Parish.usp_FamilyHead_Manage through IDapperHandler for the parish of UserContextData; only Result DTOs leave this layer.
    /// </summary>
    public class FamilyHeadRepository(IDapperHandler dapperHandler, UserContextData userContext): IFamilyHeadRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads the members of a family of the signed-in user's parish who may become its head.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the New Head Of Family select of the Change Head Of Family dialog.
        /// Request Flow: IFamilyHeadService.GetCandidatesAsync() -> IFamilyHeadRepository.GetCandidatesAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Live, active, not archived members, 18 or older, whose relationship is head-eligible (Parish.RelationshipType.IsHeadEligible); a family
        /// of another parish has no rows.
        /// Repository Interaction: Runs StoredProcedure.FamilyHeadManage with ActionId DefaultNumber.One (eligible members) through IDapperHandler.QueryAsync.
        /// Response Details: The eligible members.
        /// </remarks>
        /// <param name="familyId">The family identifier.</param>
        /// <returns>The eligible members.</returns>
        public async Task<List<FamilyHeadCandidateResult>> GetCandidatesAsync(int familyId)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Common.FamilyId, familyId, DbType.Int32);
            var candidates = await dapperHandler.QueryAsync<FamilyHeadCandidateResult>(StoredProcedure.FamilyHeadManage, parameters, CommandType.StoredProcedure);
            return [.. candidates];
        }

        /// <summary>
        /// Reads the head changes of a family of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Head Of Family History section of the Family History page.
        /// Request Flow: IFamilyHeadService.GetHistoryAsync() -> IFamilyHeadRepository.GetHistoryAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: A family of another parish has no rows; latest first.
        /// Repository Interaction: Runs StoredProcedure.FamilyHeadManage with ActionId DefaultNumber.Three (history) through IDapperHandler.QueryAsync.
        /// Response Details: The head changes.
        /// </remarks>
        /// <param name="familyId">The family identifier.</param>
        /// <returns>The head changes.</returns>
        public async Task<List<FamilyHeadHistoryResult>> GetHistoryAsync(int familyId)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Three, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Common.FamilyId, familyId, DbType.Int32);
            var history = await dapperHandler.QueryAsync<FamilyHeadHistoryResult>(StoredProcedure.FamilyHeadManage, parameters, CommandType.StoredProcedure);
            return [.. history];
        }

        /// <summary>
        /// Reads one page of the families of the signed-in user's parish whose head is not valid.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the grid of the Head Of Family Report.
        /// Request Flow: IFamilyHeadService.GetIssuesAsync() -> IFamilyHeadRepository.GetIssuesAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: Passes the parish, the issue filter, the paging, search and sort as given, and reads the page and the total count in one round trip.
        /// Repository Interaction: Runs StoredProcedure.FamilyHeadManage with ActionId DefaultNumber.Four (correction report) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of FamilyHeadIssueResult.
        /// </remarks>
        /// <param name="query">The paging, search, sort and issue filter.</param>
        /// <returns>The page and the total count.</returns>
        public async Task<PagedResult<FamilyHeadIssueResult>> GetIssuesAsync(FamilyHeadIssueQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Four, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.FamilyHead.IssueType, query.IssueType, DbType.Byte);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.String, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.SortDescending, query.SortDescending, DbType.Boolean);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.FamilyHeadManage, parameters, async grid => new PagedResult<FamilyHeadIssueResult>
            {
                Items = [.. await grid.ReadAsync<FamilyHeadIssueResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Makes an eligible member the head of a family of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the Change Head Of Family dialog.
        /// Request Flow: IFamilyHeadService.ChangeHeadAsync() -> IFamilyHeadRepository.ChangeHeadAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes UserContextData.ParishId and UserContextData.UserId as UpdatedBy; the procedure checks the family and the member's eligibility,
        /// changes the head under a lock of the family row, writes the history (through the trigger) and the notifications in one transaction.
        /// Repository Interaction: Runs StoredProcedure.FamilyHeadManage with ActionId DefaultNumber.Two (change head) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: a FamilyHeadChangeStatus.
        /// </remarks>
        /// <param name="input">The family, the new head, the effective date and the reason.</param>
        /// <returns>The outcome of the change.</returns>
        public async Task<FamilyHeadSaveResult> ChangeHeadAsync(FamilyHeadChangeDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Common.FamilyId, input.FamilyId, DbType.Int32);
            parameters.Add(Params.Common.MemberId, input.MemberId, DbType.Int32);
            parameters.Add(Params.FamilyHead.EffectiveOn, input.EffectiveOn?.Date, DbType.Date);
            parameters.Add(Params.FamilyHead.Reason, input.Reason.Trim(), DbType.String, size: FamilyLimits.HeadChangeReasonMaxLength);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<FamilyHeadSaveResult>(StoredProcedure.FamilyHeadManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion POST Methods
    }
}
