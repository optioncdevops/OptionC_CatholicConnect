namespace CatholicConnect.ParishAcutis.Application.Tests.Services.CfrSyncQueue
{
    /// <summary>
    /// Tests for <see cref="CfrSyncQueueService"/>: every outcome of the list, queue parish, queue pending, retry and background queue operations with its exact status code and message,
    /// the calls made to the repository (none without a user) and the exception path.
    /// </summary>
    public class CfrSyncQueueServiceTests
    {
        private readonly FakeCfrSyncQueueRepository _repository = new();
        private readonly CapturingLogger<CfrSyncQueueService> _logger = new();

        private CfrSyncQueueService Service(UserContextData? user = null)
        {
            return new CfrSyncQueueService(_repository, user ?? TestUsers.SignedIn(), _logger);
        }

        [Fact]
        public async Task GetCfrSyncQueueAsync_Page_ReturnsSuccessWithThePage()
        {
            _repository.Page = new PagedResult<CfrSyncQueueResult> { Items = [new CfrSyncQueueResult { Id = 3 }], TotalCount = 1 };

            var result = await Service().GetCfrSyncQueueAsync(new CfrSyncQueueQueryDTO());

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Page, result.ResultData);
        }

        [Fact]
        public async Task GetCfrSyncQueueAsync_NoUser_ReturnsUnAuthorizedWithoutReadingData()
        {
            var result = await Service(TestUsers.Anonymous()).GetCfrSyncQueueAsync(new CfrSyncQueueQueryDTO());

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task GetCfrSyncQueueAsync_RepositoryThrows_ReturnsInternalServerErrorAndLogs()
        {
            _repository.Throws = true;

            var result = await Service().GetCfrSyncQueueAsync(new CfrSyncQueueQueryDTO());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
            Assert.NotEmpty(_logger.Entries);
        }

        [Fact]
        public async Task QueueCfrSyncParishAsync_Queued_ReturnsSuccess()
        {
            var result = await Service().QueueCfrSyncParishAsync(new CfrSyncQueueParishDTO { ParishId = 12 });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ParishAcutisMessages.CfrSyncQueued, result.StatusMessage);
            Assert.Equal(12, Assert.Single(_repository.Added));
        }

        [Fact]
        public async Task QueueCfrSyncParishAsync_UnknownParish_ReturnsNotFound()
        {
            _repository.AddResult = 0;

            var result = await Service().QueueCfrSyncParishAsync(new CfrSyncQueueParishDTO { ParishId = 12 });

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
        }

        [Fact]
        public async Task QueueCfrSyncParishAsync_NoUser_ReturnsUnAuthorizedWithoutWriting()
        {
            var result = await Service(TestUsers.Anonymous()).QueueCfrSyncParishAsync(new CfrSyncQueueParishDTO { ParishId = 12 });

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task QueueCfrSyncParishAsync_RepositoryThrows_ReturnsInternalServerErrorAndLogs()
        {
            _repository.Throws = true;

            var result = await Service().QueueCfrSyncParishAsync(new CfrSyncQueueParishDTO { ParishId = 12 });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
            Assert.NotEmpty(_logger.Entries);
        }

        [Fact]
        public async Task QueueCfrSyncPendingAsync_Queued_ReturnsSuccessWithTheNumberQueued()
        {
            var result = await Service().QueueCfrSyncPendingAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ParishAcutisMessages.CfrSyncPendingQueued, result.StatusMessage);
            Assert.Equal(4, result.ResultData);
        }

        [Fact]
        public async Task QueueCfrSyncPendingAsync_NothingPending_ReturnsSuccessWithZero()
        {
            _repository.PendingResult = 0;

            var result = await Service().QueueCfrSyncPendingAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(0, result.ResultData);
        }

        [Fact]
        public async Task QueueCfrSyncPendingAsync_NoUser_ReturnsUnAuthorizedWithoutWriting()
        {
            var result = await Service(TestUsers.Anonymous()).QueueCfrSyncPendingAsync();

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task QueueCfrSyncPendingAsync_RepositoryThrows_ReturnsInternalServerErrorAndLogs()
        {
            _repository.Throws = true;

            var result = await Service().QueueCfrSyncPendingAsync();

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
            Assert.NotEmpty(_logger.Entries);
        }

        [Fact]
        public async Task RetryCfrSyncQueueItemAsync_GivenUpRow_ReturnsSuccess()
        {
            var result = await Service().RetryCfrSyncQueueItemAsync(new CfrSyncQueueRetryDTO { Id = 9 });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ParishAcutisMessages.CfrSyncQueueRetried, result.StatusMessage);
            Assert.Equal(9, Assert.Single(_repository.Requeued));
        }

        [Fact]
        public async Task RetryCfrSyncQueueItemAsync_NotAGivenUpRow_ReturnsConflict()
        {
            _repository.RequeueResult = 0;

            var result = await Service().RetryCfrSyncQueueItemAsync(new CfrSyncQueueRetryDTO { Id = 9 });

            Assert.Equal(ErrorCodes.Conflict, result.StatusCode);
            Assert.Equal(ParishAcutisMessages.CfrSyncQueueNotRetryable, result.StatusMessage);
        }

        [Fact]
        public async Task RetryCfrSyncQueueItemAsync_NoUser_ReturnsUnAuthorizedWithoutWriting()
        {
            var result = await Service(TestUsers.Anonymous()).RetryCfrSyncQueueItemAsync(new CfrSyncQueueRetryDTO { Id = 9 });

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task RetryCfrSyncQueueItemAsync_RepositoryThrows_ReturnsInternalServerErrorAndLogs()
        {
            _repository.Throws = true;

            var result = await Service().RetryCfrSyncQueueItemAsync(new CfrSyncQueueRetryDTO { Id = 9 });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
            Assert.NotEmpty(_logger.Entries);
        }

        [Fact]
        public async Task QueueParishAfterSaveAsync_Parish_QueuesItAndReturnsTrue()
        {
            bool queued = await Service().QueueParishAfterSaveAsync(5);

            Assert.True(queued);
            Assert.Equal(5, Assert.Single(_repository.Added));
        }

        [Fact]
        public async Task QueueParishAfterSaveAsync_UnknownParish_ReturnsFalse()
        {
            _repository.AddResult = 0;

            Assert.False(await Service().QueueParishAfterSaveAsync(5));
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-3)]
        public async Task QueueParishAfterSaveAsync_IdBelowOne_ReturnsFalseWithoutCallingTheRepository(int parishId)
        {
            bool queued = await Service().QueueParishAfterSaveAsync(parishId);

            Assert.False(queued);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task QueueParishAfterSaveAsync_RepositoryThrows_ReturnsFalseAndLogsWithoutThrowing()
        {
            _repository.Throws = true;

            bool queued = await Service().QueueParishAfterSaveAsync(5);

            Assert.False(queued);
            Assert.NotEmpty(_logger.Entries);
        }

        [Fact]
        public async Task QueueParishAfterSaveAsync_NoUserInTheContext_StillQueues()
        {
            bool queued = await Service(TestUsers.Anonymous()).QueueParishAfterSaveAsync(5);

            Assert.True(queued);
        }

        [Fact]
        public async Task Methods_NullInput_ThrowArgumentNullException()
        {
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().GetCfrSyncQueueAsync(null!));
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().QueueCfrSyncParishAsync(null!));
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().RetryCfrSyncQueueItemAsync(null!));
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public void Messages_AreTitleCaseSentences()
        {
            string[] messages = [ParishAcutisMessages.CfrSyncQueued, ParishAcutisMessages.CfrSyncPendingQueued, ParishAcutisMessages.CfrSyncQueueRetried, ParishAcutisMessages.CfrSyncQueueNotRetryable, ParishAcutisMessages.CfrSyncQueueStatusInvalid, ParishAcutisMessages.CfrSyncQueueParishIdInvalid, ParishAcutisMessages.CfrSyncQueueIdInvalid, ParishAcutisMessages.CfrSyncQueueFailedReason];

            foreach (string message in messages)
            {
                Assert.EndsWith(".", message, StringComparison.Ordinal);
                Assert.All(message.TrimEnd('.').Split(' '), word => Assert.True(char.IsUpper(word[0]) || char.IsDigit(word[0]), $"'{word}' in '{message}'"));
            }
        }
    }
}
