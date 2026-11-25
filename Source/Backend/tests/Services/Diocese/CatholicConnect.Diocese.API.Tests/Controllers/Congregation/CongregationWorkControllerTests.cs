namespace CatholicConnect.Diocese.API.Tests.Controllers.Congregation
{
    /// <summary>
    /// Tests for <see cref="MenCongregationWorkController"/> and <see cref="WomenCongregationWorkController"/> over <see cref="CongregationWorkControllerBase"/>: each
    /// class is protected by the token and its own menu feature, the actions carry their verbs and no action-level feature, the writes read a JSON body, and each action
    /// calls its shared service method once with the controller's type and maps the status of the ResultArgs.
    /// </summary>
    public class CongregationWorkControllerTests
    {
        private readonly FakeCongregationWorkService _service = new();

        /// <summary>Gets the two controllers with their type.</summary>
        public static TheoryData<string, CongregationType> Controllers { get; } = new() { { nameof(MenCongregationWorkController), CongregationType.Men }, { nameof(WomenCongregationWorkController), CongregationType.Women } };

        private CongregationWorkControllerBase Controller(string name)
        {
            CongregationWorkControllerBase controller = name == nameof(MenCongregationWorkController) ? new MenCongregationWorkController(_service) : new WomenCongregationWorkController(_service);
            controller.ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() };
            return controller;
        }

        [Fact]
        public void Classes_RequireATokenAndTheirOwnFeature()
        {
            Assert.NotNull(typeof(MenCongregationWorkController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.NotNull(typeof(WomenCongregationWorkController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.Equal(DioceseFeature.ReligiousMenCongregations, typeof(MenCongregationWorkController).GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
            Assert.Equal(DioceseFeature.ReligiousWomenCongregations, typeof(WomenCongregationWorkController).GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
            Assert.Null(typeof(CongregationWorkControllerBase).GetCustomAttribute<FeatureAccessAttribute>());
        }

        [Fact]
        public void Actions_CarryTheirVerbsBodiesAndNoActionLevelFeature()
        {
            var type = typeof(CongregationWorkControllerBase);
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(type, nameof(CongregationWorkControllerBase.GetWorks)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(type, nameof(CongregationWorkControllerBase.GetWork)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(type, nameof(CongregationWorkControllerBase.GetWorkOptions)));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(type, nameof(CongregationWorkControllerBase.SaveWork)));
            Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(type, nameof(CongregationWorkControllerBase.UpdateWork)));
            Assert.Single(ActionResults.AttributesOf<HttpDeleteAttribute>(type, nameof(CongregationWorkControllerBase.DeleteWork)));
            Assert.NotNull(type.GetMethod(nameof(CongregationWorkControllerBase.SaveWork))!.GetParameters().Single().GetCustomAttribute<FromBodyAttribute>());
            Assert.NotNull(type.GetMethod(nameof(CongregationWorkControllerBase.UpdateWork))!.GetParameters().Single().GetCustomAttribute<FromBodyAttribute>());
            foreach (var method in type.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly))
            {
                Assert.Null(method.GetCustomAttribute<FeatureAccessAttribute>());
            }
        }

        [Theory]
        [MemberData(nameof(Controllers))]
        public async Task GetWorks_PassesTheTypeAndQuery(string name, CongregationType type)
        {
            var query = new CongregationWorkQueryDTO { PresenceId = 3 };

            var result = await Controller(name).GetWorks(query);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ICongregationWorkService.GetListAsync)], _service.Calls);
            Assert.Equal(type, _service.LastKind);
            Assert.Same(query, _service.LastArgument);
        }

        [Theory]
        [MemberData(nameof(Controllers))]
        public async Task GetWork_NotFound_Returns404(string name, CongregationType type)
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await Controller(name).GetWork(4);

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ICongregationWorkService.GetByIdAsync)], _service.Calls);
            Assert.Equal(type, _service.LastKind);
            Assert.Equal(4, _service.LastArgument);
        }

        [Theory]
        [MemberData(nameof(Controllers))]
        public async Task GetWorkOptions_PassesTheSearch(string name, CongregationType type)
        {
            var query = new CongregationWorkOptionsQueryDTO { Search = "St" };

            var result = await Controller(name).GetWorkOptions(query);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ICongregationWorkService.GetOptionsAsync)], _service.Calls);
            Assert.Equal(type, _service.LastKind);
            Assert.Same(query, _service.LastArgument);
        }

        [Theory]
        [MemberData(nameof(Controllers))]
        public async Task SaveWork_Created_Returns201(string name, CongregationType type)
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Created, StatusMessage = ErrorMessages.SavedSuccessfully, ResultData = 9 };
            var input = new CongregationWorkDTO { PresenceId = 3, Name = "St Joseph", WorkTypeId = 1 };

            var result = await Controller(name).SaveWork(input);

            Assert.Equal(StatusCodes.Status201Created, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ICongregationWorkService.AddAsync)], _service.Calls);
            Assert.Equal(type, _service.LastKind);
            Assert.Same(input, _service.LastArgument);
        }

        [Fact]
        public async Task SaveWork_Conflict_Returns409()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Conflict, StatusMessage = DPCommonMessages.WorkNameExists };

            var result = await Controller(nameof(MenCongregationWorkController)).SaveWork(new CongregationWorkDTO());

            Assert.Equal(StatusCodes.Status409Conflict, ActionResults.StatusOf(result));
        }

        [Theory]
        [MemberData(nameof(Controllers))]
        public async Task UpdateWork_PassesTheTypeAndForm(string name, CongregationType type)
        {
            var input = new CongregationWorkUpdateDTO { Id = 4, Name = "St Joseph", WorkTypeId = 1 };

            var result = await Controller(name).UpdateWork(input);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ICongregationWorkService.UpdateAsync)], _service.Calls);
            Assert.Equal(type, _service.LastKind);
            Assert.Same(input, _service.LastArgument);
        }

        [Fact]
        public async Task DeleteWork_CurrentAssignments_Returns409()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Conflict, StatusMessage = DPCommonMessages.WorkHasAssignments };

            var result = await Controller(nameof(WomenCongregationWorkController)).DeleteWork(4);

            Assert.Equal(StatusCodes.Status409Conflict, ActionResults.StatusOf(result));
        }

        [Theory]
        [MemberData(nameof(Controllers))]
        public async Task DeleteWork_PassesTheTypeAndIdentifier(string name, CongregationType type)
        {
            var result = await Controller(name).DeleteWork(4);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ICongregationWorkService.DeleteAsync)], _service.Calls);
            Assert.Equal(type, _service.LastKind);
            Assert.Equal(4, _service.LastArgument);
        }
    }
}
