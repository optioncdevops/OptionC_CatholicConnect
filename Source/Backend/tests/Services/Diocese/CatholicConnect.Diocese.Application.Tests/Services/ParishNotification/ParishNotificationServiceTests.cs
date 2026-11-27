namespace CatholicConnect.Diocese.Application.Tests.Services.ParishNotification
{
    /// <summary>
    /// Tests for <see cref="ParishNotificationService"/>: every outcome of the parish half of the Notification page with its status code and message, including the vicariate rule (-2),
    /// the parish rule (-3), the no-recipient rule (-4), the already-cancelled rule (-5) and the not-found answers.
    /// </summary>
    public class ParishNotificationServiceTests
    {
        private readonly FakeParishNotificationRepository _repository = new();

        private ParishNotificationService Service(UserContextData? user = null)
        {
            return new ParishNotificationService(_repository, user ?? TestUsers.SignedIn(), NullLogger<ParishNotificationService>.Instance);
        }

        [Fact]
        public async Task GetParishNotificationListAsync_SignedIn_ReturnsThePageAndPassesTheQuery()
        {
            var query = new ParishNotificationQueryDTO { PageNumber = 3, PageSize = 25, Search = "Lent", SortBy = "title" };

            var result = await Service().GetParishNotificationListAsync(query);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            var page = Assert.IsType<PagedResult<ParishNotificationSummaryResult>>(result.ResultData);
            Assert.Equal(3, page.PageNumber);
            Assert.Equal(25, page.PageSize);
            Assert.Same(query, _repository.LastQuery);
        }

        [Fact]
        public async Task GetParishNotificationListAsync_NoUser_ReturnsUnAuthorizedWithoutReadingData()
        {
            var result = await Service(TestUsers.Anonymous()).GetParishNotificationListAsync(new ParishNotificationQueryDTO());

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task GetParishNotificationListAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetParishNotificationListAsync(new ParishNotificationQueryDTO());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task GetParishNotificationByIdAsync_Found_ReturnsTheNotification()
        {
            _repository.Notification = new ParishNotificationResult { Id = 5, Title = "Lent", Parishes = [new ParishNotificationParishResult { Id = 4, Name = "St Anne" }] };

            var result = await Service().GetParishNotificationByIdAsync(5);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Notification, result.ResultData);
        }

        [Fact]
        public async Task GetParishNotificationByIdAsync_NotFound_ReturnsNotFound()
        {
            var result = await Service().GetParishNotificationByIdAsync(5);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        [Fact]
        public async Task GetParishNotificationByIdAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).GetParishNotificationByIdAsync(5);

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task GetParishNotificationByIdAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetParishNotificationByIdAsync(5);

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task GetParishNotificationOptionsAsync_SignedIn_ReturnsTheVicariatesAndParishes()
        {
            var result = await Service().GetParishNotificationOptionsAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            var options = Assert.IsType<ParishNotificationOptionsResult>(result.ResultData);
            Assert.Single(options.Vicariates);
            Assert.Equal(2, options.Parishes.Count);
        }

        [Fact]
        public async Task GetParishNotificationOptionsAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).GetParishNotificationOptionsAsync();

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task GetParishNotificationOptionsAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetParishNotificationOptionsAsync();

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task AddParishNotificationAsync_Sent_ReturnsCreatedWithTheNewId()
        {
            _repository.AddResult = 42;

            var result = await Service().AddParishNotificationAsync(new ParishNotificationDTO());

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal("Saved Successfully.", result.StatusMessage);
            Assert.Equal(42, result.ResultData);
        }

        [Theory]
        [InlineData(ParishNotificationSaveStatus.VicariateInvalid, ErrorCodes.UnprocessableEntity, "The Vicariate Is Not One Of The Diocese's.")]
        [InlineData(ParishNotificationSaveStatus.ParishInvalid, ErrorCodes.UnprocessableEntity, "A Parish Is Not One Of The Diocese's.")]
        [InlineData(ParishNotificationSaveStatus.NoRecipient, ErrorCodes.UnprocessableEntity, "No Parish User Matches These Recipients.")]
        [InlineData(ParishNotificationSaveStatus.NotFound, ErrorCodes.InternalServerError, "Failed To Save Record.")]
        [InlineData(ParishNotificationSaveStatus.AlreadyCancelled, ErrorCodes.InternalServerError, "Failed To Save Record.")]
        public async Task AddParishNotificationAsync_EveryRefusal_MapsItsStatusAndMessage(ParishNotificationSaveStatus status, int code, string message)
        {
            _repository.AddResult = (int)status;

            var result = await Service().AddParishNotificationAsync(new ParishNotificationDTO());

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        [Fact]
        public async Task AddParishNotificationAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).AddParishNotificationAsync(new ParishNotificationDTO());

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task AddParishNotificationAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().AddParishNotificationAsync(new ParishNotificationDTO());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Theory]
        [InlineData(ParishNotificationSaveStatus.Done, ErrorCodes.Success, "Updated Successfully.")]
        [InlineData(ParishNotificationSaveStatus.NotFound, ErrorCodes.NotFound, "No Record Found.")]
        [InlineData(ParishNotificationSaveStatus.AlreadyCancelled, ErrorCodes.Conflict, "This Notification Is Already Cancelled.")]
        [InlineData(ParishNotificationSaveStatus.NoRecipient, ErrorCodes.InternalServerError, "Failed To Save Record.")]
        public async Task CancelParishNotificationAsync_EveryOutcome_MapsItsStatusAndMessage(ParishNotificationSaveStatus status, int code, string message)
        {
            _repository.Status = status;

            var result = await Service().CancelParishNotificationAsync(new ParishNotificationCancelDTO { Id = 5 });

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
        }

        [Fact]
        public async Task CancelParishNotificationAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).CancelParishNotificationAsync(new ParishNotificationCancelDTO { Id = 5 });

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task CancelParishNotificationAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().CancelParishNotificationAsync(new ParishNotificationCancelDTO { Id = 5 });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }
    }
}
