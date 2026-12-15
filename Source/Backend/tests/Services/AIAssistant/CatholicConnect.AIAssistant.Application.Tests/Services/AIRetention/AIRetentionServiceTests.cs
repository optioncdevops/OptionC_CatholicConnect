namespace CatholicConnect.AIAssistant.Application.Tests.Services.AIRetention
{
    /// <summary>
    /// Tests for <see cref="AIRetentionService"/>, the daily retention job: both steps run with the batch bounds of the setting, the counts (and only the counts) are logged, a failing step does not stop
    /// the other one and is reported, and the service never throws.
    /// </summary>
    public class AIRetentionServiceTests
    {
        private readonly FakeAIRetentionRepository _repository = new();
        private readonly CapturingLogger<AIRetentionService> _logger = new();

        private AIRetentionService Service(AIRetentionSetting? setting = null)
        {
            return new AIRetentionService(_repository, Options.Create(setting ?? new AIRetentionSetting { Enabled = true }), _logger);
        }

        /// <summary>
        /// Both steps run once, the answer is Success with both counts, and the batch bounds come from the setting.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task RunAIRetentionAsync_BothStepsSucceed_ReturnsSuccessWithBothCounts()
        {
            var result = await Service(new AIRetentionSetting { Enabled = true, BatchSize = 500, MaxBatches = 7 }).RunAIRetentionAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            var run = Assert.IsType<AIRetentionRunResult>(result.ResultData);
            Assert.Equal(5, run.Chat!.MessagesDeleted);
            Assert.Equal(6, run.History!.AuditRowsDeleted);
            Assert.Equal(8, run.QuestionSamples!.SamplesCleared);
            Assert.Equal(4, run.PromotedDrafts!.DraftsCleared);
            Assert.Equal(12, run.QuestionSingletons!.RowsDeleted);
            Assert.Equal(1, _repository.PromotedCalls);
            Assert.Equal(1, _repository.SingletonCalls);
            Assert.Equal(1, _repository.SampleCalls);
            Assert.Equal(1, _repository.ChatCalls);
            Assert.Equal(1, _repository.HistoryCalls);
            Assert.Equal(500, _repository.Batch!.BatchSize);
            Assert.Equal(7, _repository.Batch.MaxBatches);
        }

        /// <summary>
        /// The log holds the counts and the retention periods, and nothing but numbers about the rows.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task RunAIRetentionAsync_LogsCountsOnly()
        {
            await Service().RunAIRetentionAsync();

            Assert.Equal(6, _logger.Entries.Count);
            Assert.Contains("removed 5 messages, cleared 2 titles and removed 1 empty conversations older than 90 days", _logger.Entries[0], StringComparison.Ordinal);
            Assert.Contains("removed 3 key events, 4 account events and 6 audit rows older than 7 years", _logger.Entries[1], StringComparison.Ordinal);
            Assert.Contains("cleared the samples of 8 question statistics older than 90 days", _logger.Entries[2], StringComparison.Ordinal);
            Assert.Contains("cleared the answer and phrases of 4 unedited Draft FAQ entries made from top questions, older than 90 days", _logger.Entries[3], StringComparison.Ordinal);
            Assert.Contains("deleted 12 question statistics that were asked once, held no sample and were older than 365 days", _logger.Entries[4], StringComparison.Ordinal);
            Assert.Contains("deleted 3 security events older than 730 days", _logger.Entries[5], StringComparison.Ordinal);
        }

        /// <summary>
        /// A failing chat step is logged and reported as null, and the history step still runs; the answer is 500.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task RunAIRetentionAsync_ChatStepFails_HistoryStillRunsAndTheRunIsReported()
        {
            _repository.ChatThrows = true;

            var result = await Service().RunAIRetentionAsync();

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            var run = Assert.IsType<AIRetentionRunResult>(result.ResultData);
            Assert.Null(run.Chat);
            Assert.NotNull(run.History);
            Assert.Equal(1, _repository.HistoryCalls);
            Assert.Contains(_logger.Entries, entry => entry.Contains(nameof(IAIRetentionRepository.PurgeAIChatTextAsync), StringComparison.Ordinal));
        }

        /// <summary>
        /// When both steps fail the service still returns (it never throws) with both counts null.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task RunAIRetentionAsync_BothStepsFail_DoesNotThrow()
        {
            _repository.ChatThrows = true;
            _repository.HistoryThrows = true;

            var result = await Service().RunAIRetentionAsync();

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            var run = Assert.IsType<AIRetentionRunResult>(result.ResultData);
            Assert.Null(run.Chat);
            Assert.Null(run.History);
            Assert.NotNull(run.QuestionSamples);
        }

        /// <summary>
        /// A failing question sample step is logged and reported as null, the other two steps still run, and the answer is 500.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task RunAIRetentionAsync_SampleStepFails_OtherStepsStillRunAndTheRunIsReported()
        {
            _repository.SamplesThrow = true;

            var result = await Service().RunAIRetentionAsync();

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            var run = Assert.IsType<AIRetentionRunResult>(result.ResultData);
            Assert.Null(run.QuestionSamples);
            Assert.NotNull(run.Chat);
            Assert.NotNull(run.History);
            Assert.Contains(_logger.Entries, entry => entry.Contains(nameof(IAIRetentionRepository.PurgeAIQuestionSamplesAsync), StringComparison.Ordinal));
        }

        /// <summary>
        /// A failing promoted Draft step, or a failing single-ask step, is logged and reported as null, every other step still runs, and the answer is 500.
        /// </summary>
        /// <param name="draftStep">True makes the promoted Draft step fail, false the single-ask step.</param>
        /// <returns>A task that completes when the check is done.</returns>
        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public async Task RunAIRetentionAsync_NewStepFails_OtherStepsStillRun(bool draftStep)
        {
            _repository.PromotedThrow = draftStep;
            _repository.SingletonsThrow = !draftStep;

            var result = await Service().RunAIRetentionAsync();

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            var run = Assert.IsType<AIRetentionRunResult>(result.ResultData);
            Assert.Equal(draftStep, run.PromotedDrafts is null);
            Assert.Equal(!draftStep, run.QuestionSingletons is null);
            Assert.NotNull(run.Chat);
            Assert.NotNull(run.QuestionSamples);
            Assert.Contains(_logger.Entries, entry => entry.Contains(draftStep ? nameof(IAIRetentionRepository.PurgeAIPromotedDraftsAsync) : nameof(IAIRetentionRepository.PurgeAIQuestionSingletonsAsync), StringComparison.Ordinal));
        }

        /// <summary>
        /// A failing security event step is logged and reported as null, every other step still runs, and the answer is 500; a good run reports the security event counts.
        /// </summary>
        /// <param name="fails">True makes the security event step fail.</param>
        /// <returns>A task that completes when the check is done.</returns>
        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public async Task RunAIRetentionAsync_SecurityEventStep_IsRunAndReported(bool fails)
        {
            _repository.SecurityEventsThrow = fails;

            var result = await Service().RunAIRetentionAsync();

            var run = Assert.IsType<AIRetentionRunResult>(result.ResultData);
            Assert.Equal(1, _repository.SecurityEventCalls);
            Assert.Equal(fails, run.SecurityEvents is null);
            Assert.Equal(fails ? ErrorCodes.InternalServerError : ErrorCodes.Success, result.StatusCode);
            Assert.NotNull(run.QuestionSingletons);
            if (fails)
            {
                Assert.Contains(_logger.Entries, entry => entry.Contains(nameof(IAIRetentionRepository.PurgeAISecurityEventsAsync), StringComparison.Ordinal));
            }
            else
            {
                Assert.Equal(3, run.SecurityEvents!.RowsDeleted);
            }
        }
    }
}
