namespace CatholicConnect.Event.Application.Tests.Services.ParticipantSurvey
{
    /// <summary>
    /// Tests for <see cref="ParticipantSurveyService"/>: every outcome of every method to its exact status code and message, the booking and the survey passed to the
    /// repository (the participant is the one of the token), the answer once per survey and event, the unauthenticated refusal and the exception path.
    /// </summary>
    public class ParticipantSurveyServiceTests
    {
        private readonly FakeEventSurveyRepository _repository = new();
        private readonly FakeFileHandler _files = new();

        private ParticipantSurveyService Service(UserContextData? user = null)
        {
            return new ParticipantSurveyService(_repository, _files, user ?? TestUsers.SignedIn(), NullLogger<ParticipantSurveyService>.Instance);
        }

        private static SurveyAnswersDTO Answers()
        {
            return new SurveyAnswersDTO { Answers = [new SurveyAnswerDTO { QuestionId = 1, OptionIds = [5] }] };
        }

        [Fact]
        public async Task GetMySurveyListAsync_ConfirmedBooking_ReturnsTheSurveys()
        {
            var result = await Service().GetMySurveyListAsync(11);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.List, result.ResultData);
            Assert.Equal(11, _repository.ReceivedId);
        }

        [Fact]
        public async Task GetMySurveyListAsync_NotAConfirmedBookingOfTheParticipant_ReturnsNotFound()
        {
            _repository.List = null;

            var result = await Service().GetMySurveyListAsync(11);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
        }

        [Fact]
        public async Task GetMySurveyListAsync_NoParticipant_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).GetMySurveyListAsync(11);

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
            Assert.Empty(_repository.CallNames);
        }

        [Fact]
        public async Task GetMySurveyListAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetMySurveyListAsync(11);

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task GetMySurveyAsync_OpenSurvey_ReturnsTheFormAndPassesTheIds()
        {
            var result = await Service().GetMySurveyAsync(11, 4);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Same(_repository.Form, result.ResultData);
            Assert.Equal((11, 4), (_repository.ReceivedId, _repository.ReceivedSecondId));
        }

        [Fact]
        public async Task GetMySurveyAsync_NoSuchOpenOrAnsweredSurvey_ReturnsNotFound()
        {
            _repository.Form = null;

            var result = await Service().GetMySurveyAsync(11, 4);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
        }

        [Fact]
        public async Task GetMySurveyAsync_NoParticipant_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).GetMySurveyAsync(11, 4);

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Empty(_repository.CallNames);
        }

        [Fact]
        public async Task GetMySurveyAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetMySurveyAsync(11, 4);

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Theory]
        [InlineData("a.png", EventFilePaths.PngContentType)]
        [InlineData("a.jpg", EventFilePaths.JpegContentType)]
        public async Task GetMySurveyImageAsync_FileExists_ReturnsTheFileWithItsContentType(string name, string contentType)
        {
            _repository.Outcome = new SurveySaveResult { Result = 1, FileName = name };
            _files.Files[$"{EventFilePaths.SurveyFolder}/{name}"] = [7, 7];

            var result = await Service().GetMySurveyImageAsync(11, 4);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            var file = Assert.IsType<FileDownloadResult>(result.ResultData);
            Assert.Equal(contentType, file.ContentType);
            Assert.Equal([7, 7], file.Content);
            Assert.Equal((11, 4), (_repository.ReceivedId, _repository.ReceivedSecondId));
        }

        [Fact]
        public async Task GetMySurveyImageAsync_NoImageOrNotTheBookingsSurvey_ReturnsNotFound()
        {
            _repository.Outcome = new SurveySaveResult { Result = 0 };

            var result = await Service().GetMySurveyImageAsync(11, 4);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
        }

        [Fact]
        public async Task GetMySurveyImageAsync_RowButFileMissing_ReturnsNotFound()
        {
            _repository.Outcome = new SurveySaveResult { Result = 1, FileName = "gone.png" };

            var result = await Service().GetMySurveyImageAsync(11, 4);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
        }

        [Fact]
        public async Task GetMySurveyImageAsync_NoParticipant_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).GetMySurveyImageAsync(11, 4);

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Empty(_repository.CallNames);
        }

        [Fact]
        public async Task GetMySurveyImageAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetMySurveyImageAsync(11, 4);

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Fact]
        public async Task SaveMySurveyAsync_FirstAnswer_ReturnsCreated()
        {
            var input = Answers();

            var result = await Service().SaveMySurveyAsync(11, 4, input);

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(ErrorMessages.SavedSuccessfully, result.StatusMessage);
            Assert.Equal((11, 4), (_repository.ReceivedId, _repository.ReceivedSecondId));
            Assert.Same(input, _repository.ReceivedArgument);
        }

        [Theory]
        [InlineData(0, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(-1, ErrorCodes.Conflict, EventMessages.SurveyAlreadyAnswered)]
        [InlineData(-30, ErrorCodes.Conflict, EventMessages.SurveyNotOpen)]
        [InlineData(-29, ErrorCodes.UnprocessableEntity, EventMessages.SurveyRequiredUnanswered)]
        [InlineData(-2, ErrorCodes.UnprocessableEntity, EventMessages.SurveyAnswerNotAllowed)]
        [InlineData(-28, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        public async Task SaveMySurveyAsync_Refused_ReturnsTheMappedAnswer(int outcome, long statusCode, string message)
        {
            _repository.ResponseOutcome = new SurveyResponseSaveResult { Result = outcome };

            var result = await Service().SaveMySurveyAsync(11, 4, Answers());

            Assert.Equal(statusCode, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
        }

        [Fact]
        public async Task SaveMySurveyAsync_NoParticipant_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).SaveMySurveyAsync(11, 4, Answers());

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Empty(_repository.CallNames);
        }

        [Fact]
        public async Task SaveMySurveyAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().SaveMySurveyAsync(11, 4, Answers());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }
    }
}
