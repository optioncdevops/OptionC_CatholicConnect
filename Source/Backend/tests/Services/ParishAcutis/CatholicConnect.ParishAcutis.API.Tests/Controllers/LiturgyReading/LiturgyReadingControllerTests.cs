namespace CatholicConnect.ParishAcutis.API.Tests.Controllers.LiturgyReading
{
    /// <summary>
    /// Tests for <see cref="LiturgyReadingController"/>: the class is protected by the token and the LiturgyCalendar right, each action has its verb, calls its service method
    /// once with the bound argument and maps the status of the ResultArgs to the HTTP answer.
    /// </summary>
    public class LiturgyReadingControllerTests
    {
        private readonly FakeLiturgyReadingService _service = new();
        private readonly FakeLiturgyReadingImportService _importService = new();

        private LiturgyReadingController Controller()
        {
            return new LiturgyReadingController(_service, _importService) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        [Fact]
        public void Class_RequiresATokenAndTheLiturgyCalendarRight()
        {
            Assert.NotNull(typeof(LiturgyReadingController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.Equal(ParishAcutisFeature.LiturgyCalendar, typeof(LiturgyReadingController).GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
        }

        [Fact]
        public void Actions_HaveTheExpectedVerbs()
        {
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(LiturgyReadingController), nameof(LiturgyReadingController.GetReadings)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(LiturgyReadingController), nameof(LiturgyReadingController.GetCalendar)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(LiturgyReadingController), nameof(LiturgyReadingController.GetReading)));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(typeof(LiturgyReadingController), nameof(LiturgyReadingController.SaveReading)));
            Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(typeof(LiturgyReadingController), nameof(LiturgyReadingController.UpdateReading)));
            Assert.Single(ActionResults.AttributesOf<HttpDeleteAttribute>(typeof(LiturgyReadingController), nameof(LiturgyReadingController.DeleteReading)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(LiturgyReadingController), nameof(LiturgyReadingController.GetTemplate)));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(typeof(LiturgyReadingController), nameof(LiturgyReadingController.ImportValidate)));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(typeof(LiturgyReadingController), nameof(LiturgyReadingController.ImportCommit)));
        }

        [Fact]
        public void Actions_HaveTheCatalogActionNames()
        {
            Assert.Equal(ApiActionName.ParishAcutis.GetReadings, ActionResults.AttributesOf<ActionNameAttribute>(typeof(LiturgyReadingController), nameof(LiturgyReadingController.GetReadings)).Single().Name);
            Assert.Equal(ApiActionName.ParishAcutis.GetCalendar, ActionResults.AttributesOf<ActionNameAttribute>(typeof(LiturgyReadingController), nameof(LiturgyReadingController.GetCalendar)).Single().Name);
            Assert.Equal(ApiActionName.ParishAcutis.GetReading, ActionResults.AttributesOf<ActionNameAttribute>(typeof(LiturgyReadingController), nameof(LiturgyReadingController.GetReading)).Single().Name);
            Assert.Equal(ApiActionName.ParishAcutis.SaveReading, ActionResults.AttributesOf<ActionNameAttribute>(typeof(LiturgyReadingController), nameof(LiturgyReadingController.SaveReading)).Single().Name);
            Assert.Equal(ApiActionName.ParishAcutis.UpdateReading, ActionResults.AttributesOf<ActionNameAttribute>(typeof(LiturgyReadingController), nameof(LiturgyReadingController.UpdateReading)).Single().Name);
            Assert.Equal(ApiActionName.ParishAcutis.DeleteReading, ActionResults.AttributesOf<ActionNameAttribute>(typeof(LiturgyReadingController), nameof(LiturgyReadingController.DeleteReading)).Single().Name);
            Assert.Equal(ApiActionName.ParishAcutis.GetTemplate, ActionResults.AttributesOf<ActionNameAttribute>(typeof(LiturgyReadingController), nameof(LiturgyReadingController.GetTemplate)).Single().Name);
            Assert.Equal(ApiActionName.ParishAcutis.ImportValidate, ActionResults.AttributesOf<ActionNameAttribute>(typeof(LiturgyReadingController), nameof(LiturgyReadingController.ImportValidate)).Single().Name);
            Assert.Equal(ApiActionName.ParishAcutis.ImportCommit, ActionResults.AttributesOf<ActionNameAttribute>(typeof(LiturgyReadingController), nameof(LiturgyReadingController.ImportCommit)).Single().Name);
        }

        [Fact]
        public void Actions_DoNotAcceptAnAuditOrUserValueFromTheRequest()
        {
            foreach (var type in new[] { typeof(LiturgyReadingDTO), typeof(LiturgyReadingUpdateDTO), typeof(LiturgyReadingQueryDTO), typeof(LiturgyCalendarQueryDTO), typeof(LiturgyReadingImportDTO), typeof(LiturgyReadingImportRowDTO) })
            {
                string[] names = [.. type.GetProperties().Select(property => property.Name)];

                Assert.DoesNotContain("CreatedBy", names);
                Assert.DoesNotContain("UpdatedBy", names);
                Assert.DoesNotContain("CreatedAt", names);
                Assert.DoesNotContain("UpdatedAt", names);
                Assert.DoesNotContain("IsDeleted", names);
                Assert.DoesNotContain("UserId", names);
            }
        }

        [Fact]
        public async Task GetReadings_ServiceSucceeds_ReturnsOkAndPassesTheQuery()
        {
            var query = new LiturgyReadingQueryDTO { PageNumber = 2, PageSize = 5, Search = "Chr" };

            var result = await Controller().GetReadings(query);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ILiturgyReadingService.GetReadingListAsync)], _service.Calls);
            Assert.Same(query, _service.LastArgument);
        }

        [Fact]
        public async Task GetReadings_ServiceAnswersUnAuthorized_Returns401()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.UnAuthorized, StatusMessage = ErrorMessages.UnAuthorized };

            var result = await Controller().GetReadings(new LiturgyReadingQueryDTO());

            Assert.Equal(StatusCodes.Status401Unauthorized, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task GetCalendar_ServiceSucceeds_ReturnsOkAndPassesTheQuery()
        {
            var query = new LiturgyCalendarQueryDTO { From = new DateOnly(2027, 12, 1), To = new DateOnly(2027, 12, 31) };

            var result = await Controller().GetCalendar(query);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ILiturgyReadingService.GetCalendarAsync)], _service.Calls);
            Assert.Same(query, _service.LastArgument);
        }

        [Fact]
        public async Task GetReading_ServiceSucceeds_ReturnsOkAndPassesTheId()
        {
            var result = await Controller().GetReading(3);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ILiturgyReadingService.GetReadingByIdAsync)], _service.Calls);
            Assert.Equal(3, _service.LastArgument);
        }

        [Fact]
        public async Task GetReading_ServiceAnswersNotFound_Returns404WithTheBody()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await Controller().GetReading(99);

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
            Assert.Same(_service.Answer, Assert.IsType<NotFoundObjectResult>(result).Value);
        }

        [Fact]
        public async Task SaveReading_ServiceCreates_Returns201AndPassesTheBody()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Created, StatusMessage = ErrorMessages.SavedSuccessfully, ResultData = 11 };
            var input = new LiturgyReadingDTO { LiturgyTitle = "Christmas Day" };

            var result = await Controller().SaveReading(input);

            Assert.Equal(StatusCodes.Status201Created, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ILiturgyReadingService.AddReadingAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
        }

        [Fact]
        public async Task SaveReading_ServiceAnswersConflict_Returns409WithTheBody()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Conflict, StatusMessage = ParishAcutisMessages.ReadingDateExists };

            var result = await Controller().SaveReading(new LiturgyReadingDTO());

            Assert.Equal(StatusCodes.Status409Conflict, ActionResults.StatusOf(result));
            Assert.Same(_service.Answer, Assert.IsType<ConflictObjectResult>(result).Value);
        }

        [Fact]
        public async Task UpdateReading_ServiceSucceeds_ReturnsOkAndPassesTheBody()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.UpdatedSuccessfully };
            var input = new LiturgyReadingUpdateDTO { Id = 3 };

            var result = await Controller().UpdateReading(input);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ILiturgyReadingService.UpdateReadingAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
        }

        [Theory]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        [InlineData(ErrorCodes.Conflict, StatusCodes.Status409Conflict)]
        [InlineData(ErrorCodes.UnAuthorized, StatusCodes.Status401Unauthorized)]
        [InlineData(ErrorCodes.InternalServerError, StatusCodes.Status500InternalServerError)]
        public async Task UpdateReading_ServiceRefuses_ReturnsTheMappedStatus(int code, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = "x" };

            var result = await Controller().UpdateReading(new LiturgyReadingUpdateDTO());

            Assert.Equal(http, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task DeleteReading_ServiceSucceeds_ReturnsOkAndPassesTheId()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.DeleteSuccess };

            var result = await Controller().DeleteReading(3);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ILiturgyReadingService.DeleteReadingAsync)], _service.Calls);
            Assert.Equal(3, _service.LastArgument);
        }

        [Fact]
        public async Task DeleteReading_ServiceAnswersNotFound_Returns404()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await Controller().DeleteReading(99);

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
        }

        [Fact]
        public void GetTemplate_ServiceSucceedsWithAFile_ReturnsTheFileWithItsDownloadName()
        {
            byte[] content = [1, 2, 3];
            _importService.Answer = new ResultArgs { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.DataRetrievedSuccessfully, ResultData = new FileDownloadResult { Content = content, ContentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", FileName = "LiturgyReadingTemplate.xlsx" } };

            var result = Controller().GetTemplate();

            var file = Assert.IsType<FileContentResult>(result);
            Assert.Equal(content, file.FileContents);
            Assert.Equal("application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", file.ContentType);
            Assert.Equal("LiturgyReadingTemplate.xlsx", file.FileDownloadName);
            Assert.Equal([nameof(ILiturgyReadingImportService.GetImportTemplate)], _importService.Calls);
        }

        [Theory]
        [InlineData(ErrorCodes.UnAuthorized, StatusCodes.Status401Unauthorized)]
        [InlineData(ErrorCodes.InternalServerError, StatusCodes.Status500InternalServerError)]
        public void GetTemplate_ServiceRefuses_ReturnsTheEnvelopeWithTheMappedStatus(int code, int http)
        {
            _importService.Answer = new ResultArgs { StatusCode = code, StatusMessage = "x" };

            var result = Controller().GetTemplate();

            Assert.Equal(http, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task ImportValidate_ServiceSucceeds_ReturnsOkAndPassesTheUpload()
        {
            _importService.Answer = new ResultArgs { StatusCode = ErrorCodes.Success, StatusMessage = ParishAcutisMessages.ImportValidated };
            var input = new LiturgyReadingImportDTO();

            var result = await Controller().ImportValidate(input);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ILiturgyReadingImportService.ValidateImportAsync)], _importService.Calls);
            Assert.Same(input, _importService.LastArgument);
        }

        [Theory]
        [InlineData(ErrorCodes.BadRequest, StatusCodes.Status400BadRequest)]
        [InlineData(ErrorCodes.UnprocessableEntity, StatusCodes.Status422UnprocessableEntity)]
        [InlineData(ErrorCodes.UnAuthorized, StatusCodes.Status401Unauthorized)]
        [InlineData(ErrorCodes.InternalServerError, StatusCodes.Status500InternalServerError)]
        public async Task ImportValidate_ServiceRefuses_ReturnsTheMappedStatus(int code, int http)
        {
            _importService.Answer = new ResultArgs { StatusCode = code, StatusMessage = "x" };

            var result = await Controller().ImportValidate(new LiturgyReadingImportDTO());

            Assert.Equal(http, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task ImportCommit_ServiceCreates_Returns201AndPassesTheUpload()
        {
            _importService.Answer = new ResultArgs { StatusCode = ErrorCodes.Created, StatusMessage = ParishAcutisMessages.ImportSaved, ResultData = new LiturgyImportCommitResult { ImportedRows = 2 } };
            var input = new LiturgyReadingImportDTO();

            var result = await Controller().ImportCommit(input);

            Assert.Equal(StatusCodes.Status201Created, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ILiturgyReadingImportService.CommitImportAsync)], _importService.Calls);
            Assert.Same(input, _importService.LastArgument);
        }

        [Fact]
        public async Task ImportCommit_ServiceAnswersUnprocessable_Returns422WithTheErrorsInTheBody()
        {
            _importService.Answer = new ResultArgs { StatusCode = ErrorCodes.UnprocessableEntity, StatusMessage = ParishAcutisMessages.ImportHasErrors, ResultData = new LiturgyImportValidationResult() };

            var result = await Controller().ImportCommit(new LiturgyReadingImportDTO());

            Assert.Equal(StatusCodes.Status422UnprocessableEntity, ActionResults.StatusOf(result));
            Assert.Same(_importService.Answer, Assert.IsType<UnprocessableEntityObjectResult>(result).Value);
        }

        [Fact]
        public async Task ImportCommit_ServiceAnswersConflict_Returns409WithTheBody()
        {
            _importService.Answer = new ResultArgs { StatusCode = ErrorCodes.Conflict, StatusMessage = ParishAcutisMessages.ReadingDateExists };

            var result = await Controller().ImportCommit(new LiturgyReadingImportDTO());

            Assert.Equal(StatusCodes.Status409Conflict, ActionResults.StatusOf(result));
            Assert.Same(_importService.Answer, Assert.IsType<ConflictObjectResult>(result).Value);
        }

        [Theory]
        [InlineData(ErrorCodes.BadRequest, StatusCodes.Status400BadRequest)]
        [InlineData(ErrorCodes.UnAuthorized, StatusCodes.Status401Unauthorized)]
        [InlineData(ErrorCodes.InternalServerError, StatusCodes.Status500InternalServerError)]
        public async Task ImportCommit_ServiceRefuses_ReturnsTheMappedStatus(int code, int http)
        {
            _importService.Answer = new ResultArgs { StatusCode = code, StatusMessage = "x" };

            var result = await Controller().ImportCommit(new LiturgyReadingImportDTO());

            Assert.Equal(http, ActionResults.StatusOf(result));
        }
    }
}
