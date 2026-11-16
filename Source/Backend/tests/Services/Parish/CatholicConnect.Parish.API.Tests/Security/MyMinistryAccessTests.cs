namespace CatholicConnect.Parish.API.Tests.Security
{
    /// <summary>
    /// End-to-end tests of the server-side rights of <see cref="MyMinistryController"/>: the real FeatureAccessFilter and AuthenticationService run against its
    /// attributes. The controller checks the Groups feature (102): Read Only runs every read (the attachment file included) and every write of the office bearers
    /// (P64, ReadIsEnough: the office-bearer rule of the service is the authority), Deny and a right on another feature only are refused, no user is refused.
    /// </summary>
    public class MyMinistryAccessTests
    {
        private static readonly string[] _reads =
        [
            nameof(MyMinistryController.GetMyMinistries), nameof(MyMinistryController.GetMyMinistry), nameof(MyMinistryController.GetMyMinistryActivities),
            nameof(MyMinistryController.GetMyMinistryMeetings), nameof(MyMinistryController.GetMyMinistryMeeting), nameof(MyMinistryController.GetMyMinistryAttachment),
            nameof(MyMinistryController.GetMyMinistryForEdit), nameof(MyMinistryController.GetMyMinistryOptions), nameof(MyMinistryController.GetMyMinistryMembers),
            nameof(MyMinistryController.GetMyMinistryMember), nameof(MyMinistryController.SearchMyMinistryPeople)
        ];

        private static readonly string[] _writes =
        [
            nameof(MyMinistryController.UpdateMyMinistry), nameof(MyMinistryController.SaveMyMinistryMember), nameof(MyMinistryController.UpdateMyMinistryMember),
            nameof(MyMinistryController.DeleteMyMinistryMember)
        ];

        /// <summary>Gets every read of the controller.</summary>
        public static TheoryData<string> Reads { get; } = [.. _reads];

        /// <summary>Gets every write of the controller.</summary>
        public static TheoryData<string> Writes { get; } = [.. _writes];

        /// <summary>Gets every action of the controller.</summary>
        public static TheoryData<string> All { get; } = [.. _reads, .. _writes];

        /// <summary>Runs the real feature filter for one action with a user holding one right on one feature.</summary>
        /// <param name="action">The action name.</param>
        /// <param name="feature">The feature the user has a right on.</param>
        /// <param name="accessRight">The right.</param>
        /// <param name="userId">The user, 0 for none.</param>
        /// <returns>Whether the action ran, the refusal and the feature checked.</returns>
        private static async Task<(bool Ran, ObjectResult? Refusal, int? Checked)> Run(string action, ParishFeature feature, int accessRight, int userId = 7)
        {
            var controller = typeof(MyMinistryController);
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

        /// <summary>Every action runs with Read Only on the Groups feature, and that feature is the one checked.</summary>
        /// <param name="action">The action name.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(Reads))]
        public async Task Read_ReadOnlyOnTheGroupsFeature_RunsAndChecksTheFeature(string action)
        {
            var (ran, refusal, checkedFeature) = await Run(action, ParishFeature.MinistryGroups, (int)AccessRight.ReadOnly);

            Assert.True(ran);
            Assert.Null(refusal);
            Assert.Equal((int)ParishFeature.MinistryGroups, checkedFeature);
            Assert.Equal(102, checkedFeature);
        }

        /// <summary>Every write runs with Read Only on the Groups feature (ReadIsEnough), and that feature is the one checked.</summary>
        /// <param name="action">The action name.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(Writes))]
        public async Task Write_ReadOnlyOnTheGroupsFeature_RunsAndChecksTheFeature(string action)
        {
            var (ran, refusal, checkedFeature) = await Run(action, ParishFeature.MinistryGroups, (int)AccessRight.ReadOnly);

            Assert.True(ran);
            Assert.Null(refusal);
            Assert.Equal((int)ParishFeature.MinistryGroups, checkedFeature);
        }

        /// <summary>Every action is refused with Deny on the Groups feature.</summary>
        /// <param name="action">The action name.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(All))]
        public async Task Any_DenyOnTheGroupsFeature_Gets403(string action)
        {
            var (ran, refusal, _) = await Run(action, ParishFeature.MinistryGroups, (int)AccessRight.Deny);

            Assert.False(ran);
            Assert.Equal(StatusCodes.Status403Forbidden, refusal!.StatusCode);
        }

        /// <summary>Every action runs with Read/Write on the Groups feature.</summary>
        /// <param name="action">The action name.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(All))]
        public async Task Any_ReadWriteOnTheGroupsFeature_Runs(string action)
        {
            var (ran, refusal, _) = await Run(action, ParishFeature.MinistryGroups, (int)AccessRight.ReadWrite);

            Assert.True(ran);
            Assert.Null(refusal);
        }

        /// <summary>Every action is refused when the user has a right on another feature only (the councils page included).</summary>
        /// <param name="action">The action name.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(All))]
        public async Task Any_RightOnAnotherFeatureOnly_Gets403(string action)
        {
            var (ran, refusal, _) = await Run(action, ParishFeature.Councils, (int)AccessRight.ReadWrite);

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
            var (ran, refusal, _) = await Run(action, ParishFeature.MinistryGroups, (int)AccessRight.ReadWrite, userId: 0);

            Assert.False(ran);
            Assert.Equal(StatusCodes.Status401Unauthorized, refusal!.StatusCode);
        }

        /// <summary>Every public action of the controller is covered, none is anonymous, the token is required, and only the writes carry ReadIsEnough.</summary>
        [Fact]
        public void Controller_EveryPublicActionIsCoveredAndNoneIsAnonymous()
        {
            var controller = typeof(MyMinistryController);
            string[] actions = [.. controller.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Select(method => method.Name)];

            Assert.Equal(_reads.Concat(_writes).Order(), actions.Order());
            Assert.NotNull(controller.GetCustomAttribute<AuthorizeAttribute>());
            Assert.Null(controller.GetCustomAttribute<AllowAnonymousAttribute>());
            Assert.False(controller.GetCustomAttribute<FeatureAccessAttribute>()!.ReadIsEnough);
            foreach (string action in actions)
            {
                Assert.Empty(controller.GetMethod(action)!.GetCustomAttributes<AllowAnonymousAttribute>(true));
            }

            foreach (string action in _reads)
            {
                Assert.Empty(controller.GetMethod(action)!.GetCustomAttributes<FeatureAccessAttribute>(true));
                Assert.NotNull(controller.GetMethod(action)!.GetCustomAttribute<HttpGetAttribute>());
            }

            foreach (string action in _writes)
            {
                Assert.True(controller.GetMethod(action)!.GetCustomAttribute<FeatureAccessAttribute>()!.ReadIsEnough);
                Assert.Null(controller.GetMethod(action)!.GetCustomAttribute<HttpGetAttribute>());
            }
        }
    }
}
