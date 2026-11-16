namespace CatholicConnect.Event.Application.Tests.Services.ParticipantNotification
{
    /// <summary>
    /// Tests for <see cref="ParticipantNotificationService"/>: the list, the bell summary, mark read (own and not own), the unauthenticated refusals and the
    /// exception paths.
    /// </summary>
    public class ParticipantNotificationServiceTests
    {
        private readonly FakeParticipantNotificationRepository _repository = new();

        private ParticipantNotificationService Service(UserContextData? user = null)
        {
            return new ParticipantNotificationService(_repository, user ?? TestUsers.SignedIn(), NullLogger<ParticipantNotificationService>.Instance);
        }

        [Fact]
        public async Task GetNotificationListAsync_Participant_ReturnsThePage()
        {
            var result = await Service().GetNotificationListAsync(new ParticipantPageQueryDTO());

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Page, result.ResultData);
        }

        [Fact]
        public async Task GetNotificationListAsync_NoParticipantOrException_AnswersUnAuthorizedOrInternalServerError()
        {
            var anonymous = await Service(TestUsers.Anonymous()).GetNotificationListAsync(new ParticipantPageQueryDTO());
            Assert.Empty(_repository.CallNames);
            _repository.Throws = true;
            var failed = await Service().GetNotificationListAsync(new ParticipantPageQueryDTO());

            Assert.Equal(ErrorCodes.UnAuthorized, anonymous.StatusCode);
            Assert.Equal(ErrorCodes.InternalServerError, failed.StatusCode);
        }

        [Fact]
        public async Task GetNotificationSummaryAsync_Participant_ReturnsTheSummary()
        {
            var result = await Service().GetNotificationSummaryAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Same(_repository.Summary, result.ResultData);
        }

        [Fact]
        public async Task GetNotificationSummaryAsync_NoParticipantOrException_AnswersUnAuthorizedOrInternalServerError()
        {
            var anonymous = await Service(TestUsers.Anonymous()).GetNotificationSummaryAsync();
            _repository.Throws = true;
            var failed = await Service().GetNotificationSummaryAsync();

            Assert.Equal(ErrorCodes.UnAuthorized, anonymous.StatusCode);
            Assert.Equal(ErrorCodes.InternalServerError, failed.StatusCode);
        }

        [Fact]
        public async Task MarkNotificationReadAsync_OwnNotification_ReturnsUpdated()
        {
            var result = await Service().MarkNotificationReadAsync(8);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.UpdatedSuccessfully, result.StatusMessage);
            Assert.Equal(8, _repository.ReceivedId);
        }

        [Fact]
        public async Task MarkNotificationReadAsync_NotOwn_ReturnsNotFound()
        {
            _repository.Outcome = new TicketingSaveResult { Result = 0 };

            var result = await Service().MarkNotificationReadAsync(8);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
        }

        [Fact]
        public async Task MarkNotificationReadAsync_NoParticipantOrException_AnswersUnAuthorizedOrInternalServerError()
        {
            var anonymous = await Service(TestUsers.Anonymous()).MarkNotificationReadAsync(8);
            Assert.Empty(_repository.CallNames);
            _repository.Throws = true;
            var failed = await Service().MarkNotificationReadAsync(8);

            Assert.Equal(ErrorCodes.UnAuthorized, anonymous.StatusCode);
            Assert.Equal(ErrorCodes.InternalServerError, failed.StatusCode);
        }
    }
}
