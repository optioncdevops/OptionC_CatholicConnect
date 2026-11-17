namespace CatholicConnect.Donor.API.Tests.Controllers.Registration
{
    /// <summary>
    /// Tests for <see cref="RegistrationController"/>: the controller is anonymous, and each action calls its service method once with the
    /// bound body and maps the status of the ResultArgs to the HTTP answer.
    /// </summary>
    public class RegistrationControllerTests
    {
        private readonly FakeServices _service = new();

        [Fact]
        public void Class_IsAnonymous()
        {
            Assert.NotNull(typeof(RegistrationController).GetCustomAttribute<AllowAnonymousAttribute>());
        }

        [Fact]
        public async Task GetOrganizations_ServiceSucceeds_ReturnsOk()
        {
            var result = await new RegistrationController(_service).GetOrganizations();

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IRegistrationService.GetOrganizationsAsync)], _service.Calls);
        }

        [Fact]
        public async Task CheckEmail_ServiceSucceeds_ReturnsOkAndPassesTheBody()
        {
            var input = new CheckEmailDTO { OrganizationId = 1047, Email = "user@example.org" };

            var result = await new RegistrationController(_service).CheckEmail(input);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IRegistrationService.CheckEmailAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
        }

        [Theory]
        [InlineData(ErrorCodes.Created, StatusCodes.Status201Created)]
        [InlineData(ErrorCodes.Success, StatusCodes.Status200OK)]
        [InlineData(ErrorCodes.Conflict, StatusCodes.Status409Conflict)]
        [InlineData(ErrorCodes.UnprocessableEntity, StatusCodes.Status422UnprocessableEntity)]
        [InlineData(ErrorCodes.Forbidden, StatusCodes.Status403Forbidden)]
        public async Task SignUp_ServiceStatus_BecomesTheHttpStatus(int status, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = status, StatusMessage = ErrorMessages.Success };
            var input = new SignUpDTO { OrganizationId = 1047, Email = "user@example.org" };

            var result = await new RegistrationController(_service).SignUp(input);

            Assert.Equal(http, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IRegistrationService.SignUpAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
        }
    }
}
