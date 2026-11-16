namespace CatholicConnect.Diocese.API.Tests.Controllers.Activity
{
    /// <summary>
    /// Tests for the five activity controllers (one per owner kind, sharing the actions of <see cref="ActivityControllerBase"/>): each is guarded by the feature of its own owner, each action
    /// has its verb, passes the controller's owner kind and the bound value to the service and maps the status of the ResultArgs to the HTTP answer.
    /// </summary>
    public class ActivityControllerTests
    {
        private readonly FakeActivityService _service = new();

        /// <summary>Gets the name of every activity controller.</summary>
        public static TheoryData<string> Names { get; } = ["Association", "Council", "Commission", "Community", "Program"];

        private static ActivityControllerBase Create(string name, IActivityService service)
        {
            return name switch
            {
                "Association" => new AssociationActivityController(service),
                "Council" => new CouncilActivityController(service),
                "Commission" => new CommissionActivityController(service),
                "Community" => new CommunityActivityController(service),
                _ => new ProgramActivityController(service)
            };
        }

        private static (DioceseFeature Feature, ActivityOwnerKind Kind) Expected(string name)
        {
            return name switch
            {
                "Association" => (DioceseFeature.Associations, ActivityOwnerKind.Association),
                "Council" => (DioceseFeature.Council, ActivityOwnerKind.Council),
                "Commission" => (DioceseFeature.Commissions, ActivityOwnerKind.Commission),
                "Community" => (DioceseFeature.Communities, ActivityOwnerKind.Community),
                _ => (DioceseFeature.Programs, ActivityOwnerKind.Program)
            };
        }

        [Theory]
        [MemberData(nameof(Names))]
        public void Controller_RequiresATokenAndTheFeatureOfItsOwner(string name)
        {
            var type = Create(name, _service).GetType();

            Assert.NotNull(type.GetCustomAttribute<AuthorizeAttribute>());
            Assert.Equal(Expected(name).Feature, type.GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
            Assert.True(typeof(ActivityControllerBase).IsAssignableFrom(type));
        }

        [Theory]
        [InlineData(nameof(ActivityControllerBase.GetActivities), typeof(HttpGetAttribute))]
        [InlineData(nameof(ActivityControllerBase.GetActivity), typeof(HttpGetAttribute))]
        [InlineData(nameof(ActivityControllerBase.GetActivityOptions), typeof(HttpGetAttribute))]
        [InlineData(nameof(ActivityControllerBase.SaveActivity), typeof(HttpPostAttribute))]
        [InlineData(nameof(ActivityControllerBase.UpdateActivity), typeof(HttpPutAttribute))]
        [InlineData(nameof(ActivityControllerBase.DeleteActivity), typeof(HttpDeleteAttribute))]
        public void Action_HasItsVerb(string action, Type verb)
        {
            Assert.Contains(typeof(ActivityControllerBase).GetMethod(action)!.GetCustomAttributes(), attribute => attribute.GetType() == verb);
        }

        [Fact]
        public void Base_PublicActionsAreExactlyTheSixActivityActions()
        {
            string[] actions = [.. typeof(ActivityControllerBase).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Select(method => method.Name)];

            Assert.Equal([nameof(ActivityControllerBase.DeleteActivity), nameof(ActivityControllerBase.GetActivities), nameof(ActivityControllerBase.GetActivity), nameof(ActivityControllerBase.GetActivityOptions), nameof(ActivityControllerBase.SaveActivity), nameof(ActivityControllerBase.UpdateActivity)], actions.Order());
        }

        [Fact]
        public void Base_IsAbstractAndCarriesNoFeatureOfItsOwn()
        {
            Assert.True(typeof(ActivityControllerBase).IsAbstract);
            Assert.Null(typeof(ActivityControllerBase).GetCustomAttribute<FeatureAccessAttribute>());
        }

        [Theory]
        [MemberData(nameof(Names))]
        public async Task GetActivities_PassesTheOwnerKindAndTheQuery(string name)
        {
            var query = new ActivityQueryDTO { OwnerId = 7, PageNumber = 2 };

            var result = await Create(name, _service).GetActivities(query);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IActivityService.GetActivityListAsync)], _service.Calls);
            Assert.Same(query, _service.LastArgument);
            Assert.Equal(Expected(name).Kind, _service.LastKind);
        }

        [Theory]
        [MemberData(nameof(Names))]
        public async Task GetActivity_PassesTheOwnerKindAndTheId(string name)
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await Create(name, _service).GetActivity(5);

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
            Assert.Equal(5, _service.LastArgument);
            Assert.Equal(Expected(name).Kind, _service.LastKind);
        }

        [Theory]
        [MemberData(nameof(Names))]
        public async Task GetActivityOptions_PassesTheOwnerKindAndTheQuery(string name)
        {
            var query = new ActivityPersonQueryDTO { OwnerId = 3 };

            var result = await Create(name, _service).GetActivityOptions(query);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IActivityService.GetActivityOptionsAsync)], _service.Calls);
            Assert.Same(query, _service.LastArgument);
            Assert.Equal(Expected(name).Kind, _service.LastKind);
        }

        [Theory]
        [MemberData(nameof(Names))]
        public async Task SaveActivity_ServiceAnswersCreated_Returns201WithTheOwnerKind(string name)
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Created, StatusMessage = ErrorMessages.SavedSuccessfully, ResultData = 9 };
            var input = new ActivityDTO { OwnerId = 4 };

            var result = await Create(name, _service).SaveActivity(input);

            Assert.Equal(StatusCodes.Status201Created, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IActivityService.AddActivityAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
            Assert.Equal(Expected(name).Kind, _service.LastKind);
        }

        [Theory]
        [InlineData(ErrorCodes.Conflict, StatusCodes.Status409Conflict)]
        [InlineData(ErrorCodes.UnprocessableEntity, StatusCodes.Status422UnprocessableEntity)]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        public async Task SaveActivity_ServiceRefuses_ReturnsTheMatchingStatus(int serviceStatus, int httpStatus)
        {
            _service.Answer = new ResultArgs { StatusCode = serviceStatus, StatusMessage = ErrorMessages.SaveFailed };

            var result = await new CouncilActivityController(_service).SaveActivity(new ActivityDTO());

            Assert.Equal(httpStatus, ActionResults.StatusOf(result));
        }

        [Theory]
        [MemberData(nameof(Names))]
        public async Task UpdateActivity_ServiceSucceeds_ReturnsOkWithTheOwnerKind(string name)
        {
            var input = new ActivityUpdateDTO { Id = 5 };

            var result = await Create(name, _service).UpdateActivity(input);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IActivityService.UpdateActivityAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
            Assert.Equal(Expected(name).Kind, _service.LastKind);
        }

        [Theory]
        [MemberData(nameof(Names))]
        public async Task DeleteActivity_ServiceSucceeds_ReturnsOkWithTheOwnerKind(string name)
        {
            var result = await Create(name, _service).DeleteActivity(5);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IActivityService.DeleteActivityAsync)], _service.Calls);
            Assert.Equal(5, _service.LastArgument);
            Assert.Equal(Expected(name).Kind, _service.LastKind);
        }
    }
}
