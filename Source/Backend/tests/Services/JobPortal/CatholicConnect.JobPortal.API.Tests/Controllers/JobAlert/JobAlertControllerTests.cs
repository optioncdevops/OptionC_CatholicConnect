namespace CatholicConnect.JobPortal.API.Tests.Controllers.JobAlert
{
    /// <summary>
    /// Hand-written fake of IJobAlertService: every method answers with the same configured ResultArgs and records its name and argument.
    /// </summary>
    public sealed class FakeJobAlertService: IJobAlertService
    {
        /// <summary>Gets or sets the answer of every method.</summary>
        public ResultArgs Answer { get; set; } = new() { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.DataRetrievedSuccessfully };

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the last argument received.</summary>
        public object? LastArgument { get; private set; }

        /// <summary>Records GetJobAlertsAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetJobAlertsAsync()
        {
            Calls.Add(nameof(GetJobAlertsAsync));
            return Task.FromResult(Answer);
        }

        /// <summary>Records GetJobAlertAsync.</summary>
        /// <param name="id">The alert id.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetJobAlertAsync(int id)
        {
            return Record(nameof(GetJobAlertAsync), id);
        }

        /// <summary>Records GetJobAlertJobsAsync.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetJobAlertJobsAsync(JobAlertJobsQueryDTO query)
        {
            return Record(nameof(GetJobAlertJobsAsync), query);
        }

        /// <summary>Records AddJobAlertAsync.</summary>
        /// <param name="input">The input.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> AddJobAlertAsync(JobAlertDTO input)
        {
            return Record(nameof(AddJobAlertAsync), input);
        }

        /// <summary>Records UpdateJobAlertAsync.</summary>
        /// <param name="input">The input.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UpdateJobAlertAsync(JobAlertUpdateDTO input)
        {
            return Record(nameof(UpdateJobAlertAsync), input);
        }

        /// <summary>Records SetJobAlertPausedAsync.</summary>
        /// <param name="input">The input.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> SetJobAlertPausedAsync(JobAlertPauseDTO input)
        {
            return Record(nameof(SetJobAlertPausedAsync), input);
        }

        /// <summary>Records DeleteJobAlertAsync.</summary>
        /// <param name="id">The alert id.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> DeleteJobAlertAsync(int id)
        {
            return Record(nameof(DeleteJobAlertAsync), id);
        }

        /// <summary>Records one call with its argument.</summary>
        /// <param name="name">The method name.</param>
        /// <param name="input">The argument.</param>
        /// <returns>The configured answer.</returns>
        private Task<ResultArgs> Record(string name, object input)
        {
            Calls.Add(name);
            LastArgument = input;
            return Task.FromResult(Answer);
        }
    }

    /// <summary>
    /// Tests for <see cref="JobAlertController"/> (PHASE.md section 3): the class needs a token and a current Job Seeker; each action has its verb and catalog
    /// name, the bodies are limited to 16 KB, each action calls the service once with its argument and the service status becomes the HTTP answer (201, 404, 409,
    /// 422).
    /// </summary>
    public class JobAlertControllerTests
    {
        private readonly FakeJobAlertService _service = new();

        [Fact]
        public void Controller_RequiresATokenAndASeeker()
        {
            Assert.NotNull(typeof(JobAlertController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.NotNull(typeof(JobAlertController).GetCustomAttribute<SeekerAccessAttribute>());
            Assert.DoesNotContain(typeof(JobAlertController).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly), method => method.GetCustomAttribute<AllowAnonymousAttribute>() is not null);
        }

        [Theory]
        [InlineData(nameof(JobAlertController.GetJobAlerts), AlertActionName.GetJobAlerts, "GET")]
        [InlineData(nameof(JobAlertController.GetJobAlert), AlertActionName.GetJobAlert, "GET")]
        [InlineData(nameof(JobAlertController.GetJobAlertJobs), AlertActionName.GetJobAlertJobs, "GET")]
        [InlineData(nameof(JobAlertController.AddJobAlert), AlertActionName.AddJobAlert, "POST")]
        [InlineData(nameof(JobAlertController.UpdateJobAlert), AlertActionName.UpdateJobAlert, "PUT")]
        [InlineData(nameof(JobAlertController.SetJobAlertPaused), AlertActionName.SetJobAlertPaused, "PUT")]
        [InlineData(nameof(JobAlertController.DeleteJobAlert), AlertActionName.DeleteJobAlert, "DELETE")]
        public void Action_HasItsVerbAndName(string action, string name, string verb)
        {
            Assert.Equal(verb, Assert.Single(Assert.Single(ActionResults.AttributesOf<HttpMethodAttribute>(typeof(JobAlertController), action)).HttpMethods));
            Assert.Equal(name, Assert.Single(ActionResults.AttributesOf<ActionNameAttribute>(typeof(JobAlertController), action)).Name);
        }

        [Theory]
        [InlineData(nameof(JobAlertController.AddJobAlert))]
        [InlineData(nameof(JobAlertController.UpdateJobAlert))]
        [InlineData(nameof(JobAlertController.SetJobAlertPaused))]
        public void Writes_LimitTheBodyTo16Kb(string action)
        {
            Assert.Equal(JobAlertLimits.RequestMaxBytes, ((IRequestSizeLimitMetadata)Assert.Single(ActionResults.AttributesOf<RequestSizeLimitAttribute>(typeof(JobAlertController), action))).MaxRequestBodySize);
        }

        [Fact]
        public async Task Actions_ServiceSucceeds_Return200AndPassTheArgument()
        {
            var controller = new JobAlertController(_service);
            var query = new JobAlertJobsQueryDTO { Id = 3 };
            var update = new JobAlertUpdateDTO { Id = 3, Name = "Organist", Frequency = 1 };
            var pause = new JobAlertPauseDTO { Id = 3, IsPaused = true };

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(await controller.GetJobAlerts()));
            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(await controller.GetJobAlert(3)));
            Assert.Equal(3, _service.LastArgument);
            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(await controller.GetJobAlertJobs(query)));
            Assert.Same(query, _service.LastArgument);
            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(await controller.UpdateJobAlert(update)));
            Assert.Same(update, _service.LastArgument);
            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(await controller.SetJobAlertPaused(pause)));
            Assert.Same(pause, _service.LastArgument);
            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(await controller.DeleteJobAlert(3)));
            Assert.Equal(6, _service.Calls.Count);
        }

        [Fact]
        public async Task AddJobAlert_Created_Returns201()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Created, StatusMessage = JobPortalMessages.JobAlertSaved };
            var input = new JobAlertDTO { Name = "Organist", Frequency = 1 };

            Assert.Equal(StatusCodes.Status201Created, ActionResults.StatusOf(await new JobAlertController(_service).AddJobAlert(input)));
            Assert.Same(input, _service.LastArgument);
        }

        [Theory]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        [InlineData(ErrorCodes.Conflict, StatusCodes.Status409Conflict)]
        [InlineData(ErrorCodes.UnprocessableEntity, StatusCodes.Status422UnprocessableEntity)]
        [InlineData(ErrorCodes.Forbidden, StatusCodes.Status403Forbidden)]
        public async Task Actions_ServiceRefuses_ReturnTheMatchingStatus(int code, int status)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = JobPortalMessages.JobAlertNotFound };
            var controller = new JobAlertController(_service);

            Assert.Equal(status, ActionResults.StatusOf(await controller.AddJobAlert(new JobAlertDTO())));
            Assert.Equal(status, ActionResults.StatusOf(await controller.UpdateJobAlert(new JobAlertUpdateDTO())));
            Assert.Equal(status, ActionResults.StatusOf(await controller.DeleteJobAlert(1)));
        }
    }
}
