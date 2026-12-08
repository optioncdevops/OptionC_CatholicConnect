namespace CatholicConnect.JobPortal.API.Tests.Controllers.Job
{
    /// <summary>
    /// Hand-written fake of IJobService: every method answers with the same configured ResultArgs and records its name and argument.
    /// </summary>
    public sealed class FakeJobService: IJobService
    {
        /// <summary>Gets or sets the answer of every method.</summary>
        public ResultArgs Answer { get; set; } = new() { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.Success };

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the last argument received.</summary>
        public object? LastArgument { get; private set; }

        /// <summary>Records GetJobOptionsAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetJobOptionsAsync()
        {
            return Record(nameof(GetJobOptionsAsync), null);
        }

        /// <summary>Records GetMyJobsAsync.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetMyJobsAsync(JobQueryDTO query)
        {
            return Record(nameof(GetMyJobsAsync), query);
        }

        /// <summary>Records GetJobAsync.</summary>
        /// <param name="id">The job id.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetJobAsync(int id)
        {
            return Record(nameof(GetJobAsync), id);
        }

        /// <summary>Records GetJobCoverAsync.</summary>
        /// <param name="id">The job id.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetJobCoverAsync(int id)
        {
            return Record(nameof(GetJobCoverAsync), id);
        }

        /// <summary>Records GetJobFileAsync.</summary>
        /// <param name="id">The job id.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetJobFileAsync(int id)
        {
            return Record(nameof(GetJobFileAsync), id);
        }

        /// <summary>Records GetJobFormAsync.</summary>
        /// <param name="id">The job id.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetJobFormAsync(int id)
        {
            return Record(nameof(GetJobFormAsync), id);
        }

        /// <summary>Records GetJobAudienceAsync.</summary>
        /// <param name="id">The job id.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetJobAudienceAsync(int id)
        {
            return Record(nameof(GetJobAudienceAsync), id);
        }

        /// <summary>Records GetAudiencePlacesAsync.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetAudiencePlacesAsync(AudiencePlaceQueryDTO query)
        {
            return Record(nameof(GetAudiencePlacesAsync), query);
        }

        /// <summary>Records GetAudienceGroupsAsync.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetAudienceGroupsAsync(AudienceGroupQueryDTO query)
        {
            return Record(nameof(GetAudienceGroupsAsync), query);
        }

        /// <summary>Records SaveJobAsync.</summary>
        /// <param name="input">The body.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> SaveJobAsync(JobDTO input)
        {
            return Record(nameof(SaveJobAsync), input);
        }

        /// <summary>Records PublishJobAsync.</summary>
        /// <param name="input">The body.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> PublishJobAsync(JobPublishDTO input)
        {
            return Record(nameof(PublishJobAsync), input);
        }

        /// <summary>Records CloseJobAsync.</summary>
        /// <param name="input">The body.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> CloseJobAsync(JobIdDTO input)
        {
            return Record(nameof(CloseJobAsync), input);
        }

        /// <summary>Records ReopenJobAsync.</summary>
        /// <param name="input">The body.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> ReopenJobAsync(JobReopenDTO input)
        {
            return Record(nameof(ReopenJobAsync), input);
        }

        /// <summary>Records DuplicateJobAsync.</summary>
        /// <param name="input">The body.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> DuplicateJobAsync(JobIdDTO input)
        {
            return Record(nameof(DuplicateJobAsync), input);
        }

        /// <summary>Records SaveJobCoverAsync.</summary>
        /// <param name="input">The form.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> SaveJobCoverAsync(JobCoverDTO input)
        {
            return Record(nameof(SaveJobCoverAsync), input);
        }

        /// <summary>Records SaveJobFileAsync.</summary>
        /// <param name="input">The form.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> SaveJobFileAsync(JobDescriptionFileDTO input)
        {
            return Record(nameof(SaveJobFileAsync), input);
        }

        /// <summary>Records SaveJobFormAsync.</summary>
        /// <param name="input">The body.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> SaveJobFormAsync(JobFormDTO input)
        {
            return Record(nameof(SaveJobFormAsync), input);
        }

        /// <summary>Records SaveJobAudienceAsync.</summary>
        /// <param name="input">The body.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> SaveJobAudienceAsync(JobAudienceDTO input)
        {
            return Record(nameof(SaveJobAudienceAsync), input);
        }

        /// <summary>Records DeleteJobAsync.</summary>
        /// <param name="id">The job id.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> DeleteJobAsync(int id)
        {
            return Record(nameof(DeleteJobAsync), id);
        }

        /// <summary>Records DeleteJobCoverAsync.</summary>
        /// <param name="id">The job id.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> DeleteJobCoverAsync(int id)
        {
            return Record(nameof(DeleteJobCoverAsync), id);
        }

        /// <summary>Records DeleteJobFileAsync.</summary>
        /// <param name="id">The job id.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> DeleteJobFileAsync(int id)
        {
            return Record(nameof(DeleteJobFileAsync), id);
        }

        /// <summary>Records a call and answers the configured result.</summary>
        /// <param name="name">The method name.</param>
        /// <param name="argument">The argument, or null.</param>
        /// <returns>The configured answer.</returns>
        private Task<ResultArgs> Record(string name, object? argument)
        {
            Calls.Add(name);
            LastArgument = argument;
            return Task.FromResult(Answer);
        }
    }

    /// <summary>
    /// Tests for <see cref="JobController"/>: the class needs a token and a current Poster; every action has its verb and catalog name, calls the service once
    /// with its argument and maps the service status to the HTTP answer; the cover and the description file are answered as files.
    /// </summary>
    public class JobControllerTests
    {
        private readonly FakeJobService _service = new();

        /// <summary>Builds the controller with an empty HTTP context (the file answers write a header).</summary>
        /// <returns>The controller.</returns>
        private JobController Controller()
        {
            return new JobController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        /// <summary>Runs one action of the controller with a fixed argument.</summary>
        /// <param name="action">The action name.</param>
        /// <returns>The action result and the argument passed.</returns>
        private async Task<(IActionResult Result, object? Argument)> RunAsync(string action)
        {
            var controller = Controller();
            object? argument = action switch
            {
                nameof(JobController.GetMyJobs) => new JobQueryDTO(),
                nameof(JobController.SaveJob) => new JobDTO(),
                nameof(JobController.UpdateJob) => new JobUpdateDTO { Id = 5 },
                nameof(JobController.PublishJob) => new JobPublishDTO { Id = 5 },
                nameof(JobController.CloseJob) or nameof(JobController.DuplicateJob) => new JobIdDTO { Id = 5 },
                nameof(JobController.ReopenJob) => new JobReopenDTO { Id = 5 },
                nameof(JobController.SaveJobCover) => new JobCoverDTO { JobId = 5 },
                nameof(JobController.SaveJobFile) => new JobDescriptionFileDTO { JobId = 5 },
                nameof(JobController.SaveJobForm) => new JobFormDTO { JobId = 5 },
                nameof(JobController.SaveJobAudience) => new JobAudienceDTO { JobId = 5 },
                nameof(JobController.GetAudiencePlaces) => new AudiencePlaceQueryDTO { PlaceKind = (int)AudienceKind.Diocese },
                nameof(JobController.GetAudienceGroups) => new AudienceGroupQueryDTO { GroupKind = 4 },
                nameof(JobController.GetJobOptions) => null,
                _ => 5
            };
            var result = action switch
            {
                nameof(JobController.GetJobOptions) => await controller.GetJobOptions(),
                nameof(JobController.GetMyJobs) => await controller.GetMyJobs((JobQueryDTO)argument!),
                nameof(JobController.GetJob) => await controller.GetJob(5),
                nameof(JobController.GetJobCover) => await controller.GetJobCover(5),
                nameof(JobController.GetJobFile) => await controller.GetJobFile(5),
                nameof(JobController.GetJobForm) => await controller.GetJobForm(5),
                nameof(JobController.GetJobAudience) => await controller.GetJobAudience(5),
                nameof(JobController.GetAudiencePlaces) => await controller.GetAudiencePlaces((AudiencePlaceQueryDTO)argument!),
                nameof(JobController.GetAudienceGroups) => await controller.GetAudienceGroups((AudienceGroupQueryDTO)argument!),
                nameof(JobController.SaveJob) => await controller.SaveJob((JobDTO)argument!),
                nameof(JobController.PublishJob) => await controller.PublishJob((JobPublishDTO)argument!),
                nameof(JobController.CloseJob) => await controller.CloseJob((JobIdDTO)argument!),
                nameof(JobController.ReopenJob) => await controller.ReopenJob((JobReopenDTO)argument!),
                nameof(JobController.DuplicateJob) => await controller.DuplicateJob((JobIdDTO)argument!),
                nameof(JobController.SaveJobCover) => await controller.SaveJobCover((JobCoverDTO)argument!),
                nameof(JobController.SaveJobFile) => await controller.SaveJobFile((JobDescriptionFileDTO)argument!),
                nameof(JobController.UpdateJob) => await controller.UpdateJob((JobUpdateDTO)argument!),
                nameof(JobController.SaveJobForm) => await controller.SaveJobForm((JobFormDTO)argument!),
                nameof(JobController.SaveJobAudience) => await controller.SaveJobAudience((JobAudienceDTO)argument!),
                nameof(JobController.DeleteJob) => await controller.DeleteJob(5),
                nameof(JobController.DeleteJobCover) => await controller.DeleteJobCover(5),
                nameof(JobController.DeleteJobFile) => await controller.DeleteJobFile(5),
                _ => throw new ArgumentOutOfRangeException(nameof(action))
            };
            return (result, argument);
        }

        [Fact]
        public void Controller_RequiresATokenAndAPoster()
        {
            Assert.NotNull(typeof(JobController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.NotNull(typeof(JobController).GetCustomAttribute<PosterAccessAttribute>());
            Assert.DoesNotContain(typeof(JobController).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly), method => method.GetCustomAttribute<AllowAnonymousAttribute>() is not null);
        }

        [Theory]
        [InlineData(nameof(JobController.GetJobOptions), ApiActionName.JobPortal.GetJobOptions, "GET")]
        [InlineData(nameof(JobController.GetMyJobs), ApiActionName.JobPortal.GetMyJobs, "GET")]
        [InlineData(nameof(JobController.GetJob), ApiActionName.JobPortal.GetJob, "GET")]
        [InlineData(nameof(JobController.GetJobCover), ApiActionName.JobPortal.GetJobCover, "GET")]
        [InlineData(nameof(JobController.GetJobFile), ApiActionName.JobPortal.GetJobFile, "GET")]
        [InlineData(nameof(JobController.GetJobForm), ApiActionName.JobPortal.GetJobForm, "GET")]
        [InlineData(nameof(JobController.SaveJob), ApiActionName.JobPortal.SaveJob, "POST")]
        [InlineData(nameof(JobController.PublishJob), ApiActionName.JobPortal.PublishJob, "POST")]
        [InlineData(nameof(JobController.CloseJob), ApiActionName.JobPortal.CloseJob, "POST")]
        [InlineData(nameof(JobController.ReopenJob), ApiActionName.JobPortal.ReopenJob, "POST")]
        [InlineData(nameof(JobController.DuplicateJob), ApiActionName.JobPortal.DuplicateJob, "POST")]
        [InlineData(nameof(JobController.SaveJobCover), ApiActionName.JobPortal.SaveJobCover, "POST")]
        [InlineData(nameof(JobController.SaveJobFile), ApiActionName.JobPortal.SaveJobFile, "POST")]
        [InlineData(nameof(JobController.UpdateJob), ApiActionName.JobPortal.UpdateJob, "PUT")]
        [InlineData(nameof(JobController.SaveJobForm), ApiActionName.JobPortal.SaveJobForm, "PUT")]
        [InlineData(nameof(JobController.GetJobAudience), ApiActionName.JobPortal.GetJobAudience, "GET")]
        [InlineData(nameof(JobController.GetAudiencePlaces), ApiActionName.JobPortal.GetAudiencePlaces, "GET")]
        [InlineData(nameof(JobController.GetAudienceGroups), GroupActionName.GetAudienceGroups, "GET")]
        [InlineData(nameof(JobController.SaveJobAudience), ApiActionName.JobPortal.SaveJobAudience, "PUT")]
        [InlineData(nameof(JobController.DeleteJob), ApiActionName.JobPortal.DeleteJob, "DELETE")]
        [InlineData(nameof(JobController.DeleteJobCover), ApiActionName.JobPortal.DeleteJobCover, "DELETE")]
        [InlineData(nameof(JobController.DeleteJobFile), ApiActionName.JobPortal.DeleteJobFile, "DELETE")]
        public void Action_HasItsVerbAndCatalogName(string action, string name, string verb)
        {
            var verbs = ActionResults.AttributesOf<HttpMethodAttribute>(typeof(JobController), action);

            Assert.Equal(verb, Assert.Single(Assert.Single(verbs).HttpMethods));
            Assert.Equal(name, Assert.Single(ActionResults.AttributesOf<ActionNameAttribute>(typeof(JobController), action)).Name);
        }

        [Theory]
        [InlineData(nameof(JobController.GetJobOptions), nameof(IJobService.GetJobOptionsAsync))]
        [InlineData(nameof(JobController.GetMyJobs), nameof(IJobService.GetMyJobsAsync))]
        [InlineData(nameof(JobController.GetJob), nameof(IJobService.GetJobAsync))]
        [InlineData(nameof(JobController.GetJobForm), nameof(IJobService.GetJobFormAsync))]
        [InlineData(nameof(JobController.SaveJobForm), nameof(IJobService.SaveJobFormAsync))]
        [InlineData(nameof(JobController.GetJobAudience), nameof(IJobService.GetJobAudienceAsync))]
        [InlineData(nameof(JobController.GetAudiencePlaces), nameof(IJobService.GetAudiencePlacesAsync))]
        [InlineData(nameof(JobController.GetAudienceGroups), nameof(IJobService.GetAudienceGroupsAsync))]
        [InlineData(nameof(JobController.SaveJobAudience), nameof(IJobService.SaveJobAudienceAsync))]
        [InlineData(nameof(JobController.SaveJob), nameof(IJobService.SaveJobAsync))]
        [InlineData(nameof(JobController.UpdateJob), nameof(IJobService.SaveJobAsync))]
        [InlineData(nameof(JobController.PublishJob), nameof(IJobService.PublishJobAsync))]
        [InlineData(nameof(JobController.CloseJob), nameof(IJobService.CloseJobAsync))]
        [InlineData(nameof(JobController.ReopenJob), nameof(IJobService.ReopenJobAsync))]
        [InlineData(nameof(JobController.DuplicateJob), nameof(IJobService.DuplicateJobAsync))]
        [InlineData(nameof(JobController.SaveJobCover), nameof(IJobService.SaveJobCoverAsync))]
        [InlineData(nameof(JobController.SaveJobFile), nameof(IJobService.SaveJobFileAsync))]
        [InlineData(nameof(JobController.DeleteJob), nameof(IJobService.DeleteJobAsync))]
        [InlineData(nameof(JobController.DeleteJobCover), nameof(IJobService.DeleteJobCoverAsync))]
        [InlineData(nameof(JobController.DeleteJobFile), nameof(IJobService.DeleteJobFileAsync))]
        public async Task Action_CallsTheServiceOnceWithItsArgumentAndReturnsOk(string action, string serviceMethod)
        {
            var (result, argument) = await RunAsync(action);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([serviceMethod], _service.Calls);
            if (argument is int id)
            {
                Assert.Equal(id, _service.LastArgument);
            }
            else
            {
                Assert.Same(argument, _service.LastArgument);
            }
        }

        [Theory]
        [InlineData(ErrorCodes.Created, StatusCodes.Status201Created)]
        [InlineData(ErrorCodes.BadRequest, StatusCodes.Status400BadRequest)]
        [InlineData(ErrorCodes.UnAuthorized, StatusCodes.Status401Unauthorized)]
        [InlineData(ErrorCodes.Forbidden, StatusCodes.Status403Forbidden)]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        [InlineData(ErrorCodes.Conflict, StatusCodes.Status409Conflict)]
        [InlineData(ErrorCodes.UnprocessableEntity, StatusCodes.Status422UnprocessableEntity)]
        [InlineData(ErrorCodes.InternalServerError, StatusCodes.Status500InternalServerError)]
        public async Task SaveJob_ServiceStatus_ReturnsTheMatchingStatus(int code, int expected)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = ErrorMessages.SaveFailed };

            var result = await Controller().SaveJob(new JobDTO());

            Assert.Equal(expected, ActionResults.StatusOf(result));
        }

        [Theory]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        [InlineData(ErrorCodes.Conflict, StatusCodes.Status409Conflict)]
        public async Task UpdateJob_ServiceRefuses_ReturnsTheMatchingStatus(int code, int expected)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = ErrorMessages.SaveFailed };

            var result = await Controller().UpdateJob(new JobUpdateDTO { Id = 5 });

            Assert.Equal(expected, ActionResults.StatusOf(result));
        }

        [Theory]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        [InlineData(ErrorCodes.Forbidden, StatusCodes.Status403Forbidden)]
        [InlineData(ErrorCodes.Conflict, StatusCodes.Status409Conflict)]
        [InlineData(ErrorCodes.UnprocessableEntity, StatusCodes.Status422UnprocessableEntity)]
        [InlineData(ErrorCodes.InternalServerError, StatusCodes.Status500InternalServerError)]
        public async Task SaveJobForm_ServiceRefuses_ReturnsTheMatchingStatus(int code, int expected)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = JobPortalMessages.FormLocked };

            var result = await Controller().SaveJobForm(new JobFormDTO { JobId = 5 });

            Assert.Equal(expected, ActionResults.StatusOf(result));
        }

        [Fact]
        public void SaveJobForm_LimitsTheRequestSize()
        {
            var limit = Assert.Single(ActionResults.AttributesOf<RequestSizeLimitAttribute>(typeof(JobController), nameof(JobController.SaveJobForm)));

            Assert.Equal(FormLimits.RequestMaxBytes, ((IRequestSizeLimitMetadata)limit).MaxRequestBodySize);
        }

        [Fact]
        public async Task GetJobForm_ServiceAnswersNotFound_Returns404()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = JobPortalMessages.JobNotFound };

            var result = await Controller().GetJobForm(5);

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
        }

        [Theory]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        [InlineData(ErrorCodes.Forbidden, StatusCodes.Status403Forbidden)]
        [InlineData(ErrorCodes.Conflict, StatusCodes.Status409Conflict)]
        [InlineData(ErrorCodes.UnprocessableEntity, StatusCodes.Status422UnprocessableEntity)]
        [InlineData(ErrorCodes.InternalServerError, StatusCodes.Status500InternalServerError)]
        public async Task SaveJobAudience_ServiceRefuses_ReturnsTheMatchingStatus(int code, int expected)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = JobPortalMessages.AudienceInvalid };

            var result = await Controller().SaveJobAudience(new JobAudienceDTO { JobId = 5 });

            Assert.Equal(expected, ActionResults.StatusOf(result));
        }

        [Theory]
        [InlineData(ErrorCodes.Forbidden, StatusCodes.Status403Forbidden)]
        [InlineData(ErrorCodes.UnprocessableEntity, StatusCodes.Status422UnprocessableEntity)]
        [InlineData(ErrorCodes.InternalServerError, StatusCodes.Status500InternalServerError)]
        public async Task GetAudienceGroups_ServiceRefuses_ReturnsTheMatchingStatus(int code, int expected)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = JobPortalMessages.AudienceGroupInvalid };

            var result = await Controller().GetAudienceGroups(new AudienceGroupQueryDTO { GroupKind = 1 });

            Assert.Equal(expected, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task SaveJobAudience_ServiceAnswersAGroupNotAllowed_Returns422WithTheMessage()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.UnprocessableEntity, StatusMessage = JobPortalMessages.AudienceGroupInvalid };

            var result = await Controller().SaveJobAudience(new JobAudienceDTO { JobId = 5, Groups = [new AudienceGroupDTO { GroupKind = 4, GroupId = 9 }] });

            Assert.Equal(StatusCodes.Status422UnprocessableEntity, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IJobService.SaveJobAudienceAsync)], _service.Calls);
        }

        [Fact]
        public void SaveJobAudience_LimitsTheRequestSize()
        {
            var limit = Assert.Single(ActionResults.AttributesOf<RequestSizeLimitAttribute>(typeof(JobController), nameof(JobController.SaveJobAudience)));

            Assert.Equal(AudienceLimits.RequestMaxBytes, ((IRequestSizeLimitMetadata)limit).MaxRequestBodySize);
        }

        [Fact]
        public async Task GetJobAudience_ServiceAnswersNotFound_Returns404()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = JobPortalMessages.JobNotFound };

            var result = await Controller().GetJobAudience(5);

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
        }

        [Theory]
        [InlineData(nameof(JobController.PublishJob))]
        [InlineData(nameof(JobController.ReopenJob))]
        public async Task PublishOrReopen_ServiceAnswersAudienceMissing_Returns422WithTheMessage(string action)
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.UnprocessableEntity, StatusMessage = JobPortalMessages.AudienceMissing };

            var (result, _) = await RunAsync(action);

            Assert.Equal(StatusCodes.Status422UnprocessableEntity, ActionResults.StatusOf(result));
        }

        [Theory]
        [InlineData(nameof(JobController.PublishJob))]
        [InlineData(nameof(JobController.ReopenJob))]
        public async Task PublishOrReopen_ServiceAnswersAGroupNoLongerAllowed_Returns422(string action)
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.UnprocessableEntity, StatusMessage = JobPortalMessages.AudienceGroupNotAllowed };

            var (result, _) = await RunAsync(action);

            Assert.Equal(StatusCodes.Status422UnprocessableEntity, ActionResults.StatusOf(result));
        }

        [Theory]
        [InlineData(nameof(JobController.GetJobCover))]
        [InlineData(nameof(JobController.GetJobFile))]
        public async Task FileAction_ServiceAnswersAFile_ReturnsTheFile(string action)
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.DataRetrievedSuccessfully, ResultData = new FileDownloadResult { Content = [1, 2, 3], ContentType = "image/png", FileName = "cover.png" } };

            var (result, _) = await RunAsync(action);

            var file = Assert.IsType<FileContentResult>(result);
            Assert.Equal("image/png", file.ContentType);
            Assert.Equal("cover.png", file.FileDownloadName);
            Assert.Equal([1, 2, 3], file.FileContents);
        }

        [Theory]
        [InlineData(nameof(JobController.GetJobCover))]
        [InlineData(nameof(JobController.GetJobFile))]
        public async Task FileAction_ServiceAnswersNotFound_Returns404(string action)
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = JobPortalMessages.FileNotFound };

            var (result, _) = await RunAsync(action);

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
        }
    }
}
