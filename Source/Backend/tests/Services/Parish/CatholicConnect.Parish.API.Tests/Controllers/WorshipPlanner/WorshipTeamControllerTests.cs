namespace CatholicConnect.Parish.API.Tests.Controllers.WorshipPlanner
{
    /// <summary>
    /// Tests for <see cref="WorshipTeamController"/> and <see cref="WorshipServiceTeamController"/> over <see cref="WorshipTeamControllerBase"/>: each class is
    /// protected by the token and the menu feature of its page (Teams and Roles 60, Worship Services 92), no action overrides it or is anonymous, the verbs, action
    /// names and bindings are those of the base, no request carries a parish or an audit value, the parish-level controller passes a null scope whatever service
    /// the request names while the service controller passes the service or 0, each action calls its service method once with the request values and maps the
    /// status of the ResultArgs to the HTTP answer.
    /// </summary>
    public class WorshipTeamControllerTests
    {
        private static readonly string[] _actions =
        [
            nameof(WorshipTeamControllerBase.GetWorshipTeams), nameof(WorshipTeamControllerBase.GetWorshipTeam), nameof(WorshipTeamControllerBase.GetWorshipTeamOptions),
            nameof(WorshipTeamControllerBase.GetWorshipTeamUsers), nameof(WorshipTeamControllerBase.SaveWorshipTeam), nameof(WorshipTeamControllerBase.UpdateWorshipTeam),
            nameof(WorshipTeamControllerBase.DeleteWorshipTeam)
        ];

        private static readonly Dictionary<string, (Type Type, ParishFeature Feature, Func<IWorshipTeamService, WorshipTeamControllerBase> Create, Func<int?, int?> Scope)> _controllers = new()
        {
            [nameof(WorshipTeamController)] = (typeof(WorshipTeamController), ParishFeature.TeamsAndRoles, service => new WorshipTeamController(service), _ => null),
            [nameof(WorshipServiceTeamController)] = (typeof(WorshipServiceTeamController), ParishFeature.WorshipServices, service => new WorshipServiceTeamController(service), serviceId => serviceId ?? 0)
        };

        private readonly FakeWorshipTeamService _service = new();

        /// <summary>Gets every action of the base.</summary>
        public static TheoryData<string> Actions { get; } = [.. _actions];

        /// <summary>Gets each controller name with its menu feature.</summary>
        public static TheoryData<string, ParishFeature> Controllers { get; } = new()
        {
            { nameof(WorshipTeamController), ParishFeature.TeamsAndRoles },
            { nameof(WorshipServiceTeamController), ParishFeature.WorshipServices }
        };

        /// <summary>Gets each controller name.</summary>
        public static TheoryData<string> Names { get; } = [nameof(WorshipTeamController), nameof(WorshipServiceTeamController)];

        /// <summary>Gets the services a request may name (none, 0, a negative one, a service).</summary>
        public static TheoryData<int?> ServiceIds { get; } = [null, 0, -1, 5];

        /// <summary>Creates a controller by name over the fake service with an HTTP context.</summary>
        /// <param name="name">The controller name.</param>
        /// <returns>The controller.</returns>
        private WorshipTeamControllerBase Create(string name)
        {
            var controller = _controllers[name].Create(_service);
            controller.ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() };
            return controller;
        }

        /// <summary>A valid add form naming a service.</summary>
        /// <param name="serviceId">The service the request names.</param>
        /// <returns>The form.</returns>
        private static WorshipTeamDTO Form(int? serviceId)
        {
            return new WorshipTeamDTO { Name = "Choir", ServiceId = serviceId, Members = [new WorshipTeamMemberDTO { UserId = 21, RoleId = 2, IsActive = true }] };
        }

        /// <summary>Calls every action once with the given service, in order.</summary>
        /// <param name="controller">The controller.</param>
        /// <param name="serviceId">The service the request names.</param>
        /// <returns>The results, in order.</returns>
        private static async Task<IActionResult[]> CallEveryAction(WorshipTeamControllerBase controller, int? serviceId)
        {
            return
            [
                await controller.GetWorshipTeams(serviceId), await controller.GetWorshipTeam(4, serviceId), await controller.GetWorshipTeamOptions(serviceId),
                await controller.GetWorshipTeamUsers(2, serviceId), await controller.SaveWorshipTeam(Form(serviceId)),
                await controller.UpdateWorshipTeam(new WorshipTeamUpdateDTO { Id = 4, Name = "Choir", ServiceId = serviceId }), await controller.DeleteWorshipTeam(4, serviceId)
            ];
        }

        /// <summary>Each controller requires a token and the feature of its page, and derives from the base.</summary>
        /// <param name="name">The controller name.</param>
        /// <param name="feature">The expected feature.</param>
        [Theory]
        [MemberData(nameof(Controllers))]
        public void Class_RequiresATokenAndItsOwnFeature(string name, ParishFeature feature)
        {
            var controller = _controllers[name].Type;

            Assert.NotNull(controller.GetCustomAttribute<AuthorizeAttribute>());
            Assert.Null(controller.GetCustomAttribute<AllowAnonymousAttribute>());
            Assert.Equal(feature, controller.GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
            Assert.True(typeof(WorshipTeamControllerBase).IsAssignableFrom(controller));
        }

        /// <summary>The features are those of the Teams and Roles and the Worship Services pages.</summary>
        [Fact]
        public void Features_AreTheTeamsAndRolesAndTheWorshipServicesPages()
        {
            Assert.Equal(60, (int)ParishFeature.TeamsAndRoles);
            Assert.Equal(92, (int)ParishFeature.WorshipServices);
        }

        /// <summary>The base is abstract and carries no feature: each derived controller decides the right checked.</summary>
        [Fact]
        public void Base_IsAbstractWithoutAFeature()
        {
            Assert.True(typeof(WorshipTeamControllerBase).IsAbstract);
            Assert.Null(typeof(WorshipTeamControllerBase).GetCustomAttribute<FeatureAccessAttribute>(false));
            Assert.Null(typeof(WorshipTeamControllerBase).GetCustomAttribute<AllowAnonymousAttribute>(false));
        }

        /// <summary>A derived controller adds no public action of its own.</summary>
        /// <param name="name">The controller name.</param>
        [Theory]
        [MemberData(nameof(Names))]
        public void Derived_DeclaresNoAction(string name)
        {
            Assert.Empty(_controllers[name].Type.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly));
        }

        /// <summary>The base declares exactly the seven actions.</summary>
        [Fact]
        public void Base_DeclaresOnlyTheSevenActions()
        {
            string[] actions = [.. typeof(WorshipTeamControllerBase).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Select(method => method.Name)];

            Assert.Equal(_actions.Order(), actions.Order());
        }

        /// <summary>No action of the base carries its own feature or is anonymous.</summary>
        /// <param name="action">The action name.</param>
        [Theory]
        [MemberData(nameof(Actions))]
        public void Actions_UseTheClassFeatureAndAreNotAnonymous(string action)
        {
            Assert.Empty(ActionResults.AttributesOf<FeatureAccessAttribute>(typeof(WorshipTeamControllerBase), action));
            Assert.Empty(ActionResults.AttributesOf<AllowAnonymousAttribute>(typeof(WorshipTeamControllerBase), action));
        }

        /// <summary>Each action carries the action name of its method.</summary>
        /// <param name="action">The action name.</param>
        [Theory]
        [MemberData(nameof(Actions))]
        public void Actions_CarryTheirActionNames(string action)
        {
            Assert.Equal(action, Assert.Single(ActionResults.AttributesOf<ActionNameAttribute>(typeof(WorshipTeamControllerBase), action)).Name);
        }

        /// <summary>Each action carries its verb.</summary>
        [Fact]
        public void Actions_CarryTheirVerbs()
        {
            foreach (string action in _actions.Where(name => name.StartsWith("Get", StringComparison.Ordinal)))
            {
                Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(WorshipTeamControllerBase), action));
            }

            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(typeof(WorshipTeamControllerBase), nameof(WorshipTeamControllerBase.SaveWorshipTeam)));
            Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(typeof(WorshipTeamControllerBase), nameof(WorshipTeamControllerBase.UpdateWorshipTeam)));
            Assert.Single(ActionResults.AttributesOf<HttpDeleteAttribute>(typeof(WorshipTeamControllerBase), nameof(WorshipTeamControllerBase.DeleteWorshipTeam)));
        }

        /// <summary>The saves read their form from the JSON body.</summary>
        /// <param name="action">The action name.</param>
        [Theory]
        [InlineData(nameof(WorshipTeamControllerBase.SaveWorshipTeam))]
        [InlineData(nameof(WorshipTeamControllerBase.UpdateWorshipTeam))]
        public void Saves_ReadTheirBodiesAsJson(string action)
        {
            Assert.NotNull(typeof(WorshipTeamControllerBase).GetMethod(action)!.GetParameters().Single().GetCustomAttribute<FromBodyAttribute>());
        }

        /// <summary>The reads and the delete read every value from the query string.</summary>
        /// <param name="action">The action name.</param>
        [Theory]
        [InlineData(nameof(WorshipTeamControllerBase.GetWorshipTeams))]
        [InlineData(nameof(WorshipTeamControllerBase.GetWorshipTeam))]
        [InlineData(nameof(WorshipTeamControllerBase.GetWorshipTeamOptions))]
        [InlineData(nameof(WorshipTeamControllerBase.GetWorshipTeamUsers))]
        [InlineData(nameof(WorshipTeamControllerBase.DeleteWorshipTeam))]
        public void ReadsAndDeletes_ReadTheQueryString(string action)
        {
            var parameters = typeof(WorshipTeamControllerBase).GetMethod(action)!.GetParameters();

            Assert.NotEmpty(parameters);
            Assert.All(parameters, parameter => Assert.NotNull(parameter.GetCustomAttribute<FromQueryAttribute>()));
        }

        /// <summary>No request carries a parish or an audit value; the only user is the member of a team row, never the signed-in user.</summary>
        [Fact]
        public void Requests_DoNotCarryAParishOrAnAuditValue()
        {
            Type[] teams = [typeof(WorshipTeamBaseDTO), typeof(WorshipTeamDTO), typeof(WorshipTeamUpdateDTO)];
            string[] names = [.. teams.SelectMany(type => type.GetProperties()).Select(property => property.Name)];
            string[] member = [.. typeof(WorshipTeamMemberDTO).GetProperties().Select(property => property.Name)];

            Assert.DoesNotContain("ParishId", names);
            Assert.DoesNotContain("UserId", names);
            Assert.DoesNotContain("CreatedBy", names);
            Assert.DoesNotContain("UpdatedBy", names);
            Assert.Equal([nameof(WorshipTeamMemberDTO.IsActive), nameof(WorshipTeamMemberDTO.RoleId), nameof(WorshipTeamMemberDTO.UserId)], member.Order(StringComparer.Ordinal));
            Assert.All(
                typeof(WorshipTeamControllerBase).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).SelectMany(method => method.GetParameters()),
                parameter => Assert.False(parameter.Name is "parishId" or "userId" or "scope"));
        }

        /// <summary>The parish-level controller passes a null scope to every service method, whatever service the query or the body names.</summary>
        /// <param name="serviceId">The service the request names.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(ServiceIds))]
        public async Task ParishTeams_AnyService_PassANullScope(int? serviceId)
        {
            await CallEveryAction(Create(nameof(WorshipTeamController)), serviceId);

            Assert.Equal(7, _service.Scopes.Count);
            Assert.All(_service.Scopes, scope => Assert.Null(scope));
        }

        /// <summary>The service controller passes the service the query or the body names, or 0 when it names none, to every service method.</summary>
        /// <param name="serviceId">The service the request names.</param>
        /// <param name="expected">The expected scope.</param>
        /// <returns>A task.</returns>
        [Theory]
        [InlineData(5, 5)]
        [InlineData(null, 0)]
        [InlineData(0, 0)]
        [InlineData(-1, -1)]
        public async Task ServiceTeams_TheService_PassTheServiceOrZero(int? serviceId, int expected)
        {
            await CallEveryAction(Create(nameof(WorshipServiceTeamController)), serviceId);

            Assert.Equal(7, _service.Scopes.Count);
            Assert.All(_service.Scopes, scope => Assert.Equal(expected, scope));
        }

        /// <summary>Every action passes the request values to its service method, once and in order, with the controller's scope.</summary>
        /// <param name="name">The controller name.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(Names))]
        public async Task EveryAction_PassesTheValues(string name)
        {
            var controller = Create(name);
            int? expected = _controllers[name].Scope(5);
            var form = Form(5);
            var update = new WorshipTeamUpdateDTO { Id = 4, Name = "Choir", ServiceId = 5 };

            await controller.GetWorshipTeams(5);
            Assert.Null(_service.LastArgument);
            Assert.Equal(expected, _service.LastScope);
            await controller.GetWorshipTeam(4, 5);
            Assert.Equal(4, _service.LastArgument);
            Assert.Equal(expected, _service.LastScope);
            await controller.GetWorshipTeamOptions(5);
            Assert.Null(_service.LastArgument);
            Assert.Equal(expected, _service.LastScope);
            await controller.GetWorshipTeamUsers(2, 5);
            Assert.Equal(2, _service.LastArgument);
            Assert.Equal(expected, _service.LastScope);
            await controller.GetWorshipTeamUsers(null, 5);
            Assert.Null(_service.LastArgument);
            await controller.SaveWorshipTeam(form);
            Assert.Same(form, _service.LastArgument);
            Assert.Equal(expected, _service.LastScope);
            await controller.UpdateWorshipTeam(update);
            Assert.Same(update, _service.LastArgument);
            Assert.Equal(expected, _service.LastScope);
            await controller.DeleteWorshipTeam(4, 5);
            Assert.Equal(4, _service.LastArgument);
            Assert.Equal(expected, _service.LastScope);

            Assert.Equal(
                [
                    nameof(IWorshipTeamService.GetTeamsAsync), nameof(IWorshipTeamService.GetTeamAsync), nameof(IWorshipTeamService.GetOptionsAsync),
                    nameof(IWorshipTeamService.GetUsersAsync), nameof(IWorshipTeamService.GetUsersAsync), nameof(IWorshipTeamService.AddTeamAsync),
                    nameof(IWorshipTeamService.UpdateTeamAsync), nameof(IWorshipTeamService.DeleteTeamAsync)
                ],
                _service.Calls);
        }

        /// <summary>The saves refuse a null body without calling the service.</summary>
        /// <param name="name">The controller name.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(Names))]
        public async Task Saves_NullBody_Throw(string name)
        {
            var controller = Create(name);

            await Assert.ThrowsAsync<ArgumentNullException>(() => controller.SaveWorshipTeam(null!));
            await Assert.ThrowsAsync<ArgumentNullException>(() => controller.UpdateWorshipTeam(null!));
            Assert.Empty(_service.Calls);
        }

        /// <summary>The add answers 201 with the envelope holding the new identifier.</summary>
        /// <param name="name">The controller name.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(Names))]
        public async Task SaveWorshipTeam_Created_Returns201WithTheEnvelope(string name)
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Created, StatusMessage = ErrorMessages.SavedSuccessfully, ResultData = 4 };

            var result = await Create(name).SaveWorshipTeam(Form(5));

            Assert.Equal(StatusCodes.Status201Created, ActionResults.StatusOf(result));
            Assert.Same(_service.Answer, Assert.IsAssignableFrom<ObjectResult>(result).Value);
        }

        /// <summary>Every action of both controllers maps the service status to the HTTP answer and returns the envelope unchanged.</summary>
        /// <param name="code">The service status.</param>
        /// <param name="http">The expected HTTP status.</param>
        /// <returns>A task.</returns>
        [Theory]
        [InlineData(ErrorCodes.Success, StatusCodes.Status200OK)]
        [InlineData(ErrorCodes.Created, StatusCodes.Status201Created)]
        [InlineData(ErrorCodes.BadRequest, StatusCodes.Status400BadRequest)]
        [InlineData(ErrorCodes.UnAuthorized, StatusCodes.Status401Unauthorized)]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        [InlineData(ErrorCodes.Conflict, StatusCodes.Status409Conflict)]
        [InlineData(ErrorCodes.UnprocessableEntity, StatusCodes.Status422UnprocessableEntity)]
        [InlineData(ErrorCodes.InternalServerError, StatusCodes.Status500InternalServerError)]
        public async Task EveryAction_ServiceStatus_MapsToTheHttpStatus(int code, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = "x" };

            IActionResult[] results = [.. await CallEveryAction(Create(nameof(WorshipTeamController)), null), .. await CallEveryAction(Create(nameof(WorshipServiceTeamController)), 5)];

            Assert.Equal(14, results.Length);
            Assert.All(results, result => Assert.Equal(http, ActionResults.StatusOf(result)));
            Assert.All(results, result => Assert.Same(_service.Answer, Assert.IsAssignableFrom<ObjectResult>(result).Value));
            Assert.Equal("x", _service.Answer.StatusMessage);
        }
    }
}
