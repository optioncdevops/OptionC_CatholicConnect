namespace CatholicConnect.Diocese.API.Tests.Controllers.Congregation
{
    /// <summary>
    /// Tests for <see cref="MenCongregationParishController"/> and <see cref="WomenCongregationParishController"/> over <see cref="CongregationParishControllerBase"/>:
    /// each class is protected by the token and its own menu feature, the actions carry their verbs and no action-level feature, the writes read a JSON body, and each
    /// action calls its shared service method once with the controller's type (the Women type is what makes the service refuse Entrusted) and maps the status.
    /// </summary>
    public class CongregationParishControllerTests
    {
        private readonly FakeCongregationParishService _service = new();

        /// <summary>Gets the two controllers with their type.</summary>
        public static TheoryData<string, CongregationType> Controllers { get; } = new() { { nameof(MenCongregationParishController), CongregationType.Men }, { nameof(WomenCongregationParishController), CongregationType.Women } };

        private CongregationParishControllerBase Controller(string name)
        {
            CongregationParishControllerBase controller = name == nameof(MenCongregationParishController) ? new MenCongregationParishController(_service) : new WomenCongregationParishController(_service);
            controller.ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() };
            return controller;
        }

        [Fact]
        public void Classes_RequireATokenAndTheirOwnFeature()
        {
            Assert.NotNull(typeof(MenCongregationParishController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.NotNull(typeof(WomenCongregationParishController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.Equal(DioceseFeature.ReligiousMenCongregations, typeof(MenCongregationParishController).GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
            Assert.Equal(DioceseFeature.ReligiousWomenCongregations, typeof(WomenCongregationParishController).GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
            Assert.Null(typeof(CongregationParishControllerBase).GetCustomAttribute<FeatureAccessAttribute>());
        }

        [Fact]
        public void Actions_CarryTheirVerbsBodiesAndNoActionLevelFeature()
        {
            var type = typeof(CongregationParishControllerBase);
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(type, nameof(CongregationParishControllerBase.GetParishes)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(type, nameof(CongregationParishControllerBase.GetParishOptions)));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(type, nameof(CongregationParishControllerBase.SaveParish)));
            Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(type, nameof(CongregationParishControllerBase.UpdateParish)));
            Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(type, nameof(CongregationParishControllerBase.EndParish)));
            Assert.Single(ActionResults.AttributesOf<HttpDeleteAttribute>(type, nameof(CongregationParishControllerBase.DeleteParish)));
            foreach (string action in new[] { nameof(CongregationParishControllerBase.SaveParish), nameof(CongregationParishControllerBase.UpdateParish), nameof(CongregationParishControllerBase.EndParish) })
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
        public async Task GetParishes_PassesTheTypeAndQuery(string name, CongregationType type)
        {
            var query = new CongregationParishQueryDTO { PresenceId = 3 };

            var result = await Controller(name).GetParishes(query);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ICongregationParishService.GetListAsync)], _service.Calls);
            Assert.Equal(type, _service.LastKind);
            Assert.Same(query, _service.LastArgument);
        }

        [Theory]
        [MemberData(nameof(Controllers))]
        public async Task GetParishOptions_PassesTheTypeAndQuery(string name, CongregationType type)
        {
            var query = new CongregationParishOptionQueryDTO { Search = "St" };

            var result = await Controller(name).GetParishOptions(query);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ICongregationParishService.GetParishOptionsAsync)], _service.Calls);
            Assert.Equal(type, _service.LastKind);
            Assert.Same(query, _service.LastArgument);
        }

        [Theory]
        [MemberData(nameof(Controllers))]
        public async Task SaveParish_Created_Returns201(string name, CongregationType type)
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Created, StatusMessage = ErrorMessages.SavedSuccessfully, ResultData = 9 };
            var input = new CongregationParishDTO { PresenceId = 3, ParishId = 8, LinkKind = 1 };

            var result = await Controller(name).SaveParish(input);

            Assert.Equal(StatusCodes.Status201Created, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ICongregationParishService.AddAsync)], _service.Calls);
            Assert.Equal(type, _service.LastKind);
            Assert.Same(input, _service.LastArgument);
        }

        [Fact]
        public async Task SaveParish_EntrustedRefused_Returns422()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.UnprocessableEntity, StatusMessage = DPCommonMessages.EntrustedMenOnly };

            var result = await Controller(nameof(WomenCongregationParishController)).SaveParish(new CongregationParishDTO { LinkKind = 2 });

            Assert.Equal(StatusCodes.Status422UnprocessableEntity, ActionResults.StatusOf(result));
            Assert.Equal(CongregationType.Women, _service.LastKind);
        }

        [Theory]
        [MemberData(nameof(Controllers))]
        public async Task UpdateParish_PassesTheTypeAndForm(string name, CongregationType type)
        {
            var input = new CongregationParishUpdateDTO { Id = 5, LinkKind = 1 };

            var result = await Controller(name).UpdateParish(input);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ICongregationParishService.UpdateAsync)], _service.Calls);
            Assert.Equal(type, _service.LastKind);
            Assert.Same(input, _service.LastArgument);
        }

        [Theory]
        [MemberData(nameof(Controllers))]
        public async Task EndParish_PassesTheTypeAndForm(string name, CongregationType type)
        {
            var input = new CongregationParishEndDTO { Id = 5, EndedOn = DateTime.UtcNow.Date };

            var result = await Controller(name).EndParish(input);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ICongregationParishService.EndAsync)], _service.Calls);
            Assert.Equal(type, _service.LastKind);
            Assert.Same(input, _service.LastArgument);
        }

        [Fact]
        public async Task EndParish_AlreadyEnded_Returns409()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Conflict, StatusMessage = DPCommonMessages.ParishLinkAlreadyEnded };

            var result = await Controller(nameof(MenCongregationParishController)).EndParish(new CongregationParishEndDTO { Id = 5 });

            Assert.Equal(StatusCodes.Status409Conflict, ActionResults.StatusOf(result));
        }

        [Theory]
        [MemberData(nameof(Controllers))]
        public async Task DeleteParish_PassesTheTypeAndIdentifier(string name, CongregationType type)
        {
            var result = await Controller(name).DeleteParish(5);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ICongregationParishService.DeleteAsync)], _service.Calls);
            Assert.Equal(type, _service.LastKind);
            Assert.Equal(5, _service.LastArgument);
        }
    }
}
