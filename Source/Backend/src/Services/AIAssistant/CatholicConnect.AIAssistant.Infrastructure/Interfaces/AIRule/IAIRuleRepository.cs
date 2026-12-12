namespace CatholicConnect.AIAssistant.Infrastructure.Interfaces.AIRule
{
    /// <summary>
    /// Data access of the AI Rules page of the Acutis portal: AIAssistant.usp_Guardrail_Manage through Dapper. The staff user of every change is the signed-in user, never a value of the request.
    /// A rule is never deleted: there is no delete method, and ActionId 3 of the procedure is reserved.
    /// </summary>
    public interface IAIRuleRepository
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the rules and the total count (ActionId 5, one round trip).
        /// </summary>
        /// <param name="query">The filters and the paging columns.</param>
        /// <returns>The page with the total count.</returns>
        Task<PagedResult<AIRuleBaseResult>> GetAIRuleListAsync(AIRuleQueryDTO query);

        /// <summary>
        /// Returns one rule with its texts and audit columns (ActionId 4).
        /// </summary>
        /// <param name="input">The rule identifier.</param>
        /// <returns>The rule, or null when it does not exist.</returns>
        Task<AIRuleResult?> GetAIRuleByIdAsync(AIRuleIdDTO input);

        /// <summary>
        /// Returns one page of the history of a rule, newest first, and the total count (ActionId 8, one round trip).
        /// </summary>
        /// <param name="query">The rule and the paging columns.</param>
        /// <returns>The page with the total count.</returns>
        Task<PagedResult<AIRuleHistoryResult>> GetAIRuleHistoryListAsync(AIRuleHistoryQueryDTO query);

        /// <summary>
        /// Returns the rules pack of the active rules of a portal as the chat reads it (ActionId 7).
        /// </summary>
        /// <param name="query">The portal, or null for every active rule.</param>
        /// <returns>The pack text, its legend and its size.</returns>
        Task<AIRulesPackResult> GetAIRulesPackAsync(AIRulesPackQueryDTO query);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a staff rule, never locked (ActionId 1).
        /// </summary>
        /// <param name="input">The rule.</param>
        /// <returns>The new rule identifier, or -3 when the code already exists.</returns>
        Task<AIIdResult> SaveAIRuleAsync(AIRuleDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Changes a staff rule (ActionId 2).
        /// </summary>
        /// <param name="input">The rule identifier and its new values.</param>
        /// <returns>1, -1 when the rule is locked (refused and recorded), -2 when it does not exist.</returns>
        Task<AIRowsAffectedResult> UpdateAIRuleAsync(AIRuleUpdateDTO input);

        /// <summary>
        /// Switches a staff rule on or off (ActionId 6).
        /// </summary>
        /// <param name="input">The rule identifier and the new state.</param>
        /// <returns>1, 0 when it already was in that state, -1 when the rule is locked (refused and recorded), -2 when it does not exist.</returns>
        Task<AIRowsAffectedResult> UpdateAIRuleStatusAsync(AIRuleStatusDTO input);

        #endregion PUT Methods
    }
}
