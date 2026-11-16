namespace CatholicConnect.Diocese.API.Tests.Controllers.Ministry
{
    /// <summary>
    /// Tests for the four ministry controllers (Council, Commission, Association, Community): token and feature right required, each action has its verb, calls its service method once
    /// with its own kind and the bound value, and maps the status of the ResultArgs to the HTTP answer. One theory runs every check on every controller.
    /// </summary>
    public class MinistryControllerTests
    {
        private readonly FakeMinistryService _service = new();

        /// <summary>Gets the controllers under test: type, feature, kind, singular and plural action noun.</summary>
        public static TheoryData<Type, DioceseFeature, MinistryKind, string, string> Controllers { get; } = new()
        {
            { typeof(CouncilController), DioceseFeature.Council, MinistryKind.Council, "Council", "Councils" },
            { typeof(CommissionController), DioceseFeature.Commissions, MinistryKind.Commission, "Commission", "Commissions" },
            { typeof(AssociationController), DioceseFeature.Associations, MinistryKind.Association, "Association", "Associations" },
            { typeof(CommunityController), DioceseFeature.Communities, MinistryKind.Community, "Community", "Communities" }
        };

        private async Task<IActionResult> Call(Type controller, string action, params object?[] arguments)
        {
            object instance = Activator.CreateInstance(controller, _service)!;
            return await (Task<IActionResult>)controller.GetMethod(action)!.Invoke(instance, arguments)!;
        }

        [Theory]
        [MemberData(nameof(Controllers))]
        public void Class_RequiresATokenAndItsFeature(Type controller, DioceseFeature feature, MinistryKind kind, string single, string plural)
        {
            ArgumentNullException.ThrowIfNull(controller);
            Assert.NotNull(controller.GetCustomAttribute<AuthorizeAttribute>());
            Assert.Equal(feature, controller.GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
            Assert.NotEmpty(single);
            Assert.NotEmpty(plural);
            Assert.True(Enum.IsDefined(kind));
        }

        [Theory]
        [MemberData(nameof(Controllers))]
        public void Controller_PublicActionsAreExactlyTheSixActionsOfItsNoun(Type controller, DioceseFeature feature, MinistryKind kind, string single, string plural)
        {
            ArgumentNullException.ThrowIfNull(controller);
            string[] actions = [.. controller.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Select(method => method.Name)];

            Assert.Equal(new[] { $"Delete{single}", $"Get{plural}", $"Get{single}", $"Get{single}Options", $"Save{single}", $"Update{single}" }.Order(), actions.Order());
            Assert.True(Enum.IsDefined(feature));
            Assert.True(Enum.IsDefined(kind));
        }

        [Theory]
        [MemberData(nameof(Controllers))]
        public void Actions_HaveTheirVerbAndTheirActionName(Type controller, DioceseFeature feature, MinistryKind kind, string single, string plural)
        {
            ArgumentNullException.ThrowIfNull(controller);
            Assert.Contains(controller.GetMethod($"Get{plural}")!.GetCustomAttributes(), attribute => attribute is HttpGetAttribute);
            Assert.Contains(controller.GetMethod($"Get{single}")!.GetCustomAttributes(), attribute => attribute is HttpGetAttribute);
            Assert.Contains(controller.GetMethod($"Get{single}Options")!.GetCustomAttributes(), attribute => attribute is HttpGetAttribute);
            Assert.Contains(controller.GetMethod($"Save{single}")!.GetCustomAttributes(), attribute => attribute is HttpPostAttribute);
            Assert.Contains(controller.GetMethod($"Update{single}")!.GetCustomAttributes(), attribute => attribute is HttpPutAttribute);
            Assert.Contains(controller.GetMethod($"Delete{single}")!.GetCustomAttributes(), attribute => attribute is HttpDeleteAttribute);
            Assert.Equal($"Save{single}", controller.GetMethod($"Save{single}")!.GetCustomAttribute<ActionNameAttribute>()!.Name);
            Assert.True(Enum.IsDefined(feature));
            Assert.True(Enum.IsDefined(kind));
        }

        [Theory]
        [MemberData(nameof(Controllers))]
        public async Task GetList_PassesItsKindAndTheQuery(Type controller, DioceseFeature feature, MinistryKind kind, string single, string plural)
        {
            ArgumentNullException.ThrowIfNull(controller);
            var query = new MinistryQueryDTO { PageNumber = 2 };

            var result = await Call(controller, $"Get{plural}", query);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IMinistryService.GetMinistryListAsync)], _service.Calls);
            Assert.Equal(kind, _service.LastKind);
            Assert.Same(query, _service.LastArgument);
            Assert.True(Enum.IsDefined(feature));
            Assert.NotEmpty(single);
        }

        [Theory]
        [MemberData(nameof(Controllers))]
        public async Task Get_ServiceAnswersNotFound_Returns404WithItsKind(Type controller, DioceseFeature feature, MinistryKind kind, string single, string plural)
        {
            ArgumentNullException.ThrowIfNull(controller);
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await Call(controller, $"Get{single}", 5);

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IMinistryService.GetMinistryByIdAsync)], _service.Calls);
            Assert.Equal(kind, _service.LastKind);
            Assert.Equal(5, _service.LastArgument);
            Assert.True(Enum.IsDefined(feature));
            Assert.NotEmpty(plural);
        }

        [Theory]
        [MemberData(nameof(Controllers))]
        public async Task GetOptions_PassesItsKindAndTheQuery(Type controller, DioceseFeature feature, MinistryKind kind, string single, string plural)
        {
            ArgumentNullException.ThrowIfNull(controller);
            var query = new MinistryPersonQueryDTO { Search = "Pa" };

            var result = await Call(controller, $"Get{single}Options", query);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IMinistryService.GetMinistryOptionsAsync)], _service.Calls);
            Assert.Equal(kind, _service.LastKind);
            Assert.Same(query, _service.LastArgument);
            Assert.True(Enum.IsDefined(feature));
            Assert.NotEmpty(plural);
        }

        [Theory]
        [MemberData(nameof(Controllers))]
        public async Task Save_ServiceAnswersCreated_Returns201WithItsKind(Type controller, DioceseFeature feature, MinistryKind kind, string single, string plural)
        {
            ArgumentNullException.ThrowIfNull(controller);
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Created, StatusMessage = ErrorMessages.SavedSuccessfully, ResultData = 9 };
            var input = new MinistryDTO();

            var result = await Call(controller, $"Save{single}", input);

            Assert.Equal(StatusCodes.Status201Created, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IMinistryService.AddMinistryAsync)], _service.Calls);
            Assert.Equal(kind, _service.LastKind);
            Assert.Same(input, _service.LastArgument);
            Assert.True(Enum.IsDefined(feature));
            Assert.NotEmpty(plural);
        }

        [Theory]
        [MemberData(nameof(Controllers))]
        public async Task Save_ServiceAnswersConflict_Returns409(Type controller, DioceseFeature feature, MinistryKind kind, string single, string plural)
        {
            ArgumentNullException.ThrowIfNull(controller);
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Conflict, StatusMessage = "x" };

            var result = await Call(controller, $"Save{single}", new MinistryDTO());

            Assert.Equal(StatusCodes.Status409Conflict, ActionResults.StatusOf(result));
            Assert.True(Enum.IsDefined(feature));
            Assert.True(Enum.IsDefined(kind));
            Assert.NotEmpty(plural);
        }

        [Theory]
        [MemberData(nameof(Controllers))]
        public async Task Save_ServiceAnswersUnprocessable_Returns422(Type controller, DioceseFeature feature, MinistryKind kind, string single, string plural)
        {
            ArgumentNullException.ThrowIfNull(controller);
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.UnprocessableEntity, StatusMessage = "x" };

            var result = await Call(controller, $"Save{single}", new MinistryDTO());

            Assert.Equal(StatusCodes.Status422UnprocessableEntity, ActionResults.StatusOf(result));
            Assert.True(Enum.IsDefined(feature));
            Assert.True(Enum.IsDefined(kind));
            Assert.NotEmpty(plural);
        }

        [Theory]
        [MemberData(nameof(Controllers))]
        public async Task Update_PassesItsKindAndTheBody(Type controller, DioceseFeature feature, MinistryKind kind, string single, string plural)
        {
            ArgumentNullException.ThrowIfNull(controller);
            var input = new MinistryUpdateDTO { Id = 3 };

            var result = await Call(controller, $"Update{single}", input);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IMinistryService.UpdateMinistryAsync)], _service.Calls);
            Assert.Equal(kind, _service.LastKind);
            Assert.Same(input, _service.LastArgument);
            Assert.True(Enum.IsDefined(feature));
            Assert.NotEmpty(plural);
        }

        [Theory]
        [MemberData(nameof(Controllers))]
        public async Task Delete_PassesItsKindAndTheId(Type controller, DioceseFeature feature, MinistryKind kind, string single, string plural)
        {
            ArgumentNullException.ThrowIfNull(controller);
            var result = await Call(controller, $"Delete{single}", 7);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IMinistryService.DeleteMinistryAsync)], _service.Calls);
            Assert.Equal(kind, _service.LastKind);
            Assert.Equal(7, _service.LastArgument);
            Assert.True(Enum.IsDefined(feature));
            Assert.NotEmpty(plural);
        }

        [Fact]
        public void TheFourControllers_UseFourDifferentKindsAndFeatures()
        {
            Assert.Equal(4, Controllers.Select(row => (MinistryKind)row[2]).Distinct().Count());
            Assert.Equal(4, Controllers.Select(row => (DioceseFeature)row[1]).Distinct().Count());
        }

        [Fact]
        public void TheFeatureIdsAreTheLegacyMenuIds()
        {
            Assert.Equal(19, (int)DioceseFeature.Council);
            Assert.Equal(20, (int)DioceseFeature.Commissions);
            Assert.Equal(21, (int)DioceseFeature.Associations);
            Assert.Equal(22, (int)DioceseFeature.Communities);
        }
    }
}
