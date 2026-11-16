namespace CatholicConnect.Event.API.Tests.Controllers.Evaluation
{
    /// <summary>
    /// Tests for <see cref="EvaluationController"/>: the class needs a token and the Event Evaluations right, each action has its verb, calls its service method once with
    /// the bound arguments and maps the status of the ResultArgs to the HTTP answer; no DTO carries the parish, an audit field or a respondent.
    /// </summary>
    public class EvaluationControllerTests
    {
        private readonly FakeEvaluationService _service = new();

        private EvaluationController Controller()
        {
            return new EvaluationController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        [Fact]
        public void Class_RequiresATokenAndTheEventEvaluationsRight()
        {
            Assert.NotNull(typeof(EvaluationController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.Null(typeof(EvaluationController).GetCustomAttribute<AllowAnonymousAttribute>());
            Assert.Equal(EventFeature.EventEvaluations, typeof(EvaluationController).GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
        }

        [Fact]
        public void Actions_HaveTheExpectedVerbs()
        {
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(EvaluationController), nameof(EvaluationController.GetEvaluations)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(EvaluationController), nameof(EvaluationController.GetEventEvaluation)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(EvaluationController), nameof(EvaluationController.GetEvaluationForm)));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(typeof(EvaluationController), nameof(EvaluationController.SaveEvaluation)));
        }

        [Fact]
        public void Dtos_CarryNoParishNoAuditFieldAndNoRespondent()
        {
            foreach (var type in new[] { typeof(EvaluationAnswersDTO), typeof(EvaluationQueryDTO) })
            {
                string[] names = [.. type.GetProperties().Select(property => property.Name)];

                Assert.DoesNotContain("ParishId", names);
                Assert.DoesNotContain("CreatedBy", names);
                Assert.DoesNotContain("UserId", names);
                Assert.DoesNotContain("RespondentId", names);
            }
        }

        [Fact]
        public async Task GetEvaluations_ServiceSucceeds_ReturnsOkAndPassesTheQuery()
        {
            var query = new EvaluationQueryDTO { PageNumber = 2 };

            var result = await Controller().GetEvaluations(query);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IEvaluationService.GetEvaluationListAsync)], _service.Calls);
            Assert.Same(query, _service.LastArgument);
        }

        [Fact]
        public async Task GetEventEvaluation_ServiceSucceeds_ReturnsOkAndPassesTheEvent()
        {
            var result = await Controller().GetEventEvaluation(3);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IEvaluationService.GetEventEvaluationAsync)], _service.Calls);
            Assert.Equal(3, _service.LastEventId);
        }

        [Fact]
        public async Task GetEventEvaluation_NoFormPublished_Returns404()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = EventMessages.SurveyNoEvaluationForm };

            var result = await Controller().GetEventEvaluation(3);

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task GetEvaluationForm_ServiceSucceeds_ReturnsOkAndPassesTheEvent()
        {
            var result = await Controller().GetEvaluationForm(3);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IEvaluationService.GetEvaluationFormAsync)], _service.Calls);
            Assert.Equal(3, _service.LastEventId);
        }

        [Fact]
        public async Task GetEvaluationForm_NoFormPublished_Returns404()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = EventMessages.SurveyNoEvaluationForm };

            var result = await Controller().GetEvaluationForm(3);

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task SaveEvaluation_ServiceSucceeds_ReturnsOkAndPassesTheEventAndBody()
        {
            var input = new EvaluationAnswersDTO { SurveyId = 4 };

            var result = await Controller().SaveEvaluation(3, input);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IEvaluationService.SaveEvaluationAsync)], _service.Calls);
            Assert.Equal(3, _service.LastEventId);
            Assert.Same(input, _service.LastArgument);
        }

        [Theory]
        [InlineData(ErrorCodes.Conflict, StatusCodes.Status409Conflict)]
        [InlineData(ErrorCodes.UnprocessableEntity, StatusCodes.Status422UnprocessableEntity)]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        public async Task SaveEvaluation_ServiceRefuses_MapsTheStatus(int code, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = EventMessages.SurveyNotOpen };

            var result = await Controller().SaveEvaluation(3, new EvaluationAnswersDTO());

            Assert.Equal(http, ActionResults.StatusOf(result));
        }
    }
}
