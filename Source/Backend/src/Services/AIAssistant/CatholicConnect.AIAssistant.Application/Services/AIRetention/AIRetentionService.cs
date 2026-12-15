namespace CatholicConnect.AIAssistant.Application.Services.AIRetention
{
    /// <summary>
    /// Business-logic implementation of IAIRetentionService, the daily retention job.
    /// Service Responsibility:
    /// - Calls the six retention steps of AIAssistant.usp_Retention_Manage with the batch bounds of the AIRetention setting and logs the counts. Usage and ledger rows are never deleted; the retention
    ///   periods are rows of AIAssistant.Setting read by the procedure. It has no signed-in user (the job runs inside the service) and it never writes chat text to a log: counts only.
    /// </summary>
    public class AIRetentionService(IAIRetentionRepository repository, IOptions<AIRetentionSetting> options, ILogger<AIRetentionService> logger): IAIRetentionService
    {
        #region POST Methods

        /// <summary>
        /// Runs the six retention steps once.
        /// </summary>
        /// <remarks>
        /// Purpose: The body of the daily retention job.
        /// Request Flow: AIRetentionHostedService -> AIRetentionService.RunAIRetentionAsync() -> IAIRetentionRepository.PurgeAIChatTextAsync(), PurgeAIHistoryAsync(), PurgeAIQuestionSamplesAsync(), PurgeAIPromotedDraftsAsync(), PurgeAIQuestionSingletonsAsync() and PurgeAISecurityEventsAsync().
        /// Validation Details: None; the batch bounds come from the AIRetention setting and the procedure clamps them to its own limits.
        /// Business Logic: Step 1 deletes the chat messages older than ChatTextRetentionDays (clamped 7 to 365, default 90) in batches, clears the titles of those conversations and deletes the empty
        /// conversations that have no usage row. Step 2 deletes key events, account events and audit rows older than UsageRetentionYears (default 7). Step 3 clears the sample question, sample answer and keywords of the question statistics older than ChatTextRetentionDays (the counts of the rows stay). Step 4 clears the answer and the phrases of the Draft FAQ entries that were made from a top question and never edited or activated since, older than ChatTextRetentionDays (the entry shell stays and a Draft with no answer cannot be activated: the chat-derived text of a forgotten Draft does not live forever). Step 5 deletes the question statistics that were asked once, hold no sample, were not promoted or dismissed and are older than QuestionStatSingletonPurgeDays (clamped 30 to 3650, default 365), so single-ask rows cannot grow the table without limit. Step 6 deletes the security events (the blocked requests of the AI Security page) older than SecurityEventRetentionDays (clamped 30 to 3650, default 730). Usage and ledger rows are kept. A step that throws
        /// is logged and reported as null; the other step still runs, and what a stopped step left is removed by the next run.
        /// Repository Interaction: Calls IAIRetentionRepository.PurgeAIChatTextAsync() (usp_Retention_Manage ActionId 1), PurgeAIHistoryAsync() (ActionId 2) and PurgeAIQuestionSamplesAsync() (ActionId 4), PurgeAIPromotedDraftsAsync() (ActionId 5) and PurgeAIQuestionSingletonsAsync() (ActionId 6) and PurgeAISecurityEventsAsync() (ActionId 7).
        /// Response Details: Success with the counts of the six steps; InternalServerError with the counts of the step that finished when one failed (logged, counts only).
        /// </remarks>
        /// <returns>ResultArgs containing the AIRetentionRunResult.</returns>
        public async Task<ResultArgs> RunAIRetentionAsync()
        {
            var result = new ResultArgs();
            var run = new AIRetentionRunResult();
            var batch = new AIRetentionBatchDTO { BatchSize = options.Value.BatchSize, MaxBatches = options.Value.MaxBatches };
            try
            {
                run.Chat = await repository.PurgeAIChatTextAsync(batch);
                AppLogger.LogInformation(logger, null, AIRetentionLogMessages.ChatTextPurged, run.Chat.MessagesDeleted, run.Chat.TitlesCleared, run.Chat.ConversationsDeleted, run.Chat.RetentionDays);
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, AIRetentionLogMessages.StepFailed, nameof(IAIRetentionRepository.PurgeAIChatTextAsync));
            }

            try
            {
                run.History = await repository.PurgeAIHistoryAsync(batch);
                AppLogger.LogInformation(logger, null, AIRetentionLogMessages.HistoryPurged, run.History.KeyEventsDeleted, run.History.AccountEventsDeleted, run.History.AuditRowsDeleted, run.History.RetentionYears);
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, AIRetentionLogMessages.StepFailed, nameof(IAIRetentionRepository.PurgeAIHistoryAsync));
            }

            try
            {
                run.QuestionSamples = await repository.PurgeAIQuestionSamplesAsync(batch);
                AppLogger.LogInformation(logger, null, AIRetentionLogMessages.QuestionSamplesCleared, run.QuestionSamples.SamplesCleared, run.QuestionSamples.RetentionDays);
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, AIRetentionLogMessages.StepFailed, nameof(IAIRetentionRepository.PurgeAIQuestionSamplesAsync));
            }

            try
            {
                run.PromotedDrafts = await repository.PurgeAIPromotedDraftsAsync(batch);
                AppLogger.LogInformation(logger, null, AIRetentionLogMessages.PromotedDraftsCleared, run.PromotedDrafts.DraftsCleared, run.PromotedDrafts.RetentionDays);
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, AIRetentionLogMessages.StepFailed, nameof(IAIRetentionRepository.PurgeAIPromotedDraftsAsync));
            }

            try
            {
                run.QuestionSingletons = await repository.PurgeAIQuestionSingletonsAsync(batch);
                AppLogger.LogInformation(logger, null, AIRetentionLogMessages.QuestionSingletonsDeleted, run.QuestionSingletons.RowsDeleted, run.QuestionSingletons.RetentionDays);
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, AIRetentionLogMessages.StepFailed, nameof(IAIRetentionRepository.PurgeAIQuestionSingletonsAsync));
            }

            try
            {
                run.SecurityEvents = await repository.PurgeAISecurityEventsAsync(batch);
                AppLogger.LogInformation(logger, null, AIRetentionLogMessages.SecurityEventsDeleted, run.SecurityEvents.RowsDeleted, run.SecurityEvents.RetentionDays);
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, AIRetentionLogMessages.StepFailed, nameof(IAIRetentionRepository.PurgeAISecurityEventsAsync));
            }

            bool succeeded = run.Chat is not null && run.History is not null && run.QuestionSamples is not null && run.PromotedDrafts is not null && run.QuestionSingletons is not null && run.SecurityEvents is not null;
            result.StatusCode = succeeded ? ErrorCodes.Success : ErrorCodes.InternalServerError;
            result.StatusMessage = succeeded ? ErrorMessages.Success : ErrorMessages.InternalServerError;
            result.ResultData = run;
            return result;
        }

        #endregion POST Methods
    }
}
