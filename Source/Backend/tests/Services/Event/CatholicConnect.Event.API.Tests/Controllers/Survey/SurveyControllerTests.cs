namespace CatholicConnect.Event.API.Tests.Controllers.Survey
{
    /// <summary>
    /// Tests for <see cref="SurveyController"/>: the class needs a token and the Surveys right, each action has its verb, calls its service method once with the bound
    /// arguments and maps the status of the ResultArgs to the HTTP answer; no DTO carries the parish, an audit field or a respondent.
    /// </summary>
    public class SurveyControllerTests
    {
        private readonly FakeSurveyService _service = new();

        private SurveyController Controller()
        {
            return new SurveyController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        [Fact]
        public void Class_RequiresATokenAndTheSurveysRight()
        {
            Assert.NotNull(typeof(SurveyController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.Null(typeof(SurveyController).GetCustomAttribute<AllowAnonymousAttribute>());
            Assert.Equal(EventFeature.Surveys, typeof(SurveyController).GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
        }

        [Fact]
        public void Actions_HaveTheExpectedVerbs()
        {
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(SurveyController), nameof(SurveyController.GetSurveys)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(SurveyController), nameof(SurveyController.GetSurveyById)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(SurveyController), nameof(SurveyController.GetSurveyImage)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(SurveyController), nameof(SurveyController.GetSurveyResults)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(SurveyController), nameof(SurveyController.GetSurveyTextAnswers)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(SurveyController), nameof(SurveyController.GetSurveyRespondents)));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(typeof(SurveyController), nameof(SurveyController.SaveSurvey)));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(typeof(SurveyController), nameof(SurveyController.UploadSurveyImage)));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(typeof(SurveyController), nameof(SurveyController.ShareSurvey)));
            Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(typeof(SurveyController), nameof(SurveyController.UpdateSurvey)));
            Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(typeof(SurveyController), nameof(SurveyController.SetSurveyStatus)));
            Assert.Single(ActionResults.AttributesOf<HttpDeleteAttribute>(typeof(SurveyController), nameof(SurveyController.DeleteSurvey)));
            Assert.Single(ActionResults.AttributesOf<HttpDeleteAttribute>(typeof(SurveyController), nameof(SurveyController.DeleteSurveyImage)));
        }

        [Fact]
        public void Dtos_CarryNoParishNoAuditFieldNoRespondentAndNoRecipientAddress()
        {
            foreach (var type in new[] { typeof(SurveyDTO), typeof(SurveyQuestionDTO), typeof(SurveyOptionDTO), typeof(SurveyShareDTO), typeof(SurveyAnswersDTO), typeof(SurveyAnswerDTO), typeof(SurveyQueryDTO) })
            {
                string[] names = [.. type.GetProperties().Select(property => property.Name)];

                Assert.DoesNotContain("ParishId", names);
                Assert.DoesNotContain("CreatedBy", names);
                Assert.DoesNotContain("UpdatedBy", names);
                Assert.DoesNotContain("RespondentId", names);
                Assert.DoesNotContain("ParticipantId", names);
                Assert.DoesNotContain("Email", names);
                Assert.DoesNotContain("Emails", names);
            }
        }

        [Fact]
        public async Task GetSurveys_ServiceSucceeds_ReturnsOkAndPassesTheQuery()
        {
            var query = new SurveyQueryDTO { EventScope = SurveyLimits.ScopeDefault };

            var result = await Controller().GetSurveys(query);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ISurveyService.GetSurveyListAsync)], _service.Calls);
            Assert.Same(query, _service.LastArgument);
        }

        [Fact]
        public async Task GetSurveys_ServiceAnswersInternalServerError_Returns500()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.InternalServerError, StatusMessage = ErrorMessages.InternalServerError };

            var result = await Controller().GetSurveys(new SurveyQueryDTO());

            Assert.Equal(StatusCodes.Status500InternalServerError, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task GetSurveyById_ServiceSucceeds_ReturnsOkAndPassesTheId()
        {
            var result = await Controller().GetSurveyById(4);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ISurveyService.GetSurveyByIdAsync)], _service.Calls);
            Assert.Equal(4, _service.LastId);
        }

        [Fact]
        public async Task GetSurveyById_ServiceAnswersNotFound_Returns404()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await Controller().GetSurveyById(4);

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task GetSurveyImage_ServiceReturnsAFile_ReturnsTheFile()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.DataRetrievedSuccessfully, ResultData = new FileDownloadResult { Content = [1, 2], ContentType = "image/png" } };

            var result = await Controller().GetSurveyImage(4);

            var file = Assert.IsType<FileContentResult>(result);
            Assert.Equal("image/png", file.ContentType);
            Assert.Equal([nameof(ISurveyService.GetSurveyImageAsync)], _service.Calls);
            Assert.Equal(4, _service.LastId);
        }

        [Fact]
        public async Task GetSurveyImage_ServiceAnswersNotFound_Returns404()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await Controller().GetSurveyImage(4);

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task GetSurveyResults_ServiceSucceeds_ReturnsOkAndPassesTheIdAndTheEvent()
        {
            var result = await Controller().GetSurveyResults(4, 3);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ISurveyService.GetSurveyResultsAsync)], _service.Calls);
            Assert.Equal(4, _service.LastId);
            Assert.Equal(3, _service.LastOptionalEventId);
        }

        [Fact]
        public async Task GetSurveyResults_NoEventGiven_PassesNull()
        {
            await Controller().GetSurveyResults(4, null);

            Assert.Null(_service.LastOptionalEventId);
        }

        [Fact]
        public async Task GetSurveyTextAnswers_ServiceSucceeds_ReturnsOkAndPassesTheQuery()
        {
            var query = new SurveyTextAnswerQueryDTO { Id = 4, QuestionId = 7 };

            var result = await Controller().GetSurveyTextAnswers(query);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ISurveyService.GetSurveyTextAnswersAsync)], _service.Calls);
            Assert.Same(query, _service.LastArgument);
        }

        [Fact]
        public async Task GetSurveyRespondents_ServiceSucceeds_ReturnsOkAndPassesTheQuery()
        {
            var query = new SurveyRespondentQueryDTO { Id = 4 };

            var result = await Controller().GetSurveyRespondents(query);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ISurveyService.GetSurveyRespondentsAsync)], _service.Calls);
            Assert.Same(query, _service.LastArgument);
        }

        [Fact]
        public async Task GetSurveyPending_ServiceSucceeds_ReturnsOkAndPassesTheQuery()
        {
            var query = new SurveyPendingQueryDTO { Id = 4 };

            var result = await Controller().GetSurveyPending(query);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ISurveyService.GetSurveyPendingAsync)], _service.Calls);
            Assert.Same(query, _service.LastArgument);
        }

        [Fact]
        public void GetSurveyPending_IsAGetAction()
        {
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(SurveyController), nameof(SurveyController.GetSurveyPending)));
        }

        [Fact]
        public void DeleteSurveyQuestion_IsADeleteAction()
        {
            Assert.Single(ActionResults.AttributesOf<HttpDeleteAttribute>(typeof(SurveyController), nameof(SurveyController.DeleteSurveyQuestion)));
        }

        [Fact]
        public async Task DeleteSurveyQuestion_ServiceSucceeds_ReturnsOkAndPassesBothIds()
        {
            var result = await Controller().DeleteSurveyQuestion(4, 11);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ISurveyService.DeleteSurveyQuestionAsync)], _service.Calls);
            Assert.Equal((4, 11), (_service.LastId, _service.LastEventId));
        }

        [Theory]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        [InlineData(ErrorCodes.Conflict, StatusCodes.Status409Conflict)]
        [InlineData(ErrorCodes.UnprocessableEntity, StatusCodes.Status422UnprocessableEntity)]
        public async Task DeleteSurveyQuestion_ServiceRefuses_ReturnsTheMatchingStatus(long code, int status)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = ErrorMessages.DeleteFailed };

            var result = await Controller().DeleteSurveyQuestion(4, 11);

            Assert.Equal(status, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task SaveSurvey_ServiceCreates_Returns201AndPassesTheBody()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Created, StatusMessage = ErrorMessages.SavedSuccessfully, ResultData = 9 };
            var input = new SurveyDTO { Title = "Feedback" };

            var result = await Controller().SaveSurvey(input);

            Assert.Equal(StatusCodes.Status201Created, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ISurveyService.AddSurveyAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
        }

        [Theory]
        [InlineData(ErrorCodes.Conflict, StatusCodes.Status409Conflict)]
        [InlineData(ErrorCodes.UnprocessableEntity, StatusCodes.Status422UnprocessableEntity)]
        [InlineData(ErrorCodes.InternalServerError, StatusCodes.Status500InternalServerError)]
        public async Task SaveSurvey_ServiceRefuses_MapsTheStatus(int code, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = EventMessages.SurveyTitleExists };

            var result = await Controller().SaveSurvey(new SurveyDTO());

            Assert.Equal(http, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task UploadSurveyImage_ServiceSucceeds_ReturnsOkAndPassesTheFile()
        {
            var input = new SurveyImageDTO();

            var result = await Controller().UploadSurveyImage(4, input);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ISurveyService.UploadSurveyImageAsync)], _service.Calls);
            Assert.Equal(4, _service.LastId);
            Assert.Same(input, _service.LastArgument);
        }

        [Fact]
        public async Task ShareSurvey_ServiceSucceeds_ReturnsOkAndPassesTheIdsAndBody()
        {
            var input = new SurveyShareDTO { AttendeeIds = [1, 2] };

            var result = await Controller().ShareSurvey(4, 3, input);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ISurveyService.ShareSurveyAsync)], _service.Calls);
            Assert.Equal((3, 4), (_service.LastEventId, _service.LastId));
            Assert.Same(input, _service.LastArgument);
        }

        [Theory]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        [InlineData(ErrorCodes.Conflict, StatusCodes.Status409Conflict)]
        [InlineData(ErrorCodes.UnprocessableEntity, StatusCodes.Status422UnprocessableEntity)]
        public async Task ShareSurvey_ServiceRefuses_MapsTheStatus(int code, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = EventMessages.SurveyShareNotPublished };

            var result = await Controller().ShareSurvey(4, 3, new SurveyShareDTO());

            Assert.Equal(http, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task UpdateSurvey_ServiceSucceeds_ReturnsOkAndPassesTheIdAndBody()
        {
            var input = new SurveyDTO { Title = "Feedback" };

            var result = await Controller().UpdateSurvey(4, input);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ISurveyService.UpdateSurveyAsync)], _service.Calls);
            Assert.Equal(4, _service.LastId);
            Assert.Same(input, _service.LastArgument);
        }

        [Fact]
        public async Task UpdateSurvey_ServiceAnswersConflict_Returns409()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Conflict, StatusMessage = EventMessages.SurveyLocked };

            var result = await Controller().UpdateSurvey(4, new SurveyDTO());

            Assert.Equal(StatusCodes.Status409Conflict, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task SetSurveyStatus_ServiceSucceeds_ReturnsOkAndPassesTheQuery()
        {
            var input = new SurveyStatusDTO { Id = 4, Status = SurveyLimits.StatusPublished };

            var result = await Controller().SetSurveyStatus(input);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ISurveyService.SetSurveyStatusAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
        }

        [Fact]
        public async Task DeleteSurvey_ServiceSucceeds_ReturnsOkAndPassesTheId()
        {
            var result = await Controller().DeleteSurvey(4);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ISurveyService.DeleteSurveyAsync)], _service.Calls);
            Assert.Equal(4, _service.LastId);
        }

        [Fact]
        public async Task DeleteSurvey_ServiceAnswersNotFound_Returns404()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await Controller().DeleteSurvey(4);

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task DeleteSurveyImage_ServiceSucceeds_ReturnsOkAndPassesTheId()
        {
            var result = await Controller().DeleteSurveyImage(4);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ISurveyService.DeleteSurveyImageAsync)], _service.Calls);
            Assert.Equal(4, _service.LastId);
        }
    }
}
