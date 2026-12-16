namespace CatholicConnect.AIAssistant.Application.Tests.Services.AIFeedback
{
    /// <summary>
    /// Tests for <see cref="AIFeedbackService"/>, the AI Feedback page: the summary, the ratings list and the question list come back as they were read, the range of days becomes a start of day and an
    /// exclusive end, no user answers 401 and a failure answers 500.
    /// </summary>
    public class AIFeedbackServiceTests
    {
        private readonly FakeAIFeedbackRepository _repository = new();
        private readonly CapturingLogger<AIFeedbackService> _logger = new();

        private AIFeedbackService Service(UserContextData? user = null)
        {
            return new AIFeedbackService(_repository, user ?? TestUsers.SignedIn(), _logger);
        }

        /// <summary>
        /// The three reads answer 200 with what the repository gave and pass the filters through.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task Reads_ReturnWhatTheRepositoryGave()
        {
            var summary = await Service().GetAIFeedbackSummaryAsync(new AIFeedbackSummaryQueryDTO { DateFrom = new DateTime(2026, 3, 1), DateTo = new DateTime(2026, 3, 31), TenantType = 2, Portal = "parish" });
            var list = await Service().GetAIFeedbackListAsync(new AIFeedbackListQueryDTO { DateFrom = new DateTime(2026, 3, 1), DateTo = new DateTime(2026, 3, 31), Rating = 2, WithComment = true, Search = "St" });
            var questions = await Service().GetAIFeedbackQuestionListAsync(new AIFeedbackQuestionListQueryDTO { Portal = "diocese", Status = 2, Search = "How" });

            Assert.All((ResultArgs[])[summary, list, questions], result => Assert.Equal((ErrorCodes.Success, ErrorMessages.DataRetrievedSuccessfully), (result.StatusCode, result.StatusMessage)));
            Assert.Same(_repository.Summary, summary.ResultData);
            Assert.Same(_repository.ListPage, list.ResultData);
            Assert.Same(_repository.QuestionPage, questions.ResultData);
            Assert.Equal((2, "parish"), (_repository.SummaryQuery!.TenantType, _repository.SummaryQuery.Portal));
            Assert.Equal((2, true, "St"), (_repository.ListQuery!.Rating, _repository.ListQuery.WithComment, _repository.ListQuery.Search));
            Assert.Equal(("diocese", 2, "How"), (_repository.QuestionQuery!.Portal, _repository.QuestionQuery.Status, _repository.QuestionQuery.Search));
        }

        /// <summary>
        /// The summary and the ratings list read from midnight of the first day to the midnight after the last day; the question list has no date range.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task Ranges_BecomeStartOfDayAndExclusiveEnd()
        {
            await Service().GetAIFeedbackSummaryAsync(new AIFeedbackSummaryQueryDTO { DateFrom = new DateTime(2026, 3, 10, 9, 0, 0), DateTo = new DateTime(2026, 3, 12, 23, 0, 0) });
            await Service().GetAIFeedbackListAsync(new AIFeedbackListQueryDTO { DateFrom = new DateTime(2026, 3, 10, 9, 0, 0), DateTo = new DateTime(2026, 3, 12, 23, 0, 0) });

            Assert.Equal((new DateTime(2026, 3, 10), new DateTime(2026, 3, 13)), (_repository.SummaryQuery!.DateFrom, _repository.SummaryQuery.DateTo));
            Assert.Equal((new DateTime(2026, 3, 10), new DateTime(2026, 3, 13)), (_repository.ListQuery!.DateFrom, _repository.ListQuery.DateTo));
        }

        /// <summary>
        /// The summary result can say there is no rating: the helpful ratio is then empty and the portal list is empty.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task Summary_NoRatings_KeepsAnEmptyRatio()
        {
            _repository.Summary = new AIFeedbackSummaryResult();

            var result = await Service().GetAIFeedbackSummaryAsync(new AIFeedbackSummaryQueryDTO { DateFrom = new DateTime(2026, 3, 1), DateTo = new DateTime(2026, 3, 1) });

            var summary = Assert.IsType<AIFeedbackSummaryResult>(result.ResultData);
            Assert.Equal(0, summary.TotalRatings);
            Assert.Null(summary.HelpfulRatio);
            Assert.Empty(summary.ByPortal);
        }

        /// <summary>
        /// A request with no signed-in user answers 401 and reads nothing.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task EveryAction_NoUser_Answers401AndCallsNothing()
        {
            var user = TestUsers.Anonymous();

            var summary = await Service(user).GetAIFeedbackSummaryAsync(new AIFeedbackSummaryQueryDTO());
            var list = await Service(user).GetAIFeedbackListAsync(new AIFeedbackListQueryDTO());
            var questions = await Service(user).GetAIFeedbackQuestionListAsync(new AIFeedbackQuestionListQueryDTO());

            Assert.All((ResultArgs[])[summary, list, questions], result => Assert.Equal((ErrorCodes.UnAuthorized, ErrorMessages.UnAuthorized), (result.StatusCode, result.StatusMessage)));
            Assert.Null(_repository.SummaryQuery);
            Assert.Null(_repository.ListQuery);
            Assert.Null(_repository.QuestionQuery);
        }

        /// <summary>
        /// A repository failure answers 500 with the standard message and is logged once for each call.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task EveryAction_RepositoryThrows_Answers500AndLogs()
        {
            _repository.Throws = true;

            var summary = await Service().GetAIFeedbackSummaryAsync(new AIFeedbackSummaryQueryDTO());
            var list = await Service().GetAIFeedbackListAsync(new AIFeedbackListQueryDTO());
            var questions = await Service().GetAIFeedbackQuestionListAsync(new AIFeedbackQuestionListQueryDTO());

            Assert.All((ResultArgs[])[summary, list, questions], result => Assert.Equal((ErrorCodes.InternalServerError, ErrorMessages.InternalServerError), (result.StatusCode, result.StatusMessage)));
            Assert.Equal(3, _logger.Entries.Count);
        }

        /// <summary>
        /// A missing query is a programming error, not a service answer.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task EveryAction_NullQuery_Throws()
        {
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().GetAIFeedbackSummaryAsync(null!));
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().GetAIFeedbackListAsync(null!));
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().GetAIFeedbackQuestionListAsync(null!));
        }
    }
}
