namespace CatholicConnect.Congregation.API.Tests.Controllers
{
    /// <summary>
    /// Tests for the RC7 controllers of the Congregation portal (<see cref="HouseController"/>, <see cref="MemberController"/>, <see cref="FormationController"/>,
    /// <see cref="AssignmentController"/>, <see cref="AbsenceController"/>, <see cref="WorkController"/>, <see cref="ParishController"/>): every class names its menu
    /// feature (Congregation.ModuleFeature), the Provincial-only actions (README 10.1: only the Provincial adds, transfers and assigns; works and parishes) carry the access
    /// check, every action has its verb, name and binding, no request carries a scope, and every action calls its service method once with its argument and maps
    /// the status.
    /// </summary>
    public class ScreenControllerTests
    {
        private readonly FakePortalScreenService _service = new();

        /// <summary>Gets the RC7 controllers.</summary>
        public static TheoryData<Type> Controllers { get; } = new() { typeof(HouseController), typeof(MemberController), typeof(FormationController), typeof(AssignmentController), typeof(AbsenceController), typeof(WorkController), typeof(ParishController) };

        private static readonly Dictionary<string, Type> _expectedVerb = new()
        {
            [nameof(HouseController.GetHouseOptions)] = typeof(HttpGetAttribute),
            [nameof(HouseController.GetHouses)] = typeof(HttpGetAttribute),
            [nameof(HouseController.GetHouse)] = typeof(HttpGetAttribute),
            [nameof(HouseController.SaveHouse)] = typeof(HttpPostAttribute),
            [nameof(HouseController.UpdateHouse)] = typeof(HttpPutAttribute),
            [nameof(HouseController.DeleteHouse)] = typeof(HttpDeleteAttribute),
            [nameof(MemberController.GetMembers)] = typeof(HttpGetAttribute),
            [nameof(MemberController.GetMember)] = typeof(HttpGetAttribute),
            [nameof(MemberController.GetTransferHistory)] = typeof(HttpGetAttribute),
            [nameof(MemberController.SaveMember)] = typeof(HttpPostAttribute),
            [nameof(MemberController.UpdateMember)] = typeof(HttpPutAttribute),
            [nameof(MemberController.TransferMember)] = typeof(HttpPutAttribute),
            [nameof(MemberController.DeleteMember)] = typeof(HttpDeleteAttribute),
            [nameof(FormationController.GetFormation)] = typeof(HttpGetAttribute),
            [nameof(FormationController.GetMemberFormation)] = typeof(HttpGetAttribute),
            [nameof(FormationController.GetFormationStageOptions)] = typeof(HttpGetAttribute),
            [nameof(FormationController.SaveMemberFormation)] = typeof(HttpPostAttribute),
            [nameof(FormationController.DeleteMemberFormation)] = typeof(HttpDeleteAttribute),
            [nameof(AssignmentController.GetAssignments)] = typeof(HttpGetAttribute),
            [nameof(AssignmentController.GetAssignment)] = typeof(HttpGetAttribute),
            [nameof(AssignmentController.GetTargetOptions)] = typeof(HttpGetAttribute),
            [nameof(AssignmentController.SaveAssignment)] = typeof(HttpPostAttribute),
            [nameof(AssignmentController.UpdateAssignment)] = typeof(HttpPutAttribute),
            [nameof(AssignmentController.EndAssignment)] = typeof(HttpPutAttribute),
            [nameof(AssignmentController.DeleteAssignment)] = typeof(HttpDeleteAttribute),
            [nameof(AbsenceController.GetAbsences)] = typeof(HttpGetAttribute),
            [nameof(AbsenceController.GetAbsence)] = typeof(HttpGetAttribute),
            [nameof(AbsenceController.GetAbsenceOptions)] = typeof(HttpGetAttribute),
            [nameof(AbsenceController.SaveAbsence)] = typeof(HttpPostAttribute),
            [nameof(AbsenceController.UpdateAbsence)] = typeof(HttpPutAttribute),
            [nameof(AbsenceController.RecordReturn)] = typeof(HttpPutAttribute),
            [nameof(AbsenceController.DeleteAbsence)] = typeof(HttpDeleteAttribute),
            [nameof(WorkController.GetWorks)] = typeof(HttpGetAttribute),
            [nameof(WorkController.GetWork)] = typeof(HttpGetAttribute),
            [nameof(WorkController.GetWorkOptions)] = typeof(HttpGetAttribute),
            [nameof(WorkController.SaveWork)] = typeof(HttpPostAttribute),
            [nameof(WorkController.UpdateWork)] = typeof(HttpPutAttribute),
            [nameof(WorkController.DeleteWork)] = typeof(HttpDeleteAttribute),
            [nameof(ParishController.GetParishes)] = typeof(HttpGetAttribute),
            [nameof(ParishController.ProposeParish)] = typeof(HttpPostAttribute)
        };

        private static readonly Dictionary<Type, CongregationFeature> _features = new()
        {
            [typeof(HouseController)] = CongregationFeature.Houses,
            [typeof(MemberController)] = CongregationFeature.Members,
            [typeof(FormationController)] = CongregationFeature.Formation,
            [typeof(AssignmentController)] = CongregationFeature.Assignments,
            [typeof(AbsenceController)] = CongregationFeature.AwayAndAbroad,
            [typeof(WorkController)] = CongregationFeature.Works,
            [typeof(ParishController)] = CongregationFeature.Parishes
        };

        private static readonly string[] _provincialActions =
        [
            nameof(HouseController.SaveHouse),
            nameof(HouseController.DeleteHouse),
            nameof(MemberController.SaveMember),
            nameof(MemberController.TransferMember),
            nameof(MemberController.DeleteMember),
            nameof(AssignmentController.GetTargetOptions),
            nameof(AssignmentController.SaveAssignment),
            nameof(AssignmentController.UpdateAssignment),
            nameof(AssignmentController.EndAssignment),
            nameof(AssignmentController.DeleteAssignment)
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
        public void Class_NamesItsFeatureAndTheDefaultScheme(Type controller)
        {
            ArgumentNullException.ThrowIfNull(controller);
            var authorize = controller.GetCustomAttribute<AuthorizeAttribute>();
            var access = controller.GetCustomAttribute<FeatureAccessAttribute>();
            bool provincialOnly = controller == typeof(WorkController) || controller == typeof(ParishController);

            Assert.NotNull(authorize);
            Assert.Null(authorize.AuthenticationSchemes);
            Assert.Null(controller.GetCustomAttribute<AllowAnonymousAttribute>());
            Assert.NotNull(access);
            Assert.Equal(_features[controller], access.Feature);
            Assert.Equal(provincialOnly, access.ProvincialOnly);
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
                var actionAccess = action.GetCustomAttribute<FeatureAccessAttribute>();
                Assert.Equal(_provincialActions.Contains(action.Name), actionAccess is not null);
                if (actionAccess is not null)
                {
                    Assert.True(actionAccess.ProvincialOnly);
                    Assert.Equal(_features[controller], actionAccess.Feature);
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
            Type[] controllers = [typeof(HouseController), typeof(MemberController), typeof(FormationController), typeof(AssignmentController), typeof(AbsenceController), typeof(WorkController), typeof(ParishController)];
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

            var save = await (Create(typeof(MemberController)) as MemberController)!.SaveMember(new MemberDTO());
            var transfer = await (Create(typeof(MemberController)) as MemberController)!.TransferMember(new MemberTransferDTO());
            var propose = await (Create(typeof(ParishController)) as ParishController)!.ProposeParish(new ParishProposeDTO());

            Assert.Equal(status, ActionResults.StatusOf(save));
            Assert.Equal(status, ActionResults.StatusOf(transfer));
            Assert.Equal(status, ActionResults.StatusOf(propose));
        }

        [Fact]
        public void Requests_DoNotCarryAScopeOrAnAuditColumn()
        {
            Type[] requests =
            [
                typeof(HouseQueryDTO), typeof(MemberQueryDTO), typeof(MemberDTO), typeof(MemberUpdateDTO), typeof(MemberTransferDTO), typeof(FormationQueryDTO),
                typeof(FormationRowDTO), typeof(AssignmentQueryDTO), typeof(AbsenceQueryDTO), typeof(AbsenceOptionQueryDTO), typeof(WorkQueryDTO),
                typeof(WorkOptionQueryDTO), typeof(ParishQueryDTO), typeof(ParishProposeDTO)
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
                if (type != typeof(AssignmentQueryDTO) && type != typeof(ParishQueryDTO))
                {
                    Assert.DoesNotContain("ApprovalStatus", names);
                }
            }
        }
    }
}
