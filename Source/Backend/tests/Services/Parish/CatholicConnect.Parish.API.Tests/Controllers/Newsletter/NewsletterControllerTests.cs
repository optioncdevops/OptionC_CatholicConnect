namespace CatholicConnect.Parish.API.Tests.Controllers.Newsletter
{
    /// <summary>
    /// Tests for <see cref="NewsletterController"/>: the class is protected by the token and the Newsletters feature (20, kept from the replaced Parish newsletters), no action carries its own feature; the save, update
    /// and set-current read a JSON body and the uploads a form; each action calls its shared service method once with the portal Parish and the request values, and maps the
    /// status of the ResultArgs to the HTTP answer (a file for the cover and the issue file).
    /// </summary>
    public class NewsletterControllerTests
    {
        private readonly FakeNewsletterService _service = new();

        private NewsletterController Controller()
        {
            return new NewsletterController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        [Fact]
        public void Class_RequiresATokenAndTheFeature()
        {
            Assert.NotNull(typeof(NewsletterController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.Equal(ParishFeature.Newsletters, typeof(NewsletterController).GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
            Assert.False(typeof(NewsletterController).GetCustomAttribute<FeatureAccessAttribute>()!.ReadIsEnough);
            Assert.Equal(20, (int)ParishFeature.Newsletters);
            Assert.Equal(NewsletterLimits.ParishNewsletterFeatureId, (int)ParishFeature.Newsletters);
            Assert.All(typeof(NewsletterController).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly), method => Assert.Null(method.GetCustomAttribute<FeatureAccessAttribute>()));
        }

        [Fact]
        public void Actions_CarryTheirVerbs()
        {
            foreach (string action in new[] { nameof(NewsletterController.GetNewsletterList), nameof(NewsletterController.GetNewsletterById), nameof(NewsletterController.GetNewsletterOptions), nameof(NewsletterController.GetCover), nameof(NewsletterController.GetIssueFile) })
            {
                Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(NewsletterController), action));
            }

            foreach (string action in new[] { nameof(NewsletterController.SaveNewsletter), nameof(NewsletterController.UploadCover), nameof(NewsletterController.UploadIssueFile) })
            {
                Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(typeof(NewsletterController), action));
            }

            foreach (string action in new[] { nameof(NewsletterController.UpdateNewsletter), nameof(NewsletterController.SetCurrentNewsletter) })
            {
                Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(typeof(NewsletterController), action));
            }

            foreach (string action in new[] { nameof(NewsletterController.DeleteNewsletter), nameof(NewsletterController.RemoveCover), nameof(NewsletterController.DeleteIssueFile) })
            {
                Assert.Single(ActionResults.AttributesOf<HttpDeleteAttribute>(typeof(NewsletterController), action));
            }
        }

        [Theory]
        [InlineData(nameof(NewsletterController.SaveNewsletter))]
        [InlineData(nameof(NewsletterController.UpdateNewsletter))]
        [InlineData(nameof(NewsletterController.SetCurrentNewsletter))]
        public void BodyActions_ReadTheirBodiesAsJson(string action)
        {
            Assert.NotNull(typeof(NewsletterController).GetMethod(action)!.GetParameters().Single().GetCustomAttribute<FromBodyAttribute>());
        }

        [Theory]
        [InlineData(nameof(NewsletterController.UploadCover))]
        [InlineData(nameof(NewsletterController.UploadIssueFile))]
        public void Uploads_ReadTheirBodiesAsAForm(string action)
        {
            Assert.NotNull(typeof(NewsletterController).GetMethod(action)!.GetParameters().Single().GetCustomAttribute<FromFormAttribute>());
        }

        [Fact]
        public async Task GetNewsletterList_ServiceSucceeds_ReturnsOkAndPassesThePortalAndQuery()
        {
            var query = new NewsletterQueryDTO { IsCurrent = true, Status = 2, PageSize = 100 };

            var result = await Controller().GetNewsletterList(query);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(INewsletterService.GetListAsync)], _service.Calls);
            Assert.Equal(NewsletterPortal.Parish, _service.LastPortal);
            Assert.Same(query, _service.LastArguments[0]);
        }

        [Fact]
        public async Task GetNewsletterById_ServiceAnswersNotFound_Returns404()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await Controller().GetNewsletterById(9);

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
            Assert.Equal([nameof(INewsletterService.GetByIdAsync)], _service.Calls);
            Assert.Equal(NewsletterPortal.Parish, _service.LastPortal);
            Assert.Equal(9, _service.LastArguments[0]);
        }

        [Fact]
        public async Task GetNewsletterOptions_ServiceSucceedsOrRefuses_ReturnsOkOr403()
        {
            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(await Controller().GetNewsletterOptions()));
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Forbidden, StatusMessage = ErrorMessages.Forbidden };
            Assert.Equal(StatusCodes.Status403Forbidden, ActionResults.StatusOf(await Controller().GetNewsletterOptions()));
            Assert.Equal([nameof(INewsletterService.GetOptionsAsync), nameof(INewsletterService.GetOptionsAsync)], _service.Calls);
            Assert.Equal(NewsletterPortal.Parish, _service.LastPortal);
        }

        [Fact]
        public async Task GetCover_ServiceReturnsAFileOrNotFound_ReturnsTheImageOr404()
        {
            byte[] content = [1, 2, 3];
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Success, ResultData = new FileDownloadResult { Content = content, ContentType = "image/png" } };

            var file = Assert.IsType<FileContentResult>(await Controller().GetCover(4));
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };
            var missing = await Controller().GetCover(4);

            Assert.Equal("image/png", file.ContentType);
            Assert.Equal(content, file.FileContents);
            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(missing));
            Assert.Equal([nameof(INewsletterService.GetCoverAsync), nameof(INewsletterService.GetCoverAsync)], _service.Calls);
            Assert.Equal(4, _service.LastArguments[0]);
        }

        [Fact]
        public async Task GetIssueFile_ServiceReturnsAPdf_ReturnsItWithItsName()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Success, ResultData = new FileDownloadResult { Content = [1], ContentType = "application/pdf", FileName = "Summer.pdf" } };

            var result = await Controller().GetIssueFile(4);

            Assert.Equal("Summer.pdf", Assert.IsType<FileContentResult>(result).FileDownloadName);
            Assert.Equal([nameof(INewsletterService.GetIssueFileAsync)], _service.Calls);
            Assert.Equal(NewsletterPortal.Parish, _service.LastPortal);
            Assert.Equal(4, _service.LastArguments[0]);
        }

        [Fact]
        public async Task SaveNewsletter_ServiceCreatesOrRefuses_Returns201Or422AndPassesTheBody()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Created, StatusMessage = ErrorMessages.SavedSuccessfully, ResultData = 8 };
            var input = new NewsletterDTO { Title = "T" };

            Assert.Equal(StatusCodes.Status201Created, ActionResults.StatusOf(await Controller().SaveNewsletter(input)));
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.UnprocessableEntity, StatusMessage = DPCommonMessages.NewsletterFileRequiredToPublish };
            Assert.Equal(StatusCodes.Status422UnprocessableEntity, ActionResults.StatusOf(await Controller().SaveNewsletter(input)));
            Assert.Equal([nameof(INewsletterService.AddAsync), nameof(INewsletterService.AddAsync)], _service.Calls);
            Assert.Equal(NewsletterPortal.Parish, _service.LastPortal);
            Assert.Same(input, _service.LastArguments[0]);
        }

        [Fact]
        public async Task UpdateNewsletter_ServiceAnswersNotFound_Returns404AndPassesTheBody()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };
            var input = new NewsletterUpdateDTO { Id = 8 };

            var result = await Controller().UpdateNewsletter(input);

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
            Assert.Equal([nameof(INewsletterService.UpdateAsync)], _service.Calls);
            Assert.Same(input, _service.LastArguments[0]);
        }

        [Fact]
        public async Task SetCurrentNewsletter_ServiceSucceeds_ReturnsOkAndPassesTheBody()
        {
            var input = new NewsletterCurrentDTO { Id = 8, IsCurrent = true };

            var result = await Controller().SetCurrentNewsletter(input);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(INewsletterService.SetCurrentAsync)], _service.Calls);
            Assert.Equal(NewsletterPortal.Parish, _service.LastPortal);
            Assert.Same(input, _service.LastArguments[0]);
        }

        [Fact]
        public async Task DeleteNewsletter_ServiceSucceeds_ReturnsOk()
        {
            var result = await Controller().DeleteNewsletter(8);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(INewsletterService.DeleteAsync)], _service.Calls);
            Assert.Equal(8, _service.LastArguments[0]);
        }

        [Fact]
        public async Task UploadCover_ServiceSucceeds_ReturnsOkAndPassesTheForm()
        {
            var input = new NewsletterCoverUploadDTO { NewsletterId = 8 };

            var result = await Controller().UploadCover(input);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(INewsletterService.UploadCoverAsync)], _service.Calls);
            Assert.Same(input, _service.LastArguments[0]);
        }

        [Fact]
        public async Task UploadIssueFile_ServiceCreatesOrRefuses_Returns201Or400()
        {
            var input = new NewsletterIssueFileUploadDTO { NewsletterId = 8 };
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Created, StatusMessage = DPCommonMessages.NewsFileUploaded, ResultData = 3 };

            Assert.Equal(StatusCodes.Status201Created, ActionResults.StatusOf(await Controller().UploadIssueFile(input)));
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.BadRequest, StatusMessage = DPCommonMessages.NewsletterFileInvalidType };
            Assert.Equal(StatusCodes.Status400BadRequest, ActionResults.StatusOf(await Controller().UploadIssueFile(input)));
            Assert.Equal([nameof(INewsletterService.UploadIssueFileAsync), nameof(INewsletterService.UploadIssueFileAsync)], _service.Calls);
            Assert.Same(input, _service.LastArguments[0]);
        }

        [Fact]
        public async Task RemoveCover_ServiceSucceeds_ReturnsOk()
        {
            var result = await Controller().RemoveCover(8);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(INewsletterService.RemoveCoverAsync)], _service.Calls);
            Assert.Equal(8, _service.LastArguments[0]);
        }

        [Fact]
        public async Task DeleteIssueFile_ServiceRefuses_Returns422()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.UnprocessableEntity, StatusMessage = DPCommonMessages.NewsletterPublishedFileRequired };

            var result = await Controller().DeleteIssueFile(8);

            Assert.Equal(StatusCodes.Status422UnprocessableEntity, ActionResults.StatusOf(result));
            Assert.Equal([nameof(INewsletterService.DeleteIssueFileAsync)], _service.Calls);
            Assert.Equal(8, _service.LastArguments[0]);
        }
    }
}
