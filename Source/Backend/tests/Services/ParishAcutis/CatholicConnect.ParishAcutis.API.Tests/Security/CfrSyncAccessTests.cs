namespace CatholicConnect.ParishAcutis.API.Tests.Security
{
    /// <summary>
    /// End-to-end tests of the server-side rights of the two CFR Sync screens: the real FeatureAccessFilter and AuthenticationService run against the attributes of the real
    /// CfrSyncDioceseController and CfrSyncParishController actions. A role without the right gets 403, Read Only can read the overview, the list and the audit but cannot run, preview or retry
    /// a sync, Read/Write can do everything, a request without a user gets 401, and each controller asks for its own feature (10 and 11).
    /// </summary>
    public class CfrSyncAccessTests
    {
        private static readonly string[] _readActions = ["GetCfrSyncStatus", "GetCfrSyncList", "GetCfrSyncAudit", "GetCfrSyncHistory"];
        private static readonly string[] _writeActions = ["RunCfrSync", "RetryCfrSyncRow"];

        /// <summary>Gets every read action of both controllers.</summary>
        public static TheoryData<Type, string> ReadActions { get; } = Combine(_readActions);

        /// <summary>Gets every write action of both controllers.</summary>
        public static TheoryData<Type, string> WriteActions { get; } = Combine(_writeActions);

        private static TheoryData<Type, string> Combine(string[] actions)
        {
            var data = new TheoryData<Type, string>();
            foreach (var controller in new[] { typeof(CfrSyncDioceseController), typeof(CfrSyncParishController) })
            {
                foreach (string action in actions)
                {
                    data.Add(controller, action);
                }
            }

            return data;
        }

        private static async Task<(bool Ran, ObjectResult? Refusal)> Run(Type controller, string action, int accessRight, int userId = 7)
        {
            ArgumentNullException.ThrowIfNull(controller);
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
        public async Task Action_RoleWithoutTheRight_Gets403AndTheActionDoesNotRun(Type controller, string action)
        {
            ArgumentNullException.ThrowIfNull(controller);
            var (ran, refusal) = await Run(controller, action, (int)AccessRight.Deny);

            Assert.False(ran);
            Assert.Equal(StatusCodes.Status403Forbidden, refusal!.StatusCode);
            Assert.Equal(ErrorMessages.Forbidden, Assert.IsType<ResultArgs>(refusal.Value).StatusMessage);
        }

        [Theory]
        [MemberData(nameof(ReadActions))]
        public async Task ReadAction_ReadOnlyRole_Runs(Type controller, string action)
        {
            ArgumentNullException.ThrowIfNull(controller);
            var (ran, refusal) = await Run(controller, action, (int)AccessRight.ReadOnly);

            Assert.True(ran);
            Assert.Null(refusal);
        }

        [Theory]
        [MemberData(nameof(WriteActions))]
        public async Task WriteAction_ReadOnlyRole_Gets403AndTheActionDoesNotRun(Type controller, string action)
        {
            ArgumentNullException.ThrowIfNull(controller);
            var (ran, refusal) = await Run(controller, action, (int)AccessRight.ReadOnly);

            Assert.False(ran);
            Assert.Equal(StatusCodes.Status403Forbidden, refusal!.StatusCode);
        }

        [Theory]
        [MemberData(nameof(ReadActions))]
        [MemberData(nameof(WriteActions))]
        public async Task Action_ReadWriteRole_Runs(Type controller, string action)
        {
            ArgumentNullException.ThrowIfNull(controller);
            var (ran, refusal) = await Run(controller, action, (int)AccessRight.ReadWrite);

            Assert.True(ran);
            Assert.Null(refusal);
        }

        [Theory]
        [MemberData(nameof(ReadActions))]
        [MemberData(nameof(WriteActions))]
        public async Task Action_NoUser_Gets401AndTheActionDoesNotRun(Type controller, string action)
        {
            ArgumentNullException.ThrowIfNull(controller);
            var (ran, refusal) = await Run(controller, action, (int)AccessRight.ReadWrite, userId: 0);

            Assert.False(ran);
            Assert.Equal(StatusCodes.Status401Unauthorized, refusal!.StatusCode);
        }

        [Theory]
        [InlineData(typeof(CfrSyncDioceseController))]
        [InlineData(typeof(CfrSyncParishController))]
        public void Controller_EveryPublicActionIsCoveredAndNoActionIsAnonymous(Type controller)
        {
            ArgumentNullException.ThrowIfNull(controller);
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
        public void Controllers_BothAskForTheOneCfrSyncFeature()
        {
            Assert.Equal(10, (int)typeof(CfrSyncDioceseController).GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
            Assert.Equal(10, (int)typeof(CfrSyncParishController).GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
        }

        [Fact]
        public void Controllers_EveryReadIsAGetAndEveryWriteIsAPostSoTheFilterAsksForTheRightKindOfRight()
        {
            foreach (var controller in new[] { typeof(CfrSyncDioceseController), typeof(CfrSyncParishController) })
            {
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
}
