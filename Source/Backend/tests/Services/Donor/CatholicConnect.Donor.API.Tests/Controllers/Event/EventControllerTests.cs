namespace CatholicConnect.Donor.API.Tests.Controllers.Event
{
    /// <summary>
    /// Tests for <see cref="EventController"/>: a token and the Admin role are required, no body or query carries a user or an organisation,
    /// each action has its verb, calls its service method once with the bound input and maps the status of the ResultArgs to the HTTP answer
    /// (404 an event of another organisation, 409 a name in use, 422 invalid items or the image limit); the image download answers the file.
    /// </summary>
    public class EventControllerTests
    {
        private readonly FakeEventService _service = new();

        private EventController Controller()
        {
            return new EventController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        [Fact]
        public void Class_NeedsATokenAndTheAdminRole()
        {
            Assert.NotNull(typeof(EventController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.Equal([DonorRole.Admin], typeof(EventController).GetCustomAttribute<DonorRoleAccessAttribute>()!.Roles);
        }

        [Fact]
        public void Inputs_CarryNoUserOrOrganization()
        {
            Type[] inputs = [typeof(EventCreateDTO), typeof(EventUpdateDTO), typeof(EventItemDTO), typeof(EventQueryDTO), typeof(EventImageDTO)];

            Assert.DoesNotContain(inputs.SelectMany(type => type.GetProperties()), property => property.Name is "UserId" or "OrgId" or "OrganizationId" or "CreatedBy" or "UpdatedBy" or "DeletedBy");
        }

        [Theory]
        [InlineData(nameof(EventController.GetList), typeof(HttpGetAttribute))]
        [InlineData(nameof(EventController.GetById), typeof(HttpGetAttribute))]
        [InlineData(nameof(EventController.GetImage), typeof(HttpGetAttribute))]
        [InlineData(nameof(EventController.GetPicker), typeof(HttpGetAttribute))]
        [InlineData(nameof(EventController.GetDateRange), typeof(HttpGetAttribute))]
        [InlineData(nameof(EventController.Create), typeof(HttpPostAttribute))]
        [InlineData(nameof(EventController.UploadImage), typeof(HttpPostAttribute))]
        [InlineData(nameof(EventController.Update), typeof(HttpPutAttribute))]
        [InlineData(nameof(EventController.Delete), typeof(HttpDeleteAttribute))]
        [InlineData(nameof(EventController.DeleteImage), typeof(HttpDeleteAttribute))]
        public void Actions_HaveTheirVerb(string action, Type verb)
        {
            Assert.Contains(ActionResults.AttributesOf<HttpMethodAttribute>(typeof(EventController), action), attribute => attribute.GetType() == verb);
        }

        [Fact]
        public async Task GetList_ServiceSucceeds_ReturnsOkAndPassesTheQuery()
        {
            var query = new EventQueryDTO { Search = "Fe", StatusId = 3 };

            var result = await Controller().GetList(query);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IEventService.GetListAsync)], _service.Calls);
            Assert.Same(query, _service.LastArguments[0]);
        }

        [Theory]
        [InlineData(ErrorCodes.Success, StatusCodes.Status200OK)]
        [InlineData(ErrorCodes.InternalServerError, StatusCodes.Status500InternalServerError)]
        public async Task GetDateRange_ServiceStatus_BecomesTheHttpStatus(int status, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = status, StatusMessage = ErrorMessages.Success };

            var result = await Controller().GetDateRange();

            Assert.Equal(http, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IEventService.GetDateRangeAsync)], _service.Calls);
        }

        [Theory]
        [InlineData(ErrorCodes.Success, StatusCodes.Status200OK)]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        public async Task GetById_ServiceStatus_BecomesTheHttpStatus(int status, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = status, StatusMessage = ErrorMessages.Success };

            var result = await Controller().GetById(66);

            Assert.Equal(http, ActionResults.StatusOf(result));
            Assert.Equal([66], _service.LastArguments);
        }

        [Fact]
        public async Task GetImage_File_ReturnsTheFile()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Success, ResultData = new FileDownloadResult { Content = [1], ContentType = "image/jpeg" } };

            var result = await Controller().GetImage(66, 4);

            Assert.Equal("image/jpeg", Assert.IsType<FileContentResult>(result).ContentType);
            Assert.Equal([66, 4], _service.LastArguments);
        }

        [Fact]
        public async Task GetImage_NotFound_Returns404()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await Controller().GetImage(66, 4);

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task GetPicker_PassesTheSwitch()
        {
            var result = await Controller().GetPicker(true);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([true], _service.LastArguments);
        }

        [Theory]
        [InlineData(ErrorCodes.Created, StatusCodes.Status201Created)]
        [InlineData(ErrorCodes.Conflict, StatusCodes.Status409Conflict)]
        [InlineData(ErrorCodes.UnprocessableEntity, StatusCodes.Status422UnprocessableEntity)]
        public async Task Create_ServiceStatus_BecomesTheHttpStatus(int status, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = status, StatusMessage = ErrorMessages.Success };
            var input = new EventCreateDTO { EventName = "Feast" };

            var result = await Controller().Create(input);

            Assert.Equal(http, ActionResults.StatusOf(result));
            Assert.Same(input, _service.LastArguments[0]);
        }

        [Theory]
        [InlineData(ErrorCodes.Created, StatusCodes.Status201Created)]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        [InlineData(ErrorCodes.UnprocessableEntity, StatusCodes.Status422UnprocessableEntity)]
        public async Task UploadImage_ServiceStatus_BecomesTheHttpStatus(int status, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = status, StatusMessage = ErrorMessages.Success };

            var result = await Controller().UploadImage(new EventImageDTO { EventId = 66 });

            Assert.Equal(http, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IEventService.UploadImageAsync)], _service.Calls);
        }

        [Theory]
        [InlineData(ErrorCodes.Success, StatusCodes.Status200OK)]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        [InlineData(ErrorCodes.Conflict, StatusCodes.Status409Conflict)]
        [InlineData(ErrorCodes.UnprocessableEntity, StatusCodes.Status422UnprocessableEntity)]
        public async Task Update_ServiceStatus_BecomesTheHttpStatus(int status, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = status, StatusMessage = ErrorMessages.Success };

            var result = await Controller().Update(new EventUpdateDTO { EventId = 66 });

            Assert.Equal(http, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IEventService.UpdateAsync)], _service.Calls);
        }

        [Theory]
        [InlineData(ErrorCodes.Success, StatusCodes.Status200OK)]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        public async Task Delete_ServiceStatus_BecomesTheHttpStatus(int status, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = status, StatusMessage = ErrorMessages.Success };

            var result = await Controller().Delete(66);

            Assert.Equal(http, ActionResults.StatusOf(result));
            Assert.Equal([66], _service.LastArguments);
        }

        [Theory]
        [InlineData(ErrorCodes.Success, StatusCodes.Status200OK)]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        public async Task DeleteImage_ServiceStatus_BecomesTheHttpStatus(int status, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = status, StatusMessage = ErrorMessages.Success };

            var result = await Controller().DeleteImage(66, 4);

            Assert.Equal(http, ActionResults.StatusOf(result));
            Assert.Equal([66, 4], _service.LastArguments);
        }
    }
}
