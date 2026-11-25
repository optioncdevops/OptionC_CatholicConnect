namespace CatholicConnect.DPCommon.Infrastructure.Repositories.CongregationApproval
{
    /// <summary>
    /// Dapper (SQL Server) implementation of ICongregationApprovalRepository for the DPCommon library (the Diocese Approvals inbox and the read-only switch, phase RC8).
    /// Infrastructure Responsibility:
    /// - Calls dbo.usp_CongregationApproval_Manage and dbo.usp_CongregationPresence_PortalManaged through IDapperHandler with the diocese and the user of
    ///   UserContextData and the type of the calling menu, never values of the request; only Result DTOs leave this layer.
    /// </summary>
    public class CongregationApprovalRepository(IDapperHandler dapperHandler, UserContextData userContext): ICongregationApprovalRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the inbox items.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Approvals list of a menu and the Approvals tab of Congregation Details.
        /// Request Flow: ICongregationApprovalService.GetListAsync() -> ICongregationApprovalRepository.GetListAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: Only items of the diocese and type with an approval status; the page and the total count come in one round trip.
        /// Repository Interaction: Runs StoredProcedure.CongregationApprovalManage with ActionId DefaultNumber.One (list) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of CongregationApprovalListResult.
        /// </remarks>
        /// <param name="type">The type of the menu.</param>
        /// <param name="query">The presence, paging, search, sort and filters.</param>
        /// <returns>The page and the total count.</returns>
        public async Task<PagedResult<CongregationApprovalListResult>> GetListAsync(CongregationType type, CongregationApprovalQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = Scope(DefaultNumber.One, type);
            parameters.Add(Params.Common.PresenceId, query.PresenceId, DbType.Int32);
            parameters.Add(Params.CongregationApproval.ItemKind, query.ItemKind, DbType.Byte);
            parameters.Add(Params.CongregationApproval.ApprovalStatus, query.ApprovalStatus, DbType.Byte);
            parameters.Add(Params.CongregationAssignment.AssignmentKind, query.AssignmentKind, DbType.Byte);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.String, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.SortDescending, query.SortDescending, DbType.Boolean);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.CongregationApprovalManage, parameters, async grid => new PagedResult<CongregationApprovalListResult>
            {
                Items = [.. await grid.ReadAsync<CongregationApprovalListResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

        /// <summary>
        /// Reads one item of the inbox.
        /// </summary>
        /// <remarks>
        /// Purpose: The Approve and Decline dialogs.
        /// Request Flow: ICongregationApprovalService.GetAsync() -> ICongregationApprovalRepository.GetAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: An item of another diocese or type, or without an approval status, gives no row.
        /// Repository Interaction: Runs StoredProcedure.CongregationApprovalManage with ActionId DefaultNumber.Two (get) through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The item, or null.
        /// </remarks>
        /// <param name="type">The type of the menu.</param>
        /// <param name="item">The item kind and row.</param>
        /// <returns>The item, or null when not found.</returns>
        public async Task<CongregationApprovalResult?> GetAsync(CongregationType type, CongregationApprovalItemDTO item)
        {
            ArgumentNullException.ThrowIfNull(item);
            var parameters = Scope(DefaultNumber.Two, type);
            parameters.Add(Params.CongregationApproval.ItemKind, item.ItemKind, DbType.Byte);
            parameters.Add(Params.Common.Id, item.Id, DbType.Int32);
            return await dapperHandler.QueryFirstOrDefaultAsync<CongregationApprovalResult>(StoredProcedure.CongregationApprovalManage, parameters, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Reads the number of Pending items of every presence of the type in the diocese that has any.
        /// </summary>
        /// <remarks>
        /// Purpose: The Pending column of the two congregation lists.
        /// Request Flow: ICongregationApprovalService.GetPendingCountsAsync() -> ICongregationApprovalRepository.GetPendingCountsAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Read by the filtered pending indexes of script 390 (phase RC7).
        /// Repository Interaction: Runs StoredProcedure.CongregationApprovalManage with ActionId DefaultNumber.Five (pending counts) through IDapperHandler.QueryAsync.
        /// Response Details: One row per presence with pending items.
        /// </remarks>
        /// <param name="type">The type of the menu.</param>
        /// <returns>The counts.</returns>
        public async Task<IReadOnlyList<CongregationPendingCountResult>> GetPendingCountsAsync(CongregationType type)
        {
            var parameters = Scope(DefaultNumber.Five, type);
            return [.. await dapperHandler.QueryAsync<CongregationPendingCountResult>(StoredProcedure.CongregationApprovalManage, parameters, CommandType.StoredProcedure)];
        }

        /// <summary>
        /// Reads whether the presence of a record is managed by its congregation in the portal (the read-only switch).
        /// </summary>
        /// <remarks>
        /// Purpose: The check of the DPCommon services before a write of a house, member, assignment, absence or work, and the switch the diocese app reads to hide its
        /// write buttons.
        /// Request Flow: ICongregationPortalGuard.IsPortalManagedAsync() or ICongregationApprovalService.GetPortalManagedAsync() ->
        /// ICongregationApprovalRepository.GetPortalManagedAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The procedure answers one row always; a record of another diocese or type gives no presence and false.
        /// Repository Interaction: Runs StoredProcedure.CongregationPresencePortalManaged through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The presence and the switch.
        /// </remarks>
        /// <param name="type">The type of the menu.</param>
        /// <param name="kind">The kind of the record.</param>
        /// <param name="id">The record.</param>
        /// <returns>The presence of the record (null when not found) and the switch.</returns>
        public async Task<CongregationPortalManagedResult> GetPortalManagedAsync(CongregationType type, CongregationPortalItemKind kind, int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.DioceseId, userContext.DioceseId, DbType.Int32);
            parameters.Add(Params.Common.CongregationType, (byte)type, DbType.Byte);
            parameters.Add(Params.CongregationApproval.ItemKind, (byte)kind, DbType.Byte);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            var row = await dapperHandler.QueryFirstOrDefaultAsync<CongregationPortalManagedResult>(StoredProcedure.CongregationPresencePortalManaged, parameters, CommandType.StoredProcedure);
            return row ?? new CongregationPortalManagedResult();
        }

        #endregion GET Methods

        #region PUT Methods

        /// <summary>
        /// Approves or declines a Pending item.
        /// </summary>
        /// <remarks>
        /// Purpose: The Approve and Decline buttons of the inbox.
        /// Request Flow: ICongregationApprovalService.ApproveAsync() / DeclineAsync() -> ICongregationApprovalRepository.DecideAsync() -> SQL Server.
        /// Validation Details: None; the form was validated before the action ran.
        /// Business Logic: The procedure refuses an item of another diocese or type (0), an item no longer Pending (-1) and a decline without a note (-2); the decider and
        /// the editor are the signed-in user; the decision is one guarded UPDATE in a transaction.
        /// Repository Interaction: Runs StoredProcedure.CongregationApprovalManage with ActionId DefaultNumber.Three (approve) or DefaultNumber.Four (decline) through
        /// IDapperHandler.QuerySingleAsync.
        /// Response Details: 1 done, or the refusal code.
        /// </remarks>
        /// <param name="type">The type of the menu.</param>
        /// <param name="input">The item and the note.</param>
        /// <param name="approve">True to approve, false to decline.</param>
        /// <returns>The procedure outcome.</returns>
        public async Task<int> DecideAsync(CongregationType type, CongregationApprovalDecisionDTO input, bool approve)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = Scope(approve ? DefaultNumber.Three : DefaultNumber.Four, type);
            parameters.Add(Params.CongregationApproval.ItemKind, input.ItemKind, DbType.Byte);
            parameters.Add(Params.Common.Id, input.Id, DbType.Int32);
            parameters.Add(Params.CongregationApproval.ApprovalNote, input.ApprovalNote, DbType.String, size: CongregationApprovalLimits.ApprovalNoteMaxLength);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            return await dapperHandler.QuerySingleAsync<int>(StoredProcedure.CongregationApprovalManage, parameters, CommandType.StoredProcedure);
        }

        #endregion PUT Methods

        #region Helpers

        /// <summary>
        /// Starts the parameter set of a call: the action, the diocese of the signed-in user and the type of the menu.
        /// </summary>
        /// <param name="action">The action.</param>
        /// <param name="type">The type of the menu.</param>
        /// <returns>The parameter set.</returns>
        public DynamicParameters Scope(DefaultNumber action, CongregationType type)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)action, DbType.Int32);
            parameters.Add(Params.Common.DioceseId, userContext.DioceseId, DbType.Int32);
            parameters.Add(Params.Common.CongregationType, (byte)type, DbType.Byte);
            return parameters;
        }

        #endregion Helpers
    }
}
