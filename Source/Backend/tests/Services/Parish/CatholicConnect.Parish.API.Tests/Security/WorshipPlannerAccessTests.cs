namespace CatholicConnect.Parish.API.Tests.Security
{
    /// <summary>
    /// End-to-end tests of the server-side rights of the worship planner controllers: the real FeatureAccessFilter and AuthenticationService run against the
    /// attributes of the real WorshipServiceController, WorshipServiceItemController, RehearsalController and WorshipServiceTeamController (Worship Services,
    /// feature 92), WorshipTemplateController (Worship Templates, 93), WorshipSettingController (Worship Settings, 89), WorshipTeamController and
    /// WorshipRoleController (Teams and Roles, 60), the team controllers with the actions inherited from WorshipTeamControllerBase. Each controller checks its
    /// own menu feature: Read Only reads, only Read/Write writes, a right on another feature only is refused, no user is refused.
    /// </summary>
    public class WorshipPlannerAccessTests
    {
        private static readonly (string Controller, string Action)[] _reads =
        [
            (nameof(WorshipServiceController), nameof(WorshipServiceController.GetWorshipServices)),
            (nameof(WorshipServiceController), nameof(WorshipServiceController.GetWorshipService)),
            (nameof(WorshipServiceController), nameof(WorshipServiceController.GetWorshipServiceOptions)),
            (nameof(WorshipTemplateController), nameof(WorshipTemplateController.GetWorshipTemplates)),
            (nameof(WorshipSettingController), nameof(WorshipSettingController.GetWorshipSetting)),
            (nameof(WorshipServiceItemController), nameof(WorshipServiceItemController.GetWorshipServiceItems)),
            (nameof(WorshipServiceItemController), nameof(WorshipServiceItemController.GetWorshipServiceItem)),
            (nameof(WorshipServiceItemController), nameof(WorshipServiceItemController.GetWorshipServiceItemOptions)),
            (nameof(RehearsalController), nameof(RehearsalController.GetRehearsals)),
            (nameof(RehearsalController), nameof(RehearsalController.GetRehearsal)),
            (nameof(RehearsalController), nameof(RehearsalController.GetRehearsalOptions)),
            (nameof(WorshipTeamController), nameof(WorshipTeamControllerBase.GetWorshipTeams)),
            (nameof(WorshipTeamController), nameof(WorshipTeamControllerBase.GetWorshipTeam)),
            (nameof(WorshipTeamController), nameof(WorshipTeamControllerBase.GetWorshipTeamOptions)),
            (nameof(WorshipTeamController), nameof(WorshipTeamControllerBase.GetWorshipTeamUsers)),
            (nameof(WorshipServiceTeamController), nameof(WorshipTeamControllerBase.GetWorshipTeams)),
            (nameof(WorshipServiceTeamController), nameof(WorshipTeamControllerBase.GetWorshipTeam)),
            (nameof(WorshipServiceTeamController), nameof(WorshipTeamControllerBase.GetWorshipTeamOptions)),
            (nameof(WorshipServiceTeamController), nameof(WorshipTeamControllerBase.GetWorshipTeamUsers)),
            (nameof(WorshipRoleController), nameof(WorshipRoleController.GetWorshipRoles))
        ];

        private static readonly (string Controller, string Action)[] _writes =
        [
            (nameof(WorshipServiceController), nameof(WorshipServiceController.SaveWorshipService)),
            (nameof(WorshipServiceController), nameof(WorshipServiceController.CloneWorshipService)),
            (nameof(WorshipServiceController), nameof(WorshipServiceController.UpdateWorshipService)),
            (nameof(WorshipServiceController), nameof(WorshipServiceController.DeleteWorshipService)),
            (nameof(WorshipTemplateController), nameof(WorshipTemplateController.RemoveWorshipTemplate)),
            (nameof(WorshipSettingController), nameof(WorshipSettingController.SaveWorshipSetting)),
            (nameof(WorshipServiceItemController), nameof(WorshipServiceItemController.SaveWorshipServiceItem)),
            (nameof(WorshipServiceItemController), nameof(WorshipServiceItemController.UpdateWorshipServiceItem)),
            (nameof(WorshipServiceItemController), nameof(WorshipServiceItemController.DeleteWorshipServiceItem)),
            (nameof(RehearsalController), nameof(RehearsalController.SaveRehearsal)),
            (nameof(RehearsalController), nameof(RehearsalController.UpdateRehearsal)),
            (nameof(RehearsalController), nameof(RehearsalController.DeleteRehearsal)),
            (nameof(WorshipTeamController), nameof(WorshipTeamControllerBase.SaveWorshipTeam)),
            (nameof(WorshipTeamController), nameof(WorshipTeamControllerBase.UpdateWorshipTeam)),
            (nameof(WorshipTeamController), nameof(WorshipTeamControllerBase.DeleteWorshipTeam)),
            (nameof(WorshipServiceTeamController), nameof(WorshipTeamControllerBase.SaveWorshipTeam)),
            (nameof(WorshipServiceTeamController), nameof(WorshipTeamControllerBase.UpdateWorshipTeam)),
            (nameof(WorshipServiceTeamController), nameof(WorshipTeamControllerBase.DeleteWorshipTeam)),
            (nameof(WorshipRoleController), nameof(WorshipRoleController.SaveWorshipRole)),
            (nameof(WorshipRoleController), nameof(WorshipRoleController.DeleteWorshipRole))
        ];

        private static readonly Dictionary<string, (Type Controller, ParishFeature Feature)> _controllers = new()
        {
            [nameof(WorshipServiceController)] = (typeof(WorshipServiceController), ParishFeature.WorshipServices),
            [nameof(WorshipTemplateController)] = (typeof(WorshipTemplateController), ParishFeature.WorshipTemplates),
            [nameof(WorshipSettingController)] = (typeof(WorshipSettingController), ParishFeature.WorshipSettings),
            [nameof(WorshipServiceItemController)] = (typeof(WorshipServiceItemController), ParishFeature.WorshipServices),
            [nameof(RehearsalController)] = (typeof(RehearsalController), ParishFeature.WorshipServices),
            [nameof(WorshipTeamController)] = (typeof(WorshipTeamController), ParishFeature.TeamsAndRoles),
            [nameof(WorshipServiceTeamController)] = (typeof(WorshipServiceTeamController), ParishFeature.WorshipServices),
            [nameof(WorshipRoleController)] = (typeof(WorshipRoleController), ParishFeature.TeamsAndRoles)
        };

        /// <summary>Gets every read action as controller name, its feature and action name.</summary>
        public static TheoryData<string, ParishFeature, string> Reads { get; } = Data(_reads);

        /// <summary>Gets every write action as controller name, its feature and action name.</summary>
        public static TheoryData<string, ParishFeature, string> Writes { get; } = Data(_writes);

        /// <summary>Gets every action as controller name, its feature and action name.</summary>
        public static TheoryData<string, ParishFeature, string> All { get; } = Data([.. _reads, .. _writes]);

        /// <summary>Gets each controller name with its menu feature.</summary>
        public static TheoryData<string, ParishFeature> Controllers { get; } = Features();

        /// <summary>Builds the theory rows of a list of actions.</summary>
        /// <param name="actions">The controller name and action pairs.</param>
        /// <returns>The rows: controller name, its feature and action name.</returns>
        private static TheoryData<string, ParishFeature, string> Data((string Controller, string Action)[] actions)
        {
            var data = new TheoryData<string, ParishFeature, string>();
            foreach (var (controller, action) in actions)
            {
                data.Add(controller, _controllers[controller].Feature, action);
            }

            return data;
        }

        /// <summary>Builds the controller names with their menu features.</summary>
        /// <returns>The rows: controller name and its feature.</returns>
        private static TheoryData<string, ParishFeature> Features()
        {
            var data = new TheoryData<string, ParishFeature>();
            foreach (var entry in _controllers)
            {
                data.Add(entry.Key, entry.Value.Feature);
            }

            return data;
        }

        /// <summary>The public actions a controller exposes: its own, or those of WorshipTeamControllerBase for the team controllers.</summary>
        /// <param name="controllerName">The controller name.</param>
        /// <returns>The action names.</returns>
        private static string[] PublicActions(string controllerName)
        {
            var controller = _controllers[controllerName].Controller;
            var owner = typeof(WorshipTeamControllerBase).IsAssignableFrom(controller) ? typeof(WorshipTeamControllerBase) : controller;
            return [.. owner.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Select(method => method.Name)];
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

        /// <summary>Every action is refused when the user has a right on another worship planner feature only (Teams and Roles for the Worship Services pages,
        /// Worship Services for the others).</summary>
        /// <param name="controller">The controller name.</param>
        /// <param name="feature">The feature of the controller.</param>
        /// <param name="action">The action name.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(All))]
        public async Task Any_RightOnAnotherFeatureOnly_Gets403(string controller, ParishFeature feature, string action)
        {
            var other = feature == ParishFeature.WorshipServices ? ParishFeature.TeamsAndRoles : ParishFeature.WorshipServices;

            var (ran, refusal, _) = await Run(controller, action, other, (int)AccessRight.ReadWrite);

            Assert.False(ran);
            Assert.Equal(StatusCodes.Status403Forbidden, refusal!.StatusCode);
            Assert.Equal(ErrorMessages.Forbidden, Assert.IsType<ResultArgs>(refusal.Value).StatusMessage);
        }

        /// <summary>A right on the Worship Templates page does not open the Worship Services actions, and the reverse.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task TemplatesAndServices_RightOnTheOtherPage_Get403()
        {
            var (servicesRan, servicesRefusal, _) = await Run(nameof(WorshipServiceController), nameof(WorshipServiceController.GetWorshipServices), ParishFeature.WorshipTemplates, (int)AccessRight.ReadWrite);
            var (templatesRan, templatesRefusal, _) = await Run(nameof(WorshipTemplateController), nameof(WorshipTemplateController.GetWorshipTemplates), ParishFeature.WorshipServices, (int)AccessRight.ReadWrite);

            Assert.False(servicesRan);
            Assert.Equal(StatusCodes.Status403Forbidden, servicesRefusal!.StatusCode);
            Assert.False(templatesRan);
            Assert.Equal(StatusCodes.Status403Forbidden, templatesRefusal!.StatusCode);
        }

        /// <summary>The same team action checks Teams and Roles on the parish-level controller and Worship Services on the service controller.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task TeamControllers_SameAction_CheckTheirOwnFeature()
        {
            var (parishRan, _, parishChecked) = await Run(nameof(WorshipTeamController), nameof(WorshipTeamControllerBase.SaveWorshipTeam), ParishFeature.WorshipServices, (int)AccessRight.ReadWrite);
            var (serviceRan, _, serviceChecked) = await Run(nameof(WorshipServiceTeamController), nameof(WorshipTeamControllerBase.SaveWorshipTeam), ParishFeature.TeamsAndRoles, (int)AccessRight.ReadWrite);

            Assert.False(parishRan);
            Assert.Equal((int)ParishFeature.TeamsAndRoles, parishChecked);
            Assert.False(serviceRan);
            Assert.Equal((int)ParishFeature.WorshipServices, serviceChecked);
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

        /// <summary>Each controller carries its own feature and the token requirement, every public action is covered and none is anonymous.</summary>
        /// <param name="controllerName">The controller name.</param>
        /// <param name="feature">The feature of the controller.</param>
        [Theory]
        [MemberData(nameof(Controllers))]
        public void Controller_EveryPublicActionIsCoveredAndNoneIsAnonymous(string controllerName, ParishFeature feature)
        {
            var controller = _controllers[controllerName].Controller;
            string[] actions = PublicActions(controllerName);
            string[] covered = [.. _reads.Concat(_writes).Where(item => item.Controller == controllerName).Select(item => item.Action)];

            Assert.Equal(covered.Order(), actions.Order());
            Assert.Equal(feature, controller.GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
            Assert.Null(controller.GetCustomAttribute<AllowAnonymousAttribute>());
            Assert.NotNull(controller.GetCustomAttribute<AuthorizeAttribute>());
            foreach (string action in actions)
            {
                Assert.Empty(controller.GetMethod(action)!.GetCustomAttributes<AllowAnonymousAttribute>(true));
                Assert.Empty(controller.GetMethod(action)!.GetCustomAttributes<FeatureAccessAttribute>(true));
            }
        }

        /// <summary>The reads are GETs and the writes are POST, PUT or DELETE, so the filter tells them apart.</summary>
        [Fact]
        public void Verbs_SeparateTheReadsFromTheWrites()
        {
            foreach (var (controllerName, action) in _reads)
            {
                Assert.NotNull(_controllers[controllerName].Controller.GetMethod(action)!.GetCustomAttribute<HttpGetAttribute>());
            }

            foreach (var (controllerName, action) in _writes)
            {
                Assert.Null(_controllers[controllerName].Controller.GetMethod(action)!.GetCustomAttribute<HttpGetAttribute>());
            }

            Assert.Equal(40, _reads.Length + _writes.Length);
        }
    }
}
