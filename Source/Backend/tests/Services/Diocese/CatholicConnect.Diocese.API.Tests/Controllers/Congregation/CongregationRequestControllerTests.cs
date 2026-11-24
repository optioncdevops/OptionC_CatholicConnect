namespace CatholicConnect.Diocese.API.Tests.Controllers.Congregation
{
    /// <summary>
    /// Tests for <see cref="MenCongregationRequestController"/> and <see cref="WomenCongregationRequestController"/> over
    /// <see cref="CongregationRequestControllerBase"/>: each class is protected by the token and its own menu feature (71, 72), the actions carry their verbs, the
    /// send and the withdrawal read a JSON body, and each action calls its shared service method once with the controller's type and maps the status to the answer.
    /// </summary>
    public class CongregationRequestControllerTests
    {
        private readonly FakeCongregationRequestService _service = new();

        /// <summary>Gets the two controllers with their type.</summary>
        public static TheoryData<string, CongregationType> Controllers { get; } = new() { { nameof(MenCongregationRequestController), CongregationType.Men }, { nameof(WomenCongregationRequestController), CongregationType.Women } };

        private CongregationRequestControllerBase Controller(string name)
        {
            CongregationRequestControllerBase controller = name == nameof(MenCongregationRequestController) ? new MenCongregationRequestController(_service) : new WomenCongregationRequestController(_service);
            controller.ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() };
            return controller;
        }

        [Fact]
        public void Classes_RequireATokenAndTheirOwnFeature()
        {
            Assert.NotNull(typeof(MenCongregationRequestController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.NotNull(typeof(WomenCongregationRequestController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.Equal(DioceseFeature.ReligiousMenCongregations, typeof(MenCongregationRequestController).GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
            Assert.Equal(DioceseFeature.ReligiousWomenCongregations, typeof(WomenCongregationRequestController).GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
            Assert.Null(typeof(CongregationRequestControllerBase).GetCustomAttribute<FeatureAccessAttribute>());
        }

        [Fact]
        public void Actions_CarryTheirVerbsAndReadJsonBodies()
        {
            var type = typeof(CongregationRequestControllerBase);
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(type, nameof(CongregationRequestControllerBase.GetRequests)));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(type, nameof(CongregationRequestControllerBase.SaveRequest)));
            Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(type, nameof(CongregationRequestControllerBase.WithdrawRequest)));
            Assert.NotNull(type.GetMethod(nameof(CongregationRequestControllerBase.SaveRequest))!.GetParameters().Single().GetCustomAttribute<FromBodyAttribute>());
            Assert.NotNull(type.GetMethod(nameof(CongregationRequestControllerBase.WithdrawRequest))!.GetParameters().Single().GetCustomAttribute<FromBodyAttribute>());
            foreach (var method in typeof(CongregationRequestControllerBase).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly))
            {
                Assert.Null(method.GetCustomAttribute<FeatureAccessAttribute>());
            }
        }

        [Theory]
        [MemberData(nameof(Controllers))]
        public async Task GetRequests_ServiceSucceeds_ReturnsOkAndPassesTheTypeAndQuery(string name, CongregationType type)
        {
            var query = new CongregationRequestQueryDTO { Status = 1 };

            var result = await Controller(name).GetRequests(query);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ICongregationRequestService.GetListAsync)], _service.Calls);
            Assert.Equal(type, _service.LastKind);
            Assert.Same(query, _service.LastArgument);
        }

        [Theory]
        [MemberData(nameof(Controllers))]
        public async Task SaveRequest_ServiceCreates_Returns201(string name, CongregationType type)
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Created, StatusMessage = DPCommonMessages.RequestSent, ResultData = 3 };
            var input = new CongregationRequestDTO { Name = "Sisters of Mercy" };

            var result = await Controller(name).SaveRequest(input);

            Assert.Equal(StatusCodes.Status201Created, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ICongregationRequestService.AddAsync)], _service.Calls);
            Assert.Equal(type, _service.LastKind);
            Assert.Same(input, _service.LastArgument);
        }

        [Theory]
        [MemberData(nameof(Controllers))]
        public async Task WithdrawRequest_ServiceAnswersConflict_Returns409(string name, CongregationType type)
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Conflict, StatusMessage = DPCommonMessages.RequestNotPending };
            var input = new CongregationRequestIdDTO { Id = 6 };

            var result = await Controller(name).WithdrawRequest(input);

            Assert.Equal(StatusCodes.Status409Conflict, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ICongregationRequestService.WithdrawAsync)], _service.Calls);
            Assert.Equal(type, _service.LastKind);
            Assert.Same(input, _service.LastArgument);
        }

        [Fact]
        public async Task WithdrawRequest_ServiceSucceeds_ReturnsOk()
        {
            var result = await Controller(nameof(MenCongregationRequestController)).WithdrawRequest(new CongregationRequestIdDTO { Id = 6 });

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
        }
    }
}
