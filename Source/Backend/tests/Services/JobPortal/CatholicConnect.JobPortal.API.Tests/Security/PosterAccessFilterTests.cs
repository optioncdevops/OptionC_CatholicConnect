namespace CatholicConnect.JobPortal.API.Tests.Security
{
    /// <summary>
    /// Tests for <see cref="PosterAccessFilter"/>: an action without PosterAccessAttribute runs without a check; an action with it runs only when the account is a
    /// current Poster, otherwise the filter answers with the refusal of the service and its status code.
    /// </summary>
    public class PosterAccessFilterTests
    {
        private readonly FakeAuthenticationService _service = new();

        /// <summary>
        /// Runs the real filter for one action, with the metadata the MVC endpoint would carry: the attributes of the controller class and of the action.
        /// </summary>
        /// <param name="controller">The controller type.</param>
        /// <param name="action">The action name.</param>
        /// <returns>Whether the action ran, and the result the filter set.</returns>
        private async Task<(bool Ran, IActionResult? Result)> RunAsync(Type controller, string action)
        {
            var method = controller.GetMethod(action)!;
            object[] metadata = [.. controller.GetCustomAttributes(true), .. method.GetCustomAttributes(true)];
            var context = new ActionExecutingContext(new ActionContext(new DefaultHttpContext(), new RouteData(), new ActionDescriptor { EndpointMetadata = metadata }), [], new Dictionary<string, object?>(), new object());
            bool ran = false;

            await new PosterAccessFilter(_service).OnActionExecutionAsync(context, () =>
            {
                ran = true;
                return Task.FromResult<ActionExecutedContext>(null!);
            });

            return (ran, context.Result);
        }

        [Fact]
        public async Task ActionWithoutTheAttribute_RunsWithoutCallingTheService()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Forbidden, StatusMessage = JobPortalMessages.PosterOnly };

            var (ran, result) = await RunAsync(typeof(AuthenticationController), nameof(AuthenticationController.GetSession));

            Assert.True(ran);
            Assert.Null(result);
            Assert.Empty(_service.Calls);
        }

        [Theory]
        [InlineData(typeof(JobController), nameof(JobController.SaveJob))]
        [InlineData(typeof(JobController), nameof(JobController.GetJobOptions))]
        [InlineData(typeof(EmployerController), nameof(EmployerController.SaveEmployer))]
        public async Task PosterAction_AccountIsAPoster_RunsTheAction(Type controller, string action)
        {
            ArgumentNullException.ThrowIfNull(controller);
            var (ran, result) = await RunAsync(controller, action);

            Assert.True(ran);
            Assert.Null(result);
            Assert.Equal([nameof(IAuthenticationService.CheckPosterAccessAsync)], _service.Calls);
        }

        [Theory]
        [InlineData(ErrorCodes.UnAuthorized, StatusCodes.Status401Unauthorized)]
        [InlineData(ErrorCodes.Forbidden, StatusCodes.Status403Forbidden)]
        [InlineData(ErrorCodes.InternalServerError, StatusCodes.Status500InternalServerError)]
        public async Task PosterAction_AccountRefused_AnswersTheRefusalWithoutRunningTheAction(int code, int expected)
        {
            var refusal = new ResultArgs { StatusCode = code, StatusMessage = JobPortalMessages.PosterOnly };
            _service.Answer = refusal;

            var (ran, result) = await RunAsync(typeof(JobController), nameof(JobController.DeleteJob));

            Assert.False(ran);
            var objectResult = Assert.IsType<ObjectResult>(result);
            Assert.Equal(expected, objectResult.StatusCode);
            Assert.Same(refusal, objectResult.Value);
        }
    }
}
