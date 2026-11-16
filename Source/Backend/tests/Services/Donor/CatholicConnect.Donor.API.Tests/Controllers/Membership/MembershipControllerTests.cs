namespace CatholicConnect.Donor.API.Tests.Controllers.Membership
{
    /// <summary>
    /// Tests for <see cref="MembershipController"/>: a token and the Donor role are required, each action has its verb, calls its service method
    /// once with the bound input and maps the status of the ResultArgs to the HTTP answer.
    /// </summary>
    public class MembershipControllerTests
    {
        private readonly FakeGroupServices _service = new();

        private MembershipController Controller()
        {
            return new MembershipController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        [Fact]
        public void Class_NeedsATokenAndTheDonorRole()
        {
            Assert.NotNull(typeof(MembershipController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.Equal([DonorRole.Donor], typeof(MembershipController).GetCustomAttribute<DonorRoleAccessAttribute>()!.Roles);
        }

        [Theory]
        [InlineData(nameof(MembershipController.GetList), typeof(HttpGetAttribute))]
        [InlineData(nameof(MembershipController.Respond), typeof(HttpPutAttribute))]
        public void Actions_HaveTheirVerb(string action, Type verb)
        {
            Assert.Contains(ActionResults.AttributesOf<HttpMethodAttribute>(typeof(MembershipController), action), attribute => attribute.GetType() == verb);
        }

        [Fact]
        public async Task GetList_ServiceSucceeds_ReturnsOkAndPassesTheQuery()
        {
            var query = new MembershipQueryDTO { Status = "Invited" };

            var result = await Controller().GetList(query);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IMembershipService.GetListAsync)], _service.Calls);
            Assert.Same(query, _service.LastArgument);
        }

        [Theory]
        [InlineData(ErrorCodes.Success, StatusCodes.Status200OK)]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        public async Task Respond_ServiceStatus_BecomesTheHttpStatus(int status, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = status, StatusMessage = ErrorMessages.Success };
            var input = new MembershipRespondDTO { MembershipId = 4, Accept = true };

            var result = await Controller().Respond(input);

            Assert.Equal(http, ActionResults.StatusOf(result));
            Assert.Same(input, _service.LastArgument);
        }
    }
}
