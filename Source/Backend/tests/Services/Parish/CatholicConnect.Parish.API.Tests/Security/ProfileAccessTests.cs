namespace CatholicConnect.Parish.API.Tests.Security
{
    /// <summary>
    /// End-to-end tests of the server-side protection of the My Profile page: the real FeatureAccessFilter runs against the attributes of the real
    /// ProfileController actions. The controller has no feature right, so every signed-in user may run every action whatever the rights of the role; a
    /// request without a token is refused by [Authorize] and one without a user by the service (the legacy API let any user id be read and changed with a token).
    /// </summary>
    public class ProfileAccessTests
    {
        private static readonly string[] _actions = [nameof(ProfileController.GetProfile), nameof(ProfileController.GetOptions), nameof(ProfileController.GetPhoto), nameof(ProfileController.GetAccountPhoto), nameof(ProfileController.UploadPhoto), nameof(ProfileController.UpdateContact), nameof(ProfileController.UpdateMobile), nameof(ProfileController.ChangeEmail), nameof(ProfileController.SendEmailChangeCode), nameof(ProfileController.RemovePhoto), nameof(ProfileController.GetMySignature), nameof(ProfileController.UploadMySignature), nameof(ProfileController.RemoveMySignature)];

        /// <summary>Gets every action of the ProfileController.</summary>
        public static TheoryData<string> Actions { get; } = [.. _actions];

        private static async Task<(bool Ran, ObjectResult? Refusal)> Run(string action, int accessRight, int userId = 7)
        {
            var controller = typeof(ProfileController);
            var method = controller.GetMethod(action)!;
            object[] metadata = [.. controller.GetCustomAttributes(true), .. method.GetCustomAttributes(true)];
            var http = new DefaultHttpContext();
            http.Request.Method = method.GetCustomAttributes(true).Any(attribute => attribute is HttpGetAttribute) ? HttpMethods.Get : method.GetCustomAttributes(true).Any(attribute => attribute is HttpPutAttribute) ? HttpMethods.Put : method.GetCustomAttributes(true).Any(attribute => attribute is HttpDeleteAttribute) ? HttpMethods.Delete : HttpMethods.Post;
            var context = new ActionExecutingContext(new ActionContext(http, new RouteData(), new ActionDescriptor { EndpointMetadata = metadata }), [], new Dictionary<string, object?>(), new object());
            var service = new AuthenticationService(new FakeAccessRepository(accessRight), new FakeTokenGenerator(), new UserContextData { UserId = userId, ParishId = 12, RoleId = 10 }, Microsoft.Extensions.Logging.Abstractions.NullLogger<AuthenticationService>.Instance);
            bool ran = false;

            await new FeatureAccessFilter(service).OnActionExecutionAsync(context, () =>
            {
                ran = true;
                return Task.FromResult<ActionExecutedContext>(null!);
            });

            return (ran, context.Result as ObjectResult);
        }

        [Theory]
        [MemberData(nameof(Actions))]
        public async Task Action_RoleWithoutAnyRight_Runs(string action)
        {
            var (ran, refusal) = await Run(action, (int)AccessRight.Deny);

            Assert.True(ran);
            Assert.Null(refusal);
        }

        [Theory]
        [MemberData(nameof(Actions))]
        public async Task Action_NoUser_IsNotTheFilterJobButTheTokenAndTheService(string action)
        {
            // Without a feature the filter has nothing to check: [Authorize] refuses a request without a valid token before the filter runs, and the
            // service answers UnAuthorized for a context without a user (ProfileServiceTests).
            var (ran, refusal) = await Run(action, (int)AccessRight.ReadWrite, userId: 0);

            Assert.True(ran);
            Assert.Null(refusal);
            Assert.NotNull(typeof(ProfileController).GetCustomAttribute<AuthorizeAttribute>());
        }

        [Fact]
        public void ProfileController_EveryPublicActionIsCoveredByTheTests()
        {
            string[] actions = [.. typeof(ProfileController).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Select(method => method.Name)];

            Assert.Equal(_actions.Order(), actions.Order());
        }
    }
}
