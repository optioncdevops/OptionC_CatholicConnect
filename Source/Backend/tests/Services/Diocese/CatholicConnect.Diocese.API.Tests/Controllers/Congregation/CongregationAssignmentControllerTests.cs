namespace CatholicConnect.Diocese.API.Tests.Controllers.Congregation
{
    /// <summary>
    /// Tests for <see cref="MenCongregationAssignmentController"/> and <see cref="WomenCongregationAssignmentController"/> over
    /// <see cref="CongregationAssignmentControllerBase"/>: each class is protected by the token and its own menu feature, the actions carry their verbs and no action-level
    /// feature, the writes read a JSON body, and each action calls its shared service method once with the controller's type and maps the status.
    /// </summary>
    public class CongregationAssignmentControllerTests
    {
        private readonly FakeCongregationAssignmentService _service = new();

        /// <summary>Gets the two controllers with their type.</summary>
        public static TheoryData<string, CongregationType> Controllers { get; } = new() { { nameof(MenCongregationAssignmentController), CongregationType.Men }, { nameof(WomenCongregationAssignmentController), CongregationType.Women } };

        private CongregationAssignmentControllerBase Controller(string name)
        {
            CongregationAssignmentControllerBase controller = name == nameof(MenCongregationAssignmentController) ? new MenCongregationAssignmentController(_service) : new WomenCongregationAssignmentController(_service);
            controller.ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() };
            return controller;
        }

        [Fact]
        public void Classes_RequireATokenAndTheirOwnFeature()
        {
            Assert.NotNull(typeof(MenCongregationAssignmentController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.NotNull(typeof(WomenCongregationAssignmentController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.Equal(DioceseFeature.ReligiousMenCongregations, typeof(MenCongregationAssignmentController).GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
            Assert.Equal(DioceseFeature.ReligiousWomenCongregations, typeof(WomenCongregationAssignmentController).GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
            Assert.Null(typeof(CongregationAssignmentControllerBase).GetCustomAttribute<FeatureAccessAttribute>());
        }

        [Fact]
        public void Actions_CarryTheirVerbsBodiesAndNoActionLevelFeature()
        {
            var type = typeof(CongregationAssignmentControllerBase);
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(type, nameof(CongregationAssignmentControllerBase.GetAssignments)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(type, nameof(CongregationAssignmentControllerBase.GetAssignment)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(type, nameof(CongregationAssignmentControllerBase.GetTargetOptions)));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(type, nameof(CongregationAssignmentControllerBase.SaveAssignment)));
            Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(type, nameof(CongregationAssignmentControllerBase.UpdateAssignment)));
            Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(type, nameof(CongregationAssignmentControllerBase.EndAssignment)));
            Assert.Single(ActionResults.AttributesOf<HttpDeleteAttribute>(type, nameof(CongregationAssignmentControllerBase.DeleteAssignment)));
            foreach (string action in new[] { nameof(CongregationAssignmentControllerBase.SaveAssignment), nameof(CongregationAssignmentControllerBase.UpdateAssignment), nameof(CongregationAssignmentControllerBase.EndAssignment) })
            {
                Assert.NotNull(type.GetMethod(action)!.GetParameters().Single().GetCustomAttribute<FromBodyAttribute>());
            }

            foreach (var method in type.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly))
            {
                Assert.Null(method.GetCustomAttribute<FeatureAccessAttribute>());
            }
        }

        [Theory]
        [MemberData(nameof(Controllers))]
        public async Task GetAssignments_PassesTheTypeAndQuery(string name, CongregationType type)
        {
            var query = new CongregationAssignmentQueryDTO { PresenceId = 3, Status = 1 };

            var result = await Controller(name).GetAssignments(query);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ICongregationAssignmentService.GetListAsync)], _service.Calls);
            Assert.Equal(type, _service.LastKind);
            Assert.Same(query, _service.LastArgument);
        }

        [Theory]
        [MemberData(nameof(Controllers))]
        public async Task GetAssignment_PassesTheTypeAndIdentifier(string name, CongregationType type)
        {
            var result = await Controller(name).GetAssignment(5);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ICongregationAssignmentService.GetByIdAsync)], _service.Calls);
            Assert.Equal(type, _service.LastKind);
            Assert.Equal(5, _service.LastArgument);
        }

        [Fact]
        public async Task GetAssignment_NotFound_Returns404()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await Controller(nameof(WomenCongregationAssignmentController)).GetAssignment(5);

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
        }

        [Theory]
        [MemberData(nameof(Controllers))]
        public async Task GetTargetOptions_PassesTheTypeAndQuery(string name, CongregationType type)
        {
            var query = new CongregationAssignmentTargetQueryDTO { PresenceId = 3, AssignmentKind = 4, Search = "St" };

            var result = await Controller(name).GetTargetOptions(query);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ICongregationAssignmentService.GetTargetOptionsAsync)], _service.Calls);
            Assert.Equal(type, _service.LastKind);
            Assert.Same(query, _service.LastArgument);
        }

        [Theory]
        [MemberData(nameof(Controllers))]
        public async Task GetJobRoleOptions_PassesTheTypeAndQuery(string name, CongregationType type)
        {
            var query = new CongregationAssignmentJobRoleQueryDTO { PresenceId = 3, InstitutionId = 2 };

            var result = await Controller(name).GetJobRoleOptions(query);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ICongregationAssignmentService.GetJobRoleOptionsAsync)], _service.Calls);
            Assert.Equal(type, _service.LastKind);
            Assert.Same(query, _service.LastArgument);
        }

        [Theory]
        [MemberData(nameof(Controllers))]
        public async Task SaveAssignment_Created_Returns201(string name, CongregationType type)
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Created, StatusMessage = ErrorMessages.SavedSuccessfully, ResultData = 9 };
            var input = new CongregationAssignmentDTO { MemberId = 4, AssignmentKind = 1, HouseId = 9, RoleId = 1 };

            var result = await Controller(name).SaveAssignment(input);

            Assert.Equal(StatusCodes.Status201Created, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ICongregationAssignmentService.AddAsync)], _service.Calls);
            Assert.Equal(type, _service.LastKind);
            Assert.Same(input, _service.LastArgument);
        }

        [Fact]
        public async Task SaveAssignment_ResidenceExists_Returns409()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Conflict, StatusMessage = DPCommonMessages.ResidenceExists };

            var result = await Controller(nameof(MenCongregationAssignmentController)).SaveAssignment(new CongregationAssignmentDTO { MemberId = 4 });

            Assert.Equal(StatusCodes.Status409Conflict, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task SaveAssignment_InstitutionOfAnotherDiocese_Returns422()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.UnprocessableEntity, StatusMessage = DPCommonMessages.AssignmentPlaceInvalid };

            var result = await Controller(nameof(WomenCongregationAssignmentController)).SaveAssignment(new CongregationAssignmentDTO { AssignmentKind = 2, InstitutionId = 3, InstitutionJobRoleId = 11 });

            Assert.Equal(StatusCodes.Status422UnprocessableEntity, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task SaveAssignment_JobRoleAlreadyHeld_Returns409()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Conflict, StatusMessage = DPCommonMessages.AssignmentStaffExists };

            var result = await Controller(nameof(MenCongregationAssignmentController)).SaveAssignment(new CongregationAssignmentDTO { AssignmentKind = 2, InstitutionId = 3, InstitutionJobRoleId = 11 });

            Assert.Equal(StatusCodes.Status409Conflict, ActionResults.StatusOf(result));
        }

        [Theory]
        [MemberData(nameof(Controllers))]
        public async Task UpdateAssignment_PassesTheTypeAndForm(string name, CongregationType type)
        {
            var input = new CongregationAssignmentUpdateDTO { Id = 5, AssignmentKind = 4 };

            var result = await Controller(name).UpdateAssignment(input);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ICongregationAssignmentService.UpdateAsync)], _service.Calls);
            Assert.Equal(type, _service.LastKind);
            Assert.Same(input, _service.LastArgument);
        }

        [Theory]
        [MemberData(nameof(Controllers))]
        public async Task EndAssignment_PassesTheTypeAndForm(string name, CongregationType type)
        {
            var input = new CongregationAssignmentEndDTO { Id = 5, EndDate = DateTime.UtcNow.Date };

            var result = await Controller(name).EndAssignment(input);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ICongregationAssignmentService.EndAsync)], _service.Calls);
            Assert.Equal(type, _service.LastKind);
            Assert.Same(input, _service.LastArgument);
        }

        [Fact]
        public async Task EndAssignment_AlreadyEnded_Returns409()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Conflict, StatusMessage = DPCommonMessages.AssignmentAlreadyEnded };

            var result = await Controller(nameof(MenCongregationAssignmentController)).EndAssignment(new CongregationAssignmentEndDTO { Id = 5 });

            Assert.Equal(StatusCodes.Status409Conflict, ActionResults.StatusOf(result));
        }

        [Theory]
        [MemberData(nameof(Controllers))]
        public async Task DeleteAssignment_PassesTheTypeAndIdentifier(string name, CongregationType type)
        {
            var result = await Controller(name).DeleteAssignment(5);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ICongregationAssignmentService.DeleteAsync)], _service.Calls);
            Assert.Equal(type, _service.LastKind);
            Assert.Equal(5, _service.LastArgument);
        }
    }
}
