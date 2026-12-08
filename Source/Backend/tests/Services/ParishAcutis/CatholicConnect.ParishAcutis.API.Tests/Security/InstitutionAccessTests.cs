namespace CatholicConnect.ParishAcutis.API.Tests.Security
{
    /// <summary>
    /// End-to-end tests of the server-side rights of the Institutions screen (all dioceses, read only): the real FeatureAccessFilter and AuthenticationService run against the
    /// attributes of the real InstitutionController actions. A role without the right gets 403, Read Only and Read/Write can read, a request without a user gets 401, the
    /// controller asks for feature 23 and has no write action.
    /// </summary>
    public class InstitutionAccessTests
    {
        private static readonly string[] _readActions = ["GetInstitutions", "GetInstitution", "GetInstitutionOptions", "GetInstitutionSummary"];

        /// <summary>Gets every action of the controller (all of them read).</summary>
        public static TheoryData<string> ReadActions { get; } = [.. _readActions];

        private static async Task<(bool Ran, ObjectResult? Refusal)> Run(string action, int accessRight, int userId = 7)
        {
            var controller = typeof(InstitutionController);
            var method = controller.GetMethod(action)!;
            object[] metadata = [.. controller.GetCustomAttributes(true), .. method.GetCustomAttributes(true)];
            var http = new DefaultHttpContext();
            http.Request.Method = HttpMethods.Get;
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
        public async Task Action_RoleWithoutTheRight_Gets403AndTheActionDoesNotRun(string action)
        {
            var (ran, refusal) = await Run(action, (int)AccessRight.Deny);

            Assert.False(ran);
            Assert.Equal(StatusCodes.Status403Forbidden, refusal!.StatusCode);
            Assert.Equal(ErrorMessages.Forbidden, Assert.IsType<ResultArgs>(refusal.Value).StatusMessage);
        }

        [Theory]
        [MemberData(nameof(ReadActions))]
        public async Task Action_ReadOnlyRole_Runs(string action)
        {
            var (ran, refusal) = await Run(action, (int)AccessRight.ReadOnly);

            Assert.True(ran);
            Assert.Null(refusal);
        }

        [Theory]
        [MemberData(nameof(ReadActions))]
        public async Task Action_ReadWriteRole_Runs(string action)
        {
            var (ran, refusal) = await Run(action, (int)AccessRight.ReadWrite);

            Assert.True(ran);
            Assert.Null(refusal);
        }

        [Theory]
        [MemberData(nameof(ReadActions))]
        public async Task Action_NoUser_Gets401AndTheActionDoesNotRun(string action)
        {
            var (ran, refusal) = await Run(action, (int)AccessRight.ReadWrite, userId: 0);

            Assert.False(ran);
            Assert.Equal(StatusCodes.Status401Unauthorized, refusal!.StatusCode);
        }

        [Fact]
        public void Controller_EveryPublicActionIsCoveredReadOnlyAndNotAnonymous()
        {
            var controller = typeof(InstitutionController);
            string[] actions = [.. controller.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Select(method => method.Name)];

            Assert.Equal(_readActions.Order(), actions.Order());
            foreach (string action in actions)
            {
                Assert.Empty(ActionResults.AttributesOf<AllowAnonymousAttribute>(controller, action));
                Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(controller, action));
                Assert.Empty(ActionResults.AttributesOf<HttpPostAttribute>(controller, action));
                Assert.Empty(ActionResults.AttributesOf<HttpPutAttribute>(controller, action));
                Assert.Empty(ActionResults.AttributesOf<HttpDeleteAttribute>(controller, action));
            }

            Assert.Null(controller.GetCustomAttribute<AllowAnonymousAttribute>());
        }

        /// <summary>
        /// The controller asks for menu feature 23, the Institutions page (17 to 22 are taken on dev: Role Details, Seminaries and AI Integration).
        /// </summary>
        [Fact]
        public void Controller_AsksForFeature23()
        {
            Assert.Equal(23, (int)typeof(InstitutionController).GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
        }

        [Fact]
        public void Query_DoesNotTakeAUserOrAScopeFromTheRequest()
        {
            string[] names = [.. typeof(InstitutionQueryDTO).GetProperties().Select(property => property.Name)];

            Assert.DoesNotContain("UserId", names);
            Assert.DoesNotContain("CreatedBy", names);
            Assert.DoesNotContain("UpdatedBy", names);
        }
    }
}
