namespace CatholicConnect.Donor.API.Tests.Controllers.Subscription
{
    /// <summary>
    /// Tests for <see cref="SubscriptionController"/>: a token and the Donor role are required, each action has its verb, calls its service
    /// method once and maps the status of the ResultArgs to the HTTP answer; the logo download answers a file.
    /// </summary>
    public class SubscriptionControllerTests
    {
        private readonly FakeGroupServices _service = new();

        private SubscriptionController Controller()
        {
            return new SubscriptionController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        [Fact]
        public void Class_NeedsATokenAndTheDonorRole()
        {
            Assert.NotNull(typeof(SubscriptionController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.Equal([DonorRole.Donor], typeof(SubscriptionController).GetCustomAttribute<DonorRoleAccessAttribute>()!.Roles);
        }

        [Theory]
        [InlineData(nameof(SubscriptionController.GetList), typeof(HttpGetAttribute))]
        [InlineData(nameof(SubscriptionController.GetOrganizationHistory), typeof(HttpGetAttribute))]
        [InlineData(nameof(SubscriptionController.GetGroupHistory), typeof(HttpGetAttribute))]
        [InlineData(nameof(SubscriptionController.GetLogo), typeof(HttpGetAttribute))]
        [InlineData(nameof(SubscriptionController.SetOrganization), typeof(HttpPutAttribute))]
        [InlineData(nameof(SubscriptionController.SetGroup), typeof(HttpPutAttribute))]
        public void Actions_HaveTheirVerb(string action, Type verb)
        {
            Assert.Contains(ActionResults.AttributesOf<HttpMethodAttribute>(typeof(SubscriptionController), action), attribute => attribute.GetType() == verb);
        }

        [Fact]
        public async Task GetList_ServiceSucceeds_ReturnsOk()
        {
            var result = await Controller().GetList();

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ISubscriptionService.GetListAsync)], _service.Calls);
        }

        [Theory]
        [InlineData(ErrorCodes.Success, StatusCodes.Status200OK)]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        public async Task Histories_ServiceStatus_BecomesTheHttpStatus(int status, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = status, StatusMessage = ErrorMessages.Success };

            Assert.Equal(http, ActionResults.StatusOf(await Controller().GetOrganizationHistory(1040)));
            Assert.Equal(http, ActionResults.StatusOf(await Controller().GetGroupHistory(9)));
            Assert.Equal([nameof(ISubscriptionService.GetOrganizationHistoryAsync), nameof(ISubscriptionService.GetGroupHistoryAsync)], _service.Calls);
        }

        [Fact]
        public async Task GetLogo_File_ReturnsTheFile()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Success, ResultData = new FileDownloadResult { Content = [1], ContentType = "image/png" } };

            var result = await Controller().GetLogo(1040);

            Assert.Equal("image/png", Assert.IsType<FileContentResult>(result).ContentType);
            Assert.Equal(1040, _service.LastArgument);
        }

        [Theory]
        [InlineData(ErrorCodes.Success, StatusCodes.Status200OK)]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        public async Task SetOrganizationAndSetGroup_ServiceStatus_BecomesTheHttpStatus(int status, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = status, StatusMessage = ErrorMessages.Success };
            var organization = new OrganizationSubscriptionDTO { OrganizationId = 1040, IsSubscribed = true };
            var group = new GroupSubscriptionDTO { GroupId = 9 };

            Assert.Equal(http, ActionResults.StatusOf(await Controller().SetOrganization(organization)));
            Assert.Equal(http, ActionResults.StatusOf(await Controller().SetGroup(group)));
            Assert.Same(group, _service.LastArgument);
        }
    }
}
