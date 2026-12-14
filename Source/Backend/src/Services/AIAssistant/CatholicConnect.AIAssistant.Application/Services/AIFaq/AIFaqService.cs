namespace CatholicConnect.AIAssistant.Application.Services.AIFaq
{
    /// <summary>
    /// Business-logic implementation of IAIFaqService for the AI FAQ page.
    /// Service Responsibility:
    /// - Owns the ResultArgs responses, maps every outcome of AIAssistant.usp_Faq_Manage to an explicit status code and a sentence-case message, and logs failures. An entry is never deleted (it is
    ///   retired). The staff user of every change is the signed-in user (in the repository), never a value of the request.
    /// - Builds what the procedure stores from the request: the key of the question and the key and keyword set of every phrasing (AIFaqMatcher, the one rule set the chat also uses). It screens every answer
    ///   with the safety rules of the chat (IAIFaqScreeningService) before an entry is saved or activated: an answer that names a page that is not in the Published catalog, names an organization, holds personal
    ///   data or breaks any other rule of the chat is refused with 422.
    /// </summary>
    public class AIFaqService(IAIFaqRepository repository, IAIFaqScreeningService screening, UserContextData userContext, ILogger<AIFaqService> logger): IAIFaqService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the FAQ entries.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the FAQ grid of the AI FAQ page (server-side paging, sort and filters).
        /// Request Flow: AIFaqController.GetAIFaqList() -> AIFaqService.GetAIFaqListAsync() -> IAIFaqRepository.GetAIFaqListAsync().
        /// Validation Details: AIFaqQueryDTOValidator ran before the action (paging, the filters within their allowed values, sort column); the request must carry a user.
        /// Business Logic: None; with no sort the newest entry comes first. The result flags an Active entry written against an older knowledge version of its portal (NeedsReview).
        /// Repository Interaction: Calls IAIFaqRepository.GetAIFaqListAsync() (AIAssistant.usp_Faq_Manage ActionId 5, one page and the total count in one call).
        /// Response Details: Success with "Data retrieved successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The filters and the paging columns.</param>
        /// <returns>ResultArgs containing the PagedResult of AIFaqListResult.</returns>
        public async Task<ResultArgs> GetAIFaqListAsync(AIFaqQueryDTO query)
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
                    query.PortalCode = ConversionHelper.TrimToNull(query.PortalCode);
                    query.RoutePath = ConversionHelper.TrimToNull(query.RoutePath);
                    query.Language = ConversionHelper.TrimToNull(query.Language);
                    result.ResultData = await repository.GetAIFaqListAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, AIFaqLogMessages.GetFaqsFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one FAQ entry with its answer, its audit columns and its phrasings.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the form and detail of the AI FAQ page.
        /// Request Flow: AIFaqController.GetAIFaqById() -> AIFaqService.GetAIFaqByIdAsync() -> IAIFaqRepository.GetAIFaqByIdAsync().
        /// Validation Details: AIFaqIdDTOValidator ran before the action (a positive id); the request must carry a user.
        /// Business Logic: None.
        /// Repository Interaction: Calls IAIFaqRepository.GetAIFaqByIdAsync() (AIAssistant.usp_Faq_Manage ActionId 4, the entry and its phrasings in one call).
        /// Response Details: Success with "Data retrieved successfully." and the entry; UnAuthorized; NotFound ("The FAQ entry was not found."); InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The entry identifier.</param>
        /// <returns>ResultArgs containing the AIFaqResult.</returns>
        public async Task<ResultArgs> GetAIFaqByIdAsync(AIFaqIdDTO input)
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
                    var entry = await repository.GetAIFaqByIdAsync(input);
                    (result.StatusCode, result.StatusMessage) = entry is null ? (ErrorCodes.NotFound, AIFaqMessages.FaqNotFound) : (ErrorCodes.Success, ErrorMessages.DataRetrievedSuccessfully);
                    result.ResultData = entry;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, AIFaqLogMessages.GetFaqFailed, input.Id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a FAQ entry as a Draft with its phrasings.
        /// </summary>
        /// <remarks>
        /// Purpose: The Add FAQ button of the AI FAQ page, and the form that fills the answer of an entry made from a top question.
        /// Request Flow: AIFaqController.AddAIFaq() -> AIFaqService.AddAIFaqAsync() -> IAIFaqScreeningService, IAIFaqRepository.AddAIFaqAsync().
        /// Validation Details: AIFaqDTOValidator ran before the action (portal, language, page route, the question, the answer, at most 20 phrases within their lengths, the estimate); the request must carry a user.
        /// Business Logic: The texts are trimmed. The answer is screened with the safety rules of the chat and the names of every organization (the shared in-memory list: dioceses, parishes, congregations, provinces, seminaries; 422 when refused). The key of the question and the key and
        /// keyword set of each phrasing are computed here (the canonical question is always a phrase; equal phrasings are kept once). The entry starts as a Draft, stamped with the current Published knowledge
        /// version of its portal; activating it is a separate step that screens the answer again. A question that exists in the same portal, page and language, or a phrase another entry already uses, is a conflict.
        /// Repository Interaction: Calls IAIFaqRepository.AddAIFaqAsync() (AIAssistant.usp_Faq_Manage ActionId 1) after the screen.
        /// Response Details: Created with "Saved successfully." and the entry id; UnAuthorized; UnprocessableEntity (answer refused, unknown portal); Conflict (question or phrase already used); InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The entry.</param>
        /// <returns>ResultArgs with the new entry identifier.</returns>
        public async Task<ResultArgs> AddAIFaqAsync(AIFaqDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                    return result;
                }

                var save = new AIFaqSaveDTO
                {
                    PortalCode = ConversionHelper.TrimToNull(input.PortalCode) ?? string.Empty,
                    RoutePath = ConversionHelper.TrimToNull(input.RoutePath),
                    Language = ConversionHelper.TrimToNull(input.Language) ?? string.Empty,
                    QuestionText = ConversionHelper.TrimToNull(input.QuestionText) ?? string.Empty,
                    AnswerText = ConversionHelper.TrimToNull(input.AnswerText) ?? string.Empty,
                    EstimatedTokensSaved = input.EstimatedTokensSaved
                };
                save.Phrases = AIFaqMatcher.BuildPhrases(save.QuestionText, input.Phrases);
                save.QuestionKeyHex = AIFaqMatcher.Key(save.QuestionText);

                var screened = await screening.ScreenAnswerAsync(new AIFaqScreenRequest { AnswerText = save.AnswerText, PortalCode = save.PortalCode });
                if (!screened.IsAllowed)
                {
                    result.StatusCode = ErrorCodes.UnprocessableEntity;
                    result.StatusMessage = AIFaqMessages.ForScreen(screened.RuleCode);
                    return result;
                }

                var saved = await repository.AddAIFaqAsync(save);
                (result.StatusCode, result.StatusMessage) = saved.Id switch
                {
                    > 0 => (ErrorCodes.Created, ErrorMessages.SavedSuccessfully),
                    AIFaqOutcome.NotFound => (ErrorCodes.UnprocessableEntity, AIFaqMessages.PortalInvalid),
                    AIFaqOutcome.Duplicate => (ErrorCodes.Conflict, AIFaqMessages.QuestionExists),
                    AIFaqOutcome.PhraseInUse => (ErrorCodes.Conflict, AIFaqMessages.PhraseInUse),
                    _ => (ErrorCodes.UnprocessableEntity, AIFaqMessages.PhrasesInvalid)
                };
                result.ResultData = saved.Id > 0 ? saved.Id : null;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, AIFaqLogMessages.AddFaqFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Changes a FAQ entry and replaces its phrasings.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the FAQ form of the AI FAQ page. Saving also marks the entry as reviewed against the current Published knowledge version of its portal.
        /// Request Flow: AIFaqController.UpdateAIFaq() -> AIFaqService.UpdateAIFaqAsync() -> IAIFaqRepository.GetAIFaqByIdAsync(), IAIFaqScreeningService, IAIFaqRepository.UpdateAIFaqAsync().
        /// Validation Details: AIFaqUpdateDTOValidator ran before the action (the same rules as an add, and a positive id); the request must carry a user.
        /// Business Logic: The entry is read first (NotFound when it does not exist; its portal selects the routes the answer may name). The texts are trimmed and the answer is screened as on an add (422 when
        /// refused), whatever the status of the entry. The keys and keyword sets are rebuilt. The portal and the status do not change here; the page and language may. Another entry with the same question
        /// in the same portal, page and language, or a phrase another entry already uses, is a conflict.
        /// Repository Interaction: Calls IAIFaqRepository.GetAIFaqByIdAsync() (ActionId 4), then UpdateAIFaqAsync() (AIAssistant.usp_Faq_Manage ActionId 2).
        /// Response Details: Success with "Updated successfully."; UnAuthorized; NotFound; UnprocessableEntity (answer refused); Conflict; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The entry identifier and its new values.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> UpdateAIFaqAsync(AIFaqUpdateDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                    return result;
                }

                var existing = await repository.GetAIFaqByIdAsync(new AIFaqIdDTO { Id = input.Id });
                if (existing is null)
                {
                    result.StatusCode = ErrorCodes.NotFound;
                    result.StatusMessage = AIFaqMessages.FaqNotFound;
                    return result;
                }

                var save = new AIFaqSaveDTO
                {
                    Id = input.Id,
                    PortalCode = existing.PortalCode,
                    RoutePath = ConversionHelper.TrimToNull(input.RoutePath),
                    Language = ConversionHelper.TrimToNull(input.Language) ?? string.Empty,
                    QuestionText = ConversionHelper.TrimToNull(input.QuestionText) ?? string.Empty,
                    AnswerText = ConversionHelper.TrimToNull(input.AnswerText) ?? string.Empty,
                    EstimatedTokensSaved = input.EstimatedTokensSaved
                };
                save.Phrases = AIFaqMatcher.BuildPhrases(save.QuestionText, input.Phrases);
                save.QuestionKeyHex = AIFaqMatcher.Key(save.QuestionText);

                var screened = await screening.ScreenAnswerAsync(new AIFaqScreenRequest { AnswerText = save.AnswerText, PortalCode = save.PortalCode });
                if (!screened.IsAllowed)
                {
                    result.StatusCode = ErrorCodes.UnprocessableEntity;
                    result.StatusMessage = AIFaqMessages.ForScreen(screened.RuleCode);
                    return result;
                }

                var updated = await repository.UpdateAIFaqAsync(save);
                (result.StatusCode, result.StatusMessage) = updated.RowsAffected switch
                {
                    > 0 => (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully),
                    AIFaqOutcome.NotFound => (ErrorCodes.NotFound, AIFaqMessages.FaqNotFound),
                    AIFaqOutcome.Duplicate => (ErrorCodes.Conflict, AIFaqMessages.QuestionExists),
                    AIFaqOutcome.PhraseInUse => (ErrorCodes.Conflict, AIFaqMessages.PhraseInUse),
                    _ => (ErrorCodes.UnprocessableEntity, AIFaqMessages.PhrasesInvalid)
                };
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, AIFaqLogMessages.UpdateFaqFailed, input.Id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Changes the status of a FAQ entry; activating screens the answer.
        /// </summary>
        /// <remarks>
        /// Purpose: The Activate, Retire, Draft and Needs Review actions of the AI FAQ page: an entry is retired instead of deleted.
        /// Request Flow: AIFaqController.UpdateAIFaqStatus() -> AIFaqService.UpdateAIFaqStatusAsync() -> IAIFaqRepository.GetAIFaqByIdAsync(), IAIFaqScreeningService, IAIFaqRepository.UpdateAIFaqStatusAsync().
        /// Validation Details: AIFaqStatusDTOValidator ran before the action (a positive id, a status of 1 to 4); the request must carry a user.
        /// Business Logic: To ACTIVATE (status 2) the stored answer is read and screened with the safety rules of the chat and the names of every organization (the shared in-memory list); a violating answer is refused with 422 and the
        /// entry stays as it was. An entry with no answer cannot be activated (422). An entry that already has the status is not written and answers Success with "The entry already has this status."
        /// Leaving Retired is refused with a conflict when a phrase of the entry is now used by another entry of the same portal, page and language. Only an Active entry answers in the chat.
        /// Repository Interaction: Calls IAIFaqRepository.GetAIFaqByIdAsync() (ActionId 4, only to activate), then UpdateAIFaqStatusAsync() (AIAssistant.usp_Faq_Manage ActionId 6).
        /// Response Details: Success with "Updated successfully."; UnAuthorized; NotFound; UnprocessableEntity (answer refused or empty); Conflict (phrase in use); InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The entry identifier and the new status.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> UpdateAIFaqStatusAsync(AIFaqStatusDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                    return result;
                }

                if (input.Status == AIFaqStatus.Active)
                {
                    var existing = await repository.GetAIFaqByIdAsync(new AIFaqIdDTO { Id = input.Id });
                    if (existing is null)
                    {
                        result.StatusCode = ErrorCodes.NotFound;
                        result.StatusMessage = AIFaqMessages.FaqNotFound;
                        return result;
                    }

                    if (!string.IsNullOrWhiteSpace(existing.AnswerText))
                    {
                        var screened = await screening.ScreenAnswerAsync(new AIFaqScreenRequest { AnswerText = existing.AnswerText.Trim(), PortalCode = existing.PortalCode });
                        if (!screened.IsAllowed)
                        {
                            result.StatusCode = ErrorCodes.UnprocessableEntity;
                            result.StatusMessage = AIFaqMessages.ForScreen(screened.RuleCode);
                            return result;
                        }
                    }
                }

                var updated = await repository.UpdateAIFaqStatusAsync(input);
                (result.StatusCode, result.StatusMessage) = updated.RowsAffected switch
                {
                    > 0 => (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully),
                    AIFaqOutcome.NoChange => (ErrorCodes.Success, AIFaqMessages.NoChange),
                    AIFaqOutcome.NotFound => (ErrorCodes.NotFound, AIFaqMessages.FaqNotFound),
                    AIFaqOutcome.AnswerRequired => (ErrorCodes.UnprocessableEntity, AIFaqMessages.AnswerRequiredToActivate),
                    _ => (ErrorCodes.Conflict, AIFaqMessages.PhraseInUse)
                };
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, AIFaqLogMessages.UpdateStatusFailed, input.Id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion PUT Methods
    }
}
