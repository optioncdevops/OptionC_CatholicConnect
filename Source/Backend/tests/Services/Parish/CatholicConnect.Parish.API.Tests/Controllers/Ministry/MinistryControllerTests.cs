namespace CatholicConnect.Parish.API.Tests.Controllers.Ministry
{
    /// <summary>
    /// Tests for <see cref="CouncilController"/>, <see cref="AssociationController"/> and <see cref="CommunityController"/> over <see cref="MinistryControllerBase"/>:
    /// each class is protected by the token and its own menu feature, no action overrides it or is anonymous, the verbs and bindings are those of the base, and each
    /// action passes the controller's kind and the request value to its service method and maps the status of the ResultArgs to the HTTP answer.
    /// </summary>
    public class MinistryControllerTests
    {
        private static readonly string[] _actions =
        [
            nameof(MinistryControllerBase.GetMinistries), nameof(MinistryControllerBase.GetMinistry), nameof(MinistryControllerBase.GetMinistryOptions),
            nameof(MinistryControllerBase.GetMinistryMembers), nameof(MinistryControllerBase.GetMinistryMember), nameof(MinistryControllerBase.SearchMinistryPeople),
            nameof(MinistryControllerBase.SaveMinistry), nameof(MinistryControllerBase.SaveMinistryMember), nameof(MinistryControllerBase.UpdateMinistry),
            nameof(MinistryControllerBase.UpdateMinistryMember), nameof(MinistryControllerBase.DeleteMinistry), nameof(MinistryControllerBase.DeleteMinistryMember)
        ];

        private readonly FakeMinistryService _service = new();

        /// <summary>Gets every action of the base.</summary>
        public static TheoryData<string> Actions { get; } = [.. _actions];

        private static readonly Dictionary<string, Type> _types = new()
        {
            [nameof(CouncilController)] = typeof(CouncilController),
            [nameof(AssociationController)] = typeof(AssociationController),
            [nameof(CommunityController)] = typeof(CommunityController)
        };

        /// <summary>Gets each controller name with its menu feature.</summary>
        public static TheoryData<string, ParishFeature> Controllers { get; } = Pairs();

        private static TheoryData<string, ParishFeature> Pairs()
        {
            var data = new TheoryData<string, ParishFeature>();
            data.Add(nameof(CouncilController), ParishFeature.Councils);
            data.Add(nameof(AssociationController), ParishFeature.Associations);
            data.Add(nameof(CommunityController), ParishFeature.Communities);
            return data;
        }

        private static T WithContext<T>(T controller) where T : ControllerBase
        {
            controller.ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() };
            return controller;
        }

        [Theory]
        [MemberData(nameof(Controllers))]
        public void Class_RequiresATokenAndItsOwnFeature(string name, ParishFeature feature)
        {
            var controller = _types[name];
            Assert.NotNull(controller.GetCustomAttribute<AuthorizeAttribute>());
            Assert.Null(controller.GetCustomAttribute<AllowAnonymousAttribute>());
            Assert.Equal(feature, controller.GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
            Assert.True(typeof(MinistryControllerBase).IsAssignableFrom(controller));
        }

        [Theory]
        [MemberData(nameof(Actions))]
        public void Actions_UseTheClassFeatureAndAreNotAnonymous(string action)
        {
            Assert.Empty(ActionResults.AttributesOf<FeatureAccessAttribute>(typeof(MinistryControllerBase), action));
            Assert.Empty(ActionResults.AttributesOf<AllowAnonymousAttribute>(typeof(MinistryControllerBase), action));
        }

        [Fact]
        public void Actions_CarryTheirVerbs()
        {
            foreach (string action in _actions.Where(name => name.StartsWith("Get", StringComparison.Ordinal) || name.StartsWith("Search", StringComparison.Ordinal)))
            {
                Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(MinistryControllerBase), action));
            }

            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(typeof(MinistryControllerBase), nameof(MinistryControllerBase.SaveMinistry)));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(typeof(MinistryControllerBase), nameof(MinistryControllerBase.SaveMinistryMember)));
            Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(typeof(MinistryControllerBase), nameof(MinistryControllerBase.UpdateMinistry)));
            Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(typeof(MinistryControllerBase), nameof(MinistryControllerBase.UpdateMinistryMember)));
            Assert.Single(ActionResults.AttributesOf<HttpDeleteAttribute>(typeof(MinistryControllerBase), nameof(MinistryControllerBase.DeleteMinistry)));
            Assert.Single(ActionResults.AttributesOf<HttpDeleteAttribute>(typeof(MinistryControllerBase), nameof(MinistryControllerBase.DeleteMinistryMember)));
        }

        [Theory]
        [InlineData(nameof(MinistryControllerBase.SaveMinistry))]
        [InlineData(nameof(MinistryControllerBase.SaveMinistryMember))]
        [InlineData(nameof(MinistryControllerBase.UpdateMinistry))]
        [InlineData(nameof(MinistryControllerBase.UpdateMinistryMember))]
        public void Writes_ReadTheirBodiesAsJson(string action)
        {
            Assert.NotNull(typeof(MinistryControllerBase).GetMethod(action)!.GetParameters().Single().GetCustomAttribute<FromBodyAttribute>());
        }

        [Fact]
        public async Task Council_GetMinistries_PassesTheCouncilKindAndTheQuery()
        {
            var query = new MinistryQueryDTO { Search = "Pa" };

            var result = await WithContext(new CouncilController(_service)).GetMinistries(query);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal(MinistryKind.Council, _service.LastKind);
            Assert.Same(query, _service.LastArgument);
        }

        [Fact]
        public async Task Association_SaveMinistry_Created_Returns201WithTheAssociationKind()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Created, StatusMessage = ErrorMessages.SavedSuccessfully, ResultData = 4 };
            var input = new MinistryDTO { Name = "Legion" };

            var result = await WithContext(new AssociationController(_service)).SaveMinistry(input);

            Assert.Equal(StatusCodes.Status201Created, ActionResults.StatusOf(result));
            Assert.Equal(MinistryKind.Association, _service.LastKind);
            Assert.Same(input, _service.LastArgument);
        }

        [Fact]
        public async Task Community_UpdateMinistry_Conflict_Returns409WithTheCommunityKind()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Conflict, StatusMessage = ParishMessages.CommunityNameExists };

            var result = await WithContext(new CommunityController(_service)).UpdateMinistry(new MinistryUpdateDTO { Id = 3 });

            Assert.Equal(StatusCodes.Status409Conflict, ActionResults.StatusOf(result));
            Assert.Equal(MinistryKind.Community, _service.LastKind);
        }

        [Fact]
        public async Task Council_OtherReads_PassTheKindAndTheIds()
        {
            var controller = WithContext(new CouncilController(_service));

            await controller.GetMinistry(5);
            Assert.Equal(5, _service.LastArgument);
            await controller.GetMinistryOptions();
            Assert.Equal(MinistryKind.Council, _service.LastKind);
            var membersQuery = new MinistryMemberQueryDTO { MinistryId = 6 };
            await controller.GetMinistryMembers(membersQuery);
            Assert.Same(membersQuery, _service.LastArgument);
            await controller.GetMinistryMember(7);
            Assert.Equal(7, _service.LastArgument);
            var query = new PersonSearchQueryDTO { PersonType = 10 };
            await controller.SearchMinistryPeople(query);
            Assert.Same(query, _service.LastArgument);

            Assert.Equal([nameof(IMinistryService.GetMinistryAsync), nameof(IMinistryService.GetOptionsAsync), nameof(IMinistryService.GetMembersAsync), nameof(IMinistryService.GetMemberAsync), nameof(IMinistryService.SearchPeopleAsync)], _service.Calls);
        }

        [Fact]
        public async Task Council_MemberWritesAndDeletes_PassTheKindAndTheValues()
        {
            var controller = WithContext(new CouncilController(_service));
            var add = new MinistryMemberDTO { MinistryId = 3 };
            var update = new MinistryMemberUpdateDTO { Id = 9 };

            await controller.SaveMinistryMember(add);
            Assert.Same(add, _service.LastArgument);
            await controller.UpdateMinistryMember(update);
            Assert.Same(update, _service.LastArgument);
            await controller.DeleteMinistryMember(9);
            Assert.Equal(9, _service.LastArgument);
            var result = await controller.DeleteMinistry(3);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal(MinistryKind.Council, _service.LastKind);
            Assert.Equal([nameof(IMinistryService.AddMemberAsync), nameof(IMinistryService.UpdateMemberAsync), nameof(IMinistryService.DeleteMemberAsync), nameof(IMinistryService.DeleteMinistryAsync)], _service.Calls);
        }
    }
}
