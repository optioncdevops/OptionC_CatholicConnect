namespace CatholicConnect.Diocese.API.Tests.Controllers.CongregationPortal
{
    /// <summary>
    /// Tests for the RC7 controllers of the Congregation portal (<see cref="PortalHouseController"/>, <see cref="PortalMemberController"/>, <see cref="PortalFormationController"/>,
    /// <see cref="PortalAssignmentController"/>, <see cref="PortalAbsenceController"/>, <see cref="PortalWorkController"/>, <see cref="PortalParishController"/>): every class names the
    /// Congregation scheme and no staff feature, the Provincial-only actions (README 10.1: only the Provincial adds, transfers and assigns; works and parishes) carry the access
    /// check, every action has its verb, name and binding, no request carries a scope, and every action calls its service method once with its argument and maps
    /// the status.
    /// </summary>
    public class PortalScreenControllerTests
    {
        private readonly FakePortalScreenService _service = new();

        /// <summary>Gets the RC7 controllers.</summary>
        public static TheoryData<Type> Controllers { get; } = new() { typeof(PortalHouseController), typeof(PortalMemberController), typeof(PortalFormationController), typeof(PortalAssignmentController), typeof(PortalAbsenceController), typeof(PortalWorkController), typeof(PortalParishController) };

        private static readonly Dictionary<string, Type> _expectedVerb = new()
        {
            [nameof(PortalHouseController.GetHouseOptions)] = typeof(HttpGetAttribute),
            [nameof(PortalHouseController.GetHouses)] = typeof(HttpGetAttribute),
            [nameof(PortalHouseController.GetHouse)] = typeof(HttpGetAttribute),
            [nameof(PortalHouseController.SaveHouse)] = typeof(HttpPostAttribute),
            [nameof(PortalHouseController.UpdateHouse)] = typeof(HttpPutAttribute),
            [nameof(PortalHouseController.DeleteHouse)] = typeof(HttpDeleteAttribute),
            [nameof(PortalMemberController.GetMembers)] = typeof(HttpGetAttribute),
            [nameof(PortalMemberController.GetMember)] = typeof(HttpGetAttribute),
            [nameof(PortalMemberController.GetTransferHistory)] = typeof(HttpGetAttribute),
            [nameof(PortalMemberController.SaveMember)] = typeof(HttpPostAttribute),
            [nameof(PortalMemberController.UpdateMember)] = typeof(HttpPutAttribute),
            [nameof(PortalMemberController.TransferMember)] = typeof(HttpPutAttribute),
            [nameof(PortalMemberController.DeleteMember)] = typeof(HttpDeleteAttribute),
            [nameof(PortalFormationController.GetFormation)] = typeof(HttpGetAttribute),
            [nameof(PortalFormationController.GetMemberFormation)] = typeof(HttpGetAttribute),
            [nameof(PortalFormationController.GetFormationStageOptions)] = typeof(HttpGetAttribute),
            [nameof(PortalFormationController.SaveMemberFormation)] = typeof(HttpPostAttribute),
            [nameof(PortalFormationController.DeleteMemberFormation)] = typeof(HttpDeleteAttribute),
            [nameof(PortalAssignmentController.GetAssignments)] = typeof(HttpGetAttribute),
            [nameof(PortalAssignmentController.GetAssignment)] = typeof(HttpGetAttribute),
            [nameof(PortalAssignmentController.GetTargetOptions)] = typeof(HttpGetAttribute),
            [nameof(PortalAssignmentController.SaveAssignment)] = typeof(HttpPostAttribute),
            [nameof(PortalAssignmentController.UpdateAssignment)] = typeof(HttpPutAttribute),
            [nameof(PortalAssignmentController.EndAssignment)] = typeof(HttpPutAttribute),
            [nameof(PortalAssignmentController.DeleteAssignment)] = typeof(HttpDeleteAttribute),
            [nameof(PortalAbsenceController.GetAbsences)] = typeof(HttpGetAttribute),
            [nameof(PortalAbsenceController.GetAbsence)] = typeof(HttpGetAttribute),
            [nameof(PortalAbsenceController.GetAbsenceOptions)] = typeof(HttpGetAttribute),
            [nameof(PortalAbsenceController.SaveAbsence)] = typeof(HttpPostAttribute),
            [nameof(PortalAbsenceController.UpdateAbsence)] = typeof(HttpPutAttribute),
            [nameof(PortalAbsenceController.RecordReturn)] = typeof(HttpPutAttribute),
            [nameof(PortalAbsenceController.DeleteAbsence)] = typeof(HttpDeleteAttribute),
            [nameof(PortalWorkController.GetWorks)] = typeof(HttpGetAttribute),
            [nameof(PortalWorkController.GetWork)] = typeof(HttpGetAttribute),
            [nameof(PortalWorkController.GetWorkOptions)] = typeof(HttpGetAttribute),
            [nameof(PortalWorkController.SaveWork)] = typeof(HttpPostAttribute),
            [nameof(PortalWorkController.UpdateWork)] = typeof(HttpPutAttribute),
            [nameof(PortalWorkController.DeleteWork)] = typeof(HttpDeleteAttribute),
            [nameof(PortalParishController.GetParishes)] = typeof(HttpGetAttribute),
            [nameof(PortalParishController.ProposeParish)] = typeof(HttpPostAttribute)
        };

        private static readonly string[] _provincialActions =
        [
            nameof(PortalHouseController.SaveHouse),
            nameof(PortalHouseController.DeleteHouse),
            nameof(PortalMemberController.SaveMember),
            nameof(PortalMemberController.TransferMember),
            nameof(PortalMemberController.DeleteMember),
            nameof(PortalAssignmentController.GetTargetOptions),
            nameof(PortalAssignmentController.SaveAssignment),
            nameof(PortalAssignmentController.UpdateAssignment),
            nameof(PortalAssignmentController.EndAssignment),
            nameof(PortalAssignmentController.DeleteAssignment)
        ];

        private static MethodInfo[] ActionsOf(Type controller)
        {
            return controller.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly);
        }

        private ControllerBase Create(Type controller)
        {
            var instance = (ControllerBase)Activator.CreateInstance(controller, _service)!;
            instance.ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() };
            return instance;
        }

        [Theory]
        [MemberData(nameof(Controllers))]
        public void Class_NamesTheCongregationSchemeAndTheAccessCheck(Type controller)
        {
            ArgumentNullException.ThrowIfNull(controller);
            var authorize = controller.GetCustomAttribute<AuthorizeAttribute>();
            var access = controller.GetCustomAttribute<CongregationAccessAttribute>();
            bool provincialOnly = controller == typeof(PortalWorkController) || controller == typeof(PortalParishController);

            Assert.NotNull(authorize);
            Assert.Equal(CongregationAuthentication.Scheme, authorize.AuthenticationSchemes);
            Assert.Null(controller.GetCustomAttribute<FeatureAccessAttribute>());
            Assert.Null(controller.GetCustomAttribute<AllowAnonymousAttribute>());
            Assert.NotNull(access);
            Assert.Equal(provincialOnly ? CongregationPortalRole.Provincial : null, access.Role);
        }

        [Theory]
        [MemberData(nameof(Controllers))]
        public void Actions_HaveTheirVerbNameBindingAndAccess(Type controller)
        {
            ArgumentNullException.ThrowIfNull(controller);
            foreach (var action in ActionsOf(controller))
            {
                Assert.True(_expectedVerb.ContainsKey(action.Name), action.Name);
                Assert.Single(action.GetCustomAttributes(_expectedVerb[action.Name], false));
                Assert.Equal(action.Name, action.GetCustomAttribute<ActionNameAttribute>()!.Name);
                Assert.Null(action.GetCustomAttribute<AllowAnonymousAttribute>());
                var actionAccess = action.GetCustomAttribute<CongregationAccessAttribute>();
                Assert.Equal(_provincialActions.Contains(action.Name), actionAccess is not null);
                if (actionAccess is not null)
                {
                    Assert.Equal(CongregationPortalRole.Provincial, actionAccess.Role);
                }

                bool body = _expectedVerb[action.Name] == typeof(HttpPostAttribute) || _expectedVerb[action.Name] == typeof(HttpPutAttribute);
                foreach (var parameter in action.GetParameters())
                {
                    Assert.Equal(body, parameter.GetCustomAttribute<FromBodyAttribute>() is not null);
                    Assert.Equal(!body, parameter.GetCustomAttribute<FromQueryAttribute>() is not null);
                }
            }
        }

        [Fact]
        public void EveryExpectedAction_Exists()
        {
            Type[] controllers = [typeof(PortalHouseController), typeof(PortalMemberController), typeof(PortalFormationController), typeof(PortalAssignmentController), typeof(PortalAbsenceController), typeof(PortalWorkController), typeof(PortalParishController)];
            string[] actions = controllers.SelectMany(ActionsOf).Select(action => action.Name).ToArray();

            Assert.Equal(_expectedVerb.Keys.OrderBy(name => name, StringComparer.Ordinal), actions.OrderBy(name => name, StringComparer.Ordinal));
        }

        [Theory]
        [MemberData(nameof(Controllers))]
        public async Task Actions_CallTheirServiceMethodOnceWithTheArgument(Type controller)
        {
            ArgumentNullException.ThrowIfNull(controller);
            foreach (var action in ActionsOf(controller))
            {
                _service.Calls.Clear();
                object?[] arguments = [.. action.GetParameters().Select(parameter => parameter.ParameterType == typeof(int) ? 5 : Activator.CreateInstance(parameter.ParameterType))];

                var result = await (Task<IActionResult>)action.Invoke(Create(controller), arguments)!;

                Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
                Assert.Single(_service.Calls);
                if (arguments.Length == 1)
                {
                    Assert.Equal(arguments[0], _service.LastArgument);
                }
            }
        }

        [Theory]
        [InlineData(ErrorCodes.Created)]
        [InlineData(ErrorCodes.NotFound)]
        [InlineData(ErrorCodes.Conflict)]
        [InlineData(ErrorCodes.UnprocessableEntity)]
        public async Task Actions_MapTheServiceStatus(int status)
        {
            _service.Answer = new ResultArgs { StatusCode = status, StatusMessage = ErrorMessages.Success };

            var save = await (Create(typeof(PortalMemberController)) as PortalMemberController)!.SaveMember(new PortalMemberDTO());
            var transfer = await (Create(typeof(PortalMemberController)) as PortalMemberController)!.TransferMember(new PortalMemberTransferDTO());
            var propose = await (Create(typeof(PortalParishController)) as PortalParishController)!.ProposeParish(new PortalParishProposeDTO());

            Assert.Equal(status, ActionResults.StatusOf(save));
            Assert.Equal(status, ActionResults.StatusOf(transfer));
            Assert.Equal(status, ActionResults.StatusOf(propose));
        }

        [Fact]
        public void Requests_DoNotCarryAScopeOrAnAuditColumn()
        {
            Type[] requests =
            [
                typeof(PortalHouseQueryDTO), typeof(PortalMemberQueryDTO), typeof(PortalMemberDTO), typeof(PortalMemberUpdateDTO), typeof(PortalMemberTransferDTO), typeof(PortalFormationQueryDTO),
                typeof(PortalFormationRowDTO), typeof(PortalAssignmentQueryDTO), typeof(PortalAbsenceQueryDTO), typeof(PortalAbsenceOptionQueryDTO), typeof(PortalWorkQueryDTO),
                typeof(PortalWorkOptionQueryDTO), typeof(PortalParishQueryDTO), typeof(PortalParishProposeDTO)
            ];
            foreach (var type in requests)
            {
                string[] names = [.. type.GetProperties().Select(property => property.Name)];

                Assert.DoesNotContain("CongregationId", names);
                Assert.DoesNotContain("ProvinceId", names);
                Assert.DoesNotContain("PortalRole", names);
                Assert.DoesNotContain("DioceseId", names);
                Assert.DoesNotContain("CongregationType", names);
                Assert.DoesNotContain("CreatedBy", names);
                Assert.DoesNotContain("UpdatedBy", names);
                if (type != typeof(PortalAssignmentQueryDTO) && type != typeof(PortalParishQueryDTO))
                {
                    Assert.DoesNotContain("ApprovalStatus", names);
                }
            }
        }
    }
}
