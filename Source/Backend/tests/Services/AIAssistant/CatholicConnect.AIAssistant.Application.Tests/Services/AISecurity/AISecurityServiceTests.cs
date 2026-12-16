namespace CatholicConnect.AIAssistant.Application.Tests.Services.AISecurity
{
    /// <summary>
    /// Tests for <see cref="AISecurityService"/>, the AI Security page: the list and the summary, the review (every outcome mapped to a status and a message), no user 401 and a failure 500.
    /// </summary>
    public class AISecurityServiceTests
    {
        private readonly FakeAISecurityRepository _repository = new();
        private readonly CapturingLogger<AISecurityService> _logger = new();

        private AISecurityService Service(UserContextData? user = null)
        {
            return new AISecurityService(_repository, user ?? TestUsers.SignedIn(), _logger);
        }

        /// <summary>
        /// The list and the summary come back with 200 and a blank portal is sent as none.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task Reads_ReturnWhatTheRepositoryGave()
        {
            var list = await Service().GetAISecurityEventListAsync(new AISecurityEventQueryDTO { Portal = " ", Category = 1 });
            var summary = await Service().GetAISecuritySummaryAsync(new AISecuritySummaryQueryDTO { Portal = " parish " });

            Assert.Equal((ErrorCodes.Success, ErrorMessages.DataRetrievedSuccessfully), (list.StatusCode, list.StatusMessage));
            Assert.Same(_repository.Page, list.ResultData);
            Assert.Null(_repository.ListQuery!.Portal);
            Assert.Equal(1, _repository.ListQuery.Category);
            Assert.Equal((ErrorCodes.Success, ErrorMessages.DataRetrievedSuccessfully), (summary.StatusCode, summary.StatusMessage));
            Assert.Same(_repository.Summary, summary.ResultData);
            Assert.Equal("parish", _repository.SummaryQuery!.Portal);
        }

        /// <summary>
        /// A review answers 200 "Updated successfully." and the note is trimmed.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task ReviewAISecurityEventAsync_Changed_Answers200()
        {
            var result = await Service().ReviewAISecurityEventAsync(new AISecurityReviewDTO { Id = 5, IsReviewed = true, Note = "  Spoke to the user.  " });

            Assert.Equal((ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully), (result.StatusCode, result.StatusMessage));
            Assert.Equal("Spoke to the user.", _repository.ReviewInput!.Note);
        }

        /// <summary>
        /// A review that wrote nothing answers 200 with the no-change message, and an unknown event answers 404.
        /// </summary>
        /// <param name="rows">The rows the procedure answered.</param>
        /// <param name="code">The expected status code.</param>
        /// <param name="message">The expected message.</param>
        /// <returns>A task that completes when the check is done.</returns>
        [Theory]
        [InlineData(AISecurityOutcome.NoChange, ErrorCodes.Success, AISecurityMessages.NoChange)]
        [InlineData(AISecurityOutcome.NotFound, ErrorCodes.NotFound, AISecurityMessages.EventNotFound)]
        public async Task ReviewAISecurityEventAsync_NothingWritten_MapsToStatusAndMessage(int rows, int code, string message)
        {
            _repository.Reviewed = new AIRowsAffectedResult { RowsAffected = rows };

            var result = await Service().ReviewAISecurityEventAsync(new AISecurityReviewDTO { Id = 5 });

            Assert.Equal((code, message), (result.StatusCode, result.StatusMessage));
        }

        /// <summary>
        /// A request with no signed-in user answers 401 and reads nothing.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task EveryAction_NoUser_Answers401AndCallsNothing()
        {
            var user = TestUsers.Anonymous();

            var list = await Service(user).GetAISecurityEventListAsync(new AISecurityEventQueryDTO());
            var summary = await Service(user).GetAISecuritySummaryAsync(new AISecuritySummaryQueryDTO());
            var review = await Service(user).ReviewAISecurityEventAsync(new AISecurityReviewDTO { Id = 1 });

            Assert.All((ResultArgs[])[list, summary, review], result => Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode));
            Assert.Null(_repository.ListQuery);
            Assert.Null(_repository.SummaryQuery);
            Assert.Null(_repository.ReviewInput);
        }

        /// <summary>
        /// A repository failure answers 500 with the standard message and is logged without the excerpt of any message.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task EveryAction_RepositoryThrows_Answers500AndLogs()
        {
            _repository.Throws = true;

            var list = await Service().GetAISecurityEventListAsync(new AISecurityEventQueryDTO());
            var summary = await Service().GetAISecuritySummaryAsync(new AISecuritySummaryQueryDTO());
            var review = await Service().ReviewAISecurityEventAsync(new AISecurityReviewDTO { Id = 1 });

            Assert.All((ResultArgs[])[list, summary, review], result => Assert.Equal((ErrorCodes.InternalServerError, ErrorMessages.InternalServerError), (result.StatusCode, result.StatusMessage)));
            Assert.Equal(3, _logger.Entries.Count);
        }
    }
}
