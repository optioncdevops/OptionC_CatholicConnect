namespace CatholicConnect.ParishAcutis.API.Tests.Security
{
    /// <summary>
    /// End-to-end tests of the server-side rights of the CFR Sync Queue screen: the real FeatureAccessFilter and AuthenticationService run against the attributes of the real CfrSyncQueueController
    /// actions. A role without the right gets 403, Read Only can read the queue but cannot queue a parish, queue the pending parishes or queue a row again, Read/Write can do everything,
    /// a request without a user gets 401, and the controller asks for feature 14.
    /// </summary>
    public class CfrSyncQueueAccessTests
    {
        private static readonly string[] _readActions = ["GetCfrSyncQueue"];
        private static readonly string[] _writeActions = ["QueueCfrSyncParish", "QueueCfrSyncPending", "RetryCfrSyncQueueItem"];

        /// <summary>Gets every read action of the controller.</summary>
        public static TheoryData<string> ReadActions { get; } = [.. _readActions];

        /// <summary>Gets every write action of the controller.</summary>
        public static TheoryData<string> WriteActions { get; } = [.. _writeActions];

        private static async Task<(bool Ran, ObjectResult? Refusal)> Run(string action, int accessRight, int userId = 7)
        {
            var controller = typeof(CfrSyncQueueController);
            var method = controller.GetMethod(action)!;
            object[] metadata = [.. controller.GetCustomAttributes(true), .. method.GetCustomAttributes(true)];
            var http = new DefaultHttpContext();
            http.Request.Method = method.GetCustomAttributes(true).Any(attribute => attribute is HttpGetAttribute) ? HttpMethods.Get : HttpMethods.Post;
            var context = new ActionExecutingContext(new ActionContext(http, new RouteData(), new ActionDescriptor { EndpointMetadata = metadata }), [], new Dictionary<string, object?>(), new object());
            var service = new AuthenticationService(new FakeAccessRepository(accessRight), new FakeTokenGenerator(), new UnusedFileHandlerService(), new UserContextData { UserId = userId, RoleId = 37 }, Microsoft.Extensions.Logging.Abstractions.NullLogger<AuthenticationService>.Instance);
            bool ran = false;

            await new FeatureAccessFilter(service).OnActionExecutionAsync(context, () =>
            {
                ran = true;
                return Task.FromResult<ActionExecutedContext>(null!);
            });

            return (ran, context.Result as ObjectResult);
        }

        [Theory]
        [MemberData(nameof(ReadActions))]
        [MemberData(nameof(WriteActions))]
        public async Task Action_RoleWithoutTheRight_Gets403AndTheActionDoesNotRun(string action)
        {
            var (ran, refusal) = await Run(action, (int)AccessRight.Deny);

            Assert.False(ran);
            Assert.Equal(StatusCodes.Status403Forbidden, refusal!.StatusCode);
            Assert.Equal(ErrorMessages.Forbidden, Assert.IsType<ResultArgs>(refusal.Value).StatusMessage);
        }

        [Theory]
        [MemberData(nameof(ReadActions))]
        public async Task ReadAction_ReadOnlyRole_Runs(string action)
        {
            var (ran, refusal) = await Run(action, (int)AccessRight.ReadOnly);

            Assert.True(ran);
            Assert.Null(refusal);
        }

        [Theory]
        [MemberData(nameof(WriteActions))]
        public async Task WriteAction_ReadOnlyRole_Gets403AndTheActionDoesNotRun(string action)
        {
            var (ran, refusal) = await Run(action, (int)AccessRight.ReadOnly);

            Assert.False(ran);
            Assert.Equal(StatusCodes.Status403Forbidden, refusal!.StatusCode);
        }

        [Theory]
        [MemberData(nameof(ReadActions))]
        [MemberData(nameof(WriteActions))]
        public async Task Action_ReadWriteRole_Runs(string action)
        {
            var (ran, refusal) = await Run(action, (int)AccessRight.ReadWrite);

            Assert.True(ran);
            Assert.Null(refusal);
        }

        [Theory]
        [MemberData(nameof(ReadActions))]
        [MemberData(nameof(WriteActions))]
        public async Task Action_NoUser_Gets401AndTheActionDoesNotRun(string action)
        {
            var (ran, refusal) = await Run(action, (int)AccessRight.ReadWrite, userId: 0);

            Assert.False(ran);
            Assert.Equal(StatusCodes.Status401Unauthorized, refusal!.StatusCode);
        }

        [Fact]
        public void Controller_EveryPublicActionIsCoveredAndNoActionIsAnonymous()
        {
            var controller = typeof(CfrSyncQueueController);
            string[] actions = [.. controller.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Select(method => method.Name)];

            Assert.Equal(_readActions.Concat(_writeActions).Order(), actions.Order());
            foreach (string action in actions)
            {
                Assert.Empty(ActionResults.AttributesOf<AllowAnonymousAttribute>(controller, action));
                Assert.Single(ActionResults.AttributesOf<ActionNameAttribute>(controller, action));
            }

            Assert.Null(controller.GetCustomAttribute<AllowAnonymousAttribute>());
        }

        [Fact]
        public void Controller_AsksForFeature14()
        {
            Assert.Equal(14, (int)typeof(CfrSyncQueueController).GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
        }

        [Fact]
        public void Controller_EveryReadIsAGetAndEveryWriteIsAPostSoTheFilterAsksForTheRightKindOfRight()
        {
            var controller = typeof(CfrSyncQueueController);
            foreach (string action in _readActions)
            {
                Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(controller, action));
            }

            foreach (string action in _writeActions)
            {
                Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(controller, action));
            }
        }
    }
}
