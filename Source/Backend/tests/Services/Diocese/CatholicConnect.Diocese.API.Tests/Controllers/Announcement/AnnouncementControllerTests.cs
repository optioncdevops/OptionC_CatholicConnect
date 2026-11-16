namespace CatholicConnect.Diocese.API.Tests.Controllers.Announcement
{
    /// <summary>
    /// Tests for <see cref="AnnouncementController"/>: token and feature right required, each action has its verb, calls its service method
    /// once with the bound value and maps the status of the ResultArgs to the HTTP answer.
    /// </summary>
    public class AnnouncementControllerTests
    {
        private readonly FakeAnnouncementService _service = new();

        [Fact]
        public void Class_RequiresATokenAndTheAnnouncementsFeature()
        {
            Assert.NotNull(typeof(AnnouncementController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.Equal(DioceseFeature.Announcements, typeof(AnnouncementController).GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
            Assert.Equal(5, (int)DioceseFeature.Announcements);
        }

        [Theory]
        [InlineData(nameof(AnnouncementController.GetAnnouncements), typeof(HttpGetAttribute))]
        [InlineData(nameof(AnnouncementController.GetAnnouncement), typeof(HttpGetAttribute))]
        [InlineData(nameof(AnnouncementController.GetAnnouncementOptions), typeof(HttpGetAttribute))]
        [InlineData(nameof(AnnouncementController.SaveAnnouncement), typeof(HttpPostAttribute))]
        [InlineData(nameof(AnnouncementController.UpdateAnnouncement), typeof(HttpPutAttribute))]
        [InlineData(nameof(AnnouncementController.DeleteAnnouncement), typeof(HttpDeleteAttribute))]
        public void Action_HasItsVerb(string action, Type verb)
        {
            Assert.Contains(typeof(AnnouncementController).GetMethod(action)!.GetCustomAttributes(), attribute => attribute.GetType() == verb);
        }

        [Fact]
        public void Controller_PublicActionsAreExactlyTheSixAnnouncementActions()
        {
            string[] actions = [.. typeof(AnnouncementController).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Select(method => method.Name)];

            Assert.Equal([nameof(AnnouncementController.DeleteAnnouncement), nameof(AnnouncementController.GetAnnouncement), nameof(AnnouncementController.GetAnnouncementOptions), nameof(AnnouncementController.GetAnnouncements), nameof(AnnouncementController.SaveAnnouncement), nameof(AnnouncementController.UpdateAnnouncement)], actions.Order());
        }

        [Fact]
        public async Task GetAnnouncements_ServiceSucceeds_ReturnsOkAndPassesTheQuery()
        {
            var query = new AnnouncementQueryDTO { PageNumber = 2, FromDate = new DateTime(2026, 1, 1), ToDate = new DateTime(2026, 6, 30) };

            var result = await new AnnouncementController(_service).GetAnnouncements(query);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IAnnouncementService.GetAnnouncementListAsync)], _service.Calls);
            Assert.Same(query, _service.LastArgument);
        }

        [Fact]
        public async Task GetAnnouncements_ServiceAnswersForbidden_Returns403()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Forbidden, StatusMessage = DioceseMessages.AnnouncementRangeForbidden };

            var result = await new AnnouncementController(_service).GetAnnouncements(new AnnouncementQueryDTO());

            Assert.Equal(StatusCodes.Status403Forbidden, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task GetAnnouncement_ServiceAnswersNotFound_Returns404()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await new AnnouncementController(_service).GetAnnouncement(5);

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IAnnouncementService.GetAnnouncementByIdAsync)], _service.Calls);
            Assert.Equal(5, _service.LastArgument);
        }

        [Fact]
        public async Task GetAnnouncementOptions_ServiceSucceeds_ReturnsOk()
        {
            var result = await new AnnouncementController(_service).GetAnnouncementOptions();

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IAnnouncementService.GetAnnouncementOptionsAsync)], _service.Calls);
        }

        [Fact]
        public async Task SaveAnnouncement_ServiceAnswersCreated_Returns201()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Created, StatusMessage = ErrorMessages.SavedSuccessfully, ResultData = 9 };
            var input = new AnnouncementDTO();

            var result = await new AnnouncementController(_service).SaveAnnouncement(input);

            Assert.Equal(StatusCodes.Status201Created, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IAnnouncementService.AddAnnouncementAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
        }

        [Theory]
        [InlineData(ErrorCodes.Conflict, StatusCodes.Status409Conflict)]
        [InlineData(ErrorCodes.UnprocessableEntity, StatusCodes.Status422UnprocessableEntity)]
        public async Task SaveAnnouncement_ServiceRefuses_ReturnsItsStatus(int code, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = "x" };

            var result = await new AnnouncementController(_service).SaveAnnouncement(new AnnouncementDTO());

            Assert.Equal(http, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task UpdateAnnouncement_ServiceSucceeds_ReturnsOkAndPassesTheBody()
        {
            var input = new AnnouncementUpdateDTO { Id = 5 };

            var result = await new AnnouncementController(_service).UpdateAnnouncement(input);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IAnnouncementService.UpdateAnnouncementAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
        }

        [Theory]
        [InlineData(ErrorCodes.Forbidden, StatusCodes.Status403Forbidden)]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        [InlineData(ErrorCodes.Conflict, StatusCodes.Status409Conflict)]
        public async Task UpdateAnnouncement_ServiceRefuses_ReturnsItsStatus(int code, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = "x" };

            var result = await new AnnouncementController(_service).UpdateAnnouncement(new AnnouncementUpdateDTO { Id = 5 });

            Assert.Equal(http, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task DeleteAnnouncement_ServiceSucceeds_ReturnsOkAndPassesTheId()
        {
            var result = await new AnnouncementController(_service).DeleteAnnouncement(5);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IAnnouncementService.DeleteAnnouncementAsync)], _service.Calls);
            Assert.Equal(5, _service.LastArgument);
        }

        [Fact]
        public async Task DeleteAnnouncement_NotTheAuthor_Returns403()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Forbidden, StatusMessage = DioceseMessages.AnnouncementNotAuthor };

            var result = await new AnnouncementController(_service).DeleteAnnouncement(5);

            Assert.Equal(StatusCodes.Status403Forbidden, ActionResults.StatusOf(result));
        }
    }
}
