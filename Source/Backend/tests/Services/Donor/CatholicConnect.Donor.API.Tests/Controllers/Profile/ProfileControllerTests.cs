namespace CatholicConnect.Donor.API.Tests.Controllers.Profile
{
    /// <summary>
    /// Tests for <see cref="ProfileController"/>: a token and the Admin or Donor role are required, no action takes a user id, each action has
    /// its verb, calls its service method once and maps the status of the ResultArgs to the HTTP answer.
    /// </summary>
    public class ProfileControllerTests
    {
        private readonly FakeServices _service = new();

        private ProfileController Controller()
        {
            return new ProfileController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        [Fact]
        public void Class_NeedsATokenAndTheAdminOrDonorRole()
        {
            Assert.NotNull(typeof(ProfileController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.Equal([DonorRole.Admin, DonorRole.Donor], typeof(ProfileController).GetCustomAttribute<DonorRoleAccessAttribute>()!.Roles);
        }

        [Fact]
        public void Actions_TakeNoUserId()
        {
            var parameters = typeof(ProfileController).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).SelectMany(method => method.GetParameters());

            Assert.DoesNotContain(parameters, parameter => parameter.ParameterType == typeof(int));
        }

        [Theory]
        [InlineData(nameof(ProfileController.Get), typeof(HttpGetAttribute))]
        [InlineData(nameof(ProfileController.GetPhoto), typeof(HttpGetAttribute))]
        [InlineData(nameof(ProfileController.UploadPhoto), typeof(HttpPostAttribute))]
        [InlineData(nameof(ProfileController.Update), typeof(HttpPutAttribute))]
        public void Actions_HaveTheirVerb(string action, Type verb)
        {
            Assert.Contains(ActionResults.AttributesOf<HttpMethodAttribute>(typeof(ProfileController), action), attribute => attribute.GetType() == verb);
        }

        [Theory]
        [InlineData(ErrorCodes.Success, StatusCodes.Status200OK)]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        public async Task Get_ServiceStatus_BecomesTheHttpStatus(int status, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = status, StatusMessage = ErrorMessages.Success };

            var result = await Controller().Get();

            Assert.Equal(http, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IProfileService.GetAsync)], _service.Calls);
        }

        [Fact]
        public async Task GetPhoto_File_ReturnsTheFile()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Success, ResultData = new FileDownloadResult { Content = [1], ContentType = "image/gif" } };

            var result = await Controller().GetPhoto();

            Assert.Equal("image/gif", Assert.IsType<FileContentResult>(result).ContentType);
        }

        [Fact]
        public async Task UploadPhoto_ServiceSucceeds_ReturnsOk()
        {
            var input = new ImageUploadDTO();

            var result = await Controller().UploadPhoto(input);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Same(input, _service.LastArgument);
        }

        [Theory]
        [InlineData(ErrorCodes.Success, StatusCodes.Status200OK)]
        [InlineData(ErrorCodes.UnprocessableEntity, StatusCodes.Status422UnprocessableEntity)]
        public async Task Update_ServiceStatus_BecomesTheHttpStatus(int status, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = status, StatusMessage = ErrorMessages.Success };
            var input = new ProfileDTO { FirstName = "First" };

            var result = await Controller().Update(input);

            Assert.Equal(http, ActionResults.StatusOf(result));
            Assert.Same(input, _service.LastArgument);
        }
    }
}
