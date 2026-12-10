namespace CatholicConnect.AIAssistant.Infrastructure.Repositories.AIRule
{
    /// <summary>
    /// Dapper implementation of IAIRuleRepository: AIAssistant.usp_Guardrail_Manage ActionIds 1, 2, 4, 5, 6, 7 and 8. The staff user of a change is the signed-in user (UserContextData), never a value of the
    /// request. The procedure refuses every change of a locked rule and records the attempt; ActionId 3 is reserved (a rule is never deleted) and is never called.
    /// </summary>
    public class AIRuleRepository(IDapperHandler dapperHandler, UserContextData userContext): IAIRuleRepository
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the rules and the total count by AIAssistant.usp_Guardrail_Manage ActionId 5 (one round trip).
        /// </summary>
        /// <param name="query">The filters and the paging columns.</param>
        /// <returns>The page with the total count.</returns>
        public async Task<PagedResult<AIRuleBaseResult>> GetAIRuleListAsync(AIRuleQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Five, DbType.Int32);
            parameters.Add(Params.AIRule.Category, query.Category, DbType.AnsiString, size: AIRuleLimits.CategoryMaxLength);
            parameters.Add(Params.AIRule.Effect, query.Effect, DbType.AnsiString, size: AIRuleLimits.EffectMaxLength);
            parameters.Add(Params.AIRule.Subject, query.Subject, DbType.AnsiString, size: AIRuleLimits.SubjectMaxLength);
            parameters.Add(Params.Common.PortalScope, query.PortalScope, DbType.AnsiString, size: AIKnowledgeLimits.PortalCodeMaxLength);
            parameters.Add(Params.Common.IsActive, query.IsActive, DbType.Boolean);
            parameters.Add(Params.AIRule.IsLocked, query.IsLocked, DbType.Boolean);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.String, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.SortDescending, query.SortDescending, DbType.Boolean);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.GuardrailManage, parameters, async grid => new PagedResult<AIRuleBaseResult>
            {
                Items = [.. await grid.ReadAsync<AIRuleBaseResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

        /// <summary>
        /// Returns one rule with its texts and audit columns by AIAssistant.usp_Guardrail_Manage ActionId 4.
        /// </summary>
        /// <param name="input">The rule identifier.</param>
        /// <returns>The rule, or null when it does not exist.</returns>
        public async Task<AIRuleResult?> GetAIRuleByIdAsync(AIRuleIdDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Four, DbType.Int32);
            parameters.Add(Params.Common.Id, input.Id, DbType.Int32);
            var rule = await dapperHandler.QueryFirstOrDefaultAsync<AIRuleResult>(StoredProcedure.GuardrailManage, parameters, CommandType.StoredProcedure);
            return rule;
        }

        /// <summary>
        /// Returns one page of the history of a rule, newest first, and the total count by AIAssistant.usp_Guardrail_Manage ActionId 8 (one round trip).
        /// </summary>
        /// <param name="query">The rule and the paging columns.</param>
        /// <returns>The page with the total count.</returns>
        public async Task<PagedResult<AIRuleHistoryResult>> GetAIRuleHistoryListAsync(AIRuleHistoryQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Eight, DbType.Int32);
            parameters.Add(Params.Common.Id, query.Id, DbType.Int32);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.GuardrailManage, parameters, async grid => new PagedResult<AIRuleHistoryResult>
            {
                Items = [.. await grid.ReadAsync<AIRuleHistoryResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

        /// <summary>
        /// Returns the rules pack of the active rules of a portal by AIAssistant.usp_Guardrail_Manage ActionId 7, the same read the chat does.
        /// </summary>
        /// <param name="query">The portal, or null for every active rule.</param>
        /// <returns>The pack text, its legend and its size.</returns>
        public async Task<AIRulesPackResult> GetAIRulesPackAsync(AIRulesPackQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Seven, DbType.Int32);
            parameters.Add(Params.Common.PortalScope, query.PortalScope, DbType.AnsiString, size: AIKnowledgeLimits.PortalCodeMaxLength);
            var pack = await dapperHandler.QuerySingleAsync<AIRulesPackResult>(StoredProcedure.GuardrailManage, parameters, CommandType.StoredProcedure);
            return pack;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a staff rule by AIAssistant.usp_Guardrail_Manage ActionId 1 (always not locked; CreatedBy is the signed-in staff user).
        /// </summary>
        /// <param name="input">The rule.</param>
        /// <returns>The new rule identifier, or -3 when the code already exists.</returns>
        public async Task<AIIdResult> SaveAIRuleAsync(AIRuleDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.AIRule.Code, input.Code, DbType.AnsiString, size: AIRuleLimits.CodeMaxLength);
            parameters.Add(Params.AIRule.Category, input.Category, DbType.AnsiString, size: AIRuleLimits.CategoryMaxLength);
            parameters.Add(Params.AIRule.Effect, input.Effect, DbType.AnsiString, size: AIRuleLimits.EffectMaxLength);
            parameters.Add(Params.AIRule.Subject, input.Subject, DbType.AnsiString, size: AIRuleLimits.SubjectMaxLength);
            parameters.Add(Params.Common.PortalScope, input.PortalScope, DbType.AnsiString, size: AIKnowledgeLimits.PortalCodeMaxLength);
            parameters.Add(Params.AIRule.AppliesToVerb, input.AppliesToVerb, DbType.AnsiString, size: AIRuleLimits.VerbMaxLength);
            parameters.Add(Params.AIRule.AppliesToChange, input.AppliesToChange, DbType.Boolean);
            parameters.Add(Params.AIRule.AppliesToDestructive, input.AppliesToDestructive, DbType.Boolean);
            parameters.Add(Params.AIRule.MinSensitivity, input.MinSensitivity, DbType.Byte);
            parameters.Add(Params.AIRule.InstructionEn, input.InstructionEn, DbType.String, size: AIRuleLimits.InstructionMaxLength);
            parameters.Add(Params.AIRule.MessageEn, input.MessageEn, DbType.String, size: AIRuleLimits.MessageMaxLength);
            parameters.Add(Params.AIRule.MessageEs, input.MessageEs, DbType.String, size: AIRuleLimits.MessageMaxLength);
            parameters.Add(Params.Common.IsActive, input.IsActive, DbType.Boolean);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            var saved = await dapperHandler.QuerySingleAsync<AIIdResult>(StoredProcedure.GuardrailManage, parameters, CommandType.StoredProcedure);
            return saved;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Changes a staff rule by AIAssistant.usp_Guardrail_Manage ActionId 2 (UpdatedBy is the signed-in staff user). A locked rule is refused inside the procedure and the attempt is recorded.
        /// </summary>
        /// <param name="input">The rule identifier and its new values.</param>
        /// <returns>1, -1 when the rule is locked, -2 when it does not exist.</returns>
        public async Task<AIRowsAffectedResult> UpdateAIRuleAsync(AIRuleUpdateDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Common.Id, input.Id, DbType.Int32);
            parameters.Add(Params.AIRule.Category, input.Category, DbType.AnsiString, size: AIRuleLimits.CategoryMaxLength);
            parameters.Add(Params.AIRule.Effect, input.Effect, DbType.AnsiString, size: AIRuleLimits.EffectMaxLength);
            parameters.Add(Params.AIRule.Subject, input.Subject, DbType.AnsiString, size: AIRuleLimits.SubjectMaxLength);
            parameters.Add(Params.Common.PortalScope, input.PortalScope, DbType.AnsiString, size: AIKnowledgeLimits.PortalCodeMaxLength);
            parameters.Add(Params.AIRule.AppliesToVerb, input.AppliesToVerb, DbType.AnsiString, size: AIRuleLimits.VerbMaxLength);
            parameters.Add(Params.AIRule.AppliesToChange, input.AppliesToChange, DbType.Boolean);
            parameters.Add(Params.AIRule.AppliesToDestructive, input.AppliesToDestructive, DbType.Boolean);
            parameters.Add(Params.AIRule.MinSensitivity, input.MinSensitivity, DbType.Byte);
            parameters.Add(Params.AIRule.InstructionEn, input.InstructionEn, DbType.String, size: AIRuleLimits.InstructionMaxLength);
            parameters.Add(Params.AIRule.MessageEn, input.MessageEn, DbType.String, size: AIRuleLimits.MessageMaxLength);
            parameters.Add(Params.AIRule.MessageEs, input.MessageEs, DbType.String, size: AIRuleLimits.MessageMaxLength);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            var updated = await dapperHandler.QuerySingleAsync<AIRowsAffectedResult>(StoredProcedure.GuardrailManage, parameters, CommandType.StoredProcedure);
            return updated;
        }

        /// <summary>
        /// Switches a staff rule on or off by AIAssistant.usp_Guardrail_Manage ActionId 6 (UpdatedBy is the signed-in staff user). A locked rule is refused inside the procedure and the attempt is recorded.
        /// </summary>
        /// <param name="input">The rule identifier and the new state.</param>
        /// <returns>1, 0 when it already was in that state, -1 when the rule is locked, -2 when it does not exist.</returns>
        public async Task<AIRowsAffectedResult> UpdateAIRuleStatusAsync(AIRuleStatusDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Six, DbType.Int32);
            parameters.Add(Params.Common.Id, input.Id, DbType.Int32);
            parameters.Add(Params.Common.IsActive, input.IsActive, DbType.Boolean);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            var updated = await dapperHandler.QuerySingleAsync<AIRowsAffectedResult>(StoredProcedure.GuardrailManage, parameters, CommandType.StoredProcedure);
            return updated;
        }

        #endregion PUT Methods
    }
}
