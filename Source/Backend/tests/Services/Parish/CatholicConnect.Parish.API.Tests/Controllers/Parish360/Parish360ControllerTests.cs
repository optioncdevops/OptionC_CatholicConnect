namespace CatholicConnect.Parish.API.Tests.Controllers.Parish360
{
    /// <summary>
    /// Tests for <see cref="Parish360Controller"/>: the class is protected by the token and the Parish 360 View feature (111), its one action is a GET that carries
    /// no parish and no input, calls the service once and maps the status of the ResultArgs to the HTTP answer.
    /// </summary>
    public class Parish360ControllerTests
    {
        private readonly FakeParish360Service _service = new();

        /// <summary>Creates the controller over the fake service with an HTTP context.</summary>
        /// <returns>The controller.</returns>
        private Parish360Controller Create()
        {
            return new Parish360Controller(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        /// <summary>The controller requires a token and the Parish 360 View feature; the one action is a GET without parameters, not anonymous, with no action-level right.</summary>
        [Fact]
        public void Class_RequiresATokenAndTheParish360ViewFeature()
        {
            var controller = typeof(Parish360Controller);
            string[] actions = [.. controller.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Select(method => method.Name)];

            Assert.NotNull(controller.GetCustomAttribute<AuthorizeAttribute>());
            Assert.Null(controller.GetCustomAttribute<AllowAnonymousAttribute>());
            Assert.Equal(ParishFeature.Parish360View, controller.GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
            Assert.Equal(111, (int)ParishFeature.Parish360View);
            Assert.Equal([nameof(Parish360Controller.GetParish360)], actions);
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(controller, nameof(Parish360Controller.GetParish360)));
            Assert.Empty(ActionResults.AttributesOf<FeatureAccessAttribute>(controller, nameof(Parish360Controller.GetParish360)));
            Assert.Empty(ActionResults.AttributesOf<AllowAnonymousAttribute>(controller, nameof(Parish360Controller.GetParish360)));
            Assert.Empty(controller.GetMethod(nameof(Parish360Controller.GetParish360))!.GetParameters());
        }

        /// <summary>GetParish360 calls the service once.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetParish360_CallsTheService()
        {
            await Create().GetParish360();

            Assert.Equal([nameof(IParish360Service.GetParish360Async)], _service.Calls);
        }

        /// <summary>GetParish360 maps the service status to the HTTP answer and returns the envelope unchanged.</summary>
        /// <param name="code">The service status.</param>
        /// <param name="http">The expected HTTP status.</param>
        /// <returns>A task.</returns>
        [Theory]
        [InlineData(ErrorCodes.Success, StatusCodes.Status200OK)]
        [InlineData(ErrorCodes.UnAuthorized, StatusCodes.Status401Unauthorized)]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        [InlineData(ErrorCodes.InternalServerError, StatusCodes.Status500InternalServerError)]
        public async Task GetParish360_ServiceStatus_MapsToTheHttpStatus(int code, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = "x" };

            var result = await Create().GetParish360();

            Assert.Equal(http, ActionResults.StatusOf(result));
            Assert.Same(_service.Answer, Assert.IsAssignableFrom<ObjectResult>(result).Value);
        }
    }

    /// <summary>
    /// Hand-written fake of IParish360Service: answers with the configured ResultArgs and records the calls.
    /// </summary>
    public sealed class FakeParish360Service: IParish360Service
    {
        /// <summary>Gets or sets the answer.</summary>
        public ResultArgs Answer { get; set; } = new() { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.Success };

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Records GetParish360Async.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetParish360Async()
        {
            Calls.Add(nameof(GetParish360Async));
            return Task.FromResult(Answer);
        }
    }
}
