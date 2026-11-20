namespace CatholicConnect.Diocese.API.Tests.Controllers.Congregation
{
    /// <summary>
    /// Tests for <see cref="MenCongregationAbsenceController"/> and <see cref="WomenCongregationAbsenceController"/> over <see cref="CongregationAbsenceControllerBase"/>:
    /// each class is protected by the token and its own menu feature, the actions carry their verbs and no action-level feature, the writes read a JSON body, and each
    /// action calls its shared service method once with the controller's type and maps the status.
    /// </summary>
    public class CongregationAbsenceControllerTests
    {
        private readonly FakeCongregationAbsenceService _service = new();

        /// <summary>Gets the two controllers with their type.</summary>
        public static TheoryData<string, CongregationType> Controllers { get; } = new() { { nameof(MenCongregationAbsenceController), CongregationType.Men }, { nameof(WomenCongregationAbsenceController), CongregationType.Women } };

        private CongregationAbsenceControllerBase Controller(string name)
        {
            CongregationAbsenceControllerBase controller = name == nameof(MenCongregationAbsenceController) ? new MenCongregationAbsenceController(_service) : new WomenCongregationAbsenceController(_service);
            controller.ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() };
            return controller;
        }

        [Fact]
        public void Classes_RequireATokenAndTheirOwnFeature()
        {
            Assert.NotNull(typeof(MenCongregationAbsenceController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.NotNull(typeof(WomenCongregationAbsenceController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.Equal(DioceseFeature.ReligiousMenCongregations, typeof(MenCongregationAbsenceController).GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
            Assert.Equal(DioceseFeature.ReligiousWomenCongregations, typeof(WomenCongregationAbsenceController).GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
            Assert.Null(typeof(CongregationAbsenceControllerBase).GetCustomAttribute<FeatureAccessAttribute>());
        }

        [Fact]
        public void Actions_CarryTheirVerbsBodiesAndNoActionLevelFeature()
        {
            var type = typeof(CongregationAbsenceControllerBase);
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(type, nameof(CongregationAbsenceControllerBase.GetAbsences)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(type, nameof(CongregationAbsenceControllerBase.GetAbsence)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(type, nameof(CongregationAbsenceControllerBase.GetAbsenceOptions)));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(type, nameof(CongregationAbsenceControllerBase.SaveAbsence)));
            Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(type, nameof(CongregationAbsenceControllerBase.UpdateAbsence)));
            Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(type, nameof(CongregationAbsenceControllerBase.RecordReturn)));
            Assert.Single(ActionResults.AttributesOf<HttpDeleteAttribute>(type, nameof(CongregationAbsenceControllerBase.DeleteAbsence)));
            foreach (string action in new[] { nameof(CongregationAbsenceControllerBase.SaveAbsence), nameof(CongregationAbsenceControllerBase.UpdateAbsence), nameof(CongregationAbsenceControllerBase.RecordReturn) })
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
        public async Task GetAbsences_PassesTheTypeAndQuery(string name, CongregationType type)
        {
            var query = new CongregationAbsenceQueryDTO { MemberId = 4, Status = 2 };

            var result = await Controller(name).GetAbsences(query);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ICongregationAbsenceService.GetListAsync)], _service.Calls);
            Assert.Equal(type, _service.LastKind);
            Assert.Same(query, _service.LastArgument);
        }

        [Theory]
        [MemberData(nameof(Controllers))]
        public async Task GetAbsence_PassesTheTypeAndIdentifier(string name, CongregationType type)
        {
            var result = await Controller(name).GetAbsence(5);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ICongregationAbsenceService.GetByIdAsync)], _service.Calls);
            Assert.Equal(type, _service.LastKind);
            Assert.Equal(5, _service.LastArgument);
        }

        [Theory]
        [MemberData(nameof(Controllers))]
        public async Task GetAbsenceOptions_PassesTheType(string name, CongregationType type)
        {
            var result = await Controller(name).GetAbsenceOptions();

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ICongregationAbsenceService.GetOptionsAsync)], _service.Calls);
            Assert.Equal(type, _service.LastKind);
        }

        [Theory]
        [MemberData(nameof(Controllers))]
        public async Task SaveAbsence_Created_Returns201(string name, CongregationType type)
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Created, StatusMessage = ErrorMessages.SavedSuccessfully, ResultData = 9 };
            var input = new CongregationAbsenceDTO { MemberId = 4, AbsencePurposeId = 1, CountryId = 2, City = "Rome" };

            var result = await Controller(name).SaveAbsence(input);

            Assert.Equal(StatusCodes.Status201Created, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ICongregationAbsenceService.AddAsync)], _service.Calls);
            Assert.Equal(type, _service.LastKind);
            Assert.Same(input, _service.LastArgument);
        }

        [Fact]
        public async Task SaveAbsence_Overlaps_Returns409()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Conflict, StatusMessage = DPCommonMessages.AbsenceOverlaps };

            var result = await Controller(nameof(WomenCongregationAbsenceController)).SaveAbsence(new CongregationAbsenceDTO { MemberId = 4 });

            Assert.Equal(StatusCodes.Status409Conflict, ActionResults.StatusOf(result));
        }

        [Theory]
        [MemberData(nameof(Controllers))]
        public async Task UpdateAbsence_PassesTheTypeAndForm(string name, CongregationType type)
        {
            var input = new CongregationAbsenceUpdateDTO { Id = 5 };

            var result = await Controller(name).UpdateAbsence(input);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ICongregationAbsenceService.UpdateAsync)], _service.Calls);
            Assert.Equal(type, _service.LastKind);
            Assert.Same(input, _service.LastArgument);
        }

        [Theory]
        [MemberData(nameof(Controllers))]
        public async Task RecordReturn_PassesTheTypeAndForm(string name, CongregationType type)
        {
            var input = new CongregationAbsenceReturnDTO { Id = 5, ReturnDate = DateTime.UtcNow.Date };

            var result = await Controller(name).RecordReturn(input);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ICongregationAbsenceService.RecordReturnAsync)], _service.Calls);
            Assert.Equal(type, _service.LastKind);
            Assert.Same(input, _service.LastArgument);
        }

        [Fact]
        public async Task RecordReturn_AlreadyReturned_Returns409()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Conflict, StatusMessage = DPCommonMessages.AbsenceAlreadyReturned };

            var result = await Controller(nameof(MenCongregationAbsenceController)).RecordReturn(new CongregationAbsenceReturnDTO { Id = 5 });

            Assert.Equal(StatusCodes.Status409Conflict, ActionResults.StatusOf(result));
        }

        [Theory]
        [MemberData(nameof(Controllers))]
        public async Task DeleteAbsence_PassesTheTypeAndIdentifier(string name, CongregationType type)
        {
            var result = await Controller(name).DeleteAbsence(5);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ICongregationAbsenceService.DeleteAsync)], _service.Calls);
            Assert.Equal(type, _service.LastKind);
            Assert.Equal(5, _service.LastArgument);
        }
    }
}
