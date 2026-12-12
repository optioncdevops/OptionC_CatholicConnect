namespace CatholicConnect.AIAssistant.Application.Contracts.AIRule
{
    /// <summary>
    /// Service contract of the AI Rules page of the Acutis portal: the guardrail rules of the assistant. Acts as the business-logic layer between AIRuleController and IAIRuleRepository. A locked baseline
    /// rule can never be edited, switched off or deleted; a staff rule is never deleted either (it is switched off), so this contract has no delete method. Phase 1 has global rules only (at most scoped
    /// to a portal), never rules of one customer. The staff user of every change is the signed-in user, never a value of the request.
    /// </summary>
    public interface IAIRuleService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the rules.
        /// </summary>
        /// <param name="query">The filters and the paging columns.</param>
        /// <returns>ResultArgs containing the PagedResult of AIRuleBaseResult.</returns>
        Task<ResultArgs> GetAIRuleListAsync(AIRuleQueryDTO query);

        /// <summary>
        /// Returns one rule with its texts and audit columns.
        /// </summary>
        /// <param name="input">The rule identifier.</param>
        /// <returns>ResultArgs containing the AIRuleResult, or NotFound.</returns>
        Task<ResultArgs> GetAIRuleByIdAsync(AIRuleIdDTO input);

        /// <summary>
        /// Returns one page of the history of a rule, newest first.
        /// </summary>
        /// <param name="query">The rule and the paging columns.</param>
        /// <returns>ResultArgs containing the PagedResult of AIRuleHistoryResult.</returns>
        Task<ResultArgs> GetAIRuleHistoryListAsync(AIRuleHistoryQueryDTO query);

        /// <summary>
        /// Returns the rules pack of the active rules as the chat reads it.
        /// </summary>
        /// <param name="query">The portal, or none for every active rule.</param>
        /// <returns>ResultArgs containing the AIRulesPackResult.</returns>
        Task<ResultArgs> GetAIRulesPackAsync(AIRulesPackQueryDTO query);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a staff rule (never locked).
        /// </summary>
        /// <param name="input">The rule.</param>
        /// <returns>ResultArgs with the new rule identifier (Created), or Conflict.</returns>
        Task<ResultArgs> SaveAIRuleAsync(AIRuleDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Changes a staff rule.
        /// </summary>
        /// <param name="input">The rule identifier and its new values.</param>
        /// <returns>ResultArgs with the outcome (Success), or Forbidden for a locked rule, or NotFound.</returns>
        Task<ResultArgs> UpdateAIRuleAsync(AIRuleUpdateDTO input);

        /// <summary>
        /// Switches a staff rule on or off.
        /// </summary>
        /// <param name="input">The rule identifier and the new state.</param>
        /// <returns>ResultArgs with the outcome (Success), or Forbidden for a locked rule, or NotFound.</returns>
        Task<ResultArgs> UpdateAIRuleStatusAsync(AIRuleStatusDTO input);

        #endregion PUT Methods
    }
}
