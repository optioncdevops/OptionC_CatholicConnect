namespace CatholicConnect.Diocese.API.Tests.Controllers.Congregation
{
    /// <summary>
    /// Tests for <see cref="MenCongregationMemberController"/> and <see cref="WomenCongregationMemberController"/> over <see cref="CongregationMemberControllerBase"/>: each
    /// class is protected by the token and its own menu feature, the actions carry their verbs and no action-level feature, the writes read a JSON body, and each action
    /// calls its shared service method once with the controller's type and maps the status of the ResultArgs.
    /// </summary>
    public class CongregationMemberControllerTests
    {
        private readonly FakeCongregationMemberService _service = new();

        /// <summary>Gets the two controllers with their type.</summary>
        public static TheoryData<string, CongregationType> Controllers { get; } = new() { { nameof(MenCongregationMemberController), CongregationType.Men }, { nameof(WomenCongregationMemberController), CongregationType.Women } };

        private CongregationMemberControllerBase Controller(string name)
        {
            CongregationMemberControllerBase controller = name == nameof(MenCongregationMemberController) ? new MenCongregationMemberController(_service) : new WomenCongregationMemberController(_service);
            controller.ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() };
            return controller;
        }

        [Fact]
        public void Classes_RequireATokenAndTheirOwnFeature()
        {
            Assert.NotNull(typeof(MenCongregationMemberController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.NotNull(typeof(WomenCongregationMemberController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.Equal(DioceseFeature.ReligiousMenCongregations, typeof(MenCongregationMemberController).GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
            Assert.Equal(DioceseFeature.ReligiousWomenCongregations, typeof(WomenCongregationMemberController).GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
            Assert.Null(typeof(CongregationMemberControllerBase).GetCustomAttribute<FeatureAccessAttribute>());
        }

        [Fact]
        public void Actions_CarryTheirVerbsBodiesAndNoActionLevelFeature()
        {
            var type = typeof(CongregationMemberControllerBase);
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(type, nameof(CongregationMemberControllerBase.GetMembers)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(type, nameof(CongregationMemberControllerBase.GetMember)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(type, nameof(CongregationMemberControllerBase.GetPersonOptions)));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(type, nameof(CongregationMemberControllerBase.SaveMember)));
            Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(type, nameof(CongregationMemberControllerBase.UpdateMember)));
            Assert.Single(ActionResults.AttributesOf<HttpDeleteAttribute>(type, nameof(CongregationMemberControllerBase.DeleteMember)));
            Assert.NotNull(type.GetMethod(nameof(CongregationMemberControllerBase.SaveMember))!.GetParameters().Single().GetCustomAttribute<FromBodyAttribute>());
            Assert.NotNull(type.GetMethod(nameof(CongregationMemberControllerBase.UpdateMember))!.GetParameters().Single().GetCustomAttribute<FromBodyAttribute>());
            foreach (var method in type.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly))
            {
                Assert.Null(method.GetCustomAttribute<FeatureAccessAttribute>());
            }
        }

        [Theory]
        [MemberData(nameof(Controllers))]
        public async Task GetMembers_PassesTheTypeAndQuery(string name, CongregationType type)
        {
            var query = new CongregationMemberQueryDTO { PresenceId = 3, MemberStatus = 2 };

            var result = await Controller(name).GetMembers(query);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ICongregationMemberService.GetListAsync)], _service.Calls);
            Assert.Equal(type, _service.LastKind);
            Assert.Same(query, _service.LastArgument);
        }

        [Theory]
        [MemberData(nameof(Controllers))]
        public async Task GetMember_NotFound_Returns404(string name, CongregationType type)
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await Controller(name).GetMember(4);

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ICongregationMemberService.GetByIdAsync)], _service.Calls);
            Assert.Equal(type, _service.LastKind);
            Assert.Equal(4, _service.LastArgument);
        }

        [Theory]
        [MemberData(nameof(Controllers))]
        public async Task GetPersonOptions_PassesTheTypeAndSearch(string name, CongregationType type)
        {
            var query = new CongregationMemberPersonQueryDTO { Search = "Jo" };

            var result = await Controller(name).GetPersonOptions(query);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ICongregationMemberService.GetPersonOptionsAsync)], _service.Calls);
            Assert.Equal(type, _service.LastKind);
            Assert.Same(query, _service.LastArgument);
        }

        [Theory]
        [MemberData(nameof(Controllers))]
        public async Task SaveMember_Created_Returns201(string name, CongregationType type)
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Created, StatusMessage = ErrorMessages.SavedSuccessfully, ResultData = 9 };
            var input = new CongregationMemberDTO { PresenceId = 3, ReligiousPersonId = 5 };

            var result = await Controller(name).SaveMember(input);

            Assert.Equal(StatusCodes.Status201Created, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ICongregationMemberService.AddAsync)], _service.Calls);
            Assert.Equal(type, _service.LastKind);
            Assert.Same(input, _service.LastArgument);
        }

        [Fact]
        public async Task SaveMember_Conflict_Returns409()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Conflict, StatusMessage = DPCommonMessages.MemberAlreadyExists };

            var result = await Controller(nameof(MenCongregationMemberController)).SaveMember(new CongregationMemberDTO());

            Assert.Equal(StatusCodes.Status409Conflict, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task SaveMember_TypeRefused_Returns422()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.UnprocessableEntity, StatusMessage = DPCommonMessages.MemberPersonTypeInvalid };

            var result = await Controller(nameof(WomenCongregationMemberController)).SaveMember(new CongregationMemberDTO { PresenceId = 3, UserId = 8 });

            Assert.Equal(StatusCodes.Status422UnprocessableEntity, ActionResults.StatusOf(result));
        }

        [Theory]
        [MemberData(nameof(Controllers))]
        public async Task UpdateMember_PassesTheTypeAndForm(string name, CongregationType type)
        {
            var input = new CongregationMemberUpdateDTO { Id = 4, MemberStatus = 3 };

            var result = await Controller(name).UpdateMember(input);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ICongregationMemberService.UpdateAsync)], _service.Calls);
            Assert.Equal(type, _service.LastKind);
            Assert.Same(input, _service.LastArgument);
        }

        [Theory]
        [MemberData(nameof(Controllers))]
        public async Task DeleteMember_PassesTheTypeAndIdentifier(string name, CongregationType type)
        {
            var result = await Controller(name).DeleteMember(4);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ICongregationMemberService.DeleteAsync)], _service.Calls);
            Assert.Equal(type, _service.LastKind);
            Assert.Equal(4, _service.LastArgument);
        }
    }
}
