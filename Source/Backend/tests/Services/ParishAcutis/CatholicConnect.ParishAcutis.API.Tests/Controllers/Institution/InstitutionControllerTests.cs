namespace CatholicConnect.ParishAcutis.API.Tests.Controllers.Institution
{
    /// <summary>
    /// Tests for <see cref="InstitutionController"/>: the class is protected by the token and the Institutions right, every action is a GET with its catalog name
    /// (the screen is read only), calls its service method once with the bound argument and maps the status of the ResultArgs to the HTTP answer.
    /// </summary>
    public class InstitutionControllerTests
    {
        private static readonly string[] _actions = [nameof(InstitutionController.GetInstitutions), nameof(InstitutionController.GetInstitution), nameof(InstitutionController.GetInstitutionOptions), nameof(InstitutionController.GetInstitutionSummary)];

        private readonly FakeInstitutionService _service = new();

        private InstitutionController Controller()
        {
            return new InstitutionController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        [Fact]
        public void Class_RequiresATokenAndTheInstitutionsRight()
        {
            Assert.NotNull(typeof(InstitutionController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.Equal(ParishAcutisFeature.Institutions, typeof(InstitutionController).GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
        }

        [Fact]
        public void Actions_AreGetsWithTheirCatalogNames()
        {
            var type = typeof(InstitutionController);
            foreach (string action in _actions)
            {
                Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(type, action));
                Assert.Equal(action, Assert.Single(ActionResults.AttributesOf<ActionNameAttribute>(type, action)).Name);
            }
        }

        [Fact]
        public async Task GetInstitutions_ServiceSucceeds_ReturnsOkAndPassesTheQuery()
        {
            var query = new InstitutionQueryDTO { DioceseId = 4, SponsorKind = 2 };

            var result = await Controller().GetInstitutions(query);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IInstitutionService.GetInstitutionListAsync)], _service.Calls);
            Assert.Same(query, _service.LastArgument);
        }

        [Fact]
        public async Task GetInstitution_ServiceAnswersNotFound_Returns404()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await Controller().GetInstitution(9);

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IInstitutionService.GetInstitutionByIdAsync)], _service.Calls);
            Assert.Equal(9, _service.LastArgument);
        }

        [Fact]
        public async Task GetInstitutionOptions_ServiceSucceeds_ReturnsOk()
        {
            var result = await Controller().GetInstitutionOptions();

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IInstitutionService.GetInstitutionOptionsAsync)], _service.Calls);
        }

        [Theory]
        [InlineData(ErrorCodes.Success, StatusCodes.Status200OK)]
        [InlineData(ErrorCodes.UnAuthorized, StatusCodes.Status401Unauthorized)]
        [InlineData(ErrorCodes.InternalServerError, StatusCodes.Status500InternalServerError)]
        public async Task GetInstitutionSummary_MapsTheServiceStatus(int code, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = ErrorMessages.Success };

            var result = await Controller().GetInstitutionSummary();

            Assert.Equal(http, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IInstitutionService.GetInstitutionSummaryAsync)], _service.Calls);
        }
    }
}
