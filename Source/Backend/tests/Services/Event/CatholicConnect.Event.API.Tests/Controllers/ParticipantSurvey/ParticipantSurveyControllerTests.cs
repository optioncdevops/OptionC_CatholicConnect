namespace CatholicConnect.Event.API.Tests.Controllers.ParticipantSurvey
{
    /// <summary>
    /// Tests for <see cref="ParticipantSurveyController"/>: the class accepts only the participant token (the Participant scheme, never a staff token), each action has its
    /// verb, calls its service method once with the bound arguments and maps the status of the ResultArgs to the HTTP answer; the body carries no participant.
    /// </summary>
    public class ParticipantSurveyControllerTests
    {
        private readonly FakeParticipantSurveyService _service = new();

        private ParticipantSurveyController Controller()
        {
            return new ParticipantSurveyController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        [Fact]
        public void Class_RequiresTheParticipantTokenOnly()
        {
            var authorize = typeof(ParticipantSurveyController).GetCustomAttribute<AuthorizeAttribute>();

            Assert.NotNull(authorize);
            Assert.Equal(ParticipantAuthentication.Scheme, authorize.AuthenticationSchemes);
            Assert.Null(typeof(ParticipantSurveyController).GetCustomAttribute<AllowAnonymousAttribute>());
            Assert.Null(typeof(ParticipantSurveyController).GetCustomAttribute<FeatureAccessAttribute>());
        }

        [Fact]
        public void Actions_HaveTheExpectedVerbs()
        {
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(ParticipantSurveyController), nameof(ParticipantSurveyController.GetMySurveys)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(ParticipantSurveyController), nameof(ParticipantSurveyController.GetMySurvey)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(ParticipantSurveyController), nameof(ParticipantSurveyController.GetMySurveyImage)));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(typeof(ParticipantSurveyController), nameof(ParticipantSurveyController.SaveMySurvey)));
        }

        [Fact]
        public void Body_CarriesNoParticipantAndNoRespondent()
        {
            string[] names = [.. typeof(SurveyAnswersDTO).GetProperties().Concat(typeof(SurveyAnswerDTO).GetProperties()).Select(property => property.Name)];

            Assert.DoesNotContain("ParticipantId", names);
            Assert.DoesNotContain("RespondentId", names);
            Assert.DoesNotContain("BookingId", names);
        }

        [Fact]
        public async Task GetMySurveys_ServiceSucceeds_ReturnsOkAndPassesTheBooking()
        {
            var result = await Controller().GetMySurveys(11);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IParticipantSurveyService.GetMySurveyListAsync)], _service.Calls);
            Assert.Equal(11, _service.LastEventId);
        }

        [Fact]
        public async Task GetMySurveys_BookingNotTheParticipants_Returns404()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await Controller().GetMySurveys(11);

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task GetMySurvey_ServiceSucceeds_ReturnsOkAndPassesTheIds()
        {
            var result = await Controller().GetMySurvey(11, 4);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IParticipantSurveyService.GetMySurveyAsync)], _service.Calls);
            Assert.Equal((11, 4), (_service.LastEventId, _service.LastId));
        }

        [Fact]
        public async Task GetMySurveyImage_ServiceReturnsAFile_ReturnsTheFile()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.DataRetrievedSuccessfully, ResultData = new FileDownloadResult { Content = [1, 2], ContentType = "image/jpeg" } };

            var result = await Controller().GetMySurveyImage(11, 4);

            var file = Assert.IsType<FileContentResult>(result);
            Assert.Equal("image/jpeg", file.ContentType);
            Assert.Equal([nameof(IParticipantSurveyService.GetMySurveyImageAsync)], _service.Calls);
            Assert.Equal((11, 4), (_service.LastEventId, _service.LastId));
        }

        [Fact]
        public async Task GetMySurveyImage_ServiceAnswersNotFound_Returns404()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await Controller().GetMySurveyImage(11, 4);

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task SaveMySurvey_ServiceCreates_Returns201AndPassesTheIdsAndBody()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Created, StatusMessage = ErrorMessages.SavedSuccessfully };
            var input = new SurveyAnswersDTO();

            var result = await Controller().SaveMySurvey(11, 4, input);

            Assert.Equal(StatusCodes.Status201Created, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IParticipantSurveyService.SaveMySurveyAsync)], _service.Calls);
            Assert.Equal((11, 4), (_service.LastEventId, _service.LastId));
            Assert.Same(input, _service.LastArgument);
        }

        [Theory]
        [InlineData(ErrorCodes.Conflict, StatusCodes.Status409Conflict)]
        [InlineData(ErrorCodes.UnprocessableEntity, StatusCodes.Status422UnprocessableEntity)]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        public async Task SaveMySurvey_ServiceRefuses_MapsTheStatus(int code, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = EventMessages.SurveyAlreadyAnswered };

            var result = await Controller().SaveMySurvey(11, 4, new SurveyAnswersDTO());

            Assert.Equal(http, ActionResults.StatusOf(result));
        }
    }
}
