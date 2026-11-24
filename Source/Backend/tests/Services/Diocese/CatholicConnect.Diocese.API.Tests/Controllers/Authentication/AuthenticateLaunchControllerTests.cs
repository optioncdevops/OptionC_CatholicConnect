namespace CatholicConnect.Diocese.API.Tests.Controllers.Authentication
{
    /// <summary>
    /// Hand-written fake of ICfrLaunchService: records the call and answers what a test sets.
    /// </summary>
    public sealed class FakeCfrLaunchService: ICfrLaunchService
    {
        /// <summary>Gets or sets the answer.</summary>
        public ResultArgs Answer { get; set; } = new() { StatusCode = ErrorCodes.Success };

        /// <summary>Gets the body of the last call.</summary>
        public CfrLaunchDTO? LastInput { get; private set; }

        /// <summary>Gets the number of calls.</summary>
        public int Calls { get; private set; }

        /// <summary>Records the call.</summary>
        /// <param name="input">The body.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> AuthenticateLaunchAsync(CfrLaunchDTO input)
        {
            Calls++;
            LastInput = input;
            return Task.FromResult(Answer);
        }
    }

    /// <summary>
    /// Tests for <see cref="AuthenticationController.AuthenticateLaunch"/>: an anonymous POST (the launch page has no token yet) that calls the CFR launch service once with the bound body and maps
    /// its status to the HTTP answer.
    /// </summary>
    public class AuthenticateLaunchControllerTests
    {
        private readonly FakeServices _service = new();
        private readonly FakeCfrLaunchService _launch = new();

        [Fact]
        public void AuthenticateLaunch_IsAnAnonymousPostWithTheCatalogName()
        {
            Assert.Single(ActionResults.AttributesOf<AllowAnonymousAttribute>(typeof(AuthenticationController), nameof(AuthenticationController.AuthenticateLaunch)));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(typeof(AuthenticationController), nameof(AuthenticationController.AuthenticateLaunch)));
            Assert.Equal(ApiActionName.Diocese.AuthenticateLaunch, Assert.Single(ActionResults.AttributesOf<ActionNameAttribute>(typeof(AuthenticationController), nameof(AuthenticationController.AuthenticateLaunch))).Name);
        }

        [Fact]
        public async Task AuthenticateLaunch_ServiceSucceeds_ReturnsOkAndPassesTheBody()
        {
            var input = new CfrLaunchDTO { Code = "abc" };

            var result = await new AuthenticationController(_service, new FakePasswordResetService()).AuthenticateLaunch(input, _launch);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal(1, _launch.Calls);
            Assert.Same(input, _launch.LastInput);
            Assert.Empty(_service.Calls);
        }

        [Theory]
        [InlineData(ErrorCodes.UnAuthorized, StatusCodes.Status401Unauthorized)]
        [InlineData(ErrorCodes.Forbidden, StatusCodes.Status403Forbidden)]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        [InlineData(ErrorCodes.InternalServerError, StatusCodes.Status500InternalServerError)]
        public async Task AuthenticateLaunch_ServiceRefuses_ReturnsTheMatchingStatus(int code, int http)
        {
            _launch.Answer = new ResultArgs { StatusCode = code, StatusMessage = "refused" };

            var result = await new AuthenticationController(_service, new FakePasswordResetService()).AuthenticateLaunch(new CfrLaunchDTO { Code = "abc" }, _launch);

            Assert.Equal(http, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task AuthenticateLaunch_NoLaunchService_ThrowsArgumentNullException()
        {
            await Assert.ThrowsAsync<ArgumentNullException>(() => new AuthenticationController(_service, new FakePasswordResetService()).AuthenticateLaunch(new CfrLaunchDTO { Code = "abc" }, null!));
        }
    }
}
