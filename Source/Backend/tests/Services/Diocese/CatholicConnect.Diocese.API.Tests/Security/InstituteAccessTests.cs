namespace CatholicConnect.Diocese.API.Tests.Security
{
    /// <summary>
    /// Tests of the server-side rights of the Institutes page at the filter level: the real FeatureAccessFilter runs against the attributes of the real
    /// InstituteController actions and must ask the access check for the Institutes feature, with write required exactly for the actions that change
    /// data, and must stop the action when the check refuses (Deny and Read Only on a write answer Forbidden; the decision itself is tested on
    /// AuthenticationService.CheckFeatureAccessAsync). No action is anonymous (the legacy controller was).
    /// </summary>
    public class InstituteAccessTests
    {
        private static readonly string[] _readActions = [nameof(InstituteController.GetInstitutes), nameof(InstituteController.GetInstitute)];
        private static readonly string[] _writeActions = [nameof(InstituteController.SaveInstitute), nameof(InstituteController.UpdateInstitute), nameof(InstituteController.DeleteInstitute)];

        private readonly FakeServices _service = new();

        /// <summary>Gets every read action of the InstituteController.</summary>
        public static TheoryData<string> ReadActions { get; } = [.. _readActions];

        /// <summary>Gets every write action of the InstituteController.</summary>
        public static TheoryData<string> WriteActions { get; } = [.. _writeActions];

        private async Task<bool> Run(string action)
        {
            var controller = typeof(InstituteController);
            var method = controller.GetMethod(action)!;
            object[] metadata = [.. controller.GetCustomAttributes(true), .. method.GetCustomAttributes(true)];
            var http = new DefaultHttpContext();
            http.Request.Method = method.GetCustomAttributes(true).Any(attribute => attribute is HttpGetAttribute) ? HttpMethods.Get : method.GetCustomAttributes(true).Any(attribute => attribute is HttpPutAttribute) ? HttpMethods.Put : method.GetCustomAttributes(true).Any(attribute => attribute is HttpDeleteAttribute) ? HttpMethods.Delete : HttpMethods.Post;
            var context = new ActionExecutingContext(new ActionContext(http, new RouteData(), new ActionDescriptor { EndpointMetadata = metadata }), [], new Dictionary<string, object?>(), new object());
            bool ran = false;

            await new FeatureAccessFilter(_service).OnActionExecutionAsync(context, () =>
            {
                ran = true;
                return Task.FromResult<ActionExecutedContext>(null!);
            });

            return ran;
        }

        [Theory]
        [MemberData(nameof(ReadActions))]
        public async Task ReadAction_AsksForTheInstitutesFeatureWithoutWrite(string action)
        {
            bool ran = await Run(action);

            Assert.True(ran);
            Assert.Equal((DioceseFeature.Institutes, false), _service.LastArgument);
        }

        [Theory]
        [MemberData(nameof(WriteActions))]
        public async Task WriteAction_AsksForTheInstitutesFeatureWithWrite(string action)
        {
            bool ran = await Run(action);

            Assert.True(ran);
            Assert.Equal((DioceseFeature.Institutes, true), _service.LastArgument);
        }

        [Theory]
        [MemberData(nameof(ReadActions))]
        [MemberData(nameof(WriteActions))]
        public async Task Action_AccessCheckRefuses_TheActionDoesNotRun(string action)
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Forbidden, StatusMessage = ErrorMessages.Forbidden };

            bool ran = await Run(action);

            Assert.False(ran);
        }

        [Fact]
        public void InstituteController_EveryPublicActionIsCoveredByTheTests()
        {
            string[] actions = [.. typeof(InstituteController).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Select(method => method.Name)];

            Assert.Equal(_readActions.Concat(_writeActions).Order(), actions.Order());
        }

        [Fact]
        public void InstituteController_NoActionIsAnonymous()
        {
            foreach (string action in _readActions.Concat(_writeActions))
            {
                Assert.Empty(ActionResults.AttributesOf<AllowAnonymousAttribute>(typeof(InstituteController), action));
            }

            Assert.Null(typeof(InstituteController).GetCustomAttribute<AllowAnonymousAttribute>());
            Assert.NotNull(typeof(InstituteController).GetCustomAttribute<AuthorizeAttribute>());
        }
    }
}
