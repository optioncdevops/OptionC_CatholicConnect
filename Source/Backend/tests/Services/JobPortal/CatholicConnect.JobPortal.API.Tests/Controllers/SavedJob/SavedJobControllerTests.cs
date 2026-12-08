namespace CatholicConnect.JobPortal.API.Tests.Controllers.SavedJob
{
    /// <summary>
    /// Hand-written fake of ISavedJobService: every method answers with the same configured ResultArgs and records its name and argument.
    /// </summary>
    public sealed class FakeSavedJobService: ISavedJobService
    {
        /// <summary>Gets or sets the answer of every method.</summary>
        public ResultArgs Answer { get; set; } = new() { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.DataRetrievedSuccessfully };

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the last argument received.</summary>
        public object? LastArgument { get; private set; }

        /// <summary>Records GetSavedJobsAsync.</summary>
        /// <param name="query">The paging.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetSavedJobsAsync(SeekerPageQueryDTO query)
        {
            return Record(nameof(GetSavedJobsAsync), query);
        }

        /// <summary>Records GetRecentlyViewedAsync.</summary>
        /// <param name="query">The paging.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetRecentlyViewedAsync(SeekerPageQueryDTO query)
        {
            return Record(nameof(GetRecentlyViewedAsync), query);
        }

        /// <summary>Records SaveJobAsync.</summary>
        /// <param name="jobId">The job id.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> SaveJobAsync(int jobId)
        {
            return Record(nameof(SaveJobAsync), jobId);
        }

        /// <summary>Records UnsaveJobAsync.</summary>
        /// <param name="jobId">The job id.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UnsaveJobAsync(int jobId)
        {
            return Record(nameof(UnsaveJobAsync), jobId);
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
    /// Tests for <see cref="SavedJobController"/> (PHASE.md D4-5, D4-6): the class needs a token and a current Job Seeker; each action has its verb and catalog
    /// name, passes its argument and maps the service status (404 a job out of reach, 422 the limit).
    /// </summary>
    public class SavedJobControllerTests
    {
        private readonly FakeSavedJobService _service = new();

        [Fact]
        public void Controller_RequiresATokenAndASeeker()
        {
            Assert.NotNull(typeof(SavedJobController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.NotNull(typeof(SavedJobController).GetCustomAttribute<SeekerAccessAttribute>());
            Assert.DoesNotContain(typeof(SavedJobController).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly), method => method.GetCustomAttribute<AllowAnonymousAttribute>() is not null);
        }

        [Theory]
        [InlineData(nameof(SavedJobController.GetSavedJobs), ApiActionName.JobPortal.GetSavedJobs, "GET")]
        [InlineData(nameof(SavedJobController.GetRecentlyViewed), ApiActionName.JobPortal.GetRecentlyViewed, "GET")]
        [InlineData(nameof(SavedJobController.SaveJob), ApiActionName.JobPortal.SaveJob, "PUT")]
        [InlineData(nameof(SavedJobController.UnsaveJob), ApiActionName.JobPortal.UnsaveJob, "DELETE")]
        public void Action_HasItsVerbAndCatalogName(string action, string name, string verb)
        {
            var verbs = ActionResults.AttributesOf<HttpMethodAttribute>(typeof(SavedJobController), action);

            Assert.Equal(verb, Assert.Single(Assert.Single(verbs).HttpMethods));
            Assert.Equal(name, Assert.Single(ActionResults.AttributesOf<ActionNameAttribute>(typeof(SavedJobController), action)).Name);
        }

        [Fact]
        public async Task Actions_ServiceSucceeds_ReturnOkAndPassTheArgument()
        {
            var controller = new SavedJobController(_service);
            var query = new SeekerPageQueryDTO { PageSize = 20 };

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(await controller.GetSavedJobs(query)));
            Assert.Same(query, _service.LastArgument);
            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(await controller.GetRecentlyViewed(query)));
            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(await controller.SaveJob(4)));
            Assert.Equal(4, _service.LastArgument);
            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(await controller.UnsaveJob(5)));
            Assert.Equal(5, _service.LastArgument);
            Assert.Equal([nameof(ISavedJobService.GetSavedJobsAsync), nameof(ISavedJobService.GetRecentlyViewedAsync), nameof(ISavedJobService.SaveJobAsync), nameof(ISavedJobService.UnsaveJobAsync)], _service.Calls);
        }

        [Theory]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        [InlineData(ErrorCodes.UnprocessableEntity, StatusCodes.Status422UnprocessableEntity)]
        [InlineData(ErrorCodes.Forbidden, StatusCodes.Status403Forbidden)]
        public async Task SaveJob_ServiceRefuses_ReturnsTheMatchingStatus(int code, int expected)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = JobPortalMessages.SavedJobLimitReached };

            Assert.Equal(expected, ActionResults.StatusOf(await new SavedJobController(_service).SaveJob(4)));
        }
    }
}
