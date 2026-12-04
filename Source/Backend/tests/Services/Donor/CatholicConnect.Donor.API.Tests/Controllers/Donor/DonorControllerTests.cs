namespace CatholicConnect.Donor.API.Tests.Controllers.Donor
{
    /// <summary>
    /// Tests for <see cref="DonorController"/>: a token and the Admin role are required, each action has its verb, calls its service method once
    /// with the bound input and maps the status of the ResultArgs to the HTTP answer (404 another organisation's donor, 409, 422); the photo
    /// download answers a file.
    /// </summary>
    public class DonorControllerTests
    {
        private readonly FakeServices _service = new();

        private DonorController Controller()
        {
            return new DonorController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        [Fact]
        public void Class_NeedsATokenAndTheAdminRole()
        {
            Assert.NotNull(typeof(DonorController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.Equal([DonorRole.Admin], typeof(DonorController).GetCustomAttribute<DonorRoleAccessAttribute>()!.Roles);
        }

        [Theory]
        [InlineData(nameof(DonorController.GetList), typeof(HttpGetAttribute))]
        [InlineData(nameof(DonorController.GetById), typeof(HttpGetAttribute))]
        [InlineData(nameof(DonorController.GetPhoto), typeof(HttpGetAttribute))]
        [InlineData(nameof(DonorController.GetGroups), typeof(HttpGetAttribute))]
        [InlineData(nameof(DonorController.GetGroupMembers), typeof(HttpGetAttribute))]
        [InlineData(nameof(DonorController.GetDateRange), typeof(HttpGetAttribute))]
        [InlineData(nameof(DonorController.Create), typeof(HttpPostAttribute))]
        [InlineData(nameof(DonorController.UploadPhoto), typeof(HttpPostAttribute))]
        [InlineData(nameof(DonorController.Update), typeof(HttpPutAttribute))]
        [InlineData(nameof(DonorController.SetPassword), typeof(HttpPutAttribute))]
        [InlineData(nameof(DonorController.ChangeRole), typeof(HttpPutAttribute))]
        [InlineData(nameof(DonorController.ChangeStatus), typeof(HttpPutAttribute))]
        [InlineData(nameof(DonorController.Delete), typeof(HttpDeleteAttribute))]
        public void Actions_HaveTheirVerb(string action, Type verb)
        {
            Assert.Contains(ActionResults.AttributesOf<HttpMethodAttribute>(typeof(DonorController), action), attribute => attribute.GetType() == verb);
        }

        [Fact]
        public async Task GetList_ServiceSucceeds_ReturnsOkAndPassesTheQuery()
        {
            var query = new DonorListQueryDTO { DateFrom = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Unspecified) };

            var result = await Controller().GetList(query);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IDonorService.GetListAsync)], _service.Calls);
            Assert.Same(query, _service.LastArgument);
        }

        [Theory]
        [InlineData(ErrorCodes.Success, StatusCodes.Status200OK)]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        public async Task GetById_ServiceStatus_BecomesTheHttpStatus(int status, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = status, StatusMessage = ErrorMessages.Success };

            var result = await Controller().GetById(5);

            Assert.Equal(http, ActionResults.StatusOf(result));
            Assert.Equal(5, _service.LastArgument);
        }

        [Fact]
        public async Task GetPhoto_File_ReturnsTheFile()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Success, ResultData = new FileDownloadResult { Content = [1], ContentType = "image/jpeg" } };

            var result = await Controller().GetPhoto(5);

            Assert.Equal("image/jpeg", Assert.IsType<FileContentResult>(result).ContentType);
            Assert.Equal([nameof(IDonorService.GetPhotoAsync)], _service.Calls);
        }

        [Fact]
        public async Task GetGroups_ServiceSucceeds_ReturnsOk()
        {
            var result = await Controller().GetGroups(new DonorQueryDTO());

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IDonorService.GetGroupsAsync)], _service.Calls);
        }

        [Fact]
        public async Task GetGroupMembers_GroupOfAnotherOrganization_Returns404()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await Controller().GetGroupMembers(3);

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
            Assert.Equal(3, _service.LastArgument);
        }

        [Theory]
        [InlineData(ErrorCodes.Success, StatusCodes.Status200OK)]
        [InlineData(ErrorCodes.InternalServerError, StatusCodes.Status500InternalServerError)]
        public async Task GetDateRange_ServiceStatus_BecomesTheHttpStatus(int status, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = status, StatusMessage = ErrorMessages.Success };

            var result = await Controller().GetDateRange();

            Assert.Equal(http, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IDonorService.GetDateRangeAsync)], _service.Calls);
        }

        [Theory]
        [InlineData(ErrorCodes.Created, StatusCodes.Status201Created)]
        [InlineData(ErrorCodes.Success, StatusCodes.Status200OK)]
        [InlineData(ErrorCodes.Conflict, StatusCodes.Status409Conflict)]
        [InlineData(ErrorCodes.UnprocessableEntity, StatusCodes.Status422UnprocessableEntity)]
        public async Task Create_ServiceStatus_BecomesTheHttpStatus(int status, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = status, StatusMessage = ErrorMessages.Success };
            var input = new DonorCreateDTO { Email = "user@example.org" };

            var result = await Controller().Create(input);

            Assert.Equal(http, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IDonorService.CreateAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
        }

        [Theory]
        [InlineData(ErrorCodes.Success, StatusCodes.Status200OK)]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        public async Task Update_ServiceStatus_BecomesTheHttpStatus(int status, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = status, StatusMessage = ErrorMessages.Success };
            var input = new DonorUpdateDTO { DonorId = 5 };

            var result = await Controller().Update(input);

            Assert.Equal(http, ActionResults.StatusOf(result));
            Assert.Same(input, _service.LastArgument);
        }

        [Theory]
        [InlineData(ErrorCodes.Success, StatusCodes.Status200OK)]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        [InlineData(ErrorCodes.UnprocessableEntity, StatusCodes.Status422UnprocessableEntity)]
        public async Task SetPassword_ServiceStatus_BecomesTheHttpStatus(int status, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = status, StatusMessage = ErrorMessages.Success };
            var input = new DonorPasswordDTO { DonorId = 5 };

            var result = await Controller().SetPassword(input);

            Assert.Equal(http, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IDonorService.SetPasswordAsync)], _service.Calls);
        }

        [Theory]
        [InlineData(ErrorCodes.Success, StatusCodes.Status200OK)]
        [InlineData(ErrorCodes.UnprocessableEntity, StatusCodes.Status422UnprocessableEntity)]
        public async Task ChangeRole_ServiceStatus_BecomesTheHttpStatus(int status, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = status, StatusMessage = ErrorMessages.Success };
            var input = new DonorRoleDTO { DonorId = 5, RoleId = 2 };

            var result = await Controller().ChangeRole(input);

            Assert.Equal(http, ActionResults.StatusOf(result));
            Assert.Same(input, _service.LastArgument);
        }

        [Theory]
        [InlineData(ErrorCodes.Success, StatusCodes.Status200OK)]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        [InlineData(ErrorCodes.UnprocessableEntity, StatusCodes.Status422UnprocessableEntity)]
        public async Task ChangeStatus_ServiceStatus_BecomesTheHttpStatus(int status, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = status, StatusMessage = ErrorMessages.Success };
            var input = new DonorStatusDTO { DonorId = 5, IsActive = false };

            var result = await Controller().ChangeStatus(input);

            Assert.Equal(http, ActionResults.StatusOf(result));
            Assert.Same(input, _service.LastArgument);
            Assert.Equal([nameof(IDonorService.ChangeStatusAsync)], _service.Calls);
        }

        [Fact]
        public async Task UploadPhoto_ServiceSucceeds_ReturnsOk()
        {
            var input = new DonorPhotoDTO { DonorId = 5 };

            var result = await Controller().UploadPhoto(input);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Same(input, _service.LastArgument);
        }

        [Theory]
        [InlineData(ErrorCodes.Success, StatusCodes.Status200OK)]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        [InlineData(ErrorCodes.UnprocessableEntity, StatusCodes.Status422UnprocessableEntity)]
        public async Task Delete_ServiceStatus_BecomesTheHttpStatus(int status, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = status, StatusMessage = ErrorMessages.Success };

            var result = await Controller().Delete(5);

            Assert.Equal(http, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IDonorService.DeleteAsync)], _service.Calls);
            Assert.Equal(5, _service.LastArgument);
        }
    }
}
