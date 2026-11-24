namespace CatholicConnect.Parish.API.Tests.Controllers.Circular
{
    /// <summary>
    /// Tests for <see cref="CircularController"/>: the class is protected by the token and the Circulars feature (116), no action carries its own feature; the Parish portal has
    /// the acknowledge action and no acknowledgment report; the save, update and status change read a JSON body and the uploads a form; each action calls its shared service
    /// method once with the portal Parish and the request values, and maps the status of the ResultArgs to the HTTP answer (a file for the circular file and the attachment).
    /// </summary>
    public class CircularControllerTests
    {
        private readonly FakeCircularService _service = new();

        private CircularController Controller()
        {
            return new CircularController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        [Fact]
        public void Class_RequiresATokenAndTheFeatureAndHasNoReport()
        {
            Assert.NotNull(typeof(CircularController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.Equal(ParishFeature.Circulars, typeof(CircularController).GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
            Assert.False(typeof(CircularController).GetCustomAttribute<FeatureAccessAttribute>()!.ReadIsEnough);
            Assert.Equal(116, (int)ParishFeature.Circulars);
            Assert.Equal(CircularLimits.ParishCircularFeatureId, (int)ParishFeature.Circulars);
            Assert.All(typeof(CircularController).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly), method => Assert.Null(method.GetCustomAttribute<FeatureAccessAttribute>()));
            Assert.Null(typeof(CircularController).GetMethod("GetAcknowledgmentReport"));
        }

        [Fact]
        public void Actions_CarryTheirVerbsAndBodies()
        {
            foreach (string action in new[] { nameof(CircularController.GetCircularList), nameof(CircularController.GetCircularById), nameof(CircularController.GetCircularOptions), nameof(CircularController.GetSupersedeOptions), nameof(CircularController.GetCircularFile), nameof(CircularController.GetAttachment) })
            {
                Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(CircularController), action));
            }

            foreach (string action in new[] { nameof(CircularController.SaveCircular), nameof(CircularController.UploadCircularFile), nameof(CircularController.UploadAttachment), nameof(CircularController.AcknowledgeCircular) })
            {
                Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(typeof(CircularController), action));
            }

            foreach (string action in new[] { nameof(CircularController.UpdateCircular), nameof(CircularController.SetCircularStatus) })
            {
                Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(typeof(CircularController), action));
                Assert.NotNull(typeof(CircularController).GetMethod(action)!.GetParameters().Single().GetCustomAttribute<FromBodyAttribute>());
            }

            foreach (string action in new[] { nameof(CircularController.DeleteCircular), nameof(CircularController.DeleteCircularFile), nameof(CircularController.DeleteAttachment) })
            {
                Assert.Single(ActionResults.AttributesOf<HttpDeleteAttribute>(typeof(CircularController), action));
            }

            Assert.NotNull(typeof(CircularController).GetMethod(nameof(CircularController.SaveCircular))!.GetParameters().Single().GetCustomAttribute<FromBodyAttribute>());
            Assert.NotNull(typeof(CircularController).GetMethod(nameof(CircularController.UploadCircularFile))!.GetParameters().Single().GetCustomAttribute<FromFormAttribute>());
            Assert.NotNull(typeof(CircularController).GetMethod(nameof(CircularController.UploadAttachment))!.GetParameters().Single().GetCustomAttribute<FromFormAttribute>());
        }

        [Fact]
        public async Task GetCircularList_ServiceSucceeds_ReturnsOkAndPassesThePortalAndQuery()
        {
            var query = new CircularQueryDTO { Year = 2026, Status = 3 };

            var result = await Controller().GetCircularList(query);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ICircularService.GetListAsync)], _service.Calls);
            Assert.Equal(CircularPortal.Parish, _service.LastPortal);
            Assert.Same(query, _service.LastArguments[0]);
        }

        [Fact]
        public async Task GetCircularById_ServiceAnswersNotFound_Returns404()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await Controller().GetCircularById(9);

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ICircularService.GetByIdAsync)], _service.Calls);
            Assert.Equal(9, _service.LastArguments[0]);
        }

        [Fact]
        public async Task GetCircularOptionsAndSupersedeOptions_ServiceSucceeds_ReturnOk()
        {
            var query = new CircularSupersedeQueryDTO { Search = "2026", ExcludeId = 4 };

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(await Controller().GetCircularOptions()));
            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(await Controller().GetSupersedeOptions(query)));
            Assert.Equal([nameof(ICircularService.GetOptionsAsync), nameof(ICircularService.GetSupersedeOptionsAsync)], _service.Calls);
            Assert.Equal(CircularPortal.Parish, _service.LastPortal);
            Assert.Same(query, _service.LastArguments[0]);
        }

        [Fact]
        public async Task GetCircularFileAndAttachment_ServiceReturnsAFile_ReturnTheFile()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Success, ResultData = new FileDownloadResult { Content = [1], ContentType = "application/pdf", FileName = "Lent.pdf" } };

            var circularFile = Assert.IsType<FileContentResult>(await Controller().GetCircularFile(4));
            var attachment = Assert.IsType<FileContentResult>(await Controller().GetAttachment(4, 9));

            Assert.Equal("Lent.pdf", circularFile.FileDownloadName);
            Assert.Equal("application/pdf", attachment.ContentType);
            Assert.Equal([nameof(ICircularService.GetCircularFileAsync), nameof(ICircularService.GetAttachmentAsync)], _service.Calls);
            Assert.Equal([4, 9], _service.LastArguments);
        }

        [Fact]
        public async Task AcknowledgeCircular_ServiceAcknowledgesOrRefuses_Returns200Or409Or422AndPassesTheBody()
        {
            var input = new CircularIdDTO { Id = 4 };

            Assert.NotNull(typeof(CircularController).GetMethod(nameof(CircularController.AcknowledgeCircular))!.GetParameters().Single().GetCustomAttribute<FromBodyAttribute>());
            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(await Controller().AcknowledgeCircular(input)));
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Conflict, StatusMessage = DPCommonMessages.CircularAlreadyAcknowledged };
            Assert.Equal(StatusCodes.Status409Conflict, ActionResults.StatusOf(await Controller().AcknowledgeCircular(input)));
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.UnprocessableEntity, StatusMessage = DPCommonMessages.CircularNotAcknowledgeable };
            Assert.Equal(StatusCodes.Status422UnprocessableEntity, ActionResults.StatusOf(await Controller().AcknowledgeCircular(input)));
            Assert.Equal([nameof(ICircularService.AcknowledgeAsync), nameof(ICircularService.AcknowledgeAsync), nameof(ICircularService.AcknowledgeAsync)], _service.Calls);
            Assert.Equal(CircularPortal.Parish, _service.LastPortal);
            Assert.Same(input, _service.LastArguments[0]);
        }
        [Fact]
        public async Task SaveCircular_ServiceCreatesOrRefuses_Returns201Or409AndPassesTheBody()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Created, StatusMessage = ErrorMessages.SavedSuccessfully, ResultData = 8 };
            var input = new CircularDTO { Title = "T" };

            Assert.Equal(StatusCodes.Status201Created, ActionResults.StatusOf(await Controller().SaveCircular(input)));
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Conflict, StatusMessage = DPCommonMessages.CircularNumberUsed };
            Assert.Equal(StatusCodes.Status409Conflict, ActionResults.StatusOf(await Controller().SaveCircular(input)));
            Assert.Equal([nameof(ICircularService.AddAsync), nameof(ICircularService.AddAsync)], _service.Calls);
            Assert.Same(input, _service.LastArguments[0]);
        }

        [Fact]
        public async Task UpdateAndSetStatus_ServiceAnswers_ReturnTheirStatus()
        {
            var update = new CircularUpdateDTO { Id = 8 };
            var status = new CircularStatusDTO { Id = 8, Status = 3 };

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(await Controller().UpdateCircular(update)));
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.UnprocessableEntity, StatusMessage = DPCommonMessages.CircularStatusChangeInvalid };
            Assert.Equal(StatusCodes.Status422UnprocessableEntity, ActionResults.StatusOf(await Controller().SetCircularStatus(status)));
            Assert.Equal([nameof(ICircularService.UpdateAsync), nameof(ICircularService.SetStatusAsync)], _service.Calls);
            Assert.Same(status, _service.LastArguments[0]);
        }

        [Fact]
        public async Task Uploads_ServiceCreatesOrRefuses_Return201Or400()
        {
            var file = new CircularFileUploadDTO { CircularId = 8 };
            var attachment = new CircularAttachmentUploadDTO { CircularId = 8 };
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Created, StatusMessage = DPCommonMessages.NewsFileUploaded, ResultData = 3 };

            Assert.Equal(StatusCodes.Status201Created, ActionResults.StatusOf(await Controller().UploadCircularFile(file)));
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.BadRequest, StatusMessage = DPCommonMessages.CircularTooManyAttachments };
            Assert.Equal(StatusCodes.Status400BadRequest, ActionResults.StatusOf(await Controller().UploadAttachment(attachment)));
            Assert.Equal([nameof(ICircularService.UploadCircularFileAsync), nameof(ICircularService.UploadAttachmentAsync)], _service.Calls);
            Assert.Same(attachment, _service.LastArguments[0]);
        }

        [Fact]
        public async Task Deletes_ServiceAnswers_ReturnTheirStatus()
        {
            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(await Controller().DeleteCircular(8)));
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.UnprocessableEntity, StatusMessage = DPCommonMessages.CircularPublishedFileRequired };
            Assert.Equal(StatusCodes.Status422UnprocessableEntity, ActionResults.StatusOf(await Controller().DeleteCircularFile(8)));
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };
            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(await Controller().DeleteAttachment(8, 9)));
            Assert.Equal([nameof(ICircularService.DeleteAsync), nameof(ICircularService.DeleteCircularFileAsync), nameof(ICircularService.DeleteAttachmentAsync)], _service.Calls);
            Assert.Equal([8, 9], _service.LastArguments);
            Assert.Equal(CircularPortal.Parish, _service.LastPortal);
        }
    }
}
