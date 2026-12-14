namespace CatholicConnect.Parish.API.Tests.Security
{
    /// <summary>
    /// End-to-end tests of the server-side rights of the phase 6 registration controllers: the real FeatureAccessFilter and AuthenticationService run against the
    /// attributes of the real RegistrationController and PublicRegistrationController. The staff actions need the right on New Registrations (Read Only reads, only
    /// Read/Write decides, another feature's right is refused, no user is refused); the public actions run for an anonymous caller without any right check.
    /// </summary>
    public class RegistrationAccessTests
    {
        private static readonly string[] _readActions =
        [
            nameof(RegistrationController.GetRegistrations),
            nameof(RegistrationController.GetRegistration),
            nameof(RegistrationController.GetRegistrationLink),
            nameof(RegistrationController.SearchRegistrationFamilies)
        ];

        private static readonly string[] _decisionActions = [nameof(RegistrationController.ApproveRegistration), nameof(RegistrationController.RejectRegistration), nameof(RegistrationController.SetRegistrationLink)];

        private static readonly string[] _publicActions =
        [
            nameof(PublicRegistrationController.GetRegistrationForm),
            nameof(PublicRegistrationController.RegisterFamily),
            nameof(PublicRegistrationController.RegisterMember)
        ];

        /// <summary>Gets the reading actions of the staff controller.</summary>
        public static TheoryData<string> ReadActions { get; } = [.. _readActions];

        /// <summary>Gets the approve and reject actions.</summary>
        public static TheoryData<string> DecisionActions { get; } = [.. _decisionActions];

        /// <summary>Gets every action of the staff controller.</summary>
        public static TheoryData<string> StaffActions { get; } = [.. _readActions, .. _decisionActions];

        /// <summary>Gets every action of the public controller.</summary>
        public static TheoryData<string> PublicActions { get; } = [.. _publicActions];

        private static async Task<(bool Ran, ObjectResult? Refusal, int? Checked)> Run(Type controller, string action, ParishFeature feature, int accessRight, int userId = 7)
        {
            var method = controller.GetMethod(action)!;
            object[] metadata = [.. controller.GetCustomAttributes(true), .. method.GetCustomAttributes(true)];
            var http = new DefaultHttpContext();
            http.Request.Method = method.GetCustomAttributes(true).Any(attribute => attribute is HttpGetAttribute) ? HttpMethods.Get : method.GetCustomAttributes(true).Any(attribute => attribute is HttpPutAttribute) ? HttpMethods.Put : HttpMethods.Post;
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

        [Theory]
        [MemberData(nameof(ReadActions))]
        public async Task ReadAction_ReadOnlyOnNewRegistrations_RunsAndChecksTheFeature(string action)
        {
            var (ran, refusal, checkedFeature) = await Run(typeof(RegistrationController), action, ParishFeature.NewRegistrations, (int)AccessRight.ReadOnly);

            Assert.True(ran);
            Assert.Null(refusal);
            Assert.Equal((int)ParishFeature.NewRegistrations, checkedFeature);
        }

        [Theory]
        [MemberData(nameof(DecisionActions))]
        public async Task DecisionAction_ReadOnlyOnNewRegistrations_Gets403(string action)
        {
            var (ran, refusal, _) = await Run(typeof(RegistrationController), action, ParishFeature.NewRegistrations, (int)AccessRight.ReadOnly);

            Assert.False(ran);
            Assert.Equal(StatusCodes.Status403Forbidden, refusal!.StatusCode);
        }

        [Theory]
        [MemberData(nameof(DecisionActions))]
        public async Task DecisionAction_ReadWriteOnNewRegistrations_Runs(string action)
        {
            var (ran, refusal, _) = await Run(typeof(RegistrationController), action, ParishFeature.NewRegistrations, (int)AccessRight.ReadWrite);

            Assert.True(ran);
            Assert.Null(refusal);
        }

        [Theory]
        [MemberData(nameof(StaffActions))]
        public async Task StaffAction_RightOnFamiliesOnly_Gets403(string action)
        {
            var (ran, refusal, _) = await Run(typeof(RegistrationController), action, ParishFeature.Families, (int)AccessRight.ReadWrite);

            Assert.False(ran);
            Assert.Equal(StatusCodes.Status403Forbidden, refusal!.StatusCode);
        }

        [Theory]
        [MemberData(nameof(StaffActions))]
        public async Task StaffAction_NoUser_Gets401(string action)
        {
            var (ran, refusal, _) = await Run(typeof(RegistrationController), action, ParishFeature.NewRegistrations, (int)AccessRight.ReadWrite, userId: 0);

            Assert.False(ran);
            Assert.Equal(StatusCodes.Status401Unauthorized, refusal!.StatusCode);
        }

        [Theory]
        [MemberData(nameof(PublicActions))]
        public async Task PublicAction_AnonymousWithoutAnyRight_RunsWithoutACheck(string action)
        {
            var (ran, refusal, checkedFeature) = await Run(typeof(PublicRegistrationController), action, ParishFeature.Dashboard, (int)AccessRight.Deny, userId: 0);

            Assert.True(ran);
            Assert.Null(refusal);
            Assert.Null(checkedFeature);
        }

        [Fact]
        public void Controllers_EveryPublicActionIsCovered()
        {
            string[] staff = [.. typeof(RegistrationController).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Select(method => method.Name)];
            string[] open = [.. typeof(PublicRegistrationController).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Select(method => method.Name)];

            Assert.Equal(_readActions.Concat(_decisionActions).Order(), staff.Order());
            Assert.Equal(_publicActions.Order(), open.Order());
        }
    }
}
