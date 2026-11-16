namespace CatholicConnect.Parish.API.Tests.Controllers.Activity
{
    /// <summary>
    /// Tests for <see cref="ActivityController"/>, <see cref="CouncilActivityController"/>, <see cref="AssociationActivityController"/>,
    /// <see cref="CommunityActivityController"/>, <see cref="BaseCommunityActivityController"/> and <see cref="ProgramActivityController"/> over
    /// <see cref="ActivityControllerBase"/>: each class is protected by the token and the menu feature of its parent page, no action overrides it or is anonymous,
    /// the verbs and bindings are those of the base (and of the calendar), and each action passes the controller's parent kind and the request value to its
    /// service method and maps the status of the ResultArgs to the HTTP answer.
    /// </summary>
    public class ActivityControllerTests
    {
        private static readonly string[] _actions =
        [
            nameof(ActivityControllerBase.GetActivities), nameof(ActivityControllerBase.GetActivity), nameof(ActivityControllerBase.GetActivityOptions),
            nameof(ActivityControllerBase.SaveActivity), nameof(ActivityControllerBase.UpdateActivity), nameof(ActivityControllerBase.DeleteActivity)
        ];

        private static readonly Dictionary<string, (Type Type, ParishFeature Feature, ActivityParentKind Kind, Func<IActivityService, ActivityControllerBase> Create)> _controllers = new()
        {
            [nameof(ActivityController)] = (typeof(ActivityController), ParishFeature.Activities, ActivityParentKind.Church, service => new ActivityController(service)),
            [nameof(CouncilActivityController)] = (typeof(CouncilActivityController), ParishFeature.Councils, ActivityParentKind.Council, service => new CouncilActivityController(service)),
            [nameof(AssociationActivityController)] = (typeof(AssociationActivityController), ParishFeature.Associations, ActivityParentKind.Association, service => new AssociationActivityController(service)),
            [nameof(CommunityActivityController)] = (typeof(CommunityActivityController), ParishFeature.Communities, ActivityParentKind.Community, service => new CommunityActivityController(service)),
            [nameof(BaseCommunityActivityController)] = (typeof(BaseCommunityActivityController), ParishFeature.BaseCommunities, ActivityParentKind.BaseCommunity, service => new BaseCommunityActivityController(service)),
            [nameof(ProgramActivityController)] = (typeof(ProgramActivityController), ParishFeature.Programs, ActivityParentKind.Program, service => new ProgramActivityController(service))
        };

        private readonly FakeActivityService _service = new();

        /// <summary>Gets every action of the base.</summary>
        public static TheoryData<string> Actions { get; } = [.. _actions];

        /// <summary>Gets each controller name with its menu feature.</summary>
        public static TheoryData<string, ParishFeature> Controllers { get; } = Features();

        /// <summary>Gets each controller name with its parent kind.</summary>
        public static TheoryData<string, ActivityParentKind> Kinds { get; } = ParentKinds();

        private static TheoryData<string, ParishFeature> Features()
        {
            var data = new TheoryData<string, ParishFeature>();
            foreach (var entry in _controllers)
            {
                data.Add(entry.Key, entry.Value.Feature);
            }

            return data;
        }

        private static TheoryData<string, ActivityParentKind> ParentKinds()
        {
            var data = new TheoryData<string, ActivityParentKind>();
            foreach (var entry in _controllers)
            {
                data.Add(entry.Key, entry.Value.Kind);
            }

            return data;
        }

        private static T WithContext<T>(T controller) where T : ControllerBase
        {
            controller.ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() };
            return controller;
        }

        private ActivityControllerBase Create(string name)
        {
            return WithContext(_controllers[name].Create(_service));
        }

        [Theory]
        [MemberData(nameof(Controllers))]
        public void Class_RequiresATokenAndItsOwnFeature(string name, ParishFeature feature)
        {
            var controller = _controllers[name].Type;
            Assert.NotNull(controller.GetCustomAttribute<AuthorizeAttribute>());
            Assert.Null(controller.GetCustomAttribute<AllowAnonymousAttribute>());
            Assert.Equal(feature, controller.GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
            Assert.True(typeof(ActivityControllerBase).IsAssignableFrom(controller));
        }

        [Theory]
        [MemberData(nameof(Actions))]
        public void Actions_UseTheClassFeatureAndAreNotAnonymous(string action)
        {
            Assert.Empty(ActionResults.AttributesOf<FeatureAccessAttribute>(typeof(ActivityControllerBase), action));
            Assert.Empty(ActionResults.AttributesOf<AllowAnonymousAttribute>(typeof(ActivityControllerBase), action));
        }

        [Fact]
        public void Calendar_UsesTheClassFeatureIsNotAnonymousAndIsAGetFromTheQuery()
        {
            string action = nameof(ActivityController.GetActivityCalendar);

            Assert.Empty(ActionResults.AttributesOf<FeatureAccessAttribute>(typeof(ActivityController), action));
            Assert.Empty(ActionResults.AttributesOf<AllowAnonymousAttribute>(typeof(ActivityController), action));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(ActivityController), action));
            Assert.NotNull(typeof(ActivityController).GetMethod(action)!.GetParameters().Single().GetCustomAttribute<FromQueryAttribute>());
        }

        [Fact]
        public void Actions_CarryTheirVerbs()
        {
            foreach (string action in _actions.Where(name => name.StartsWith("Get", StringComparison.Ordinal)))
            {
                Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(ActivityControllerBase), action));
            }

            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(typeof(ActivityControllerBase), nameof(ActivityControllerBase.SaveActivity)));
            Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(typeof(ActivityControllerBase), nameof(ActivityControllerBase.UpdateActivity)));
            Assert.Single(ActionResults.AttributesOf<HttpDeleteAttribute>(typeof(ActivityControllerBase), nameof(ActivityControllerBase.DeleteActivity)));
        }

        [Theory]
        [InlineData(nameof(ActivityControllerBase.SaveActivity))]
        [InlineData(nameof(ActivityControllerBase.UpdateActivity))]
        public void Writes_ReadTheirBodiesAsJson(string action)
        {
            Assert.NotNull(typeof(ActivityControllerBase).GetMethod(action)!.GetParameters().Single().GetCustomAttribute<FromBodyAttribute>());
        }

        [Theory]
        [InlineData(nameof(ActivityControllerBase.GetActivities))]
        [InlineData(nameof(ActivityControllerBase.GetActivity))]
        [InlineData(nameof(ActivityControllerBase.GetActivityOptions))]
        [InlineData(nameof(ActivityControllerBase.DeleteActivity))]
        public void ReadsAndDelete_ReadTheQueryString(string action)
        {
            Assert.NotNull(typeof(ActivityControllerBase).GetMethod(action)!.GetParameters().Single().GetCustomAttribute<FromQueryAttribute>());
        }

        [Theory]
        [MemberData(nameof(Kinds))]
        public async Task EveryAction_PassesTheControllerKindAndTheValues(string name, ActivityParentKind kind)
        {
            var controller = Create(name);
            var query = new ActivityQueryDTO { ParentId = 3, Search = "Re" };
            var add = new ActivityDTO { Title = "Retreat", ParentId = 3 };
            var update = new ActivityUpdateDTO { Id = 9, Title = "Retreat" };

            await controller.GetActivities(query);
            Assert.Same(query, _service.LastArgument);
            Assert.Equal(kind, _service.LastKind);
            await controller.GetActivity(5);
            Assert.Equal(5, _service.LastArgument);
            Assert.Equal(kind, _service.LastKind);
            await controller.GetActivityOptions(3);
            Assert.Equal(3, _service.LastArgument);
            Assert.Equal(kind, _service.LastKind);
            await controller.SaveActivity(add);
            Assert.Same(add, _service.LastArgument);
            Assert.Equal(kind, _service.LastKind);
            await controller.UpdateActivity(update);
            Assert.Same(update, _service.LastArgument);
            Assert.Equal(kind, _service.LastKind);
            var result = await controller.DeleteActivity(9);
            Assert.Equal(9, _service.LastArgument);
            Assert.Equal(kind, _service.LastKind);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal(
                [
                    nameof(IActivityService.GetActivitiesAsync), nameof(IActivityService.GetActivityAsync), nameof(IActivityService.GetOptionsAsync),
                    nameof(IActivityService.AddActivityAsync), nameof(IActivityService.UpdateActivityAsync), nameof(IActivityService.DeleteActivityAsync)
                ],
                _service.Calls);
        }

        [Fact]
        public async Task Church_GetActivityOptions_NoParent_PassesNull()
        {
            var result = await Create(nameof(ActivityController)).GetActivityOptions(null);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal(ActivityParentKind.Church, _service.LastKind);
            Assert.Null(_service.LastArgument);
        }

        [Fact]
        public async Task Church_SaveActivity_Created_Returns201WithTheChurchKind()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Created, StatusMessage = ErrorMessages.SavedSuccessfully, ResultData = 14 };
            var input = new ActivityDTO { Title = "Parish Feast" };

            var result = await WithContext(new ActivityController(_service)).SaveActivity(input);

            Assert.Equal(StatusCodes.Status201Created, ActionResults.StatusOf(result));
            Assert.Equal(ActivityParentKind.Church, _service.LastKind);
            Assert.Same(input, _service.LastArgument);
        }

        [Fact]
        public async Task Council_UpdateActivity_Conflict_Returns409WithTheCouncilKind()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Conflict, StatusMessage = ParishMessages.ActivityExists };

            var result = await WithContext(new CouncilActivityController(_service)).UpdateActivity(new ActivityUpdateDTO { Id = 3 });

            Assert.Equal(StatusCodes.Status409Conflict, ActionResults.StatusOf(result));
            Assert.Equal(ActivityParentKind.Council, _service.LastKind);
        }

        [Fact]
        public async Task Program_GetActivityOptions_NotFound_Returns404WithTheProgramKind()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await WithContext(new ProgramActivityController(_service)).GetActivityOptions(8);

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
            Assert.Equal(ActivityParentKind.Program, _service.LastKind);
            Assert.Equal(8, _service.LastArgument);
        }

        [Fact]
        public async Task BaseCommunity_SaveActivity_Unprocessable_Returns422()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.UnprocessableEntity, StatusMessage = ParishMessages.ActivityBeforeEstablishment };

            var result = await WithContext(new BaseCommunityActivityController(_service)).SaveActivity(new ActivityDTO { ParentId = 4 });

            Assert.Equal(StatusCodes.Status422UnprocessableEntity, ActionResults.StatusOf(result));
            Assert.Equal(ActivityParentKind.BaseCommunity, _service.LastKind);
        }

        [Fact]
        public async Task Calendar_PassesTheQueryWithoutAKind()
        {
            var query = new ActivityCalendarQueryDTO { FromDate = new DateTime(2026, 11, 1), ToDate = new DateTime(2026, 11, 30) };

            var result = await WithContext(new ActivityController(_service)).GetActivityCalendar(query);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IActivityService.GetCalendarAsync)], _service.Calls);
            Assert.Null(_service.LastKind);
            Assert.Same(query, _service.LastArgument);
        }
    }
}
