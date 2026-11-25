namespace CatholicConnect.Diocese.API.Tests.Controllers.Congregation
{
    /// <summary>
    /// Tests for <see cref="MenCongregationHouseController"/> and <see cref="WomenCongregationHouseController"/> over <see cref="CongregationHouseControllerBase"/>: each
    /// class is protected by the token and its own menu feature, the actions carry their verbs and no action-level feature, the writes read a JSON body, and each action
    /// calls its shared service method once with the controller's type and maps the status of the ResultArgs.
    /// </summary>
    public class CongregationHouseControllerTests
    {
        private readonly FakeCongregationHouseService _service = new();

        /// <summary>Gets the two controllers with their type.</summary>
        public static TheoryData<string, CongregationType> Controllers { get; } = new() { { nameof(MenCongregationHouseController), CongregationType.Men }, { nameof(WomenCongregationHouseController), CongregationType.Women } };

        private CongregationHouseControllerBase Controller(string name)
        {
            CongregationHouseControllerBase controller = name == nameof(MenCongregationHouseController) ? new MenCongregationHouseController(_service) : new WomenCongregationHouseController(_service);
            controller.ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() };
            return controller;
        }

        [Fact]
        public void Classes_RequireATokenAndTheirOwnFeature()
        {
            Assert.NotNull(typeof(MenCongregationHouseController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.NotNull(typeof(WomenCongregationHouseController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.Equal(DioceseFeature.ReligiousMenCongregations, typeof(MenCongregationHouseController).GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
            Assert.Equal(DioceseFeature.ReligiousWomenCongregations, typeof(WomenCongregationHouseController).GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
            Assert.Null(typeof(CongregationHouseControllerBase).GetCustomAttribute<FeatureAccessAttribute>());
        }

        [Fact]
        public void Actions_CarryTheirVerbsBodiesAndNoActionLevelFeature()
        {
            var type = typeof(CongregationHouseControllerBase);
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(type, nameof(CongregationHouseControllerBase.GetHouses)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(type, nameof(CongregationHouseControllerBase.GetHouse)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(type, nameof(CongregationHouseControllerBase.GetHouseOptions)));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(type, nameof(CongregationHouseControllerBase.SaveHouse)));
            Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(type, nameof(CongregationHouseControllerBase.UpdateHouse)));
            Assert.Single(ActionResults.AttributesOf<HttpDeleteAttribute>(type, nameof(CongregationHouseControllerBase.DeleteHouse)));
            Assert.NotNull(type.GetMethod(nameof(CongregationHouseControllerBase.SaveHouse))!.GetParameters().Single().GetCustomAttribute<FromBodyAttribute>());
            Assert.NotNull(type.GetMethod(nameof(CongregationHouseControllerBase.UpdateHouse))!.GetParameters().Single().GetCustomAttribute<FromBodyAttribute>());
            foreach (var method in type.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly))
            {
                Assert.Null(method.GetCustomAttribute<FeatureAccessAttribute>());
            }
        }

        [Theory]
        [MemberData(nameof(Controllers))]
        public async Task GetHouses_PassesTheTypeAndQuery(string name, CongregationType type)
        {
            var query = new CongregationHouseQueryDTO { PresenceId = 3 };

            var result = await Controller(name).GetHouses(query);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ICongregationHouseService.GetListAsync)], _service.Calls);
            Assert.Equal(type, _service.LastKind);
            Assert.Same(query, _service.LastArgument);
        }

        [Theory]
        [MemberData(nameof(Controllers))]
        public async Task GetHouse_NotFound_Returns404(string name, CongregationType type)
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await Controller(name).GetHouse(4);

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ICongregationHouseService.GetByIdAsync)], _service.Calls);
            Assert.Equal(type, _service.LastKind);
            Assert.Equal(4, _service.LastArgument);
        }

        [Theory]
        [MemberData(nameof(Controllers))]
        public async Task GetHouseOptions_PassesThePresence(string name, CongregationType type)
        {
            var result = await Controller(name).GetHouseOptions(3);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ICongregationHouseService.GetOptionsAsync)], _service.Calls);
            Assert.Equal(type, _service.LastKind);
            Assert.Equal(3, _service.LastArgument);
        }

        [Theory]
        [MemberData(nameof(Controllers))]
        public async Task SaveHouse_Created_Returns201(string name, CongregationType type)
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Created, StatusMessage = ErrorMessages.SavedSuccessfully, ResultData = 9 };
            var input = new CongregationHouseDTO { PresenceId = 3, Name = "St Joseph", HouseTypeId = 1 };

            var result = await Controller(name).SaveHouse(input);

            Assert.Equal(StatusCodes.Status201Created, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ICongregationHouseService.AddAsync)], _service.Calls);
            Assert.Equal(type, _service.LastKind);
            Assert.Same(input, _service.LastArgument);
        }

        [Fact]
        public async Task SaveHouse_Conflict_Returns409()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Conflict, StatusMessage = DPCommonMessages.HouseNameExists };

            var result = await Controller(nameof(MenCongregationHouseController)).SaveHouse(new CongregationHouseDTO());

            Assert.Equal(StatusCodes.Status409Conflict, ActionResults.StatusOf(result));
        }

        [Theory]
        [MemberData(nameof(Controllers))]
        public async Task UpdateHouse_PassesTheTypeAndForm(string name, CongregationType type)
        {
            var input = new CongregationHouseUpdateDTO { Id = 4, Name = "St Joseph", HouseTypeId = 1 };

            var result = await Controller(name).UpdateHouse(input);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ICongregationHouseService.UpdateAsync)], _service.Calls);
            Assert.Equal(type, _service.LastKind);
            Assert.Same(input, _service.LastArgument);
        }

        [Theory]
        [MemberData(nameof(Controllers))]
        public async Task DeleteHouse_PassesTheTypeAndIdentifier(string name, CongregationType type)
        {
            var result = await Controller(name).DeleteHouse(4);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ICongregationHouseService.DeleteAsync)], _service.Calls);
            Assert.Equal(type, _service.LastKind);
            Assert.Equal(4, _service.LastArgument);
        }
    }
}
