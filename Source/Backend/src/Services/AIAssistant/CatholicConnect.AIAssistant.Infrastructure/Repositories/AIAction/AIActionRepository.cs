namespace CatholicConnect.AIAssistant.Infrastructure.Repositories.AIAction
{
    /// <summary>
    /// Dapper implementation of IAIActionRepository: AIAssistant.usp_PendingAction_Manage and AIAssistant.usp_Action_Rights (script 078).
    /// </summary>
    public class AIActionRepository(IDapperHandler dapperHandler): IAIActionRepository
    {
        #region GET Methods

        /// <summary>
        /// Returns the features, among a comma list, on which the user's role holds the write right.
        /// </summary>
        /// <remarks>
        /// Purpose: Decide which actions the model is told about.
        /// Request Flow: AIActionService.GetOfferedActionsAsync() -> AIActionRepository.GetActionWritableFeatureListAsync() -> SQL Server.
        /// Validation Details: None; the scope comes from the token.
        /// Business Logic: None.
        /// Repository Interaction: AIAssistant.usp_Action_Rights.
        /// Response Details: The feature ids.
        /// </remarks>
        /// <param name="input">The portal, the scope of the token and the feature list.</param>
        /// <returns>The feature ids; empty when none.</returns>
        public async Task<List<int>> GetActionWritableFeatureListAsync(AIActionRightsDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.PortalCode, input.PortalCode, DbType.AnsiString, size: AIActionLimits.PortalCodeMaxLength);
            parameters.Add(Params.Common.DioceseId, input.DioceseId, DbType.Int32);
            parameters.Add(Params.Common.ParishId, input.ParishId > 0 ? input.ParishId : null, DbType.Int32);
            parameters.Add(Params.Common.UserId, input.UserId, DbType.Int32);
            parameters.Add(Params.AIDataTool.RoleId, input.RoleId, DbType.Int32);
            parameters.Add(Params.AIDataTool.FeatureIds, input.FeatureIds, DbType.AnsiString, size: AIActionLimits.FeatureIdsMaxLength);
            var rows = await dapperHandler.QueryAsync<int>(StoredProcedure.ActionRights, parameters, CommandType.StoredProcedure);
            return [.. rows];
        }

        /// <summary>
        /// Returns one proposal of an owner; a Pending proposal past its time is Expired first.
        /// </summary>
        /// <remarks>
        /// Purpose: Read the stored state of a proposal (a replayed approval reports it).
        /// Request Flow: AIActionService -> AIActionRepository.GetPendingActionAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: None; the owner predicate is in the procedure.
        /// Repository Interaction: usp_PendingAction_Manage ActionId 2.
        /// Response Details: The proposal or null.
        /// </remarks>
        /// <param name="input">The proposal and its owner.</param>
        /// <returns>The proposal, or null when it is not the owner's.</returns>
        public async Task<AIPendingActionResult?> GetPendingActionAsync(AIPendingActionKeyDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Common.Id, input.Id, DbType.Int64);
            parameters.Add(Params.Common.UserId, input.UserId, DbType.Int32);
            parameters.Add(Params.Common.AccountId, input.AccountId, DbType.Int32);
            var row = await dapperHandler.QueryFirstOrDefaultAsync<AIPendingActionResult>(StoredProcedure.PendingActionManage, parameters, CommandType.StoredProcedure);
            return row;
        }

        /// <summary>
        /// Returns the latest proposals of a conversation of an owner, oldest first.
        /// </summary>
        /// <remarks>
        /// Purpose: Show the approval cards of a reopened conversation.
        /// Request Flow: AIActionService.GetCardsAsync() -> AIActionRepository.GetPendingActionListAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: None; at most 50 rows.
        /// Repository Interaction: usp_PendingAction_Manage ActionId 7.
        /// Response Details: The proposals.
        /// </remarks>
        /// <param name="input">The conversation and its owner.</param>
        /// <returns>The proposals; empty when none or when the conversation is not the owner's.</returns>
        public async Task<List<AIPendingActionResult>> GetPendingActionListAsync(AIPendingActionListDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Seven, DbType.Int32);
            parameters.Add(Params.Common.ConversationId, input.ConversationId, DbType.Int64);
            parameters.Add(Params.Common.UserId, input.UserId, DbType.Int32);
            parameters.Add(Params.Common.AccountId, input.AccountId, DbType.Int32);
            var rows = await dapperHandler.QueryAsync<AIPendingActionResult>(StoredProcedure.PendingActionManage, parameters, CommandType.StoredProcedure);
            return [.. rows];
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Stores a new proposal (any other waiting proposal of the conversation expires).
        /// </summary>
        /// <remarks>
        /// Purpose: Freeze what the user is asked to approve.
        /// Request Flow: AIActionService.CreateProposalAsync() -> AIActionRepository.AddPendingActionAsync() -> SQL Server.
        /// Validation Details: The service validated the fields against the catalog.
        /// Business Logic: None; the procedure checks that the conversation is the user's.
        /// Repository Interaction: usp_PendingAction_Manage ActionId 1.
        /// Response Details: The stored proposal or null.
        /// </remarks>
        /// <param name="input">The frozen proposal.</param>
        /// <returns>The stored proposal, or null when the conversation is not the owner's.</returns>
        public async Task<AIPendingActionResult?> AddPendingActionAsync(AIPendingActionCreateDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.AccountId, input.AccountId, DbType.Int32);
            parameters.Add(Params.Common.UserId, input.UserId, DbType.Int32);
            parameters.Add(Params.Common.ConversationId, input.ConversationId, DbType.Int64);
            parameters.Add(Params.AIAction.MessageId, input.MessageId, DbType.Int64);
            parameters.Add(Params.Common.PortalCode, input.PortalCode, DbType.AnsiString, size: AIActionLimits.PortalCodeMaxLength);
            parameters.Add(Params.AIAction.ActionCode, input.ActionCode, DbType.AnsiString, size: AIActionLimits.ActionCodeMaxLength);
            parameters.Add(Params.AIAction.Title, input.Title, DbType.String, size: AIActionLimits.TitleMaxLength);
            parameters.Add(Params.AIAction.PayloadJson, input.PayloadJson, DbType.String, size: -1);
            parameters.Add(Params.AIAction.PayloadHash, input.PayloadHash, DbType.Binary, size: AIActionLimits.PayloadHashLength);
            parameters.Add(Params.AIAction.Minutes, input.Minutes, DbType.Int32);
            var row = await dapperHandler.QueryFirstOrDefaultAsync<AIPendingActionResult>(StoredProcedure.PendingActionManage, parameters, CommandType.StoredProcedure);
            return row;
        }

        /// <summary>
        /// Claims a Pending proposal for execution in one conditional update (at most once).
        /// </summary>
        /// <remarks>
        /// Purpose: Make an approval execute at most once, whatever the double clicks, replays and tabs.
        /// Request Flow: AIActionService.ApproveAsync() -> AIActionRepository.ClaimPendingActionAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: None; Pending to Executing happens only for the owner, the account, the portal and a proposal that is not expired.
        /// Repository Interaction: usp_PendingAction_Manage ActionId 3.
        /// Response Details: The proposal; Changed is true for the single call that moved it.
        /// </remarks>
        /// <param name="input">The proposal, its owner and the portal.</param>
        /// <returns>The proposal with Changed true for the single call that moved it; null when it is not the owner's.</returns>
        public async Task<AIPendingActionResult?> ClaimPendingActionAsync(AIPendingActionClaimDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Three, DbType.Int32);
            parameters.Add(Params.Common.Id, input.Id, DbType.Int64);
            parameters.Add(Params.Common.UserId, input.UserId, DbType.Int32);
            parameters.Add(Params.Common.AccountId, input.AccountId, DbType.Int32);
            parameters.Add(Params.Common.PortalCode, input.PortalCode, DbType.AnsiString, size: AIActionLimits.PortalCodeMaxLength);
            var row = await dapperHandler.QueryFirstOrDefaultAsync<AIPendingActionResult>(StoredProcedure.PendingActionManage, parameters, CommandType.StoredProcedure);
            return row;
        }

        /// <summary>
        /// Records the outcome of an Executing proposal.
        /// </summary>
        /// <remarks>
        /// Purpose: Keep what the portal API answered, once.
        /// Request Flow: AIActionService.ApproveAsync() -> AIActionRepository.CompletePendingActionAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: None; only an Executing proposal moves, to executed or failed.
        /// Repository Interaction: usp_PendingAction_Manage ActionId 4.
        /// Response Details: The proposal; Changed is true when it moved.
        /// </remarks>
        /// <param name="input">The outcome.</param>
        /// <returns>The proposal with Changed true when it moved; null when it is not the owner's.</returns>
        public async Task<AIPendingActionResult?> CompletePendingActionAsync(AIPendingActionCompleteDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Four, DbType.Int32);
            parameters.Add(Params.Common.Id, input.Id, DbType.Int64);
            parameters.Add(Params.Common.UserId, input.UserId, DbType.Int32);
            parameters.Add(Params.Common.AccountId, input.AccountId, DbType.Int32);
            parameters.Add(Params.AIAction.Status, input.Status, DbType.Byte);
            parameters.Add(Params.AIAction.HttpStatus, input.HttpStatus, DbType.Int32);
            parameters.Add(Params.AIAction.ResultMessage, input.ResultMessage, DbType.String, size: AIActionLimits.ResultMessageMaxLength);
            parameters.Add(Params.AIAction.ResultRef, input.ResultRef, DbType.String, size: AIActionLimits.ResultRefMaxLength);
            var row = await dapperHandler.QueryFirstOrDefaultAsync<AIPendingActionResult>(StoredProcedure.PendingActionManage, parameters, CommandType.StoredProcedure);
            return row;
        }

        /// <summary>
        /// Rejects a Pending proposal.
        /// </summary>
        /// <remarks>
        /// Purpose: The Reject button of the approval card.
        /// Request Flow: AIActionService.RejectAsync() -> AIActionRepository.RejectPendingActionAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: None; only a Pending proposal of the owner moves.
        /// Repository Interaction: usp_PendingAction_Manage ActionId 5.
        /// Response Details: The proposal; Changed is true when it moved.
        /// </remarks>
        /// <param name="input">The proposal and its owner.</param>
        /// <returns>The proposal with Changed true when it moved; null when it is not the owner's.</returns>
        public async Task<AIPendingActionResult?> RejectPendingActionAsync(AIPendingActionKeyDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Five, DbType.Int32);
            parameters.Add(Params.Common.Id, input.Id, DbType.Int64);
            parameters.Add(Params.Common.UserId, input.UserId, DbType.Int32);
            parameters.Add(Params.Common.AccountId, input.AccountId, DbType.Int32);
            var row = await dapperHandler.QueryFirstOrDefaultAsync<AIPendingActionResult>(StoredProcedure.PendingActionManage, parameters, CommandType.StoredProcedure);
            return row;
        }

        /// <summary>
        /// Closes every Pending proposal past its time (housekeeping).
        /// </summary>
        /// <remarks>
        /// Purpose: Keep the table tidy: a proposal nobody approved becomes Expired.
        /// Request Flow: AIActionService.CreateProposalAsync() -> AIActionRepository.ExpirePendingActionsAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: None.
        /// Repository Interaction: usp_PendingAction_Manage ActionId 6.
        /// Response Details: The number of proposals closed.
        /// </remarks>
        /// <returns>How many proposals were closed.</returns>
        public async Task<int> ExpirePendingActionsAsync()
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Six, DbType.Int32);
            var closed = await dapperHandler.QuerySingleAsync<AIPendingActionCountResult>(StoredProcedure.PendingActionManage, parameters, CommandType.StoredProcedure);
            return closed.Count;
        }

        #endregion POST Methods
    }
}
