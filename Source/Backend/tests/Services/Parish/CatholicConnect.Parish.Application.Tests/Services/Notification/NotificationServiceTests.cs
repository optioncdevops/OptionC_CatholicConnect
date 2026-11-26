namespace CatholicConnect.Parish.Application.Tests.Services.Notification
{
    /// <summary>
    /// Tests for <see cref="NotificationService"/>: the list, the summary, mark read (one and all) and delete with their exact status codes and messages, the
    /// unauthenticated refusal and the exception path.
    /// </summary>
    public class NotificationServiceTests
    {
        private readonly FakeNotificationRepository _repository = new();

        private NotificationService Service(UserContextData? user = null)
        {
            return new NotificationService(_repository, user ?? TestUsers.SignedIn(), NullLogger<NotificationService>.Instance);
        }

        [Fact]
        public async Task GetNotificationsAsync_Page_ReturnsSuccessWithThePage()
        {
            _repository.Page = new PagedResult<NotificationResult> { Items = [new NotificationResult { Id = 3, Title = "Hello" }], TotalCount = 1 };
            var query = new NotificationQueryDTO { UnreadOnly = true };

            var result = await Service().GetNotificationsAsync(query);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Page, result.ResultData);
            Assert.Same(query, _repository.ReceivedArgument);
        }

        [Fact]
        public async Task GetNotificationsAsync_NoUser_ReturnsUnAuthorizedWithoutReadingData()
        {
            var result = await Service(TestUsers.Anonymous()).GetNotificationsAsync(new NotificationQueryDTO());

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task GetNotificationsAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetNotificationsAsync(new NotificationQueryDTO());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task GetNotificationsAsync_NullQuery_Throws()
        {
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().GetNotificationsAsync(null!));
        }

        [Fact]
        public async Task GetSummaryAsync_ReturnsSuccessWithTheSummary()
        {
            _repository.Summary = new NotificationSummaryResult { UnreadCount = 2, Latest = [new NotificationResult { Id = 1 }, new NotificationResult { Id = 2 }] };

            var result = await Service().GetSummaryAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Summary, result.ResultData);
        }

        [Fact]
        public async Task GetSummaryAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).GetSummaryAsync();

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task GetSummaryAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetSummaryAsync();

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Fact]
        public async Task MarkReadAsync_Marked_ReturnsUpdatedAndPassesTheId()
        {
            var result = await Service().MarkReadAsync(new NotificationIdDTO { Id = 8 });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.UpdatedSuccessfully, result.StatusMessage);
            Assert.Equal(8, _repository.ReceivedArgument);
        }

        [Fact]
        public async Task MarkReadAsync_NothingMarked_ReturnsNotFound()
        {
            _repository.Outcome = new NotificationSaveResult { Result = 0 };

            var result = await Service().MarkReadAsync(new NotificationIdDTO { Id = 8 });

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
        }

        [Fact]
        public async Task MarkReadAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).MarkReadAsync(new NotificationIdDTO { Id = 8 });

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task MarkReadAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().MarkReadAsync(new NotificationIdDTO { Id = 8 });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Fact]
        public async Task MarkReadAsync_NullInput_Throws()
        {
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().MarkReadAsync(null!));
        }

        [Theory]
        [InlineData(0)]
        [InlineData(4)]
        public async Task MarkAllReadAsync_AnyCount_ReturnsUpdatedWithTheCountAndNoId(int count)
        {
            _repository.Outcome = new NotificationSaveResult { Result = count };

            var result = await Service().MarkAllReadAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.UpdatedSuccessfully, result.StatusMessage);
            Assert.Equal(count, result.ResultData);
            Assert.Equal(1, _repository.Calls);
            Assert.Null(_repository.ReceivedArgument);
        }

        [Fact]
        public async Task MarkAllReadAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).MarkAllReadAsync();

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task MarkAllReadAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().MarkAllReadAsync();

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Fact]
        public async Task DeleteAsync_Deleted_ReturnsDeleteSuccess()
        {
            var result = await Service().DeleteAsync(5);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DeleteSuccess, result.StatusMessage);
            Assert.Equal(5, _repository.ReceivedArgument);
        }

        [Fact]
        public async Task DeleteAsync_NotTheUsers_ReturnsNotFound()
        {
            _repository.Outcome = new NotificationSaveResult { Result = 0 };

            var result = await Service().DeleteAsync(5);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-2)]
        public async Task DeleteAsync_IdentifierBelowOne_ReturnsBadRequestWithoutDeleting(int id)
        {
            var result = await Service().DeleteAsync(id);

            Assert.Equal(ErrorCodes.BadRequest, result.StatusCode);
            Assert.Equal(ErrorMessages.BadRequest, result.StatusMessage);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task DeleteAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).DeleteAsync(5);

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task DeleteAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().DeleteAsync(5);

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }
    }
}
