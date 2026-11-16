namespace CatholicConnect.Parish.API.Tests.Controllers.SurveyResponse
{
    /// <summary>
    /// Tests for <see cref="SurveyResponseController"/>: the class is protected by the token and the Survey Form feature (90), only the save overrides it to
    /// accept a Read Only right, no action is anonymous, each action carries its verb, the save reads a JSON body and the reads the query string, no request
    /// carries a parish, a user or an audit value, each action calls its service method once with the request value and maps the status of the ResultArgs to
    /// the HTTP answer.
    /// </summary>
    public class SurveyResponseControllerTests
    {
        private static readonly string[] _actions =
        [
            nameof(SurveyResponseController.GetOpenSurveys), nameof(SurveyResponseController.GetSurveyForm), nameof(SurveyResponseController.SaveSurveyResponse)
        ];

        private readonly FakeSurveyResponseService _service = new();

        /// <summary>Gets every action of the controller.</summary>
        public static TheoryData<string> Actions { get; } = [.. _actions];

        /// <summary>Creates the controller over the fake service with an HTTP context.</summary>
        /// <returns>The controller.</returns>
        private SurveyResponseController Create()
        {
            return new SurveyResponseController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        /// <summary>A valid response.</summary>
        /// <returns>The response.</returns>
        private static SurveyResponseDTO Response()
        {
            return new SurveyResponseDTO { SurveyId = 4, Answers = [new SurveyAnswerDTO { QuestionId = 9, OptionId = 22 }, new SurveyAnswerDTO { QuestionId = 10, AnswerText = "More events" }] };
        }

        /// <summary>The controller requires a token and the Survey Form feature.</summary>
        [Fact]
        public void Class_RequiresATokenAndTheSurveyFormFeature()
        {
            var controller = typeof(SurveyResponseController);

            Assert.NotNull(controller.GetCustomAttribute<AuthorizeAttribute>());
            Assert.Null(controller.GetCustomAttribute<AllowAnonymousAttribute>());
            Assert.Equal(ParishFeature.SurveyForm, controller.GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
            Assert.Equal(90, (int)ParishFeature.SurveyForm);
        }

        /// <summary>The reads use the class feature; the save carries the same feature with Read Only enough; none is anonymous.</summary>
        [Fact]
        public void Actions_UseTheSurveyFormFeatureAndOnlyTheSaveAcceptsReadOnly()
        {
            Assert.Empty(ActionResults.AttributesOf<FeatureAccessAttribute>(typeof(SurveyResponseController), nameof(SurveyResponseController.GetOpenSurveys)));
            Assert.Empty(ActionResults.AttributesOf<FeatureAccessAttribute>(typeof(SurveyResponseController), nameof(SurveyResponseController.GetSurveyForm)));
            var save = Assert.Single(ActionResults.AttributesOf<FeatureAccessAttribute>(typeof(SurveyResponseController), nameof(SurveyResponseController.SaveSurveyResponse)));
            Assert.Equal(ParishFeature.SurveyForm, save.Feature);
            Assert.True(save.ReadIsEnough);
            Assert.All(_actions, action => Assert.Empty(ActionResults.AttributesOf<AllowAnonymousAttribute>(typeof(SurveyResponseController), action)));
        }

        /// <summary>The controller declares exactly the three actions.</summary>
        [Fact]
        public void Class_DeclaresOnlyTheThreeActions()
        {
            string[] actions = [.. typeof(SurveyResponseController).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Select(method => method.Name)];

            Assert.Equal(_actions.Order(), actions.Order());
        }

        /// <summary>Each action carries its verb; the save reads a JSON body and the reads the query string.</summary>
        [Fact]
        public void Actions_CarryTheirVerbsAndBindings()
        {
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(SurveyResponseController), nameof(SurveyResponseController.GetOpenSurveys)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(SurveyResponseController), nameof(SurveyResponseController.GetSurveyForm)));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(typeof(SurveyResponseController), nameof(SurveyResponseController.SaveSurveyResponse)));
            Assert.NotNull(typeof(SurveyResponseController).GetMethod(nameof(SurveyResponseController.SaveSurveyResponse))!.GetParameters().Single().GetCustomAttribute<FromBodyAttribute>());
            Assert.NotNull(typeof(SurveyResponseController).GetMethod(nameof(SurveyResponseController.GetOpenSurveys))!.GetParameters().Single().GetCustomAttribute<FromQueryAttribute>());
            Assert.NotNull(typeof(SurveyResponseController).GetMethod(nameof(SurveyResponseController.GetSurveyForm))!.GetParameters().Single().GetCustomAttribute<FromQueryAttribute>());
        }

        /// <summary>No request carries a parish, a user or an audit value: the person answering is the token's.</summary>
        [Fact]
        public void Requests_DoNotCarryAParishAUserOrAnAuditValue()
        {
            Type[] requests = [typeof(SurveyResponseDTO), typeof(SurveyAnswerDTO), typeof(OpenSurveyQueryDTO)];
            string[] names = [.. requests.SelectMany(type => type.GetProperties()).Select(property => property.Name)];

            Assert.DoesNotContain("ParishId", names);
            Assert.DoesNotContain("UserId", names);
            Assert.DoesNotContain("CreatedBy", names);
            Assert.All(
                typeof(SurveyResponseController).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).SelectMany(method => method.GetParameters()),
                parameter => Assert.False(parameter.Name is "parishId" or "userId"));
        }

        /// <summary>Every action passes the request value to its service method, once and in order.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task EveryAction_PassesTheValues()
        {
            var controller = Create();
            var query = new OpenSurveyQueryDTO { Search = "Par" };
            var response = Response();

            await controller.GetOpenSurveys(query);
            Assert.Same(query, _service.LastArgument);
            await controller.GetSurveyForm(4);
            Assert.Equal(4, _service.LastArgument);
            await controller.SaveSurveyResponse(response);
            Assert.Same(response, _service.LastArgument);

            Assert.Equal([nameof(ISurveyResponseService.GetOpenSurveysAsync), nameof(ISurveyResponseService.GetFormAsync), nameof(ISurveyResponseService.SaveAsync)], _service.Calls);
        }

        /// <summary>The save answers 201 with the envelope holding the new response identifier.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Save_Created_Returns201WithTheEnvelope()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Created, StatusMessage = ErrorMessages.SavedSuccessfully, ResultData = 12 };

            var result = await Create().SaveSurveyResponse(Response());

            Assert.Equal(StatusCodes.Status201Created, ActionResults.StatusOf(result));
            Assert.Same(_service.Answer, Assert.IsAssignableFrom<ObjectResult>(result).Value);
        }

        /// <summary>Every action maps the service status to the HTTP answer and returns the envelope unchanged.</summary>
        /// <param name="code">The service status.</param>
        /// <param name="http">The expected HTTP status.</param>
        /// <returns>A task.</returns>
        [Theory]
        [InlineData(ErrorCodes.Success, StatusCodes.Status200OK)]
        [InlineData(ErrorCodes.BadRequest, StatusCodes.Status400BadRequest)]
        [InlineData(ErrorCodes.UnAuthorized, StatusCodes.Status401Unauthorized)]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        [InlineData(ErrorCodes.Conflict, StatusCodes.Status409Conflict)]
        [InlineData(ErrorCodes.UnprocessableEntity, StatusCodes.Status422UnprocessableEntity)]
        [InlineData(ErrorCodes.InternalServerError, StatusCodes.Status500InternalServerError)]
        public async Task EveryAction_ServiceStatus_MapsToTheHttpStatus(int code, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = "x" };
            var controller = Create();

            IActionResult[] results = [await controller.GetOpenSurveys(new OpenSurveyQueryDTO()), await controller.GetSurveyForm(4), await controller.SaveSurveyResponse(Response())];

            Assert.All(results, result => Assert.Equal(http, ActionResults.StatusOf(result)));
            Assert.All(results, result => Assert.Same(_service.Answer, Assert.IsAssignableFrom<ObjectResult>(result).Value));
        }
    }
}
