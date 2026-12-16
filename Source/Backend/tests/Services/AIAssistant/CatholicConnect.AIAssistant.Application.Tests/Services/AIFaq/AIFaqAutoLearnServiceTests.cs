namespace CatholicConnect.AIAssistant.Application.Tests.Services.AIFaq
{
    /// <summary>
    /// Tests for <see cref="AIFaqAutoLearnService"/>, the automatic FAQ job: the settings that make it a no-op, the read bounds, a question below the minimum asks, one at the minimum (promoted and
    /// activated), a refused question (dismissed, never promoted), a question with no sample, a failure of one question that does not stop the next, a Retired or already promoted question that is never
    /// made again, an entry that stays a Draft, no chat text in a log, and a failed read.
    /// </summary>
    public class AIFaqAutoLearnServiceTests
    {
        private const string Question = "How do I add a family?";

        private const string Answer = "Open Families and choose Add.";

        private readonly FakeAIQuestionRepository _questions = new();
        private readonly FakeAIFaqRepository _faqs = new();
        private readonly FakeAIFaqScreeningService _screening = new();
        private readonly CapturingLogger<AIFaqAutoLearnService> _logger = new();

        private AIFaqAutoLearnService Service(AIChatSetting? setting = null)
        {
            return new AIFaqAutoLearnService(_questions, _faqs, _screening, Options.Create(setting ?? new AIChatSetting()), _logger);
        }

        private static AIQuestionResult Candidate(long id, long asks = 3, string? sampleQuestion = Question, string? sampleAnswer = Answer)
        {
            return new AIQuestionResult { Id = id, PortalCode = "diocese", Language = "en", SampleQuestion = sampleQuestion, SampleAnswer = sampleAnswer, AskCount = asks };
        }

        private static AIFaqAutoLearnRunResult Run(ResultArgs result)
        {
            return Assert.IsType<AIFaqAutoLearnRunResult>(result.ResultData);
        }

        /// <summary>
        /// With the job switched off nothing is read: Success and Ran false.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task RunAIFaqAutoLearnAsync_JobOff_DoesNothing()
        {
            _questions.Candidates = [Candidate(1)];

            var result = await Service(new AIChatSetting { FaqAutoLearnEnabled = false }).RunAIFaqAutoLearnAsync();

            Assert.Equal((ErrorCodes.Success, ErrorMessages.Success), (result.StatusCode, result.StatusMessage));
            Assert.False(Run(result).Ran);
            Assert.Empty(_questions.Calls);
            Assert.Empty(_faqs.Calls);
        }

        /// <summary>
        /// While the question statistics are off, or the chat does not answer from the FAQ, the job does nothing.
        /// </summary>
        /// <param name="statistics">The value of QuestionStatEnabled.</param>
        /// <param name="faq">The value of FaqEnabled.</param>
        /// <returns>A task that completes when the check is done.</returns>
        [Theory]
        [InlineData(false, true)]
        [InlineData(true, false)]
        public async Task RunAIFaqAutoLearnAsync_StatisticsOrFaqOff_DoesNothing(bool statistics, bool faq)
        {
            _questions.Candidates = [Candidate(1)];

            var result = await Service(new AIChatSetting { QuestionStatEnabled = statistics, FaqEnabled = faq }).RunAIFaqAutoLearnAsync();

            Assert.False(Run(result).Ran);
            Assert.Empty(_questions.Calls);
        }

        /// <summary>
        /// The read gets the minimum asks and the batch size of the settings, read at the time of the run.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task RunAIFaqAutoLearnAsync_ReadsWithTheSettingsOfTheRun()
        {
            await Service(new AIChatSetting { FaqAutoLearnMinAsks = 7, FaqAutoLearnBatchSize = 11 }).RunAIFaqAutoLearnAsync();

            Assert.Equal((7L, 11), (_questions.CandidateQuery!.MinAskCount, _questions.CandidateQuery.BatchSize));
        }

        /// <summary>
        /// The read also gets the minimum thumbs up of the setting (default 2).
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task RunAIFaqAutoLearnAsync_ReadsWithTheMinimumThumbsUp()
        {
            await Service().RunAIFaqAutoLearnAsync();
            Assert.Equal(2, _questions.CandidateQuery!.MinThumbsUp);

            await Service(new AIChatSetting { FaqLearnMinThumbsUp = 5 }).RunAIFaqAutoLearnAsync();
            Assert.Equal(5, _questions.CandidateQuery.MinThumbsUp);
        }

        /// <summary>
        /// The candidate rule: asked often with thumbs down not above thumbs up, or asked rarely with at least the minimum thumbs up that outnumber the thumbs down; more thumbs down than up is never a candidate,
        /// whatever the asks. The fake applies the same rule as the SQL text in QueryText.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task RunAIFaqAutoLearnAsync_CandidateRule_FollowsTheThumbs()
        {
            _questions.Candidates = [WithThumbs(Candidate(1, asks: 5), 0, 0), WithThumbs(Candidate(2, asks: 5), 1, 3), WithThumbs(Candidate(3, asks: 1), 2, 0), WithThumbs(Candidate(4, asks: 1), 2, 2), WithThumbs(Candidate(5, asks: 5), 2, 2), WithThumbs(Candidate(6, asks: 1), 1, 0), WithThumbs(Candidate(7, asks: 1), 3, 1), WithThumbs(Candidate(8, asks: 5), 1, 1), WithThumbs(Candidate(9, asks: 1), 0, 0)];

            await Service().RunAIFaqAutoLearnAsync();

            Assert.Equal([1L, 3, 5, 7, 8], _questions.PromoteCalls);
        }

        /// <summary>
        /// A rarely asked question with thumbs down that outnumber the thumbs up is never promoted, and a rarely asked question below the minimum thumbs up needs the asks instead.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task RunAIFaqAutoLearnAsync_ThumbsDownAboveUp_IsNeverLearned()
        {
            _questions.Candidates = [WithThumbs(Candidate(1, asks: 50), 1, 2), WithThumbs(Candidate(2, asks: 1), 1, 0)];

            var result = await Service(new AIChatSetting { FaqLearnMinThumbsUp = 1 }).RunAIFaqAutoLearnAsync();

            Assert.Equal(1, Run(result).Examined);
            Assert.Equal([2L], _questions.PromoteCalls);
        }

        private static AIQuestionResult WithThumbs(AIQuestionResult question, long up, long down)
        {
            question.ThumbsUpCount = up;
            question.ThumbsDownCount = down;
            return question;
        }

        /// <summary>
        /// A question asked fewer times than the minimum is not promoted and not activated.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task RunAIFaqAutoLearnAsync_BelowMinAsks_IsNotPromoted()
        {
            _questions.Candidates = [Candidate(1, asks: 2)];

            var result = await Service(new AIChatSetting { FaqAutoLearnMinAsks = 3 }).RunAIFaqAutoLearnAsync();

            var run = Run(result);
            Assert.True(run.Ran);
            Assert.Equal((0, 0, 0), (run.Examined, run.Promoted, run.Activated));
            Assert.Empty(_questions.PromoteCalls);
            Assert.Empty(_faqs.StatusInputs);
        }

        /// <summary>
        /// A question asked exactly the minimum number of times is screened, promoted and activated through the status procedure; the screen names its portal, and no chat text is logged.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task RunAIFaqAutoLearnAsync_AtMinAsks_PromotesAndActivates()
        {
            _questions.Candidates = [Candidate(1, asks: 3)];
            _questions.Promoted = new AIIdResult { Id = 41 };

            var result = await Service(new AIChatSetting { FaqAutoLearnMinAsks = 3 }).RunAIFaqAutoLearnAsync();

            var run = Run(result);
            Assert.Equal((1, 1, 1, 0, 0, 0), (run.Examined, run.Promoted, run.Activated, run.Refused, run.Skipped, run.Failed));
            Assert.Equal([1L], _questions.PromoteCalls);
            var status = Assert.Single(_faqs.StatusInputs);
            Assert.Equal((41, AIFaqStatus.Active), (status.Id, status.Status));
            Assert.All(_screening.Requests, request => Assert.Equal("diocese", request.PortalCode));
            Assert.Equal(3, _screening.Requests.Count);
            Assert.Empty(_questions.Dismisses);
            Assert.DoesNotContain(_logger.Entries, entry => entry.Contains(Question, StringComparison.Ordinal) || entry.Contains(Answer, StringComparison.Ordinal));
        }

        /// <summary>
        /// A question the safety screen refuses is never promoted; it is dismissed so it is not read again, and the batch goes on.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task RunAIFaqAutoLearnAsync_ScreenRefuses_DismissesAndDoesNotPromote()
        {
            _questions.Candidates = [Candidate(1)];
            _screening.Verdict = new AIFaqScreenResult { IsAllowed = false, RuleCode = AIFaqMatcher.PersonalDataCode };

            var result = await Service().RunAIFaqAutoLearnAsync();

            var run = Run(result);
            Assert.Equal((1, 1, 0, 0), (run.Examined, run.Refused, run.Promoted, run.Activated));
            Assert.Empty(_questions.PromoteCalls);
            Assert.Empty(_faqs.StatusInputs);
            var dismissed = Assert.Single(_questions.Dismisses);
            Assert.Equal((1L, true), (dismissed.Id, dismissed.IsDismissed));
        }

        /// <summary>
        /// A sample answer that breaks a rule refuses the question too, even when the sample question was fine.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task RunAIFaqAutoLearnAsync_AnswerRefused_DismissesAndDoesNotPromote()
        {
            _questions.Candidates = [Candidate(1)];
            _screening.Verdict = new AIFaqScreenResult { IsAllowed = false, RuleCode = AIChatRuleCode.TenantIsolation };
            _screening.RefuseFromRequest = 2;

            var result = await Service().RunAIFaqAutoLearnAsync();

            Assert.Equal(1, Run(result).Refused);
            Assert.Empty(_questions.PromoteCalls);
            Assert.Single(_questions.Dismisses);
        }

        /// <summary>
        /// A question with no sample question or no sample answer is skipped: nothing is screened, promoted or dismissed.
        /// </summary>
        /// <param name="sampleQuestion">The sample question.</param>
        /// <param name="sampleAnswer">The sample answer.</param>
        /// <returns>A task that completes when the check is done.</returns>
        [Theory]
        [InlineData(null, Answer)]
        [InlineData(Question, null)]
        [InlineData(" ", Answer)]
        [InlineData(Question, "  ")]
        public async Task RunAIFaqAutoLearnAsync_NoSample_IsSkipped(string? sampleQuestion, string? sampleAnswer)
        {
            _questions.Candidates = [Candidate(1, sampleQuestion: sampleQuestion, sampleAnswer: sampleAnswer)];

            var result = await Service().RunAIFaqAutoLearnAsync();

            var run = Run(result);
            Assert.Equal((1, 1, 0), (run.Examined, run.Skipped, run.Promoted));
            Assert.Empty(_screening.Requests);
            Assert.Empty(_questions.PromoteCalls);
            Assert.Empty(_questions.Dismisses);
        }

        /// <summary>
        /// One question that throws is counted and logged, and the next question of the batch is still promoted and activated.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task RunAIFaqAutoLearnAsync_OneQuestionFails_NextOneIsStillHandled()
        {
            _questions.Candidates = [Candidate(1, asks: 9), Candidate(2, asks: 5)];
            _questions.PromoteThrowsFor.Add(1);

            var result = await Service().RunAIFaqAutoLearnAsync();

            var run = Run(result);
            Assert.Equal((ErrorCodes.Success, ErrorMessages.Success), (result.StatusCode, result.StatusMessage));
            Assert.Equal((2, 1, 1, 1), (run.Examined, run.Failed, run.Promoted, run.Activated));
            Assert.Equal([1L, 2L], _questions.PromoteCalls);
            Assert.Single(_faqs.StatusInputs);
            Assert.Contains(_logger.Entries, entry => entry.Contains("failed on question 1", StringComparison.Ordinal));
        }

        /// <summary>
        /// A screen that throws (the organization names cannot be read) fails closed: the question is neither promoted nor dismissed, and the batch goes on.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task RunAIFaqAutoLearnAsync_ScreenThrows_FailsClosedAndKeepsTheQuestion()
        {
            _questions.Candidates = [Candidate(1)];
            _screening.Throws = true;

            var result = await Service().RunAIFaqAutoLearnAsync();

            Assert.Equal(1, Run(result).Failed);
            Assert.Empty(_questions.PromoteCalls);
            Assert.Empty(_questions.Dismisses);
        }

        /// <summary>
        /// A question that already has an entry (a Retired one included: the procedure answers Duplicate or PhraseInUse) or was just promoted by another instance (AlreadyPromoted) is a skip: no second entry,
        /// no activation, no error and no dismiss.
        /// </summary>
        /// <param name="outcome">The code the promote procedure answers.</param>
        /// <returns>A task that completes when the check is done.</returns>
        [Theory]
        [InlineData(AIQuestionOutcome.Duplicate)]
        [InlineData(AIQuestionOutcome.PhraseInUse)]
        [InlineData(AIQuestionOutcome.AlreadyPromoted)]
        [InlineData(AIQuestionOutcome.NoSample)]
        [InlineData(AIQuestionOutcome.NotFound)]
        public async Task RunAIFaqAutoLearnAsync_PromoteOutcomeBelowOne_IsASkipWithNothingMade(int outcome)
        {
            _questions.Candidates = [Candidate(1)];
            _questions.Promoted = new AIIdResult { Id = outcome };

            var result = await Service().RunAIFaqAutoLearnAsync();

            var run = Run(result);
            Assert.Equal((ErrorCodes.Success, 1, 0, 0, 0), (result.StatusCode, run.Skipped, run.Promoted, run.Failed, run.Activated));
            Assert.DoesNotContain(nameof(IAIFaqRepository.GetAIFaqByIdAsync), _faqs.Calls);
            Assert.Empty(_faqs.StatusInputs);
            Assert.Empty(_questions.Dismisses);
        }

        /// <summary>
        /// The read excludes a question that is a question or a phrase of ANY FAQ entry of its scope with no condition on the status of the entry, so a Retired entry's question is never offered again.
        /// </summary>
        [Fact]
        public void CandidateQuery_HasNoStatusConditionOnTheEntries_SoRetiredEntriesBlockRelearning()
        {
            string sql = CatholicConnect.AIAssistant.Infrastructure.QueryText.AIQuestionAutoLearnCandidates;

            Assert.Contains("NOT EXISTS (SELECT 1 FROM AIAssistant.FaqEntry", sql, StringComparison.Ordinal);
            Assert.Contains("NOT EXISTS (SELECT 1 FROM AIAssistant.FaqPhrase", sql, StringComparison.Ordinal);
            Assert.DoesNotContain("Status", sql, StringComparison.Ordinal);
            Assert.Contains("s.PromotedFaqId IS NULL", sql, StringComparison.Ordinal);
            Assert.Contains("s.IsDismissed = 0", sql, StringComparison.Ordinal);
            Assert.Contains("TOP (@BatchSize)", sql, StringComparison.Ordinal);
            Assert.Contains("s.AskCount >= @MinAskCount", sql, StringComparison.Ordinal);
        }

        /// <summary>
        /// A made entry that has no answer when it is read back stays a Draft.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task RunAIFaqAutoLearnAsync_EntryWithNoAnswer_StaysDraft()
        {
            _questions.Candidates = [Candidate(1)];
            _faqs.Entry = new AIFaqResult { Id = 9, PortalCode = "diocese", AnswerText = " " };

            var result = await Service().RunAIFaqAutoLearnAsync();

            var run = Run(result);
            Assert.Equal((1, 1, 0), (run.Promoted, run.Skipped, run.Activated));
            Assert.Empty(_faqs.StatusInputs);
        }

        /// <summary>
        /// A stored answer the screen refuses when it is read back (the third screen call) is not activated.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task RunAIFaqAutoLearnAsync_StoredAnswerRefused_StaysDraft()
        {
            _questions.Candidates = [Candidate(1)];
            _screening.Verdict = new AIFaqScreenResult { IsAllowed = false, RuleCode = AIChatRuleCode.TenantIsolation };
            _screening.RefuseFromRequest = 3;

            var result = await Service().RunAIFaqAutoLearnAsync();

            var run = Run(result);
            Assert.Equal((1, 0, 1, 0), (run.Promoted, run.Activated, run.Skipped, run.Refused));
            Assert.Empty(_faqs.StatusInputs);
        }

        /// <summary>
        /// A status change that writes nothing (the entry already had the status) is not counted as an activation.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task RunAIFaqAutoLearnAsync_StatusWritesNothing_IsNotCountedAsActivated()
        {
            _questions.Candidates = [Candidate(1)];
            _faqs.StatusChanged = new AIRowsAffectedResult { RowsAffected = AIFaqOutcome.AnswerRequired };

            var result = await Service().RunAIFaqAutoLearnAsync();

            var run = Run(result);
            Assert.Equal((1, 0, 1), (run.Promoted, run.Activated, run.Skipped));
        }

        /// <summary>
        /// When the candidates cannot be read the run answers 500 and does not throw.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task RunAIFaqAutoLearnAsync_ReadFails_Answers500AndDoesNotThrow()
        {
            _questions.Throws = true;

            var result = await Service().RunAIFaqAutoLearnAsync();

            Assert.Equal((ErrorCodes.InternalServerError, ErrorMessages.InternalServerError), (result.StatusCode, result.StatusMessage));
            Assert.NotEmpty(_logger.Entries);
        }

        /// <summary>
        /// The screen helper returns null for an allowed text, the rule code for a refusal and an empty text for a refusal with no code, and a blank sample question screens nothing.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task AIFaqSampleScreening_ReducesTheVerdictToTheRuleCode()
        {
            Assert.Null(await AIFaqSampleScreening.ScreenTextAsync(_screening, " hello ", "parish"));
            Assert.Equal("hello", _screening.Requests[0].AnswerText);
            Assert.Null(await AIFaqSampleScreening.ScreenSampleAsync(_screening, " ", Answer, "parish"));
            Assert.Single(_screening.Requests);

            _screening.Verdict = new AIFaqScreenResult { IsAllowed = false };
            Assert.Equal(string.Empty, await AIFaqSampleScreening.ScreenSampleAsync(_screening, Question, Answer, "parish"));
        }
    }
}
