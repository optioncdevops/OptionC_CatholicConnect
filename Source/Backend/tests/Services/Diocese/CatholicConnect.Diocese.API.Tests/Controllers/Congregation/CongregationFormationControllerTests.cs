namespace CatholicConnect.Diocese.API.Tests.Controllers.Congregation
{
    /// <summary>
    /// Tests for <see cref="MenCongregationFormationController"/> and <see cref="WomenCongregationFormationController"/> over <see cref="CongregationFormationControllerBase"/>:
    /// each class is protected by the token and its own menu feature, the actions are GETs without an action-level feature, and each action calls its shared service method
    /// once with the controller's type and maps the status of the ResultArgs.
    /// </summary>
    public class CongregationFormationControllerTests
    {
        private readonly FakeCongregationFormationService _service = new();

        /// <summary>Gets the two controllers with their type.</summary>
        public static TheoryData<string, CongregationType> Controllers { get; } = new() { { nameof(MenCongregationFormationController), CongregationType.Men }, { nameof(WomenCongregationFormationController), CongregationType.Women } };

        private CongregationFormationControllerBase Controller(string name)
        {
            CongregationFormationControllerBase controller = name == nameof(MenCongregationFormationController) ? new MenCongregationFormationController(_service) : new WomenCongregationFormationController(_service);
            controller.ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() };
            return controller;
        }

        [Fact]
        public void Classes_RequireATokenAndTheirOwnFeature()
        {
            Assert.NotNull(typeof(MenCongregationFormationController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.NotNull(typeof(WomenCongregationFormationController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.Equal(DioceseFeature.ReligiousMenCongregations, typeof(MenCongregationFormationController).GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
            Assert.Equal(DioceseFeature.ReligiousWomenCongregations, typeof(WomenCongregationFormationController).GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
            Assert.Null(typeof(CongregationFormationControllerBase).GetCustomAttribute<FeatureAccessAttribute>());
        }

        [Fact]
        public void Actions_AreGetsWithoutAnActionLevelFeature()
        {
            var type = typeof(CongregationFormationControllerBase);
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(type, nameof(CongregationFormationControllerBase.GetFormation)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(type, nameof(CongregationFormationControllerBase.GetMemberFormation)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(type, nameof(CongregationFormationControllerBase.GetFormationStageOptions)));
            foreach (var method in type.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly))
            {
                Assert.Null(method.GetCustomAttribute<FeatureAccessAttribute>());
            }
        }

        [Theory]
        [MemberData(nameof(Controllers))]
        public async Task GetFormation_PassesTheTypeAndQuery(string name, CongregationType type)
        {
            var query = new CongregationFormationQueryDTO { PresenceId = 3, FormationStageId = 15 };

            var result = await Controller(name).GetFormation(query);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ICongregationFormationService.GetListAsync)], _service.Calls);
            Assert.Equal(type, _service.LastKind);
            Assert.Same(query, _service.LastArgument);
        }

        [Theory]
        [MemberData(nameof(Controllers))]
        public async Task GetMemberFormation_PassesTheTypeAndIdentifier(string name, CongregationType type)
        {
            var result = await Controller(name).GetMemberFormation(4);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ICongregationFormationService.GetMemberHistoryAsync)], _service.Calls);
            Assert.Equal(type, _service.LastKind);
            Assert.Equal(4, _service.LastArgument);
        }

        [Theory]
        [MemberData(nameof(Controllers))]
        public async Task GetMemberFormation_NotFound_Returns404(string name, CongregationType type)
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await Controller(name).GetMemberFormation(4);

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
            Assert.Equal(type, _service.LastKind);
        }

        [Theory]
        [MemberData(nameof(Controllers))]
        public async Task GetFormationStageOptions_PassesTheType(string name, CongregationType type)
        {
            var result = await Controller(name).GetFormationStageOptions();

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ICongregationFormationService.GetStageOptionsAsync)], _service.Calls);
            Assert.Equal(type, _service.LastKind);
        }

        [Fact]
        public async Task GetFormation_ServerError_Returns500()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.InternalServerError, StatusMessage = ErrorMessages.InternalServerError };

            var result = await Controller(nameof(MenCongregationFormationController)).GetFormation(new CongregationFormationQueryDTO { PresenceId = 3 });

            Assert.Equal(StatusCodes.Status500InternalServerError, ActionResults.StatusOf(result));
        }
    }
}
