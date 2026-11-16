namespace CatholicConnect.Parish.API.Tests.Controllers.Survey
{
    /// <summary>
    /// Tests for <see cref="SurveyController"/>: the class is protected by the token and the Survey feature (87) (the results and the text answers too), no action overrides it or is anonymous, each
    /// action carries its verb, the saves read a JSON body and the other actions the query string, no request carries a parish or an audit value, each action
    /// calls its service method once with the request value and maps the status of the ResultArgs to the HTTP answer.
    /// </summary>
    public class SurveyControllerTests
    {
        private static readonly string[] _actions =
        [
            nameof(SurveyController.GetSurveys), nameof(SurveyController.GetSurvey), nameof(SurveyController.GetSurveyQuestions),
            nameof(SurveyController.GetSurveyQuestion), nameof(SurveyController.SaveSurvey), nameof(SurveyController.SaveSurveyQuestion),
            nameof(SurveyController.UpdateSurvey), nameof(SurveyController.UpdateSurveyQuestion), nameof(SurveyController.DeleteSurvey),
            nameof(SurveyController.DeleteSurveyQuestion), nameof(SurveyController.GetSurveyResults), nameof(SurveyController.GetSurveyTextAnswers)
        ];

        private readonly FakeSurveyService _service = new();

        /// <summary>Gets every action of the controller.</summary>
        public static TheoryData<string> Actions { get; } = [.. _actions];

        /// <summary>Creates the controller over the fake service with an HTTP context.</summary>
        /// <returns>The controller.</returns>
        private SurveyController Create()
        {
            return new SurveyController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        /// <summary>A valid question form.</summary>
        /// <returns>The form.</returns>
        private static SurveyQuestionDTO Question()
        {
            return new SurveyQuestionDTO { SurveyId = 2, QuestionText = "How Often Do You Attend Mass?", FieldType = SurveyFieldType.SingleChoice, Options = ["Weekly", "Monthly"] };
        }

        /// <summary>The controller requires a token and the Survey feature.</summary>
        [Fact]
        public void Class_RequiresATokenAndTheSurveyFeature()
        {
            var controller = typeof(SurveyController);

            Assert.NotNull(controller.GetCustomAttribute<AuthorizeAttribute>());
            Assert.Null(controller.GetCustomAttribute<AllowAnonymousAttribute>());
            Assert.Equal(ParishFeature.Surveys, controller.GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
            Assert.Equal(87, (int)ParishFeature.Surveys);
        }

        /// <summary>No action carries its own feature or is anonymous.</summary>
        /// <param name="action">The action name.</param>
        [Theory]
        [MemberData(nameof(Actions))]
        public void Actions_UseTheClassFeatureAndAreNotAnonymous(string action)
        {
            Assert.Empty(ActionResults.AttributesOf<FeatureAccessAttribute>(typeof(SurveyController), action));
            Assert.Empty(ActionResults.AttributesOf<AllowAnonymousAttribute>(typeof(SurveyController), action));
        }

        /// <summary>The controller declares exactly the twelve actions.</summary>
        [Fact]
        public void Class_DeclaresOnlyTheTwelveActions()
        {
            string[] actions = [.. typeof(SurveyController).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Select(method => method.Name)];

            Assert.Equal(_actions.Order(), actions.Order());
        }

        /// <summary>Each action carries its verb.</summary>
        [Fact]
        public void Actions_CarryTheirVerbs()
        {
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(SurveyController), nameof(SurveyController.GetSurveys)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(SurveyController), nameof(SurveyController.GetSurvey)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(SurveyController), nameof(SurveyController.GetSurveyQuestions)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(SurveyController), nameof(SurveyController.GetSurveyQuestion)));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(typeof(SurveyController), nameof(SurveyController.SaveSurvey)));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(typeof(SurveyController), nameof(SurveyController.SaveSurveyQuestion)));
            Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(typeof(SurveyController), nameof(SurveyController.UpdateSurvey)));
            Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(typeof(SurveyController), nameof(SurveyController.UpdateSurveyQuestion)));
            Assert.Single(ActionResults.AttributesOf<HttpDeleteAttribute>(typeof(SurveyController), nameof(SurveyController.DeleteSurvey)));
            Assert.Single(ActionResults.AttributesOf<HttpDeleteAttribute>(typeof(SurveyController), nameof(SurveyController.DeleteSurveyQuestion)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(SurveyController), nameof(SurveyController.GetSurveyResults)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(SurveyController), nameof(SurveyController.GetSurveyTextAnswers)));
        }

        /// <summary>The saves read their form from the JSON body.</summary>
        /// <param name="action">The action name.</param>
        [Theory]
        [InlineData(nameof(SurveyController.SaveSurvey))]
        [InlineData(nameof(SurveyController.SaveSurveyQuestion))]
        [InlineData(nameof(SurveyController.UpdateSurvey))]
        [InlineData(nameof(SurveyController.UpdateSurveyQuestion))]
        public void Saves_ReadTheirBodiesAsJson(string action)
        {
            Assert.NotNull(typeof(SurveyController).GetMethod(action)!.GetParameters().Single().GetCustomAttribute<FromBodyAttribute>());
        }

        /// <summary>The reads and the deletes read their value from the query string.</summary>
        /// <param name="action">The action name.</param>
        [Theory]
        [InlineData(nameof(SurveyController.GetSurveys))]
        [InlineData(nameof(SurveyController.GetSurvey))]
        [InlineData(nameof(SurveyController.GetSurveyQuestions))]
        [InlineData(nameof(SurveyController.GetSurveyQuestion))]
        [InlineData(nameof(SurveyController.DeleteSurvey))]
        [InlineData(nameof(SurveyController.DeleteSurveyQuestion))]
        [InlineData(nameof(SurveyController.GetSurveyResults))]
        [InlineData(nameof(SurveyController.GetSurveyTextAnswers))]
        public void Others_ReadTheQueryString(string action)
        {
            Assert.All(typeof(SurveyController).GetMethod(action)!.GetParameters(), parameter => Assert.NotNull(parameter.GetCustomAttribute<FromQueryAttribute>()));
        }

        /// <summary>No request carries a parish, a user or an audit value.</summary>
        [Fact]
        public void Requests_DoNotCarryAParishOrAnAuditValue()
        {
            Type[] requests = [typeof(SurveyDTO), typeof(SurveyUpdateDTO), typeof(SurveyQueryDTO), typeof(SurveyQuestionDTO), typeof(SurveyQuestionUpdateDTO), typeof(SurveyTextAnswerQueryDTO)];
            string[] names = [.. requests.SelectMany(type => type.GetProperties()).Select(property => property.Name)];

            Assert.DoesNotContain("ParishId", names);
            Assert.DoesNotContain("UserId", names);
            Assert.DoesNotContain("CreatedBy", names);
            Assert.DoesNotContain("UpdatedBy", names);
            Assert.All(
                typeof(SurveyController).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).SelectMany(method => method.GetParameters()),
                parameter => Assert.False(parameter.Name is "parishId" or "userId"));
        }

        /// <summary>Every action passes the request value to its service method, once and in order.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task EveryAction_PassesTheValues()
        {
            var controller = Create();
            var query = new SurveyQueryDTO { Search = "Par" };
            var survey = new SurveyDTO { Name = "Parish Life" };
            var surveyUpdate = new SurveyUpdateDTO { Id = 4, Name = "Parish Life" };
            var question = Question();
            var questionUpdate = new SurveyQuestionUpdateDTO { Id = 9, SurveyId = 2, QuestionText = "Why?", FieldType = SurveyFieldType.Text };

            await controller.GetSurveys(query);
            Assert.Same(query, _service.LastArgument);
            await controller.GetSurvey(4);
            Assert.Equal(4, _service.LastArgument);
            await controller.GetSurveyQuestions(5);
            Assert.Equal(5, _service.LastArgument);
            await controller.GetSurveyQuestion(9);
            Assert.Equal(9, _service.LastArgument);
            await controller.SaveSurvey(survey);
            Assert.Same(survey, _service.LastArgument);
            await controller.SaveSurveyQuestion(question);
            Assert.Same(question, _service.LastArgument);
            await controller.UpdateSurvey(surveyUpdate);
            Assert.Same(surveyUpdate, _service.LastArgument);
            await controller.UpdateSurveyQuestion(questionUpdate);
            Assert.Same(questionUpdate, _service.LastArgument);
            await controller.DeleteSurvey(4);
            Assert.Equal(4, _service.LastArgument);
            await controller.DeleteSurveyQuestion(9);
            Assert.Equal(9, _service.LastArgument);
            await controller.GetSurveyResults(4);
            Assert.Equal(4, _service.LastArgument);
            var textQuery = new SurveyTextAnswerQueryDTO { QuestionId = 9 };
            await controller.GetSurveyTextAnswers(textQuery);
            Assert.Same(textQuery, _service.LastArgument);

            Assert.Equal(
                [
                    nameof(ISurveyService.GetSurveysAsync), nameof(ISurveyService.GetSurveyAsync), nameof(ISurveyService.GetQuestionsAsync),
                    nameof(ISurveyService.GetQuestionAsync), nameof(ISurveyService.AddSurveyAsync), nameof(ISurveyService.AddQuestionAsync),
                    nameof(ISurveyService.UpdateSurveyAsync), nameof(ISurveyService.UpdateQuestionAsync), nameof(ISurveyService.DeleteSurveyAsync),
                    nameof(ISurveyService.DeleteQuestionAsync), nameof(ISurveyService.GetResultsAsync), nameof(ISurveyService.GetTextAnswersAsync)
                ],
                _service.Calls);
        }

        /// <summary>The two adds answer 201 with the envelope holding the new identifier.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Adds_Created_Return201WithTheEnvelope()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Created, StatusMessage = ErrorMessages.SavedSuccessfully, ResultData = 4 };
            var controller = Create();

            IActionResult[] results = [await controller.SaveSurvey(new SurveyDTO { Name = "Parish Life" }), await controller.SaveSurveyQuestion(Question())];

            Assert.All(results, result => Assert.Equal(StatusCodes.Status201Created, ActionResults.StatusOf(result)));
            Assert.All(results, result => Assert.Same(_service.Answer, Assert.IsAssignableFrom<ObjectResult>(result).Value));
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

            IActionResult[] results =
            [
                await controller.GetSurveys(new SurveyQueryDTO()), await controller.GetSurvey(4), await controller.GetSurveyQuestions(4),
                await controller.GetSurveyQuestion(9), await controller.SaveSurvey(new SurveyDTO()), await controller.SaveSurveyQuestion(Question()),
                await controller.UpdateSurvey(new SurveyUpdateDTO { Id = 4 }), await controller.UpdateSurveyQuestion(new SurveyQuestionUpdateDTO { Id = 9 }),
                await controller.DeleteSurvey(4), await controller.DeleteSurveyQuestion(9), await controller.GetSurveyResults(4),
                await controller.GetSurveyTextAnswers(new SurveyTextAnswerQueryDTO { QuestionId = 9 })
            ];

            Assert.All(results, result => Assert.Equal(http, ActionResults.StatusOf(result)));
            Assert.All(results, result => Assert.Same(_service.Answer, Assert.IsAssignableFrom<ObjectResult>(result).Value));
            Assert.Equal("x", _service.Answer.StatusMessage);
        }
    }
}
