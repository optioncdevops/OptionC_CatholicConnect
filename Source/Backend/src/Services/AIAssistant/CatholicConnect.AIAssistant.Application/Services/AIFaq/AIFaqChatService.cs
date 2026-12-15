namespace CatholicConnect.AIAssistant.Application.Services.AIFaq
{
    /// <summary>
    /// Business-logic implementation of IAIFaqChatService: the FAQ and the question statistics as the chat uses them.
    /// Service Responsibility:
    /// - Finds an answer in the FAQ before any model call (exact key first, then the keyword overlap over a small set of candidates), refuses a question that looks like it carries personal data, an entry
    ///   of another language than the chat, an answer that breaks a safety rule or names any organization, and a user who reached the per-day limit of FAQ answers, and returns the answer with its
    ///   estimated saved tokens.
    /// - Records an answer from the FAQ (hit counters and usage row) and the question statistics. The statistics are tenant-agnostic: they hold no user, account or organization. A question is counted
    ///   ONLY when it is the FIRST message of its conversation (so a history the user steered can neither produce a sample nor inflate a count; this holds for the FAQ hit counter too), and it is not
    ///   recorded AT ALL, not even as a count, when it or the reply looks like personal data or holds the name of the signed-in user or of any organization (the unsalted key of such a question must never
    ///   be stored).
    /// - None of its methods throws: every error is logged as a warning and the chat goes on, because a FAQ or a statistic must never make a chat fail. The diocese, parish and user come only
    ///   from UserContextData.
    /// </summary>
    public class AIFaqChatService(IAIFaqRepository faqRepository, IAIQuestionRepository questionRepository, IAIChatRepository chatRepository, IAIFaqScreeningService screening, IAIFaqTenantNameService tenantNames, UserContextData userContext, IOptions<AIChatSetting> options, ILogger<AIFaqChatService> logger): IAIFaqChatService
    {
        #region GET Methods

        /// <summary>
        /// Finds the FAQ answer for a question.
        /// </summary>
        /// <remarks>
        /// Purpose: Answer a repeated question from the database with no model tokens.
        /// Request Flow: AIChatService.SendAIChatMessageAsync() -> AIFaqChatService.FindAnswerAsync() -> IAIFaqRepository, IAIChatRepository, IAIFaqScreeningService.
        /// Validation Details: The message was already screened by the rule engine; a message with no letter or digit is not looked up.
        /// Business Logic: 1) Nothing is looked up when AIChat:FaqEnabled is false, when the message has no word, or when it looks like it carries personal data (an e-mail address, a phone number, a long
        /// number): such a question is never answered from the FAQ. 2) The exact match: the Active entry that has a phrase with the same key (the SHA-256 of the normalized question) in the portal and
        /// language; the entry of the page wins over the entry of every page. 3) No exact match and at least AIChat:FaqMinTokens keywords: the Active phrases of the portal, page and language (at most
        /// AIChat:FaqMaxCandidates) are compared by keyword overlap (the keyword set of the question is split once and compared with every candidate) and the best one at or above
        /// AIChat:FaqSimilarityThreshold wins; its entry is read. 4) An entry whose language is not the chat language is refused (an English entry never answers a Spanish chat). 5) When
        /// AIChat:FaqAnswersPerUserPerDay is above 0 and an entry was found, the answers from the FAQ the user already received today (UTC) are counted with one indexed read; at or over the limit the
        /// question goes to the model path (which has its own per-day limits), so one account cannot write an unlimited number of usage rows. 6) The answer is screened by the same engine as a model
        /// answer plus the personal data check and the organization-name check against the in-memory list (a FAQ answer is global text: ANY organization name blocks it, the user's own too); a refused
        /// answer is not used, and when the list of names cannot be loaded nothing is served (fail closed: the chat continues with the model). An entry written against an older knowledge version still
        /// answers: a FAQ answer is staff-approved text, and the staff list flags the entry for review.
        /// Repository Interaction: IAIFaqRepository.FindAIFaqExactAsync() (usp_Faq_Lookup ActionId 1), GetAIFaqCandidatesAsync() (ActionId 2), GetAIFaqAnswerByIdAsync() (ActionId 3) and, when the
        /// limit is on, IAIChatRepository.GetDailyFaqAnswerCountAsync() (usp_Chat_Manage ActionId 7).
        /// Response Details: The answer, or null. An exception is caught, logged as a warning (AIFaqLogMessages.LookupFailed) and answered with null.
        /// </remarks>
        /// <param name="request">The portal, page, language and message.</param>
        /// <returns>The answer to give, or null.</returns>
        public async Task<AIFaqChatAnswer?> FindAnswerAsync(AIFaqChatRequest request)
        {
            ArgumentNullException.ThrowIfNull(request);
            var setting = options.Value;
            if (!setting.FaqEnabled)
            {
                return null;
            }

            try
            {
                if (AIFaqMatcher.Normalize(request.Message).Length == 0 || AIFaqMatcher.LooksPersonal(request.Message))
                {
                    return null;
                }

                var lookup = new AIFaqLookupDTO { PortalCode = request.PortalCode, RoutePath = request.RoutePath, Language = request.Language, PhraseKeyHex = AIFaqMatcher.Key(request.Message), MaxCandidates = setting.FaqMaxCandidates };
                var entry = await faqRepository.FindAIFaqExactAsync(lookup);
                if (entry is null)
                {
                    string tokenSet = AIFaqMatcher.TokenSet(request.Message);
                    if (AIFaqMatcher.CountTokens(tokenSet) >= setting.FaqMinTokens)
                    {
                        var candidates = await faqRepository.GetAIFaqCandidatesAsync(lookup);
                        var best = AIFaqMatcher.FindBest(candidates, tokenSet, setting.FaqSimilarityThreshold, setting.FaqMinTokens);
                        if (best is not null)
                        {
                            lookup.Id = best.FaqId;
                            entry = await faqRepository.GetAIFaqAnswerByIdAsync(lookup);
                        }
                    }
                }

                if (entry is null)
                {
                    return null;
                }

                if (!string.Equals(entry.Language, request.Language, StringComparison.OrdinalIgnoreCase))
                {
                    AppLogger.LogWarning(logger, null, AIFaqLogMessages.LanguageMismatch, entry.Id, userContext.UserId);
                    return null;
                }

                string answer = entry.AnswerText.Trim();
                if (answer.Length == 0)
                {
                    return null;
                }

                if (setting.FaqAnswersPerUserPerDay > 0)
                {
                    var today = await chatRepository.GetDailyFaqAnswerCountAsync(userContext.UserId);
                    if (today.UserFaqAnswers >= setting.FaqAnswersPerUserPerDay)
                    {
                        AppLogger.LogWarning(logger, null, AIFaqLogMessages.DailyFaqLimitReached, userContext.UserId, today.UserFaqAnswers, setting.FaqAnswersPerUserPerDay);
                        return null;
                    }
                }

                var verdict = await screening.ScreenAnswerAsync(new AIFaqScreenRequest { AnswerText = answer, PortalCode = request.PortalCode });
                if (!verdict.IsAllowed)
                {
                    AppLogger.LogWarning(logger, null, AIFaqLogMessages.AnswerRefusedAtServe, entry.Id, verdict.RuleCode ?? string.Empty, userContext.UserId);
                    return null;
                }

                return new AIFaqChatAnswer { FaqId = entry.Id, AnswerText = answer, SavedTokens = entry.EstimatedTokensSaved ?? setting.FaqEstimatedTokensPerAnswer };
            }
            catch (Exception ex)
            {
                AppLogger.LogWarning(logger, ex, AIFaqLogMessages.LookupFailed, userContext.UserId);
                return null;
            }
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Records an answer from the FAQ: the hit counters and the usage row, then the question statistic of a first message.
        /// </summary>
        /// <remarks>
        /// Purpose: Make the savings visible (usage rows with Source FAQ and the saved tokens) and count the question.
        /// Request Flow: AIChatService.SendAIChatMessageAsync() -> AIFaqChatService.RecordFaqAnswerAsync() -> IAIFaqRepository.RecordAIFaqHitAsync() and IAIQuestionRepository.RecordAIQuestionAsync().
        /// Validation Details: None; the chat passes what it answered.
        /// Business Logic: The usage row has no key, provider or model, is not billable and has four token counts of 0; its SavedTokens is the estimate. The two writes are separate and each failure is
        /// logged and swallowed. The statistic (FaqHitCount) is written only when AIChat:QuestionStatEnabled is true AND the message was the FIRST message of its conversation (the same rule as a model
        /// answer: a steered history cannot inflate a count), and it is skipped ENTIRELY when the question looks like personal data or holds the name of the signed-in user or of any organization (the key
        /// of such a question is never stored); a question answered from the FAQ keeps no sample (the FAQ already has its answer).
        /// Repository Interaction: usp_Faq_Manage ActionId 7 and usp_QuestionStat_Manage ActionId 1.
        /// Response Details: Nothing; a failure is logged as a warning.
        /// </remarks>
        /// <param name="request">What was answered.</param>
        /// <returns>A task that ends when the records are written or have failed.</returns>
        public async Task RecordFaqAnswerAsync(AIFaqAnsweredRequest request)
        {
            ArgumentNullException.ThrowIfNull(request);
            try
            {
                await faqRepository.RecordAIFaqHitAsync(new AIFaqHitDTO
                {
                    FaqId = request.FaqId,
                    AccountId = request.AccountId,
                    UserId = userContext.UserId,
                    ConversationId = request.ConversationId,
                    LatencyMs = request.LatencyMs,
                    SavedTokens = request.SavedTokens
                });
            }
            catch (Exception ex)
            {
                AppLogger.LogWarning(logger, ex, AIFaqLogMessages.HitNotRecorded, request.FaqId, userContext.UserId);
            }

            if (!options.Value.QuestionStatEnabled || !request.IsFirstTurn)
            {
                return;
            }

            try
            {
                if (AIFaqMatcher.Normalize(request.Message).Length == 0 || AIFaqMatcher.LooksPersonal(request.Message)
                    || AIFaqMatcher.ContainsPersonName(request.Message, userContext.UserDetails.Take(1).SelectMany(user => new[] { user.FirstName, user.LastName }))
                    || await tenantNames.ContainsTenantNameAsync(request.Message))
                {
                    return;
                }

                await questionRepository.RecordAIQuestionAsync(new AIQuestionRecordDTO
                {
                    PortalCode = request.PortalCode,
                    RoutePath = request.RoutePath,
                    Language = request.Language,
                    QuestionKeyHex = AIFaqMatcher.Key(request.Message),
                    AnswerSource = AIQuestionAnswerSource.Faq
                });
            }
            catch (Exception ex)
            {
                AppLogger.LogWarning(logger, ex, AIQuestionLogMessages.StatNotRecorded, userContext.UserId);
            }
        }

        /// <summary>
        /// Records the question statistic of a first message the model answered.
        /// </summary>
        /// <remarks>
        /// Purpose: Show staff what users ask that the FAQ does not answer yet.
        /// Request Flow: AIChatService.SendAIChatMessageAsync() -> AIFaqChatService.RecordModelAnswerAsync() -> IAIFaqTenantNameService and IAIQuestionRepository.RecordAIQuestionAsync().
        /// Validation Details: None.
        /// Business Logic: Nothing is recorded when AIChat:QuestionStatEnabled is false, when the message was NOT the first message of its conversation (a conversation history the user steered could
        /// otherwise produce a sample or inflate a count), or when the message has no word. A question is skipped ENTIRELY, not even counted, because even a key made of it could be tested against guessed
        /// values, when the question or the reply looks like it carries personal data (an e-mail address, a phone number, a long number), holds the first or last name of the signed-in user, or holds the
        /// name of any organization (the in-memory list of normalized names; the result of the reply screen of the model path is reused, so the reply is not scanned twice; when the list cannot be loaded
        /// nothing is recorded: fail closed). Of the rows that are recorded, a sample question and a sample answer are kept only when the model's answer was not replaced by a safety rule and the
        /// question is at most 300 characters; the database keeps the FIRST sample of a row and never overwrites it with a later answer (first writer wins), and a sample lives 90 days from the moment it
        /// was written (the retention job clears it, then the next first message may write a new one). The row holds no user, account or organization.
        /// Repository Interaction: IAIFaqTenantNameService.ContainsTenantNameAsync() and usp_QuestionStat_Manage ActionId 1.
        /// Response Details: Nothing; a failure is logged as a warning.
        /// </remarks>
        /// <param name="request">The question and the answer that was shown.</param>
        /// <returns>A task that ends when the statistic is written or has failed.</returns>
        public async Task RecordModelAnswerAsync(AIModelAnsweredRequest request)
        {
            ArgumentNullException.ThrowIfNull(request);
            if (!options.Value.QuestionStatEnabled || !request.IsFirstTurn)
            {
                return;
            }

            try
            {
                if (AIFaqMatcher.Normalize(request.Message).Length == 0 || AIFaqMatcher.LooksPersonal(request.Message) || AIFaqMatcher.LooksPersonal(request.Reply) || request.ReplyHasForeignNames)
                {
                    return;
                }

                string both = $"{request.Message}\n{request.Reply}";
                if (AIFaqMatcher.ContainsPersonName(both, userContext.UserDetails.Take(1).SelectMany(user => new[] { user.FirstName, user.LastName })))
                {
                    return;
                }

                try
                {
                    if (await tenantNames.ContainsTenantNameAsync(both))
                    {
                        return;
                    }
                }
                catch (Exception ex)
                {
                    AppLogger.LogWarning(logger, ex, AIQuestionLogMessages.SampleCheckFailed, userContext.UserId);
                    return;
                }

                string? sampleQuestion = null;
                string? sampleAnswer = null;
                string? sampleTokenSet = null;
                if (!request.IsRefused && request.Message.Trim().Length <= AIFaqLimits.QuestionMaxLength)
                {
                    // Chat path, not a staff input: a model answer may be longer than the column, so it is cut to the column length here (a safety net, the question was already checked to fit)
                    sampleQuestion = ConversionHelper.LimitText(request.Message, AIFaqLimits.QuestionMaxLength);
                    sampleAnswer = ConversionHelper.LimitText(request.Reply, AIFaqLimits.AnswerMaxLength);
                    sampleTokenSet = AIFaqMatcher.TokenSet(request.Message);
                }

                await questionRepository.RecordAIQuestionAsync(new AIQuestionRecordDTO
                {
                    PortalCode = request.PortalCode,
                    RoutePath = request.RoutePath,
                    Language = request.Language,
                    QuestionKeyHex = AIFaqMatcher.Key(request.Message),
                    SampleQuestion = sampleQuestion,
                    SampleAnswer = sampleAnswer,
                    SampleTokenSet = sampleTokenSet,
                    AnswerSource = AIQuestionAnswerSource.Model
                });
            }
            catch (Exception ex)
            {
                AppLogger.LogWarning(logger, ex, AIQuestionLogMessages.StatNotRecorded, userContext.UserId);
            }
        }

        /// <summary>
        /// Records the rating the user gave an answer in the question statistics.
        /// </summary>
        /// <remarks>
        /// Purpose: Let the thumbs teach the FAQ: a question whose answers are rated up becomes a candidate of the automatic FAQ job, a question rated down is never learned by it, and a FAQ answer rated down is
        /// flagged for staff review.
        /// Request Flow: AIChatService.SaveAIChatFeedbackAsync() -> AIFaqChatService.RecordFeedbackAsync() -> IAIChatRepository.GetRatedQuestionAsync() and IAIQuestionRepository.RecordAIQuestionFeedbackAsync().
        /// Validation Details: None; the rating was validated and saved by the caller.
        /// Business Logic: Nothing is done when the rating did not change. The question behind the answer is read from the user's own conversation (the user message before the answer, never a value of the request),
        /// and the same question key the chat counted it under is built (AIFaqMatcher.Key). The key is used ONLY when the chat counted the question (AIChat:QuestionStatEnabled, the answer was stored as tracked,
        /// the question was the first message of its conversation) and the question passes the same checks as at the count: it has a word and does not look like personal data, hold the name of the signed-in
        /// user or of any organization; a question that is skipped there has no statistic row and keeps none (the procedure never creates a row). When the answer came from a FAQ entry, the entry's thumbs
        /// counters move too, whatever the key says, and a thumbs down moves an Active entry to Needs Review. The counters move by the difference between the previous and the new rating, so one user counts once
        /// per answer, a changed rating moves the count and a removed rating takes it back. The question text is used once for the key and is never stored or logged.
        /// Repository Interaction: usp_Chat_Manage ActionId 13 and usp_QuestionStat_Manage ActionId 7 (one transaction in the procedure).
        /// Response Details: Nothing; a failure (or a missing question) is logged as a warning and the rating stays saved.
        /// </remarks>
        /// <param name="request">The rated answer, the account and the rating before and after.</param>
        /// <returns>A task that ends when the counters are written or have failed.</returns>
        public async Task RecordFeedbackAsync(AIFaqFeedbackRequest request)
        {
            ArgumentNullException.ThrowIfNull(request);
            if (request.PreviousRating == request.Rating)
            {
                return;
            }

            try
            {
                var rated = await chatRepository.GetRatedQuestionAsync(request.MessageId, userContext.UserId, request.AccountId);
                if (rated is null)
                {
                    AppLogger.LogWarning(logger, null, AIFeedbackLogMessages.QuestionNotFound, request.MessageId, userContext.UserId);
                    return;
                }

                string? keyHex = null;
                if (options.Value.QuestionStatEnabled && rated.QuestionTracked && rated.IsFirstTurn && AIFaqMatcher.Normalize(rated.QuestionText).Length > 0 && !AIFaqMatcher.LooksPersonal(rated.QuestionText)
                    && !AIFaqMatcher.ContainsPersonName(rated.QuestionText, userContext.UserDetails.Take(1).SelectMany(user => new[] { user.FirstName, user.LastName })))
                {
                    try
                    {
                        keyHex = await tenantNames.ContainsTenantNameAsync(rated.QuestionText) ? null : AIFaqMatcher.Key(rated.QuestionText);
                    }
                    catch (Exception ex)
                    {
                        AppLogger.LogWarning(logger, ex, AIQuestionLogMessages.SampleCheckFailed, userContext.UserId);
                    }
                }

                if (keyHex is null && rated.FaqEntryId is null)
                {
                    return;
                }

                await questionRepository.RecordAIQuestionFeedbackAsync(new AIQuestionFeedbackDTO
                {
                    PortalCode = keyHex is null ? null : request.PortalCode,
                    RoutePath = rated.RoutePath,
                    Language = keyHex is null ? null : rated.Language,
                    QuestionKeyHex = keyHex,
                    FeedbackFaqId = rated.FaqEntryId,
                    PreviousRating = request.PreviousRating,
                    Rating = request.Rating
                });
            }
            catch (Exception ex)
            {
                AppLogger.LogWarning(logger, ex, AIFeedbackLogMessages.RecordLearningFailed, request.MessageId, userContext.UserId);
            }
        }

        #endregion POST Methods
    }
}
