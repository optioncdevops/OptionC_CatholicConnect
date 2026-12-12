namespace CatholicConnect.AIAssistant.Application.Services.AIRule
{
    /// <summary>
    /// Business-logic implementation of IAIRuleService for the AI Rules page.
    /// Service Responsibility:
    /// - Owns the ResultArgs responses, maps every outcome of AIAssistant.usp_Guardrail_Manage to an explicit status code and a sentence-case message, and logs failures. A locked baseline rule is never
    ///   changed: the procedure refuses an edit or a switch of a locked rule, records the attempt, and the service answers 403 "This rule is locked and cannot be changed." A rule is never deleted. The staff
    ///   user of every change is the signed-in user (in the repository), never a value of the request. Phase 1 has global rules only: no rule belongs to one customer.
    /// </summary>
    public class AIRuleService(IAIRuleRepository repository, UserContextData userContext, ILogger<AIRuleService> logger): IAIRuleService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the rules.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the rule grid of the AI Rules page (server-side paging, sort and filters).
        /// Request Flow: AIRuleController.GetAIRuleList() -> AIRuleService.GetAIRuleListAsync() -> IAIRuleRepository.GetAIRuleListAsync().
        /// Validation Details: AIRuleQueryDTOValidator ran before the action (paging, the filters within their allowed values, sort column); the request must carry a user.
        /// Business Logic: None; with no sort the locked rules come first, then by code.
        /// Repository Interaction: Calls IAIRuleRepository.GetAIRuleListAsync() (AIAssistant.usp_Guardrail_Manage ActionId 5, one page and the total count in one call).
        /// Response Details: Success with "Data retrieved successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The filters and the paging columns.</param>
        /// <returns>ResultArgs containing the PagedResult of AIRuleBaseResult.</returns>
        public async Task<ResultArgs> GetAIRuleListAsync(AIRuleQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    query.Category = ConversionHelper.LimitText(query.Category, AIRuleLimits.CategoryMaxLength);
                    query.Effect = ConversionHelper.LimitText(query.Effect, AIRuleLimits.EffectMaxLength);
                    query.Subject = ConversionHelper.LimitText(query.Subject, AIRuleLimits.SubjectMaxLength);
                    query.PortalScope = ConversionHelper.LimitText(query.PortalScope, AIKnowledgeLimits.PortalCodeMaxLength);
                    result.ResultData = await repository.GetAIRuleListAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, AIRuleLogMessages.GetRulesFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one rule with its texts and audit columns.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the rule form and detail of the AI Rules page.
        /// Request Flow: AIRuleController.GetAIRuleById() -> AIRuleService.GetAIRuleByIdAsync() -> IAIRuleRepository.GetAIRuleByIdAsync().
        /// Validation Details: AIRuleIdDTOValidator ran before the action (a positive id); the request must carry a user.
        /// Business Logic: None.
        /// Repository Interaction: Calls IAIRuleRepository.GetAIRuleByIdAsync() (AIAssistant.usp_Guardrail_Manage ActionId 4).
        /// Response Details: Success with "Data retrieved successfully." and the rule; UnAuthorized; NotFound ("The rule was not found."); InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The rule identifier.</param>
        /// <returns>ResultArgs containing the AIRuleResult.</returns>
        public async Task<ResultArgs> GetAIRuleByIdAsync(AIRuleIdDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    var rule = await repository.GetAIRuleByIdAsync(input);
                    (result.StatusCode, result.StatusMessage) = rule is null ? (ErrorCodes.NotFound, AIRuleMessages.RuleNotFound) : (ErrorCodes.Success, ErrorMessages.DataRetrievedSuccessfully);
                    result.ResultData = rule;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, AIRuleLogMessages.GetRuleFailed, input.Id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one page of the history of a rule, newest first.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the history panel of a rule on the AI Rules page: every change and every refused attempt to change a locked rule.
        /// Request Flow: AIRuleController.GetAIRuleHistoryList() -> AIRuleService.GetAIRuleHistoryListAsync() -> IAIRuleRepository.GetAIRuleHistoryListAsync().
        /// Validation Details: AIRuleHistoryQueryDTOValidator ran before the action (a positive id, paging); the request must carry a user.
        /// Business Logic: None; an unknown rule gives an empty page.
        /// Repository Interaction: Calls IAIRuleRepository.GetAIRuleHistoryListAsync() (AIAssistant.usp_Guardrail_Manage ActionId 8, one page and the total count in one call).
        /// Response Details: Success with "Data retrieved successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The rule and the paging columns.</param>
        /// <returns>ResultArgs containing the PagedResult of AIRuleHistoryResult.</returns>
        public async Task<ResultArgs> GetAIRuleHistoryListAsync(AIRuleHistoryQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    result.ResultData = await repository.GetAIRuleHistoryListAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, AIRuleLogMessages.GetHistoryFailed, query.Id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the rules pack of the active rules as the chat reads it.
        /// </summary>
        /// <remarks>
        /// Purpose: The preview of the AI Rules page: exactly the text the model receives as its rules, with its legend and size.
        /// Request Flow: AIRuleController.GetAIRulesPack() -> AIRuleService.GetAIRulesPackAsync() -> IAIRuleRepository.GetAIRulesPackAsync().
        /// Validation Details: AIRulesPackQueryDTOValidator ran before the action (a portal, when given, is one of the catalog portals); the request must carry a user.
        /// Business Logic: None; only active rules are in the pack, locked rules first.
        /// Repository Interaction: Calls IAIRuleRepository.GetAIRulesPackAsync() (AIAssistant.usp_Guardrail_Manage ActionId 7, the same call the chat makes).
        /// Response Details: Success with "Data retrieved successfully." and the pack; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The portal, or none for every active rule.</param>
        /// <returns>ResultArgs containing the AIRulesPackResult.</returns>
        public async Task<ResultArgs> GetAIRulesPackAsync(AIRulesPackQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    query.PortalScope = ConversionHelper.LimitText(query.PortalScope, AIKnowledgeLimits.PortalCodeMaxLength);
                    result.ResultData = await repository.GetAIRulesPackAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, AIRuleLogMessages.GetPackFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a staff rule (never locked).
        /// </summary>
        /// <remarks>
        /// Purpose: The Add Rule button of the AI Rules page.
        /// Request Flow: AIRuleController.SaveAIRule() -> AIRuleService.SaveAIRuleAsync() -> IAIRuleRepository.SaveAIRuleAsync().
        /// Validation Details: AIRuleDTOValidator ran before the action (code, category, effect, subject, qualifiers within their allowed values, the instruction, and the message when the effect needs one); the request must carry a user.
        /// Business Logic: The texts are trimmed. A rule added here is always a staff rule (IsLocked 0) and global (at most scoped to a portal, never to one customer); the locked flag is not part of the request. A code that
        /// already exists, a locked rule's code included, is a conflict. The procedure writes the history and audit rows and bumps the configuration version so the chat reloads the rules.
        /// Repository Interaction: Calls IAIRuleRepository.SaveAIRuleAsync() (AIAssistant.usp_Guardrail_Manage ActionId 1).
        /// Response Details: Created with "Saved successfully." and the rule id; UnAuthorized; Conflict ("A rule with this code already exists."); InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The rule.</param>
        /// <returns>ResultArgs with the new rule identifier.</returns>
        public async Task<ResultArgs> SaveAIRuleAsync(AIRuleDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    input.PortalScope = ConversionHelper.LimitText(input.PortalScope, AIKnowledgeLimits.PortalCodeMaxLength);
                    input.AppliesToVerb = ConversionHelper.LimitText(input.AppliesToVerb, AIRuleLimits.VerbMaxLength);
                    input.InstructionEn = ConversionHelper.LimitText(input.InstructionEn, AIRuleLimits.InstructionMaxLength) ?? string.Empty;
                    input.MessageEn = ConversionHelper.LimitText(input.MessageEn, AIRuleLimits.MessageMaxLength);
                    input.MessageEs = ConversionHelper.LimitText(input.MessageEs, AIRuleLimits.MessageMaxLength);
                    var saved = await repository.SaveAIRuleAsync(input);
                    (result.StatusCode, result.StatusMessage) = saved.Id > 0 ? (ErrorCodes.Created, ErrorMessages.SavedSuccessfully) : (ErrorCodes.Conflict, AIRuleMessages.CodeExists);
                    result.ResultData = saved.Id > 0 ? saved.Id : null;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, AIRuleLogMessages.SaveRuleFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Changes a staff rule.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the rule form of the AI Rules page.
        /// Request Flow: AIRuleController.UpdateAIRule() -> AIRuleService.UpdateAIRuleAsync() -> IAIRuleRepository.UpdateAIRuleAsync().
        /// Validation Details: AIRuleUpdateDTOValidator ran before the action (the same rules as an add, and a positive id); the request must carry a user.
        /// Business Logic: The texts are trimmed. A LOCKED rule is never changed: the procedure refuses it, records the attempt in the rule history and the audit log, and the service answers Forbidden with
        /// "This rule is locked and cannot be changed." and logs a warning. The code and the active flag are not changed here. The Spanish text becomes unreviewed again.
        /// Repository Interaction: Calls IAIRuleRepository.UpdateAIRuleAsync() (AIAssistant.usp_Guardrail_Manage ActionId 2).
        /// Response Details: Success with "Updated successfully."; UnAuthorized; Forbidden (locked rule); NotFound ("The rule was not found."); InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The rule identifier and its new values.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> UpdateAIRuleAsync(AIRuleUpdateDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    input.PortalScope = ConversionHelper.LimitText(input.PortalScope, AIKnowledgeLimits.PortalCodeMaxLength);
                    input.AppliesToVerb = ConversionHelper.LimitText(input.AppliesToVerb, AIRuleLimits.VerbMaxLength);
                    input.InstructionEn = ConversionHelper.LimitText(input.InstructionEn, AIRuleLimits.InstructionMaxLength) ?? string.Empty;
                    input.MessageEn = ConversionHelper.LimitText(input.MessageEn, AIRuleLimits.MessageMaxLength);
                    input.MessageEs = ConversionHelper.LimitText(input.MessageEs, AIRuleLimits.MessageMaxLength);
                    var updated = await repository.UpdateAIRuleAsync(input);
                    (result.StatusCode, result.StatusMessage) = updated.RowsAffected switch
                    {
                        > 0 => (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully),
                        AIRuleOutcome.Locked => (ErrorCodes.Forbidden, AIRuleMessages.RuleLocked),
                        _ => (ErrorCodes.NotFound, AIRuleMessages.RuleNotFound)
                    };
                    if (updated.RowsAffected == AIRuleOutcome.Locked)
                    {
                        AppLogger.LogWarning(logger, null, AIRuleLogMessages.LockedChangeRefused, input.Id, userContext.UserId);
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, AIRuleLogMessages.UpdateRuleFailed, input.Id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Switches a staff rule on or off.
        /// </summary>
        /// <remarks>
        /// Purpose: The Activate and Deactivate buttons of the AI Rules page: a staff rule is switched off instead of deleted.
        /// Request Flow: AIRuleController.UpdateAIRuleStatus() -> AIRuleService.UpdateAIRuleStatusAsync() -> IAIRuleRepository.UpdateAIRuleStatusAsync().
        /// Validation Details: AIRuleStatusDTOValidator ran before the action (a positive id); the request must carry a user.
        /// Business Logic: A LOCKED rule can never be switched off (or on): the procedure refuses it, records the attempt, and the service answers Forbidden with "This rule is locked and cannot be changed." and logs
        /// a warning. A rule that already is in the requested state is not written and answers Success with "The rule is already in this state."
        /// Repository Interaction: Calls IAIRuleRepository.UpdateAIRuleStatusAsync() (AIAssistant.usp_Guardrail_Manage ActionId 6).
        /// Response Details: Success with "Updated successfully."; UnAuthorized; Forbidden (locked rule); NotFound ("The rule was not found."); InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The rule identifier and the new state.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> UpdateAIRuleStatusAsync(AIRuleStatusDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    var updated = await repository.UpdateAIRuleStatusAsync(input);
                    (result.StatusCode, result.StatusMessage) = updated.RowsAffected switch
                    {
                        > 0 => (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully),
                        AIRuleOutcome.NoChange => (ErrorCodes.Success, AIRuleMessages.NoChange),
                        AIRuleOutcome.Locked => (ErrorCodes.Forbidden, AIRuleMessages.RuleLocked),
                        _ => (ErrorCodes.NotFound, AIRuleMessages.RuleNotFound)
                    };
                    if (updated.RowsAffected == AIRuleOutcome.Locked)
                    {
                        AppLogger.LogWarning(logger, null, AIRuleLogMessages.LockedChangeRefused, input.Id, userContext.UserId);
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, AIRuleLogMessages.UpdateStatusFailed, input.Id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion PUT Methods
    }
}
