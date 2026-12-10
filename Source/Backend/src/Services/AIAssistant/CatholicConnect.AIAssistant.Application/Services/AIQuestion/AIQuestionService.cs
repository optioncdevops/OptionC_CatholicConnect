namespace CatholicConnect.AIAssistant.Application.Services.AIQuestion
{
    /// <summary>
    /// Business-logic implementation of IAIQuestionService for the top questions list of the AI FAQ page.
    /// Service Responsibility:
    /// - Owns the ResultArgs responses, maps every outcome of AIAssistant.usp_QuestionStat_Manage to an explicit status code and a sentence-case message, and logs failures. A statistic row is never
    ///   deleted (it is dismissed). The rows hold no user, account or organization, so the list is the same for every staff user. The staff user of a change is the signed-in user (in the repository).
    /// </summary>
    public class AIQuestionService(IAIQuestionRepository repository, IAIFaqScreeningService screening, UserContextData userContext, ILogger<AIQuestionService> logger): IAIQuestionService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the asked questions, the most asked first.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the top questions grid of the AI FAQ page (server-side paging, sort and filters).
        /// Request Flow: AIQuestionController.GetAIQuestionList() -> AIQuestionService.GetAIQuestionListAsync() -> IAIQuestionRepository.GetAIQuestionListAsync().
        /// Validation Details: AIQuestionQueryDTOValidator ran before the action (paging, the filters within their allowed values, sort column); the request must carry a user.
        /// Business Logic: None; with no sort the most asked question comes first, dismissed questions are hidden unless IncludeDismissed is true, and NotPromoted lists only the questions with no FAQ entry.
        /// Repository Interaction: Calls IAIQuestionRepository.GetAIQuestionListAsync() (AIAssistant.usp_QuestionStat_Manage ActionId 5, one page and the total count in one call).
        /// Response Details: Success with "Data retrieved successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The filters and the paging columns.</param>
        /// <returns>ResultArgs containing the PagedResult of AIQuestionListResult.</returns>
        public async Task<ResultArgs> GetAIQuestionListAsync(AIQuestionQueryDTO query)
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
                    result.ResultData = await repository.GetAIQuestionListAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, AIQuestionLogMessages.GetQuestionsFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one asked question with its sample answer.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the detail of a top question on the AI FAQ page: the sample question and the latest model answer that help staff write the FAQ entry.
        /// Request Flow: AIQuestionController.GetAIQuestionById() -> AIQuestionService.GetAIQuestionByIdAsync() -> IAIQuestionRepository.GetAIQuestionByIdAsync().
        /// Validation Details: AIQuestionIdDTOValidator ran before the action (a positive id); the request must carry a user.
        /// Business Logic: None. The samples are empty once the retention job cleared them (the counts stay).
        /// Repository Interaction: Calls IAIQuestionRepository.GetAIQuestionByIdAsync() (AIAssistant.usp_QuestionStat_Manage ActionId 4).
        /// Response Details: Success with "Data retrieved successfully." and the question; UnAuthorized; NotFound ("The question was not found."); InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The statistic identifier.</param>
        /// <returns>ResultArgs containing the AIQuestionResult.</returns>
        public async Task<ResultArgs> GetAIQuestionByIdAsync(AIQuestionIdDTO input)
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
                    var question = await repository.GetAIQuestionByIdAsync(input);
                    (result.StatusCode, result.StatusMessage) = question is null ? (ErrorCodes.NotFound, AIQuestionMessages.QuestionNotFound) : (ErrorCodes.Success, ErrorMessages.DataRetrievedSuccessfully);
                    result.ResultData = question;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, AIQuestionLogMessages.GetQuestionFailed, input.Id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Makes a Draft FAQ entry from an asked question.
        /// </summary>
        /// <remarks>
        /// Purpose: The Make FAQ Entry button of the top questions list: the entry takes the sample question and the latest model answer, so staff only review and activate it.
        /// Request Flow: AIQuestionController.PromoteAIQuestion() -> AIQuestionService.PromoteAIQuestionAsync() -> IAIQuestionRepository.PromoteAIQuestionAsync().
        /// Validation Details: AIQuestionIdDTOValidator ran before the action (a positive id); the request must carry a user.
        /// Business Logic: The entry is a Draft in the portal, page and language of the question, stamped with the current Published knowledge version, with the sample question as its canonical question
        /// and phrase and the sample answer as its answer (empty when none was kept). It never answers until staff activate it (which screens the answer). A question that was already promoted, that has no
        /// sample left (the retention job cleared it), whose FAQ entry already exists, or whose question is already a phrase of another entry, is refused.
        /// Before anything is made the sample question and the sample answer are READ and SCREENED like a staff-written answer (IAIFaqScreeningService: personal data, the safety rules of the chat and the names of
        /// EVERY organization from the in-memory list); a hit is refused with 422 and the standard "refused by the safety rule" message, and nothing is created. The chat-derived text of the Draft does not live
        /// forever: when nobody edits or activates the entry, the retention job clears its answer and phrases after ChatTextRetentionDays (usp_Retention_Manage ActionId 5, script 037).
        /// Repository Interaction: Calls IAIQuestionRepository.GetAIQuestionByIdAsync() (usp_QuestionStat_Manage ActionId 4, to screen the sample) and PromoteAIQuestionAsync() (AIAssistant.usp_QuestionStat_Manage ActionId 6).
        /// Response Details: Created with "Saved successfully." and the new FAQ entry id; UnAuthorized; NotFound; Conflict (already promoted, entry or phrase exists); UnprocessableEntity (no sample kept, or the sample was refused by the screen); InternalServerError (logged; also when the list of organization names cannot be loaded: nothing is made).
        /// </remarks>
        /// <param name="input">The statistic identifier.</param>
        /// <returns>ResultArgs with the new FAQ entry identifier.</returns>
        public async Task<ResultArgs> PromoteAIQuestionAsync(AIQuestionIdDTO input)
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
                    // The chat-derived text is screened at promote time with the same checks as a staff-written answer, including the names of EVERY organization (the in-memory list): the sample
                    // question (which becomes the question and the phrase of the entry) and the sample answer. A hit is refused with the standard message and nothing is made.
                    var sample = await repository.GetAIQuestionByIdAsync(input);
                    string? refusedBy = null;
                    if (sample is not null && !string.IsNullOrWhiteSpace(sample.SampleQuestion))
                    {
                        var questionVerdict = await screening.ScreenAnswerAsync(new AIFaqScreenRequest { AnswerText = sample.SampleQuestion.Trim(), PortalCode = sample.PortalCode });
                        refusedBy = questionVerdict.IsAllowed ? null : questionVerdict.RuleCode ?? string.Empty;
                        if (refusedBy is null && !string.IsNullOrWhiteSpace(sample.SampleAnswer))
                        {
                            var answerVerdict = await screening.ScreenAnswerAsync(new AIFaqScreenRequest { AnswerText = sample.SampleAnswer.Trim(), PortalCode = sample.PortalCode });
                            refusedBy = answerVerdict.IsAllowed ? null : answerVerdict.RuleCode ?? string.Empty;
                        }
                    }

                    if (refusedBy is not null)
                    {
                        result.StatusCode = ErrorCodes.UnprocessableEntity;
                        result.StatusMessage = AIFaqMessages.ForScreen(refusedBy);
                        return result;
                    }

                    var promoted = await repository.PromoteAIQuestionAsync(input);
                    (result.StatusCode, result.StatusMessage) = promoted.Id switch
                    {
                        > 0 => (ErrorCodes.Created, ErrorMessages.SavedSuccessfully),
                        AIQuestionOutcome.NotFound => (ErrorCodes.NotFound, AIQuestionMessages.QuestionNotFound),
                        AIQuestionOutcome.AlreadyPromoted => (ErrorCodes.Conflict, AIQuestionMessages.AlreadyPromoted),
                        AIQuestionOutcome.NoSample => (ErrorCodes.UnprocessableEntity, AIQuestionMessages.NoSample),
                        AIQuestionOutcome.Duplicate => (ErrorCodes.Conflict, AIQuestionMessages.FaqExists),
                        _ => (ErrorCodes.Conflict, AIQuestionMessages.PhraseInUse)
                    };
                    result.ResultData = promoted.Id > 0 ? promoted.Id : null;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, AIQuestionLogMessages.PromoteFailed, input.Id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Hides an asked question from the top list, or shows it again.
        /// </summary>
        /// <remarks>
        /// Purpose: The Dismiss button of the top questions list: a question staff do not want to see is hidden, never deleted, and can be shown again.
        /// Request Flow: AIQuestionController.DismissAIQuestion() -> AIQuestionService.DismissAIQuestionAsync() -> IAIQuestionRepository.DismissAIQuestionAsync().
        /// Validation Details: AIQuestionDismissDTOValidator ran before the action (a positive id); the request must carry a user.
        /// Business Logic: IsDismissed true hides the question (the signed-in user and the time are kept), false shows it again. A question already in that state is not written and answers Success with
        /// "The question is already in this state."
        /// Repository Interaction: Calls IAIQuestionRepository.DismissAIQuestionAsync() (AIAssistant.usp_QuestionStat_Manage ActionId 2).
        /// Response Details: Success with "Updated successfully."; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The statistic identifier and the new state.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> DismissAIQuestionAsync(AIQuestionDismissDTO input)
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
                    var updated = await repository.DismissAIQuestionAsync(input);
                    (result.StatusCode, result.StatusMessage) = updated.RowsAffected switch
                    {
                        > 0 => (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully),
                        AIQuestionOutcome.NoChange => (ErrorCodes.Success, AIQuestionMessages.NoChange),
                        _ => (ErrorCodes.NotFound, AIQuestionMessages.QuestionNotFound)
                    };
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, AIQuestionLogMessages.DismissFailed, input.Id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion PUT Methods
    }
}
