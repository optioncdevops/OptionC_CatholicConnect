namespace CatholicConnect.Event.API.Tests.Controllers.Authentication
{
    /// <summary>
    /// Tests for <see cref="SessionController"/> (QA D68): Sign Out is a POST that needs a token of either scheme (an Event portal user or a participant), is not anonymous,
    /// and maps the status of the service answer to the HTTP answer.
    /// </summary>
    public class SessionControllerTests
    {
        private readonly FakeSignOutService _service = new();

        [Fact]
        public void Class_RequiresAStaffOrParticipantToken()
        {
            var authorize = typeof(SessionController).GetCustomAttribute<AuthorizeAttribute>();

            Assert.NotNull(authorize);
            Assert.Contains(ParticipantAuthentication.Scheme, authorize.AuthenticationSchemes, StringComparison.Ordinal);
            Assert.Contains("Bearer", authorize.AuthenticationSchemes, StringComparison.Ordinal);
            Assert.Null(typeof(SessionController).GetCustomAttribute<AllowAnonymousAttribute>());
        }

        [Fact]
        public void EndSession_IsAPostNamedSignOut()
        {
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(typeof(SessionController), nameof(SessionController.EndSession)));
            var name = ActionResults.AttributesOf<ActionNameAttribute>(typeof(SessionController), nameof(SessionController.EndSession)).Single();
            Assert.Equal("SignOut", name.Name);
        }

        [Fact]
        public async Task EndSession_ServiceSucceeds_Returns200AndCallsTheServiceOnce()
        {
            var controller = new SessionController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };

            var result = await controller.EndSession();

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal(1, _service.Calls);
        }
    }

    /// <summary>
    /// Hand-written fake of ISignOutService: answers success and counts the calls.
    /// </summary>
    public sealed class FakeSignOutService: ISignOutService
    {
        /// <summary>Gets the number of calls.</summary>
        public int Calls { get; private set; }

        /// <summary>Counts the call and answers success.</summary>
        /// <returns>A success answer.</returns>
        public Task<ResultArgs> SignOutAsync()
        {
            Calls++;
            return Task.FromResult(new ResultArgs { StatusCode = ErrorCodes.Success, StatusMessage = EventMessages.SignedOut });
        }
    }
}
