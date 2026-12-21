namespace CatholicConnect.JobPortal.API.Tests.Controllers.Authentication
{
    /// <summary>
    /// Hand-written fake of IAuthenticationService: every method answers with the same configured ResultArgs and records its name and argument.
    /// </summary>
    public sealed class FakeAuthenticationService: IAuthenticationService
    {
        /// <summary>Gets or sets the answer of every method.</summary>
        public ResultArgs Answer { get; set; } = new() { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.Success };

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the last argument received.</summary>
        public object? LastArgument { get; private set; }

        /// <summary>Records GetSessionAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetSessionAsync()
        {
            Calls.Add(nameof(GetSessionAsync));
            return Task.FromResult(Answer);
        }

        /// <summary>Records GetAccountsAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetAccountsAsync()
        {
            Calls.Add(nameof(GetAccountsAsync));
            return Task.FromResult(Answer);
        }

        /// <summary>Records CheckPosterAccessAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> CheckPosterAccessAsync()
        {
            Calls.Add(nameof(CheckPosterAccessAsync));
            return Task.FromResult(Answer);
        }

        /// <summary>Records CheckSeekerAccessAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> CheckSeekerAccessAsync()
        {
            Calls.Add(nameof(CheckSeekerAccessAsync));
            return Task.FromResult(Answer);
        }

        /// <summary>Records AuthenticateLaunchAsync.</summary>
        /// <param name="input">The body.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> AuthenticateLaunchAsync(CfrLaunchDTO input)
        {
            Calls.Add(nameof(AuthenticateLaunchAsync));
            LastArgument = input;
            return Task.FromResult(Answer);
        }

        /// <summary>Records ChooseAccountAsync.</summary>
        /// <param name="input">The body.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> ChooseAccountAsync(ChooseAccountDTO input)
        {
            Calls.Add(nameof(ChooseAccountAsync));
            LastArgument = input;
            return Task.FromResult(Answer);
        }
    }

    /// <summary>
    /// Reads what the tests need from an action result and from the attributes of a controller method.
    /// </summary>
    public static class ActionResults
    {
        /// <summary>The status code of a result that carries one.</summary>
        /// <param name="result">The action result.</param>
        /// <returns>The HTTP status code, or null.</returns>
        public static int? StatusOf(IActionResult result)
        {
            return result is IStatusCodeActionResult status ? status.StatusCode : null;
        }

        /// <summary>The attributes of a controller method.</summary>
        /// <typeparam name="T">The attribute type.</typeparam>
        /// <param name="controller">The controller type.</param>
        /// <param name="action">The method name.</param>
        /// <returns>The attributes found.</returns>
        public static T[] AttributesOf<T>(Type controller, string action)
            where T : Attribute
        {
            ArgumentNullException.ThrowIfNull(controller);
            return [.. controller.GetMethod(action, BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)!.GetCustomAttributes<T>()];
        }
    }

    /// <summary>
    /// Tests for <see cref="AuthenticationController"/>: the class needs a token, only AuthenticateLaunch is anonymous (and rate limited); there is no password sign-in (JP11); each action calls the service once with
    /// the bound body and maps the service status to the HTTP answer.
    /// </summary>
    public class AuthenticationControllerTests
    {
        private readonly FakeAuthenticationService _service = new();

        [Fact]
        public void Controller_RequiresAToken()
        {
            Assert.NotNull(typeof(AuthenticationController).GetCustomAttribute<AuthorizeAttribute>());
        }

        [Theory]
        [InlineData(nameof(AuthenticationController.GetSession), false)]
        [InlineData(nameof(AuthenticationController.GetAccounts), false)]
        [InlineData(nameof(AuthenticationController.AuthenticateLaunch), true)]
        [InlineData(nameof(AuthenticationController.ChooseAccount), false)]
        public void Action_IsAnonymousOnlyForTheLaunch(string action, bool anonymous)
        {
            Assert.Equal(anonymous, ActionResults.AttributesOf<AllowAnonymousAttribute>(typeof(AuthenticationController), action).Length == 1);
        }

        [Theory]
        [InlineData(nameof(AuthenticationController.GetSession), ApiActionName.JobPortal.GetSession, false)]
        [InlineData(nameof(AuthenticationController.GetAccounts), ApiActionName.JobPortal.GetAccounts, false)]
        [InlineData(nameof(AuthenticationController.AuthenticateLaunch), ApiActionName.JobPortal.AuthenticateLaunch, true)]
        [InlineData(nameof(AuthenticationController.ChooseAccount), ApiActionName.JobPortal.ChooseAccount, true)]
        public void Action_HasItsVerbAndCatalogName(string action, string name, bool isPost)
        {
            Assert.Equal(isPost, ActionResults.AttributesOf<HttpPostAttribute>(typeof(AuthenticationController), action).Length == 1);
            Assert.Equal(!isPost, ActionResults.AttributesOf<HttpGetAttribute>(typeof(AuthenticationController), action).Length == 1);
            Assert.Equal(name, Assert.Single(ActionResults.AttributesOf<ActionNameAttribute>(typeof(AuthenticationController), action)).Name);
        }

        [Theory]
        [InlineData("SignIn")]
        [InlineData("ForgotPassword")]
        [InlineData("ResetPassword")]
        public void PasswordAction_DoesNotExist(string action)
        {
            Assert.Null(typeof(AuthenticationController).GetMethod(action, BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly));
        }

        [Fact]
        public async Task GetSession_ServiceSucceeds_ReturnsOk()
        {
            var result = await new AuthenticationController(_service).GetSession();

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IAuthenticationService.GetSessionAsync)], _service.Calls);
        }

        [Fact]
        public async Task GetAccounts_ServiceSucceeds_ReturnsOk()
        {
            var result = await new AuthenticationController(_service).GetAccounts();

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IAuthenticationService.GetAccountsAsync)], _service.Calls);
        }

        [Fact]
        public async Task AuthenticateLaunch_ServiceSucceeds_ReturnsOkAndPassesTheBody()
        {
            var input = new CfrLaunchDTO { Code = "abc" };

            var result = await new AuthenticationController(_service).AuthenticateLaunch(input);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IAuthenticationService.AuthenticateLaunchAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
        }

        [Fact]
        public async Task ChooseAccount_ServiceSucceeds_ReturnsOkAndPassesTheBody()
        {
            var input = new ChooseAccountDTO { AccountId = 5 };

            var result = await new AuthenticationController(_service).ChooseAccount(input);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IAuthenticationService.ChooseAccountAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
        }

        [Theory]
        [InlineData(ErrorCodes.UnAuthorized, StatusCodes.Status401Unauthorized)]
        [InlineData(ErrorCodes.Forbidden, StatusCodes.Status403Forbidden)]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        [InlineData(ErrorCodes.InternalServerError, StatusCodes.Status500InternalServerError)]
        public async Task AuthenticateLaunch_ServiceRefuses_ReturnsTheMatchingStatus(int code, int expected)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = ErrorMessages.Forbidden };

            var result = await new AuthenticationController(_service).AuthenticateLaunch(new CfrLaunchDTO { Code = "abc" });

            Assert.Equal(expected, ActionResults.StatusOf(result));
        }

        [Theory]
        [InlineData(ErrorCodes.UnAuthorized, StatusCodes.Status401Unauthorized)]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        public async Task ChooseAccount_ServiceRefuses_ReturnsTheMatchingStatus(int code, int expected)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = ErrorMessages.Forbidden };

            var result = await new AuthenticationController(_service).ChooseAccount(new ChooseAccountDTO { AccountId = 5 });

            Assert.Equal(expected, ActionResults.StatusOf(result));
        }

        [Theory]
        [InlineData(nameof(AuthenticationController.AuthenticateLaunch))]
        public void AnonymousAction_IsRateLimitedByTheCredentialsPolicy(string action)
        {
            Assert.Equal(PublicRateLimit.CredentialsPolicy, Assert.Single(ActionResults.AttributesOf<EnableRateLimitingAttribute>(typeof(AuthenticationController), action)).PolicyName);
        }
    }
}
