namespace CatholicConnect.Event.API.Tests.Controllers.Badge
{
    /// <summary>
    /// Tests for <see cref="BadgeController"/>: the class needs a token and the Badges right, each action has its verb (Print Badges is a POST, so it needs Read/Write),
    /// calls its service method once with the bound arguments, maps the status of the ResultArgs to the HTTP answer and serves the image and the HTML documents only when
    /// the service returns a file.
    /// </summary>
    public class BadgeControllerTests
    {
        private readonly FakeBadgeService _service = new();

        private BadgeController Controller()
        {
            return new BadgeController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        private static ResultArgs Html()
        {
            return new ResultArgs { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.DataRetrievedSuccessfully, ResultData = new FileDownloadResult { Content = "<!DOCTYPE html>"u8.ToArray(), ContentType = BadgeLimits.HtmlContentType } };
        }

        [Fact]
        public void Class_RequiresATokenAndTheBadgesRight()
        {
            Assert.NotNull(typeof(BadgeController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.Null(typeof(BadgeController).GetCustomAttribute<AllowAnonymousAttribute>());
            Assert.Equal(EventFeature.Badges, typeof(BadgeController).GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
        }

        [Fact]
        public void Actions_HaveTheExpectedVerbs()
        {
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(BadgeController), nameof(BadgeController.GetBadgePeople)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(BadgeController), nameof(BadgeController.GetBadgeTemplates)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(BadgeController), nameof(BadgeController.GetBadgeTemplateById)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(BadgeController), nameof(BadgeController.GetBadgeTemplateImage)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(BadgeController), nameof(BadgeController.PreviewBadge)));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(typeof(BadgeController), nameof(BadgeController.SaveBadgeTemplate)));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(typeof(BadgeController), nameof(BadgeController.PrintBadges)));
            Assert.Single(ActionResults.AttributesOf<HttpDeleteAttribute>(typeof(BadgeController), nameof(BadgeController.DeleteBadgeTemplate)));
        }

        [Fact]
        public void Dtos_CarryNoParishAndNoAuditField()
        {
            foreach (var type in new[] { typeof(BadgeTemplateDTO), typeof(BadgePrintDTO), typeof(BadgePeopleQueryDTO) })
            {
                string[] names = [.. type.GetProperties().Select(property => property.Name)];

                Assert.DoesNotContain("ParishId", names);
                Assert.DoesNotContain("CreatedBy", names);
                Assert.DoesNotContain("UpdatedBy", names);
                Assert.DoesNotContain("IsSystem", names);
                Assert.DoesNotContain("BackgroundFile", names);
            }
        }

        [Fact]
        public async Task GetBadgePeople_ServiceSucceeds_ReturnsOkAndPassesTheQuery()
        {
            var query = new BadgePeopleQueryDTO { EventId = 3, Role = 2 };

            var result = await Controller().GetBadgePeople(query);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IBadgeService.GetBadgePeopleAsync)], _service.Calls);
            Assert.Same(query, _service.LastArgument);
        }

        [Fact]
        public async Task GetBadgeTemplates_ServiceSucceeds_ReturnsOkAndPassesTheEvent()
        {
            var result = await Controller().GetBadgeTemplates(3);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IBadgeService.GetBadgeTemplatesAsync)], _service.Calls);
            Assert.Equal(3, _service.LastEventId);
        }

        [Fact]
        public async Task GetBadgeTemplateById_ServiceAnswersNotFound_Returns404AndPassesTheIds()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await Controller().GetBadgeTemplateById(3, 9);

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IBadgeService.GetBadgeTemplateByIdAsync)], _service.Calls);
            Assert.Equal((3, 9), (_service.LastEventId, _service.LastId));
        }

        [Fact]
        public async Task GetBadgeTemplateImage_ServiceReturnsAFile_ReturnsTheImage()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.DataRetrievedSuccessfully, ResultData = new FileDownloadResult { Content = [1, 2], ContentType = "image/png" } };

            var result = await Controller().GetBadgeTemplateImage(3, 9);

            var file = Assert.IsType<FileContentResult>(result);
            Assert.Equal("image/png", file.ContentType);
            Assert.Equal((3, 9), (_service.LastEventId, _service.LastId));
        }

        [Fact]
        public async Task GetBadgeTemplateImage_NoBackground_Returns404()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await Controller().GetBadgeTemplateImage(3, 9);

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task PreviewBadge_ServiceReturnsTheDocument_ReturnsHtml()
        {
            _service.Answer = Html();

            var result = await Controller().PreviewBadge(3, 9);

            var file = Assert.IsType<FileContentResult>(result);
            Assert.Equal(BadgeLimits.HtmlContentType, file.ContentType);
            Assert.Equal([nameof(IBadgeService.PreviewBadgeAsync)], _service.Calls);
            Assert.Equal((3, 9), (_service.LastEventId, _service.LastId));
        }

        [Fact]
        public async Task SaveBadgeTemplate_ServiceCreates_Returns201AndPassesTheForm()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Created, StatusMessage = ErrorMessages.SavedSuccessfully, ResultData = 9 };
            var input = new BadgeTemplateDTO { Title = "Gold", BodyText = "[NAME]", TextColor = "#000000", FontSize = 24, Alignment = 2 };

            var result = await Controller().SaveBadgeTemplate(3, input);

            Assert.Equal(StatusCodes.Status201Created, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IBadgeService.SaveBadgeTemplateAsync)], _service.Calls);
            Assert.Equal(3, _service.LastEventId);
            Assert.Same(input, _service.LastArgument);
        }

        [Fact]
        public async Task SaveBadgeTemplate_TitleExists_Returns409()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Conflict, StatusMessage = EventMessages.BadgeTitleExists };

            var result = await Controller().SaveBadgeTemplate(3, new BadgeTemplateDTO());

            Assert.Equal(StatusCodes.Status409Conflict, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task PrintBadges_ServiceReturnsTheDocument_ReturnsHtmlAndPassesTheBody()
        {
            _service.Answer = Html();
            var input = new BadgePrintDTO { EventId = 3, TemplateId = 9, Keys = ["A41", "S3"] };

            var result = await Controller().PrintBadges(input);

            var file = Assert.IsType<FileContentResult>(result);
            Assert.Equal(BadgeLimits.HtmlContentType, file.ContentType);
            Assert.Equal([nameof(IBadgeService.PrintBadgesAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
        }

        [Fact]
        public async Task PrintBadges_NobodyOfTheEvent_Returns404()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await Controller().PrintBadges(new BadgePrintDTO { EventId = 3, TemplateId = 9, Keys = ["A41"] });

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task DeleteBadgeTemplate_SystemTemplate_Returns409AndPassesTheIds()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Conflict, StatusMessage = EventMessages.BadgeSystemTemplate };

            var result = await Controller().DeleteBadgeTemplate(3, 1);

            Assert.Equal(StatusCodes.Status409Conflict, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IBadgeService.DeleteBadgeTemplateAsync)], _service.Calls);
            Assert.Equal((3, 1), (_service.LastEventId, _service.LastId));
        }
    }
}
