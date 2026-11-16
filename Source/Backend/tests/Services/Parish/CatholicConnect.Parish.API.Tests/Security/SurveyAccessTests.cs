namespace CatholicConnect.Parish.API.Tests.Security
{
    /// <summary>
    /// End-to-end tests of the server-side rights of SurveyController: the real FeatureAccessFilter and AuthenticationService run against the attributes of the
    /// real actions. The Survey feature (87) is checked: Read Only reads, only Read/Write writes, a right on another feature only (the Survey Form, 90) is
    /// refused, no user is refused.
    /// </summary>
    public class SurveyAccessTests
    {
        private static readonly string[] _reads =
        [
            nameof(SurveyController.GetSurveys), nameof(SurveyController.GetSurvey), nameof(SurveyController.GetSurveyQuestions), nameof(SurveyController.GetSurveyQuestion),
            nameof(SurveyController.GetSurveyResults), nameof(SurveyController.GetSurveyTextAnswers)
        ];

        private static readonly string[] _writes =
        [
            nameof(SurveyController.SaveSurvey), nameof(SurveyController.UpdateSurvey), nameof(SurveyController.DeleteSurvey),
            nameof(SurveyController.SaveSurveyQuestion), nameof(SurveyController.UpdateSurveyQuestion), nameof(SurveyController.DeleteSurveyQuestion)
        ];

        /// <summary>Gets every read action.</summary>
        public static TheoryData<string> Reads { get; } = [.. _reads];

        /// <summary>Gets every write action.</summary>
        public static TheoryData<string> Writes { get; } = [.. _writes];

        /// <summary>Gets every action.</summary>
        public static TheoryData<string> All { get; } = [.. _reads, .. _writes];

        /// <summary>Runs the real feature filter for one action with a user holding one right on one feature.</summary>
        /// <param name="action">The action name.</param>
        /// <param name="feature">The feature the user has a right on.</param>
        /// <param name="accessRight">The right.</param>
        /// <param name="userId">The user, 0 for none.</param>
        /// <returns>Whether the action ran, the refusal and the feature checked.</returns>
        private static async Task<(bool Ran, ObjectResult? Refusal, int? Checked)> Run(string action, ParishFeature feature, int accessRight, int userId = 7)
        {
            var controller = typeof(SurveyController);
            var method = controller.GetMethod(action)!;
            object[] metadata = [.. controller.GetCustomAttributes(true), .. method.GetCustomAttributes(true)];
            var http = new DefaultHttpContext();
            http.Request.Method = method.GetCustomAttributes(true).Any(attribute => attribute is HttpGetAttribute) ? HttpMethods.Get
                : method.GetCustomAttributes(true).Any(attribute => attribute is HttpPutAttribute) ? HttpMethods.Put
                : method.GetCustomAttributes(true).Any(attribute => attribute is HttpDeleteAttribute) ? HttpMethods.Delete : HttpMethods.Post;
            var context = new ActionExecutingContext(new ActionContext(http, new RouteData(), new ActionDescriptor { EndpointMetadata = metadata }), [], new Dictionary<string, object?>(), new object());
            var repository = new FakeFeatureAccessRepository((int)feature, accessRight);
            var service = new AuthenticationService(repository, new FakeTokenGenerator(), new UserContextData { UserId = userId, ParishId = 12, RoleId = 2 }, Microsoft.Extensions.Logging.Abstractions.NullLogger<AuthenticationService>.Instance);
            bool ran = false;

            await new FeatureAccessFilter(service).OnActionExecutionAsync(context, () =>
            {
                ran = true;
                return Task.FromResult<ActionExecutedContext>(null!);
            });

            return (ran, context.Result as ObjectResult, repository.CheckedFeatureId);
        }

        /// <summary>Every read runs with Read Only on the Survey feature, and that feature is the one checked.</summary>
        /// <param name="action">The action name.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(Reads))]
        public async Task Read_ReadOnly_RunsAndChecksTheFeature(string action)
        {
            var (ran, refusal, checkedFeature) = await Run(action, ParishFeature.Surveys, (int)AccessRight.ReadOnly);

            Assert.True(ran);
            Assert.Null(refusal);
            Assert.Equal((int)ParishFeature.Surveys, checkedFeature);
        }

        /// <summary>Every write is refused with Read Only.</summary>
        /// <param name="action">The action name.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(Writes))]
        public async Task Write_ReadOnly_Gets403(string action)
        {
            var (ran, refusal, _) = await Run(action, ParishFeature.Surveys, (int)AccessRight.ReadOnly);

            Assert.False(ran);
            Assert.Equal(StatusCodes.Status403Forbidden, refusal!.StatusCode);
            Assert.Equal(ErrorMessages.Forbidden, Assert.IsType<ResultArgs>(refusal.Value).StatusMessage);
        }

        /// <summary>Every write runs with Read/Write, and the Survey feature is the one checked.</summary>
        /// <param name="action">The action name.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(Writes))]
        public async Task Write_ReadWrite_RunsAndChecksTheFeature(string action)
        {
            var (ran, refusal, checkedFeature) = await Run(action, ParishFeature.Surveys, (int)AccessRight.ReadWrite);

            Assert.True(ran);
            Assert.Null(refusal);
            Assert.Equal((int)ParishFeature.Surveys, checkedFeature);
        }

        /// <summary>Every action is refused when the user has a right on the Survey Form feature only.</summary>
        /// <param name="action">The action name.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(All))]
        public async Task Any_RightOnTheSurveyFormOnly_Gets403(string action)
        {
            var (ran, refusal, _) = await Run(action, ParishFeature.SurveyForm, (int)AccessRight.ReadWrite);

            Assert.False(ran);
            Assert.Equal(StatusCodes.Status403Forbidden, refusal!.StatusCode);
            Assert.Equal(ErrorMessages.Forbidden, Assert.IsType<ResultArgs>(refusal.Value).StatusMessage);
        }

        /// <summary>Every action is refused without a user.</summary>
        /// <param name="action">The action name.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(All))]
        public async Task Any_NoUser_Gets401(string action)
        {
            var (ran, refusal, _) = await Run(action, ParishFeature.Surveys, (int)AccessRight.ReadWrite, userId: 0);

            Assert.False(ran);
            Assert.Equal(StatusCodes.Status401Unauthorized, refusal!.StatusCode);
        }

        /// <summary>Every public action is covered and none is anonymous.</summary>
        [Fact]
        public void Controller_EveryPublicActionIsCoveredAndNoneIsAnonymous()
        {
            var controller = typeof(SurveyController);
            string[] actions = [.. controller.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Select(method => method.Name)];

            Assert.Equal(_reads.Concat(_writes).Order(), actions.Order());
            Assert.Null(controller.GetCustomAttribute<AllowAnonymousAttribute>());
            Assert.NotNull(controller.GetCustomAttribute<AuthorizeAttribute>());
            foreach (string action in actions)
            {
                Assert.Empty(ActionResults.AttributesOf<AllowAnonymousAttribute>(controller, action));
            }
        }
    }
}
