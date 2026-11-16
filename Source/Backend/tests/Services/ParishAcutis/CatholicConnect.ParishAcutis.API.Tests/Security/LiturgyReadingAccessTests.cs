namespace CatholicConnect.ParishAcutis.API.Tests.Security
{
    /// <summary>
    /// End-to-end tests of the server-side rights of the Liturgy Calendar: the real FeatureAccessFilter and AuthenticationService run against the attributes of the real
    /// LiturgyReadingController actions. A role without the LiturgyCalendar right gets 403, Read Only can read but not add, change or delete, Read/Write can do everything,
    /// and a request without a user gets 401 (the legacy API let anyone list, create, edit and delete readings, defect S-1).
    /// </summary>
    public class LiturgyReadingAccessTests
    {
        private static readonly string[] _readActions = [nameof(LiturgyReadingController.GetReadings), nameof(LiturgyReadingController.GetCalendar), nameof(LiturgyReadingController.GetReading), nameof(LiturgyReadingController.GetTemplate)];
        private static readonly string[] _writeActions = [nameof(LiturgyReadingController.SaveReading), nameof(LiturgyReadingController.UpdateReading), nameof(LiturgyReadingController.DeleteReading), nameof(LiturgyReadingController.ImportValidate), nameof(LiturgyReadingController.ImportCommit)];

        /// <summary>Gets every read action of the LiturgyReadingController.</summary>
        public static TheoryData<string> ReadActions { get; } = [.. _readActions];

        /// <summary>Gets every write action of the LiturgyReadingController.</summary>
        public static TheoryData<string> WriteActions { get; } = [.. _writeActions];

        private static async Task<(bool Ran, ObjectResult? Refusal)> Run(string action, int accessRight, int userId = 7)
        {
            var controller = typeof(LiturgyReadingController);
            var method = controller.GetMethod(action)!;
            object[] metadata = [.. controller.GetCustomAttributes(true), .. method.GetCustomAttributes(true)];
            var http = new DefaultHttpContext();
            http.Request.Method = method.GetCustomAttributes(true).Any(attribute => attribute is HttpGetAttribute) ? HttpMethods.Get : method.GetCustomAttributes(true).Any(attribute => attribute is HttpPutAttribute) ? HttpMethods.Put : method.GetCustomAttributes(true).Any(attribute => attribute is HttpDeleteAttribute) ? HttpMethods.Delete : HttpMethods.Post;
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
        public void LiturgyReadingController_EveryPublicActionIsCoveredByTheTests()
        {
            string[] actions = [.. typeof(LiturgyReadingController).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Select(method => method.Name)];

            Assert.Equal(_readActions.Concat(_writeActions).Order(), actions.Order());
        }

        [Fact]
        public void LiturgyReadingController_NoActionIsAnonymous()
        {
            foreach (string action in _readActions.Concat(_writeActions))
            {
                Assert.Empty(ActionResults.AttributesOf<AllowAnonymousAttribute>(typeof(LiturgyReadingController), action));
            }

            Assert.Null(typeof(LiturgyReadingController).GetCustomAttribute<AllowAnonymousAttribute>());
            Assert.NotNull(typeof(LiturgyReadingController).GetCustomAttribute<AuthorizeAttribute>());
        }
    }
}
