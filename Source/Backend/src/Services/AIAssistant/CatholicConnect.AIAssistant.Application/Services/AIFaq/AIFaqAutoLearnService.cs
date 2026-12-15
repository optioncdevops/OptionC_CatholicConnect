namespace CatholicConnect.AIAssistant.Application.Services.AIFaq
{
    /// <summary>
    /// Business-logic implementation of IAIFaqAutoLearnService, the automatic FAQ job.
    /// Service Responsibility:
    /// - Turns the questions people ask most into Active FAQ entries with no human step. It has no signed-in user (the job runs inside the service): the user of the repositories is empty, so CreatedBy and
    ///   UpdatedBy of the entries it makes are 0 (the columns are plain nullable integers with no key, so 0 is accepted and marks "made by the job"). It reads the settings of AIChat live at every run, never
    ///   writes chat text to a log (counts and identifiers only) and never throws: one bad question never stops the batch.
    /// </summary>
    public class AIFaqAutoLearnService(IAIQuestionRepository questions, IAIFaqRepository faqs, IAIFaqScreeningService screening, IOptions<AIChatSetting> options, ILogger<AIFaqAutoLearnService> logger): IAIFaqAutoLearnService
    {
        #region POST Methods

        /// <summary>
        /// Runs one cycle of the automatic FAQ job.
        /// </summary>
        /// <remarks>
        /// Purpose: The body of the automatic FAQ job: the same two steps staff do by hand (Make FAQ Entry, then Activate), for the questions asked often enough.
        /// Request Flow: AIFaqAutoLearnHostedService -> AIFaqAutoLearnService.RunAIFaqAutoLearnAsync() -> IAIQuestionRepository.GetAIQuestionAutoLearnCandidatesAsync(), PromoteAIQuestionAsync(), DismissAIQuestionAsync() and IAIFaqRepository.GetAIFaqByIdAsync(), UpdateAIFaqStatusAsync().
        /// Validation Details: None; the batch bounds and the minimum asks come from the AIChat settings, which normalise them.
        /// Business Logic: 1) Nothing is done (Success, Ran false) when AIChat:FaqAutoLearnEnabled, AIChat:QuestionStatEnabled or AIChat:FaqEnabled is off. 2) The candidates are read in SQL: asked at least
        /// FaqAutoLearnMinAsks times with no more thumbs down than thumbs up, OR given at least FaqLearnMinThumbsUp thumbs up with more thumbs up than thumbs down (a question with more thumbs down than up is
        /// never learned), not promoted, not dismissed, with a sample question and a sample answer, most asked first, at most FaqAutoLearnBatchSize, and whose question is not already a question or a phrase of
        /// ANY FAQ entry of its scope (a Retired entry included, so a retired question is never learned again). 3) Each candidate is screened exactly as the Make FAQ Entry button screens it (AIFaqSampleScreening: the
        /// sample question, then the sample answer: personal data, the safety rules and the names of every organization). A refusal is final (the sample text never changes), so the question is dismissed (IsDismissed,
        /// shown again by staff with Include Dismissed) and not tried again. 4) A question that passed is promoted (usp_QuestionStat_Manage ActionId 6, which stays the one place that makes the entry and sets PromotedFaqId).
        /// A procedure outcome below 1 (another instance or a person promoted it first, an entry or phrase appeared since the read) is a skip, never an error. 5) The new Draft is read back, its stored answer is screened
        /// again and it is activated through the status procedure staff use (usp_Faq_Manage ActionId 6, status Active). An entry that cannot be activated stays a Draft (the retention job clears an unedited one
        /// later). A question that throws is logged and counted and the batch goes on; it is read again at the next run. Several instances may run the job: the promote procedure locks the row (UPDLOCK), so a lost
        /// race answers AlreadyPromoted, which is a skip, and only the instance that made the entry activates it.
        /// Repository Interaction: See the request flow; every write is a stored procedure call (ActionId 6 of usp_QuestionStat_Manage, ActionId 2 of usp_QuestionStat_Manage for the dismiss, ActionId 6 of usp_Faq_Manage).
        /// Response Details: Success with the AIFaqAutoLearnRunResult counts; InternalServerError (logged) when the candidates could not be read.
        /// </remarks>
        /// <returns>ResultArgs containing the AIFaqAutoLearnRunResult.</returns>
        public async Task<ResultArgs> RunAIFaqAutoLearnAsync()
        {
            var result = new ResultArgs { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.Success };
            var run = new AIFaqAutoLearnRunResult();
            result.ResultData = run;
            try
            {
                var setting = options.Value;
                if (!setting.FaqAutoLearnEnabled || !setting.QuestionStatEnabled || !setting.FaqEnabled)
                {
                    return result;
                }

                run.Ran = true;
                var candidates = await questions.GetAIQuestionAutoLearnCandidatesAsync(new AIQuestionAutoLearnQueryDTO { MinAskCount = setting.FaqAutoLearnMinAsks, MinThumbsUp = setting.FaqLearnMinThumbsUp, BatchSize = setting.FaqAutoLearnBatchSize });
                foreach (var candidate in candidates)
                {
                    run.Examined++;
                    try
                    {
                        if (string.IsNullOrWhiteSpace(candidate.SampleQuestion) || string.IsNullOrWhiteSpace(candidate.SampleAnswer))
                        {
                            run.Skipped++;
                            continue;
                        }

                        string? refusedBy = await AIFaqSampleScreening.ScreenSampleAsync(screening, candidate.SampleQuestion, candidate.SampleAnswer, candidate.PortalCode);
                        if (refusedBy is not null)
                        {
                            run.Refused++;
                            await questions.DismissAIQuestionAsync(new AIQuestionDismissDTO { Id = candidate.Id, IsDismissed = true });
                            AppLogger.LogInformation(logger, null, AIFaqAutoLearnLogMessages.QuestionRefused, candidate.Id, refusedBy);
                            continue;
                        }

                        var promoted = await questions.PromoteAIQuestionAsync(new AIQuestionIdDTO { Id = candidate.Id });
                        int faqId = promoted.Id ?? 0;
                        if (faqId <= 0)
                        {
                            run.Skipped++;
                            AppLogger.LogInformation(logger, null, AIFaqAutoLearnLogMessages.QuestionNotPromoted, candidate.Id, faqId);
                            continue;
                        }

                        run.Promoted++;
                        var entry = await faqs.GetAIFaqByIdAsync(new AIFaqIdDTO { Id = faqId });
                        if (entry is null || string.IsNullOrWhiteSpace(entry.AnswerText))
                        {
                            run.Skipped++;
                            AppLogger.LogInformation(logger, null, AIFaqAutoLearnLogMessages.EntryLeftDraft, faqId, AIFaqAutoLearnReason.NoAnswer);
                            continue;
                        }

                        if (await AIFaqSampleScreening.ScreenTextAsync(screening, entry.AnswerText, entry.PortalCode) is not null)
                        {
                            run.Skipped++;
                            AppLogger.LogInformation(logger, null, AIFaqAutoLearnLogMessages.EntryLeftDraft, faqId, AIFaqAutoLearnReason.AnswerRefused);
                            continue;
                        }

                        var activated = await faqs.UpdateAIFaqStatusAsync(new AIFaqStatusDTO { Id = faqId, Status = AIFaqStatus.Active });
                        if (activated.RowsAffected > 0)
                        {
                            run.Activated++;
                        }
                        else
                        {
                            run.Skipped++;
                            AppLogger.LogInformation(logger, null, AIFaqAutoLearnLogMessages.EntryLeftDraft, faqId, AIFaqAutoLearnReason.NotActivated);
                        }
                    }
                    catch (Exception ex)
                    {
                        run.Failed++;
                        AppLogger.LogError(logger, ex, AIFaqAutoLearnLogMessages.QuestionFailed, candidate.Id);
                    }
                }

                if (run.Examined > 0)
                {
                    AppLogger.LogInformation(logger, null, AIFaqAutoLearnLogMessages.RunFinished, run.Examined, run.Promoted, run.Activated, run.Refused, run.Skipped, run.Failed);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, AIFaqAutoLearnLogMessages.RunFailed);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods
    }
}
