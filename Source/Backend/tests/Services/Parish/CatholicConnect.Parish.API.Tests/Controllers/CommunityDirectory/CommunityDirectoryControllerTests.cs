namespace CatholicConnect.Parish.API.Tests.Controllers.CommunityDirectory
{
    /// <summary>
    /// Tests for <see cref="CommunityDirectoryController"/>: the class is protected by the token and the Community Directory right, every action is a GET with its catalog name
    /// (the page is read only), calls its service method once with the bound argument and maps the status of the ResultArgs to the HTTP answer.
    /// </summary>
    public class CommunityDirectoryControllerTests
    {
        private static readonly string[] _actions = [nameof(CommunityDirectoryController.GetCommunityDirectorySummary), nameof(CommunityDirectoryController.GetCommunityDirectoryFamilies), nameof(CommunityDirectoryController.GetCommunityDirectoryStaff), nameof(CommunityDirectoryController.GetCommunityDirectoryMinistries), nameof(CommunityDirectoryController.GetCommunityDirectoryParish), nameof(CommunityDirectoryController.GetCommunityDirectoryCouncils), nameof(CommunityDirectoryController.GetCommunityDirectoryMeetings), nameof(CommunityDirectoryController.GetCommunityDirectorySchools), nameof(CommunityDirectoryController.SearchCommunityDirectory), nameof(CommunityDirectoryController.GetCommunityDirectoryLetters)];

        private readonly FakeCommunityDirectoryService _service = new();

        private CommunityDirectoryController Controller()
        {
            return new CommunityDirectoryController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        [Fact]
        public void Class_RequiresATokenAndTheCommunityDirectoryRight()
        {
            Assert.NotNull(typeof(CommunityDirectoryController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.Equal(ParishFeature.CommunityDirectory, typeof(CommunityDirectoryController).GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
        }

        [Fact]
        public void Actions_AreGetsWithTheirCatalogNames()
        {
            var type = typeof(CommunityDirectoryController);
            foreach (string action in _actions)
            {
                Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(type, action));
                Assert.Equal(action, Assert.Single(ActionResults.AttributesOf<ActionNameAttribute>(type, action)).Name);
            }
        }

        [Theory]
        [InlineData(ErrorCodes.Success, StatusCodes.Status200OK)]
        [InlineData(ErrorCodes.BadRequest, StatusCodes.Status400BadRequest)]
        [InlineData(ErrorCodes.UnAuthorized, StatusCodes.Status401Unauthorized)]
        [InlineData(ErrorCodes.InternalServerError, StatusCodes.Status500InternalServerError)]
        public async Task GetCommunityDirectorySummary_MapsTheServiceStatus(int code, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = ErrorMessages.Success };

            var result = await Controller().GetCommunityDirectorySummary();

            Assert.Equal(http, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ICommunityDirectoryService.GetSummaryAsync)], _service.Calls);
            Assert.Null(_service.LastArgument);
        }

        [Fact]
        public async Task GetCommunityDirectoryFamilies_ServiceSucceeds_ReturnsOkAndPassesTheQuery()
        {
            var query = new CommunityDirectoryFamilyQueryDTO { Letter = "J" };

            var result = await Controller().GetCommunityDirectoryFamilies(query);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ICommunityDirectoryService.GetFamilyListAsync)], _service.Calls);
            Assert.Same(query, _service.LastArgument);
        }

        [Fact]
        public async Task GetCommunityDirectoryStaff_ServiceSucceeds_ReturnsOkAndPassesTheQuery()
        {
            var query = new CommunityDirectoryQueryDTO();

            var result = await Controller().GetCommunityDirectoryStaff(query);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ICommunityDirectoryService.GetStaffListAsync)], _service.Calls);
            Assert.Same(query, _service.LastArgument);
        }

        [Fact]
        public async Task GetCommunityDirectoryMinistries_ServiceSucceeds_ReturnsOkAndPassesTheQuery()
        {
            var query = new CommunityDirectoryMinistryQueryDTO { Kind = MinistryKind.Association };

            var result = await Controller().GetCommunityDirectoryMinistries(query);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ICommunityDirectoryService.GetMinistryListAsync)], _service.Calls);
            Assert.Same(query, _service.LastArgument);
        }

        [Fact]
        public async Task TabActions_ServiceSucceeds_ReturnOkAndCallTheirServiceMethods()
        {
            var controller = Controller();

            IActionResult[] results = [await controller.GetCommunityDirectoryParish(), await controller.GetCommunityDirectoryCouncils(), await controller.GetCommunityDirectoryMeetings(), await controller.GetCommunityDirectorySchools(), await controller.GetCommunityDirectoryLetters()];

            Assert.All(results, result => Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result)));
            Assert.Equal([nameof(ICommunityDirectoryService.GetParishAsync), nameof(ICommunityDirectoryService.GetCouncilsAsync), nameof(ICommunityDirectoryService.GetMeetingsAsync), nameof(ICommunityDirectoryService.GetSchoolsAsync), nameof(ICommunityDirectoryService.GetLettersAsync)], _service.Calls);
        }

        [Fact]
        public async Task SearchCommunityDirectory_ServiceSucceeds_ReturnsOkAndPassesTheQuery()
        {
            var query = new CommunityDirectoryQueryDTO { Search = "john" };

            var result = await Controller().SearchCommunityDirectory(query);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ICommunityDirectoryService.SearchAsync)], _service.Calls);
            Assert.Same(query, _service.LastArgument);
        }
    }
}
