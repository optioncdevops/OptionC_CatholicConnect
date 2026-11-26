namespace CatholicConnect.Parish.API.Tests.Controllers.BaseCommunity
{
    /// <summary>
    /// Tests for <see cref="BaseCommunityController"/>: the class is protected by the token and the Base Community feature (44), no action overrides it or is
    /// anonymous, the saves read a JSON body, each action calls its service method once with the request value and maps the status of the ResultArgs to the HTTP answer.
    /// </summary>
    public class BaseCommunityControllerTests
    {
        private static readonly string[] _actions =
        [
            nameof(BaseCommunityController.GetBaseCommunities), nameof(BaseCommunityController.GetBaseCommunity), nameof(BaseCommunityController.GetBaseCommunityFamilies),
            nameof(BaseCommunityController.GetBaseCommunityMembers), nameof(BaseCommunityController.GetBaseCommunityPresidents), nameof(BaseCommunityController.SaveBaseCommunity),
            nameof(BaseCommunityController.UpdateBaseCommunity), nameof(BaseCommunityController.DeleteBaseCommunity)
        ];

        private readonly FakeBaseCommunityService _service = new();

        /// <summary>Gets every action of the controller.</summary>
        public static TheoryData<string> Actions { get; } = [.. _actions];

        private BaseCommunityController Controller()
        {
            return new BaseCommunityController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        [Fact]
        public void Class_RequiresATokenAndTheBaseCommunitiesFeature()
        {
            Assert.NotNull(typeof(BaseCommunityController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.Null(typeof(BaseCommunityController).GetCustomAttribute<AllowAnonymousAttribute>());
            Assert.Equal(ParishFeature.BaseCommunities, typeof(BaseCommunityController).GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
        }

        [Theory]
        [MemberData(nameof(Actions))]
        public void Actions_UseTheClassFeatureAndAreNotAnonymous(string action)
        {
            Assert.Empty(ActionResults.AttributesOf<FeatureAccessAttribute>(typeof(BaseCommunityController), action));
            Assert.Empty(ActionResults.AttributesOf<AllowAnonymousAttribute>(typeof(BaseCommunityController), action));
        }

        [Fact]
        public void Actions_CarryTheirVerbs()
        {
            foreach (string action in _actions.Where(name => name.StartsWith("Get", StringComparison.Ordinal)))
            {
                Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(BaseCommunityController), action));
            }

            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(typeof(BaseCommunityController), nameof(BaseCommunityController.SaveBaseCommunity)));
            Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(typeof(BaseCommunityController), nameof(BaseCommunityController.UpdateBaseCommunity)));
            Assert.Single(ActionResults.AttributesOf<HttpDeleteAttribute>(typeof(BaseCommunityController), nameof(BaseCommunityController.DeleteBaseCommunity)));
        }

        [Theory]
        [InlineData(nameof(BaseCommunityController.SaveBaseCommunity))]
        [InlineData(nameof(BaseCommunityController.UpdateBaseCommunity))]
        public void Saves_ReadTheirBodiesAsJson(string action)
        {
            Assert.NotNull(typeof(BaseCommunityController).GetMethod(action)!.GetParameters().Single().GetCustomAttribute<FromBodyAttribute>());
        }

        [Fact]
        public async Task GetBaseCommunities_ServiceSucceeds_ReturnsOkAndPassesTheQuery()
        {
            var query = new BaseCommunityQueryDTO { Search = "St" };

            var result = await Controller().GetBaseCommunities(query);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IBaseCommunityService.GetBaseCommunitiesAsync)], _service.Calls);
            Assert.Same(query, _service.LastArgument);
        }

        [Fact]
        public async Task GetBaseCommunity_ServiceAnswersNotFound_Returns404AndPassesTheId()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await Controller().GetBaseCommunity(5);

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IBaseCommunityService.GetBaseCommunityAsync)], _service.Calls);
            Assert.Equal(5, _service.LastArgument);
        }

        [Fact]
        public async Task OtherReads_PassTheIdsAndTheQuery()
        {
            var controller = Controller();
            var query = new BaseCommunityMemberQueryDTO { BaseCommunityId = 6 };

            var familyQuery = new BaseCommunityFamilyQueryDTO { BaseCommunityId = 4 };
            await controller.GetBaseCommunityFamilies(familyQuery);
            Assert.Same(familyQuery, _service.LastArgument);
            await controller.GetBaseCommunityMembers(query);
            Assert.Same(query, _service.LastArgument);
            var result = await controller.GetBaseCommunityPresidents(8);
            Assert.Equal(8, _service.LastArgument);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IBaseCommunityService.GetFamiliesAsync), nameof(IBaseCommunityService.GetMembersAsync), nameof(IBaseCommunityService.GetPresidentsAsync)], _service.Calls);
        }

        [Fact]
        public async Task SaveBaseCommunity_Created_Returns201AndPassesTheForm()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Created, StatusMessage = ErrorMessages.SavedSuccessfully, ResultData = 4 };
            var input = new BaseCommunityDTO { Name = "St Jude" };

            var result = await Controller().SaveBaseCommunity(input);

            Assert.Equal(StatusCodes.Status201Created, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IBaseCommunityService.AddBaseCommunityAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
        }

        [Fact]
        public async Task SaveBaseCommunity_ServiceAnswersConflict_Returns409()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Conflict, StatusMessage = ParishMessages.BaseCommunityNameExists };

            var result = await Controller().SaveBaseCommunity(new BaseCommunityDTO { Name = "St Jude" });

            Assert.Equal(StatusCodes.Status409Conflict, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task UpdateBaseCommunity_ServiceSucceeds_ReturnsOkAndPassesTheForm()
        {
            var input = new BaseCommunityUpdateDTO { Id = 3, PresidentMemberId = 9 };

            var result = await Controller().UpdateBaseCommunity(input);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IBaseCommunityService.UpdateBaseCommunityAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
        }

        [Fact]
        public async Task UpdateBaseCommunity_PresidentInvalid_Returns422()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.UnprocessableEntity, StatusMessage = ParishMessages.BaseCommunityPresidentInvalid };

            var result = await Controller().UpdateBaseCommunity(new BaseCommunityUpdateDTO { Id = 3, PresidentMemberId = 9 });

            Assert.Equal(StatusCodes.Status422UnprocessableEntity, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task DeleteBaseCommunity_ServiceSucceeds_ReturnsOkAndPassesTheId()
        {
            var result = await Controller().DeleteBaseCommunity(3);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IBaseCommunityService.DeleteBaseCommunityAsync)], _service.Calls);
            Assert.Equal(3, _service.LastArgument);
        }

        [Fact]
        public async Task DeleteBaseCommunity_HasFamilies_Returns409()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Conflict, StatusMessage = ParishMessages.BaseCommunityHasFamilies };

            var result = await Controller().DeleteBaseCommunity(3);

            Assert.Equal(StatusCodes.Status409Conflict, ActionResults.StatusOf(result));
        }
    }
}
