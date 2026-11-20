namespace CatholicConnect.Parish.API.Tests.Security
{
    /// <summary>
    /// End-to-end tests of the server-side rights of the mass request controllers: the real FeatureAccessFilter and AuthenticationService run against the
    /// attributes of the real MassRequestController (Mass Requests, feature 62) and MassRequestReportController (Mass Request report, feature 75) actions. Each
    /// controller checks its own menu feature: Read Only reads, only Read/Write writes (save, update, delete, approve, reject), a right on the other feature only is
    /// refused, no user is refused. The role 10 own-only and staff-only decision rules are service rules (MassRequestServiceTests).
    /// </summary>
    public class MassRequestAccessTests
    {
        private static readonly (Type Controller, string Action)[] _reads =
        [
            (typeof(MassRequestController), nameof(MassRequestController.GetMassRequests)),
            (typeof(MassRequestController), nameof(MassRequestController.GetMassRequest)),
            (typeof(MassRequestController), nameof(MassRequestController.GetMassRequestOptions)),
            (typeof(MassRequestController), nameof(MassRequestController.SearchMassRequestMembers)),
            (typeof(MassRequestReportController), nameof(MassRequestReportController.GetMassRequestReport)),
            (typeof(MassRequestReportController), nameof(MassRequestReportController.PrintMassRequestReport)),
            (typeof(MassRequestReportController), nameof(MassRequestReportController.ExportMassRequestReport))
        ];

        private static readonly (Type Controller, string Action)[] _writes =
        [
            (typeof(MassRequestController), nameof(MassRequestController.SaveMassRequest)),
            (typeof(MassRequestController), nameof(MassRequestController.UpdateMassRequest)),
            (typeof(MassRequestController), nameof(MassRequestController.ApproveMassRequest)),
            (typeof(MassRequestController), nameof(MassRequestController.RejectMassRequest)),
            (typeof(MassRequestController), nameof(MassRequestController.DeleteMassRequest))
        ];

        private static readonly Dictionary<string, (Type Controller, ParishFeature Feature)> _controllers = new()
        {
            [nameof(MassRequestController)] = (typeof(MassRequestController), ParishFeature.MassRequests),
            [nameof(MassRequestReportController)] = (typeof(MassRequestReportController), ParishFeature.MassRequestReport)
        };
        /// <summary>Gets every read action as controller name, its feature and action name.</summary>
        public static TheoryData<string, ParishFeature, string> Reads { get; } = Data(_reads);

        /// <summary>Gets every write action as controller name, its feature and action name.</summary>
        public static TheoryData<string, ParishFeature, string> Writes { get; } = Data(_writes);

        /// <summary>Gets every action as controller name, its feature and action name.</summary>
        public static TheoryData<string, ParishFeature, string> All { get; } = Data([.. _reads, .. _writes]);

        /// <summary>Builds the theory rows of a list of actions.</summary>
        /// <param name="actions">The controller and action pairs.</param>
        /// <returns>The rows: controller name, its feature and action name.</returns>
        private static TheoryData<string, ParishFeature, string> Data((Type Controller, string Action)[] actions)
        {
            var data = new TheoryData<string, ParishFeature, string>();
            foreach (var (controller, action) in actions)
            {
                data.Add(controller.Name, _controllers[controller.Name].Feature, action);
            }

            return data;
        }

        /// <summary>Runs the real feature filter for one action with a user holding one right on one feature.</summary>
        /// <param name="controllerName">The controller name.</param>
        /// <param name="action">The action name.</param>
        /// <param name="feature">The feature the user has a right on.</param>
        /// <param name="accessRight">The right.</param>
        /// <param name="userId">The user, 0 for none.</param>
        /// <returns>Whether the action ran, the refusal and the feature checked.</returns>
        private static async Task<(bool Ran, ObjectResult? Refusal, int? Checked)> Run(string controllerName, string action, ParishFeature feature, int accessRight, int userId = 7)
        {
            var controller = _controllers[controllerName].Controller;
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

        /// <summary>Every read runs with Read Only on its feature, and that feature is the one checked.</summary>
        /// <param name="controller">The controller name.</param>
        /// <param name="feature">The feature of the controller.</param>
        /// <param name="action">The action name.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(Reads))]
        public async Task Read_ReadOnlyOnItsFeature_RunsAndChecksTheFeature(string controller, ParishFeature feature, string action)
        {
            var (ran, refusal, checkedFeature) = await Run(controller, action, feature, (int)AccessRight.ReadOnly);

            Assert.True(ran);
            Assert.Null(refusal);
            Assert.Equal((int)feature, checkedFeature);
        }

        /// <summary>Every write is refused with Read Only on its feature.</summary>
        /// <param name="controller">The controller name.</param>
        /// <param name="feature">The feature of the controller.</param>
        /// <param name="action">The action name.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(Writes))]
        public async Task Write_ReadOnlyOnItsFeature_Gets403(string controller, ParishFeature feature, string action)
        {
            var (ran, refusal, _) = await Run(controller, action, feature, (int)AccessRight.ReadOnly);

            Assert.False(ran);
            Assert.Equal(StatusCodes.Status403Forbidden, refusal!.StatusCode);
            Assert.Equal(ErrorMessages.Forbidden, Assert.IsType<ResultArgs>(refusal.Value).StatusMessage);
        }

        /// <summary>Every write runs with Read/Write on its feature, and that feature is the one checked.</summary>
        /// <param name="controller">The controller name.</param>
        /// <param name="feature">The feature of the controller.</param>
        /// <param name="action">The action name.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(Writes))]
        public async Task Write_ReadWriteOnItsFeature_RunsAndChecksTheFeature(string controller, ParishFeature feature, string action)
        {
            var (ran, refusal, checkedFeature) = await Run(controller, action, feature, (int)AccessRight.ReadWrite);

            Assert.True(ran);
            Assert.Null(refusal);
            Assert.Equal((int)feature, checkedFeature);
        }

        /// <summary>Every action is refused when the user has a right on another feature only (the other controller's feature).</summary>
        /// <param name="controller">The controller name.</param>
        /// <param name="feature">The feature of the controller.</param>
        /// <param name="action">The action name.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(All))]
        public async Task Any_RightOnAnotherFeatureOnly_Gets403(string controller, ParishFeature feature, string action)
        {
            var other = feature == ParishFeature.MassRequests ? ParishFeature.MassRequestReport : ParishFeature.MassRequests;

            var (ran, refusal, _) = await Run(controller, action, other, (int)AccessRight.ReadWrite);

            Assert.False(ran);
            Assert.Equal(StatusCodes.Status403Forbidden, refusal!.StatusCode);
            Assert.Equal(ErrorMessages.Forbidden, Assert.IsType<ResultArgs>(refusal.Value).StatusMessage);
        }

        /// <summary>Every action is refused without a user.</summary>
        /// <param name="controller">The controller name.</param>
        /// <param name="feature">The feature of the controller.</param>
        /// <param name="action">The action name.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(All))]
        public async Task Any_NoUser_Gets401(string controller, ParishFeature feature, string action)
        {
            var (ran, refusal, _) = await Run(controller, action, feature, (int)AccessRight.ReadWrite, userId: 0);

            Assert.False(ran);
            Assert.Equal(StatusCodes.Status401Unauthorized, refusal!.StatusCode);
        }

        /// <summary>Every public action of each controller is covered and none is anonymous.</summary>
        /// <param name="controllerName">The controller name.</param>
        [Theory]
        [InlineData(nameof(MassRequestController))]
        [InlineData(nameof(MassRequestReportController))]
        public void Controller_EveryPublicActionIsCoveredAndNoneIsAnonymous(string controllerName)
        {
            var controller = _controllers[controllerName].Controller;
            string[] actions = [.. controller.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Select(method => method.Name)];
            string[] covered = [.. _reads.Concat(_writes).Where(item => item.Controller == controller).Select(item => item.Action)];

            Assert.Equal(covered.Order(), actions.Order());
            Assert.Null(controller.GetCustomAttribute<AllowAnonymousAttribute>());
            Assert.NotNull(controller.GetCustomAttribute<AuthorizeAttribute>());
            foreach (string action in actions)
            {
                Assert.Empty(ActionResults.AttributesOf<AllowAnonymousAttribute>(controller, action));
            }
        }
    }
}
