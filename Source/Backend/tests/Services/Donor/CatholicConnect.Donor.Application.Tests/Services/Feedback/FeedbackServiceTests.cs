namespace CatholicConnect.Donor.Application.Tests.Services.Feedback
{
    /// <summary>
    /// Tests of FeedbackService: every read answers its data with "Data retrieved successfully."; the Events select of an organisation that is
    /// not the donor's is 404; a save is 201 with the new id or 404; a reply is 200 "Replied Successfully.", 404 or 409 "This Feedback Is Already
    /// Replied." (one reply per feedback, legacy defect 18); an unknown outcome and an exception answer 500 with the catalogue text.
    /// </summary>
    public class FeedbackServiceTests
    {
        private readonly FakeFeedbackRepository _repository = new();

        /// <summary>Builds the service as donor 1396 of organisation 1040.</summary>
        /// <returns>The service.</returns>
        private FeedbackService Service()
        {
            return new FeedbackService(_repository, new UserContextData { UserId = 1396, OrganizationId = 1040, RoleId = 3 }, NullLogger<FeedbackService>.Instance);
        }

        /// <summary>The reads answer 200 with their data.</summary>
        [Fact]
        public async Task Reads_Success_ReturnData()
        {
            var organizations = await Service().GetMyOrganizationsAsync();
            var events = await Service().GetEventsAsync(new FeedbackOrganizationKeyDTO { OrganizationId = 1040 });
            var mine = await Service().GetMineAsync(new MyFeedbackQueryDTO());
            var summary = await Service().GetDonorSummaryAsync(new FeedbackFilterQueryDTO());
            var list = await Service().GetListAsync(new FeedbackFilterQueryDTO());
            var donors = await Service().GetDonorsAsync();

            ResultArgs[] results = [organizations, events, mine, summary, list, donors];
            Assert.All(results, result =>
            {
                Assert.Equal(ErrorCodes.Success, result.StatusCode);
                Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
                Assert.NotNull(result.ResultData);
            });
            Assert.Equal(2, Assert.IsType<List<FeedbackOrganizationResult>>(organizations.ResultData).Count);
            Assert.Single(Assert.IsType<List<FeedbackEventResult>>(events.ResultData));
        }

        /// <summary>The Events select of an organisation that is not the donor's answers 404 "No record found.".</summary>
        [Fact]
        public async Task GetEventsAsync_NotHisOrganization_ReturnsNotFound()
        {
            _repository.Events = null;

            var result = await Service().GetEventsAsync(new FeedbackOrganizationKeyDTO { OrganizationId = 9999 });

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        /// <summary>A saved feedback answers 201 "Saved successfully." with the new id.</summary>
        [Fact]
        public async Task SaveAsync_Done_ReturnsCreated()
        {
            var input = new FeedbackDTO { OrganizationId = 1040, FeedbackTypeId = 1, Feedback = "Thank you" };

            var result = await Service().SaveAsync(input);

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(ErrorMessages.SavedSuccessfully, result.StatusMessage);
            Assert.Equal(99, Assert.IsType<FeedbackSaveResult>(result.ResultData).FeedbackId);
            Assert.Same(input, _repository.LastInput);
        }

        /// <summary>The refusals of a save map to their status and message, with no data.</summary>
        /// <param name="outcome">The outcome code.</param>
        /// <param name="status">The status.</param>
        /// <param name="message">The message.</param>
        [Theory]
        [InlineData((int)FeedbackOutcome.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(99, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        public async Task SaveAsync_Refused_MapsToStatusAndMessage(int outcome, int status, string message)
        {
            _repository.Outcome = outcome;

            var result = await Service().SaveAsync(new FeedbackDTO { OrganizationId = 9999, FeedbackTypeId = 1, Feedback = "x" });

            Assert.Equal(status, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        /// <summary>Every outcome of a reply maps to its status and message.</summary>
        /// <param name="outcome">The outcome code.</param>
        /// <param name="status">The status.</param>
        /// <param name="message">The message.</param>
        [Theory]
        [InlineData((int)FeedbackOutcome.Done, ErrorCodes.Success, DonorMessages.FeedbackReplied)]
        [InlineData((int)FeedbackOutcome.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData((int)FeedbackOutcome.AlreadyReplied, ErrorCodes.Conflict, DonorMessages.FeedbackAlreadyReplied)]
        [InlineData(99, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        public async Task ReplyAsync_Outcome_MapsToStatusAndMessage(int outcome, int status, string message)
        {
            _repository.Outcome = outcome;

            var result = await Service().ReplyAsync(new FeedbackReplyDTO { FeedbackId = 5, Response = "Thanks" });

            Assert.Equal(status, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
        }

        /// <summary>An exception of the repository answers 500 "Internal Server Error." for every method.</summary>
        [Fact]
        public async Task AnyMethod_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            ResultArgs[] results =
            [
                await Service().GetMyOrganizationsAsync(),
                await Service().GetEventsAsync(new FeedbackOrganizationKeyDTO()),
                await Service().GetMineAsync(new MyFeedbackQueryDTO()),
                await Service().GetDonorSummaryAsync(new FeedbackFilterQueryDTO()),
                await Service().GetListAsync(new FeedbackFilterQueryDTO()),
                await Service().GetDonorsAsync(),
                await Service().SaveAsync(new FeedbackDTO()),
                await Service().ReplyAsync(new FeedbackReplyDTO())
            ];

            Assert.All(results, result =>
            {
                Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
                Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
            });
            Assert.Equal(8, _repository.Calls.Count);
        }
    }
}
