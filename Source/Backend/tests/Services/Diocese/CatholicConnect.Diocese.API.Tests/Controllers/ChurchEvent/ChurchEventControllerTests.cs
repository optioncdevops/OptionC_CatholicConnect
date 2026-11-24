namespace CatholicConnect.Diocese.API.Tests.Controllers.ChurchEvent
{
    /// <summary>
    /// Tests for <see cref="ChurchEventController"/>: the class is protected by the token and the Events feature (60); the read actions the Diocese Calendar page needs
    /// (GetEventCalendar, GetEventOptions, GetEventById, GetBanner, GetFile) also accept a read right on feature 40, no other action does; the save and update read a JSON
    /// body and the uploads a form; each action calls its shared service method once with the portal Diocese and the request values, and maps the status of the ResultArgs
    /// to the HTTP answer (a file for the banner and the file reads).
    /// </summary>
    public class ChurchEventControllerTests
    {
        private static readonly string[] _calendarReadActions = [nameof(ChurchEventController.GetEventCalendar), nameof(ChurchEventController.GetEventOptions), nameof(ChurchEventController.GetEventById), nameof(ChurchEventController.GetBanner), nameof(ChurchEventController.GetFile)];

        private readonly FakeChurchEventService _service = new();

        private ChurchEventController Controller()
        {
            return new ChurchEventController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        [Fact]
        public void Class_RequiresATokenAndTheFeature()
        {
            Assert.NotNull(typeof(ChurchEventController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.Equal(DioceseFeature.Events, typeof(ChurchEventController).GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
            Assert.Null(typeof(ChurchEventController).GetCustomAttribute<FeatureAccessAttribute>()!.AlsoReadableBy);
            Assert.Equal(60, (int)DioceseFeature.Events);
            Assert.Equal(40, (int)DioceseFeature.DioceseCalendar);
            Assert.Equal(ChurchEventLimits.DioceseEventsFeatureId, (int)DioceseFeature.Events);
        }

        [Fact]
        public void Actions_CarryTheirVerbs()
        {
            foreach (string action in new[] { nameof(ChurchEventController.GetEventList), nameof(ChurchEventController.GetEventById), nameof(ChurchEventController.GetEventOptions), nameof(ChurchEventController.GetEventCalendar), nameof(ChurchEventController.GetBanner), nameof(ChurchEventController.GetFile) })
            {
                Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(ChurchEventController), action));
            }

            foreach (string action in new[] { nameof(ChurchEventController.SaveEvent), nameof(ChurchEventController.UploadBanner), nameof(ChurchEventController.UploadFile) })
            {
                Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(typeof(ChurchEventController), action));
            }

            Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(typeof(ChurchEventController), nameof(ChurchEventController.UpdateEvent)));
            foreach (string action in new[] { nameof(ChurchEventController.DeleteEvent), nameof(ChurchEventController.RemoveBanner), nameof(ChurchEventController.DeleteFile) })
            {
                Assert.Single(ActionResults.AttributesOf<HttpDeleteAttribute>(typeof(ChurchEventController), action));
            }
        }

        [Fact]
        public void CalendarReadActions_AlsoAcceptTheDioceseCalendarRight_AndNoOtherActionDoes()
        {
            foreach (var method in typeof(ChurchEventController).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly))
            {
                var access = method.GetCustomAttribute<FeatureAccessAttribute>();
                if (_calendarReadActions.Contains(method.Name))
                {
                    Assert.NotNull(access);
                    Assert.Equal(DioceseFeature.Events, access.Feature);
                    Assert.Equal(DioceseFeature.DioceseCalendar, access.AlsoReadableBy);
                    Assert.NotNull(method.GetCustomAttribute<HttpGetAttribute>());
                }
                else
                {
                    Assert.Null(access);
                }
            }
        }

        [Theory]
        [InlineData(nameof(ChurchEventController.SaveEvent))]
        [InlineData(nameof(ChurchEventController.UpdateEvent))]
        public void SaveAndUpdate_ReadTheirBodiesAsJson(string action)
        {
            Assert.NotNull(typeof(ChurchEventController).GetMethod(action)!.GetParameters().Single().GetCustomAttribute<FromBodyAttribute>());
        }

        [Theory]
        [InlineData(nameof(ChurchEventController.UploadBanner))]
        [InlineData(nameof(ChurchEventController.UploadFile))]
        public void Uploads_ReadTheirBodiesAsAForm(string action)
        {
            Assert.NotNull(typeof(ChurchEventController).GetMethod(action)!.GetParameters().Single().GetCustomAttribute<FromFormAttribute>());
        }

        [Fact]
        public async Task GetEventList_ServiceSucceeds_ReturnsOkAndPassesThePortalAndQuery()
        {
            var query = new ChurchEventQueryDTO { When = 1 };

            var result = await Controller().GetEventList(query);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IChurchEventService.GetListAsync)], _service.Calls);
            Assert.Equal(ChurchEventPortal.Diocese, _service.LastPortal);
            Assert.Same(query, _service.LastArguments[0]);
        }

        [Fact]
        public async Task GetEventById_ServiceAnswersNotFound_Returns404()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await Controller().GetEventById(9);

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IChurchEventService.GetByIdAsync)], _service.Calls);
            Assert.Equal(ChurchEventPortal.Diocese, _service.LastPortal);
            Assert.Equal(9, _service.LastArguments[0]);
        }

        [Fact]
        public async Task GetEventOptions_ServiceSucceeds_ReturnsOk()
        {
            var result = await Controller().GetEventOptions();

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IChurchEventService.GetOptionsAsync)], _service.Calls);
            Assert.Equal(ChurchEventPortal.Diocese, _service.LastPortal);
        }

        [Fact]
        public async Task GetEventCalendar_ServiceSucceedsOrRefuses_ReturnsOkOr403AndPassesTheRange()
        {
            var query = new ChurchEventCalendarQueryDTO { FromDate = "2026-12-01", ToDate = "2026-12-31", CategoryId = 2 };

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(await Controller().GetEventCalendar(query)));
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Forbidden, StatusMessage = ErrorMessages.Forbidden };
            Assert.Equal(StatusCodes.Status403Forbidden, ActionResults.StatusOf(await Controller().GetEventCalendar(query)));
            Assert.Equal([nameof(IChurchEventService.GetCalendarAsync), nameof(IChurchEventService.GetCalendarAsync)], _service.Calls);
            Assert.Equal(ChurchEventPortal.Diocese, _service.LastPortal);
            Assert.Same(query, _service.LastArguments[0]);
        }

        [Fact]
        public async Task GetBanner_ServiceReturnsAFile_ReturnsTheImage()
        {
            byte[] content = [1, 2, 3];
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Success, ResultData = new FileDownloadResult { Content = content, ContentType = "image/png" } };

            var result = await Controller().GetBanner(4);

            var file = Assert.IsType<FileContentResult>(result);
            Assert.Equal("image/png", file.ContentType);
            Assert.Equal(content, file.FileContents);
            Assert.Equal([nameof(IChurchEventService.GetBannerAsync)], _service.Calls);
            Assert.Equal(4, _service.LastArguments[0]);
        }

        [Fact]
        public async Task GetBanner_ServiceAnswersNotFound_Returns404()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(await Controller().GetBanner(4)));
        }

        [Fact]
        public async Task GetFile_ServiceReturnsAPdfFlyer_ReturnsItWithItsName()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Success, ResultData = new FileDownloadResult { Content = [1], ContentType = "application/pdf", FileName = "Flyer.pdf" } };

            var result = await Controller().GetFile(4, 7);

            Assert.Equal("Flyer.pdf", Assert.IsType<FileContentResult>(result).FileDownloadName);
            Assert.Equal([nameof(IChurchEventService.GetFileAsync)], _service.Calls);
            Assert.Equal([4, 7], _service.LastArguments);
        }

        [Fact]
        public async Task SaveEvent_ServiceCreatesOrRefuses_Returns201Or422AndPassesTheBody()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Created, StatusMessage = ErrorMessages.SavedSuccessfully, ResultData = 8 };
            var input = new ChurchEventDTO { Title = "T" };

            Assert.Equal(StatusCodes.Status201Created, ActionResults.StatusOf(await Controller().SaveEvent(input)));
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.UnprocessableEntity, StatusMessage = DPCommonMessages.NewsCategoryInvalid };
            Assert.Equal(StatusCodes.Status422UnprocessableEntity, ActionResults.StatusOf(await Controller().SaveEvent(input)));
            Assert.Equal([nameof(IChurchEventService.AddAsync), nameof(IChurchEventService.AddAsync)], _service.Calls);
            Assert.Equal(ChurchEventPortal.Diocese, _service.LastPortal);
            Assert.Same(input, _service.LastArguments[0]);
        }

        [Fact]
        public async Task UpdateEvent_ServiceAnswersNotFound_Returns404AndPassesTheBody()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };
            var input = new ChurchEventUpdateDTO { Id = 8 };

            var result = await Controller().UpdateEvent(input);

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IChurchEventService.UpdateAsync)], _service.Calls);
            Assert.Same(input, _service.LastArguments[0]);
        }

        [Fact]
        public async Task DeleteEvent_ServiceSucceeds_ReturnsOk()
        {
            var result = await Controller().DeleteEvent(8);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IChurchEventService.DeleteAsync)], _service.Calls);
            Assert.Equal(8, _service.LastArguments[0]);
        }

        [Fact]
        public async Task UploadBanner_ServiceSucceeds_ReturnsOkAndPassesTheForm()
        {
            var input = new ChurchEventBannerUploadDTO { EventId = 8 };

            var result = await Controller().UploadBanner(input);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IChurchEventService.UploadBannerAsync)], _service.Calls);
            Assert.Same(input, _service.LastArguments[0]);
        }

        [Fact]
        public async Task UploadFile_ServiceCreatesOrRefuses_Returns201Or400()
        {
            var input = new ChurchEventFileUploadDTO { EventId = 8, Kind = 2 };
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Created, StatusMessage = DPCommonMessages.NewsFileUploaded, ResultData = 3 };

            Assert.Equal(StatusCodes.Status201Created, ActionResults.StatusOf(await Controller().UploadFile(input)));
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.BadRequest, StatusMessage = DPCommonMessages.ChurchEventTooManyImages };
            Assert.Equal(StatusCodes.Status400BadRequest, ActionResults.StatusOf(await Controller().UploadFile(input)));
            Assert.Equal([nameof(IChurchEventService.UploadFileAsync), nameof(IChurchEventService.UploadFileAsync)], _service.Calls);
            Assert.Same(input, _service.LastArguments[0]);
        }

        [Fact]
        public async Task RemoveBanner_ServiceSucceeds_ReturnsOk()
        {
            var result = await Controller().RemoveBanner(8);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IChurchEventService.RemoveBannerAsync)], _service.Calls);
            Assert.Equal(8, _service.LastArguments[0]);
        }

        [Fact]
        public async Task DeleteFile_ServiceAnswersNotFound_Returns404()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await Controller().DeleteFile(8, 2);

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IChurchEventService.DeleteFileAsync)], _service.Calls);
            Assert.Equal([8, 2], _service.LastArguments);
        }
    }
}
