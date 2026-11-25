namespace CatholicConnect.Diocese.API.Tests.Controllers.Congregation
{
    /// <summary>
    /// Tests for <see cref="MenCongregationController"/> and <see cref="WomenCongregationController"/> over <see cref="CongregationControllerBase"/>: each class is
    /// protected by the token and its own menu feature (71, 72), the actions carry their verbs and no action-level feature, the save reads a JSON body, and each
    /// action calls its shared service method once with the controller's type and maps the status of the ResultArgs to the HTTP answer.
    /// </summary>
    public class CongregationControllerTests
    {
        private readonly FakeCongregationPresenceService _service = new();

        /// <summary>Gets the two controllers with their type.</summary>
        public static TheoryData<string, CongregationType> Controllers { get; } = new() { { nameof(MenCongregationController), CongregationType.Men }, { nameof(WomenCongregationController), CongregationType.Women } };

        private CongregationControllerBase Controller(string name)
        {
            CongregationControllerBase controller = name == nameof(MenCongregationController) ? new MenCongregationController(_service) : new WomenCongregationController(_service);
            controller.ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() };
            return controller;
        }

        [Fact]
        public void Classes_RequireATokenAndTheirOwnFeature()
        {
            Assert.NotNull(typeof(MenCongregationController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.NotNull(typeof(WomenCongregationController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.Equal(DioceseFeature.ReligiousMenCongregations, typeof(MenCongregationController).GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
            Assert.Equal(DioceseFeature.ReligiousWomenCongregations, typeof(WomenCongregationController).GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
            Assert.Equal(70, (int)DioceseFeature.ReligiousCongregations);
            Assert.Equal(71, (int)DioceseFeature.ReligiousMenCongregations);
            Assert.Equal(72, (int)DioceseFeature.ReligiousWomenCongregations);
            Assert.Null(typeof(CongregationControllerBase).GetCustomAttribute<FeatureAccessAttribute>());
        }

        [Fact]
        public void Actions_CarryTheirVerbsAndNoActionLevelFeature()
        {
            var type = typeof(CongregationControllerBase);
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(type, nameof(CongregationControllerBase.GetCongregations)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(type, nameof(CongregationControllerBase.GetMasterOptions)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(type, nameof(CongregationControllerBase.GetProvinceOptions)));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(type, nameof(CongregationControllerBase.SaveCongregation)));
            Assert.Single(ActionResults.AttributesOf<HttpDeleteAttribute>(type, nameof(CongregationControllerBase.DeleteCongregation)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(type, nameof(CongregationControllerBase.GetCongregation)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(type, nameof(CongregationControllerBase.GetCongregationOptions)));
            Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(type, nameof(CongregationControllerBase.UpdateCongregation)));
            Assert.NotNull(type.GetMethod(nameof(CongregationControllerBase.UpdateCongregation))!.GetParameters().Single().GetCustomAttribute<FromBodyAttribute>());
            foreach (var method in typeof(CongregationControllerBase).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly))
            {
                Assert.Null(method.GetCustomAttribute<FeatureAccessAttribute>());
            }
        }

        [Fact]
        public void SaveCongregation_ReadsItsBodyAsJson()
        {
            var parameter = typeof(CongregationControllerBase).GetMethod(nameof(CongregationControllerBase.SaveCongregation))!.GetParameters().Single();

            Assert.NotNull(parameter.GetCustomAttribute<FromBodyAttribute>());
        }

        [Theory]
        [MemberData(nameof(Controllers))]
        public async Task GetCongregations_ServiceSucceeds_ReturnsOkAndPassesTheTypeAndQuery(string name, CongregationType type)
        {
            var query = new CongregationPresenceQueryDTO();

            var result = await Controller(name).GetCongregations(query);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ICongregationPresenceService.GetListAsync)], _service.Calls);
            Assert.Equal(type, _service.LastKind);
            Assert.Same(query, _service.LastArgument);
        }

        [Theory]
        [MemberData(nameof(Controllers))]
        public async Task GetMasterOptions_ServiceSucceeds_ReturnsOkAndPassesTheTypeAndSearch(string name, CongregationType type)
        {
            var query = new CongregationMasterQueryDTO { Search = "Soc" };

            var result = await Controller(name).GetMasterOptions(query);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ICongregationPresenceService.GetMasterOptionsAsync)], _service.Calls);
            Assert.Equal(type, _service.LastKind);
            Assert.Same(query, _service.LastArgument);
        }

        [Theory]
        [MemberData(nameof(Controllers))]
        public async Task GetProvinceOptions_ServiceSucceeds_ReturnsOkAndPassesTheCongregation(string name, CongregationType type)
        {
            var result = await Controller(name).GetProvinceOptions(5);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ICongregationPresenceService.GetProvinceOptionsAsync)], _service.Calls);
            Assert.Equal(type, _service.LastKind);
            Assert.Equal(5, _service.LastArgument);
        }

        [Theory]
        [MemberData(nameof(Controllers))]
        public async Task SaveCongregation_ServiceCreates_Returns201(string name, CongregationType type)
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Created, StatusMessage = ErrorMessages.SavedSuccessfully, ResultData = 9 };
            var input = new CongregationPresenceDTO { CongregationId = 4 };

            var result = await Controller(name).SaveCongregation(input);

            Assert.Equal(StatusCodes.Status201Created, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ICongregationPresenceService.AddAsync)], _service.Calls);
            Assert.Equal(type, _service.LastKind);
            Assert.Same(input, _service.LastArgument);
        }

        [Fact]
        public async Task SaveCongregation_ServiceAnswersConflict_Returns409()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Conflict, StatusMessage = DPCommonMessages.CongregationAlreadyAdded };

            var result = await Controller(nameof(MenCongregationController)).SaveCongregation(new CongregationPresenceDTO { CongregationId = 4 });

            Assert.Equal(StatusCodes.Status409Conflict, ActionResults.StatusOf(result));
        }

        [Theory]
        [MemberData(nameof(Controllers))]
        public async Task DeleteCongregation_ServiceAnswersNotFound_Returns404(string name, CongregationType type)
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await Controller(name).DeleteCongregation(12);

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ICongregationPresenceService.DeleteAsync)], _service.Calls);
            Assert.Equal(type, _service.LastKind);
            Assert.Equal(12, _service.LastArgument);
        }

        [Fact]
        public async Task DeleteCongregation_ServiceSucceeds_ReturnsOk()
        {
            var result = await Controller(nameof(WomenCongregationController)).DeleteCongregation(12);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
        }

        [Theory]
        [MemberData(nameof(Controllers))]
        public async Task GetCongregation_PassesTheTypeAndIdentifier(string name, CongregationType type)
        {
            var result = await Controller(name).GetCongregation(12);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ICongregationPresenceService.GetByIdAsync)], _service.Calls);
            Assert.Equal(type, _service.LastKind);
            Assert.Equal(12, _service.LastArgument);
        }

        [Fact]
        public async Task GetCongregation_NotFound_Returns404()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await Controller(nameof(WomenCongregationController)).GetCongregation(12);

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
        }

        [Theory]
        [MemberData(nameof(Controllers))]
        public async Task GetCongregationOptions_PassesTheType(string name, CongregationType type)
        {
            var result = await Controller(name).GetCongregationOptions();

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ICongregationPresenceService.GetOptionsAsync)], _service.Calls);
            Assert.Equal(type, _service.LastKind);
        }

        [Theory]
        [MemberData(nameof(Controllers))]
        public async Task UpdateCongregation_PassesTheTypeAndForm(string name, CongregationType type)
        {
            var input = new CongregationPresenceUpdateDTO { Id = 12, Status = 1 };

            var result = await Controller(name).UpdateCongregation(input);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ICongregationPresenceService.UpdateAsync)], _service.Calls);
            Assert.Equal(type, _service.LastKind);
            Assert.Same(input, _service.LastArgument);
        }

        [Fact]
        public async Task DeleteCongregation_InUse_Returns409()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Conflict, StatusMessage = DPCommonMessages.CongregationInUse };

            var result = await Controller(nameof(MenCongregationController)).DeleteCongregation(12);

            Assert.Equal(StatusCodes.Status409Conflict, ActionResults.StatusOf(result));
        }
    }
}
