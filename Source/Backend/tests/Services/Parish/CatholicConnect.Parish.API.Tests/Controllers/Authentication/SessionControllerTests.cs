namespace CatholicConnect.Parish.API.Tests.Controllers.Authentication
{
    /// <summary>
    /// Tests for <see cref="SessionController"/>: Sign Out is a POST named SignOut that needs a token and no feature right, and the status of the service answer is the HTTP status.
    /// </summary>
    public class SessionControllerTests
    {
        /// <summary>The controller needs a token, is not anonymous and asks for no feature right.</summary>
        [Fact]
        public void Class_RequiresATokenAndNoFeatureRight()
        {
            Assert.NotNull(typeof(SessionController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.Null(typeof(SessionController).GetCustomAttribute<AllowAnonymousAttribute>());
            Assert.Null(typeof(SessionController).GetCustomAttribute<FeatureAccessAttribute>());
        }

        /// <summary>The action is a POST named SignOut and is not anonymous.</summary>
        [Fact]
        public void EndSession_IsAPostNamedSignOut()
        {
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(typeof(SessionController), nameof(SessionController.EndSession)));
            Assert.Empty(ActionResults.AttributesOf<AllowAnonymousAttribute>(typeof(SessionController), nameof(SessionController.EndSession)));
            Assert.Equal("SignOut", ActionResults.AttributesOf<ActionNameAttribute>(typeof(SessionController), nameof(SessionController.EndSession)).Single().Name);
        }

        /// <summary>The service is called once and its status becomes the HTTP status.</summary>
        /// <param name="code">The service status.</param>
        /// <param name="http">The HTTP status.</param>
        /// <returns>A task.</returns>
        [Theory]
        [InlineData(ErrorCodes.Success, StatusCodes.Status200OK)]
        [InlineData(ErrorCodes.InternalServerError, StatusCodes.Status500InternalServerError)]
        public async Task EndSession_ServiceStatus_MapsToTheHttpStatus(int code, int http)
        {
            var service = new FakeSignOutService(code);
            var controller = new SessionController(service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };

            var result = await controller.EndSession();

            Assert.Equal(http, ActionResults.StatusOf(result));
            Assert.Equal(1, service.Calls);
        }
    }

    /// <summary>
    /// Hand-written fake of ISignOutService: answers the given status and counts the calls.
    /// </summary>
    /// <param name="code">The status to answer.</param>
    public sealed class FakeSignOutService(int code): ISignOutService
    {
        /// <summary>Gets the number of calls.</summary>
        public int Calls { get; private set; }

        /// <summary>Counts the call and answers the status.</summary>
        /// <returns>The answer.</returns>
        public Task<ResultArgs> SignOutAsync()
        {
            Calls++;
            return Task.FromResult(new ResultArgs { StatusCode = code, StatusMessage = "x" });
        }
    }
}
