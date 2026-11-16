namespace CatholicConnect.Diocese.API.Tests.Security
{
    /// <summary>
    /// Tests of the server-side rights of the Pastors page at the filter level: the real FeatureAccessFilter runs against the attributes of the real
    /// PriestController actions and must ask the access check for the Pastors feature, with write required exactly for the actions that change
    /// data (including the photo and signature uploads and removals), and must stop the action when the check refuses (Deny and Read Only on a write
    /// answer Forbidden; the decision itself is tested on AuthenticationService.CheckFeatureAccessAsync). No action is anonymous (the legacy controller was).
    /// </summary>
    public class PriestAccessTests
    {
        private static readonly string[] _readActions =
        [
            nameof(PriestController.GetPriests), nameof(PriestController.GetPriest), nameof(PriestController.GetPriestOptions), nameof(PriestController.GetPriestPhoto), nameof(PriestController.GetPriestSignature)
        ];

        private static readonly string[] _writeActions =
        [
            nameof(PriestController.SavePriest), nameof(PriestController.UpdatePriest), nameof(PriestController.SavePriestPhoto), nameof(PriestController.SavePriestSignature),
            nameof(PriestController.DeletePriest), nameof(PriestController.DeletePriestPhoto), nameof(PriestController.DeletePriestSignature)
        ];

        private readonly FakeServices _service = new();

        /// <summary>Gets every read action of the PriestController.</summary>
        public static TheoryData<string> ReadActions { get; } = [.. _readActions];

        /// <summary>Gets every write action of the PriestController.</summary>
        public static TheoryData<string> WriteActions { get; } = [.. _writeActions];

        private async Task<bool> Run(string action)
        {
            var controller = typeof(PriestController);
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
        public async Task ReadAction_AsksForThePastorsFeatureWithoutWrite(string action)
        {
            bool ran = await Run(action);

            Assert.True(ran);
            Assert.Equal((DioceseFeature.Pastors, false), _service.LastArgument);
        }

        [Theory]
        [MemberData(nameof(WriteActions))]
        public async Task WriteAction_AsksForThePastorsFeatureWithWrite(string action)
        {
            bool ran = await Run(action);

            Assert.True(ran);
            Assert.Equal((DioceseFeature.Pastors, true), _service.LastArgument);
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
        public void PriestController_EveryPublicActionIsCoveredByTheTests()
        {
            string[] actions = [.. typeof(PriestController).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Select(method => method.Name)];

            Assert.Equal(_readActions.Concat(_writeActions).Order(), actions.Order());
        }

        [Fact]
        public void PriestController_NoActionIsAnonymous()
        {
            foreach (string action in _readActions.Concat(_writeActions))
            {
                Assert.Empty(ActionResults.AttributesOf<AllowAnonymousAttribute>(typeof(PriestController), action));
            }

            Assert.Null(typeof(PriestController).GetCustomAttribute<AllowAnonymousAttribute>());
            Assert.NotNull(typeof(PriestController).GetCustomAttribute<AuthorizeAttribute>());
        }
    }
}
