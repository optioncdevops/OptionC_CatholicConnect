namespace CatholicConnect.JobPortal.API.Tests.Security
{
    /// <summary>
    /// Tests for <see cref="SeekerAccessFilter"/>: an action without SeekerAccessAttribute runs without a check (a poster action is not touched); an action with
    /// it runs only when the account is a current Job Seeker, otherwise the filter answers with the refusal of the service and its status code.
    /// </summary>
    public class SeekerAccessFilterTests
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

            await new SeekerAccessFilter(_service).OnActionExecutionAsync(context, () =>
            {
                ran = true;
                return Task.FromResult<ActionExecutedContext>(null!);
            });

            return (ran, context.Result);
        }

        [Theory]
        [InlineData(typeof(AuthenticationController), nameof(AuthenticationController.GetSession))]
        [InlineData(typeof(JobController), nameof(JobController.SaveJob))]
        public async Task ActionWithoutTheAttribute_RunsWithoutCallingTheService(Type controller, string action)
        {
            ArgumentNullException.ThrowIfNull(controller);
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Forbidden, StatusMessage = JobPortalMessages.SeekerOnly };

            var (ran, result) = await RunAsync(controller, action);

            Assert.True(ran);
            Assert.Null(result);
            Assert.Empty(_service.Calls);
        }

        [Theory]
        [InlineData(typeof(ProfileController), nameof(ProfileController.GetMyProfile))]
        [InlineData(typeof(ProfileController), nameof(ProfileController.SaveSkills))]
        [InlineData(typeof(ResumeController), nameof(ResumeController.UploadResume))]
        [InlineData(typeof(PreferenceController), nameof(PreferenceController.SavePreferences))]
        public async Task SeekerAction_AccountIsASeeker_RunsTheAction(Type controller, string action)
        {
            ArgumentNullException.ThrowIfNull(controller);
            var (ran, result) = await RunAsync(controller, action);

            Assert.True(ran);
            Assert.Null(result);
            Assert.Equal([nameof(IAuthenticationService.CheckSeekerAccessAsync)], _service.Calls);
        }

        [Theory]
        [InlineData(ErrorCodes.UnAuthorized, StatusCodes.Status401Unauthorized)]
        [InlineData(ErrorCodes.Forbidden, StatusCodes.Status403Forbidden)]
        [InlineData(ErrorCodes.InternalServerError, StatusCodes.Status500InternalServerError)]
        public async Task SeekerAction_AccountRefused_AnswersTheRefusalWithoutRunningTheAction(int code, int expected)
        {
            var refusal = new ResultArgs { StatusCode = code, StatusMessage = JobPortalMessages.SeekerOnly };
            _service.Answer = refusal;

            var (ran, result) = await RunAsync(typeof(ResumeController), nameof(ResumeController.GetResumeFile));

            Assert.False(ran);
            var objectResult = Assert.IsType<ObjectResult>(result);
            Assert.Equal(expected, objectResult.StatusCode);
            Assert.Same(refusal, objectResult.Value);
        }
    }
}
