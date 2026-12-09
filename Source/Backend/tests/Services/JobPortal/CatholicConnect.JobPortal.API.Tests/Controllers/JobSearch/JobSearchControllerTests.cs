namespace CatholicConnect.JobPortal.API.Tests.Controllers.JobSearch
{
    /// <summary>
    /// Hand-written fake of IJobSearchService: every method answers with the same configured ResultArgs and records its name and argument.
    /// </summary>
    public sealed class FakeJobSearchService: IJobSearchService
    {
        /// <summary>Gets or sets the answer of every method.</summary>
        public ResultArgs Answer { get; set; } = new() { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.DataRetrievedSuccessfully };

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the last argument received.</summary>
        public object? LastArgument { get; private set; }

        /// <summary>Records GetJobFiltersAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetJobFiltersAsync()
        {
            Calls.Add(nameof(GetJobFiltersAsync));
            return Task.FromResult(Answer);
        }

        /// <summary>Records FindJobsAsync.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> FindJobsAsync(FindJobsQueryDTO query)
        {
            return Record(nameof(FindJobsAsync), query);
        }

        /// <summary>Records GetJobDetailAsync.</summary>
        /// <param name="id">The job id.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetJobDetailAsync(int id)
        {
            return Record(nameof(GetJobDetailAsync), id);
        }

        /// <summary>Records GetJobCoverAsync.</summary>
        /// <param name="id">The job id.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetJobCoverAsync(int id)
        {
            return Record(nameof(GetJobCoverAsync), id);
        }

        /// <summary>Records GetJobDescriptionFileAsync.</summary>
        /// <param name="id">The job id.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetJobDescriptionFileAsync(int id)
        {
            return Record(nameof(GetJobDescriptionFileAsync), id);
        }

        /// <summary>Records GetEmployerAsync.</summary>
        /// <param name="key">The keys.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetEmployerAsync(EmployerKeyDTO key)
        {
            return Record(nameof(GetEmployerAsync), key);
        }

        /// <summary>Records GetEmployerJobsAsync.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetEmployerJobsAsync(EmployerJobsQueryDTO query)
        {
            return Record(nameof(GetEmployerJobsAsync), query);
        }

        /// <summary>Records GetEmployerLogoAsync.</summary>
        /// <param name="key">The keys.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetEmployerLogoAsync(EmployerKeyDTO key)
        {
            return Record(nameof(GetEmployerLogoAsync), key);
        }

        /// <summary>Records GetJobsForYouAsync.</summary>
        /// <param name="query">The paging.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetJobsForYouAsync(SeekerPageQueryDTO query)
        {
            return Record(nameof(GetJobsForYouAsync), query);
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
    /// Tests for <see cref="JobSearchController"/> (PHASE.md D4-1 to D4-4): the class needs a token and a current Job Seeker; every action is a GET with its
    /// catalog name, calls the service once with its argument and maps the service status (404 for a job or employer out of reach); the files are answered as files.
    /// </summary>
    public class JobSearchControllerTests
    {
        private readonly FakeJobSearchService _service = new();

        /// <summary>Builds the controller with an empty HTTP context (the file answer writes a header).</summary>
        /// <returns>The controller.</returns>
        private JobSearchController Controller()
        {
            return new JobSearchController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        [Fact]
        public void Controller_RequiresATokenAndASeeker()
        {
            Assert.NotNull(typeof(JobSearchController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.NotNull(typeof(JobSearchController).GetCustomAttribute<SeekerAccessAttribute>());
            Assert.DoesNotContain(typeof(JobSearchController).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly), method => method.GetCustomAttribute<AllowAnonymousAttribute>() is not null);
        }

        [Theory]
        [InlineData(nameof(JobSearchController.GetJobFilters), ApiActionName.JobPortal.GetJobFilters)]
        [InlineData(nameof(JobSearchController.FindJobs), ApiActionName.JobPortal.FindJobs)]
        [InlineData(nameof(JobSearchController.GetJobDetail), ApiActionName.JobPortal.GetJobDetail)]
        [InlineData(nameof(JobSearchController.GetJobCover), ApiActionName.JobPortal.GetJobCover)]
        [InlineData(nameof(JobSearchController.GetJobDescriptionFile), ApiActionName.JobPortal.GetJobDescriptionFile)]
        [InlineData(nameof(JobSearchController.GetEmployer), ApiActionName.JobPortal.GetEmployer)]
        [InlineData(nameof(JobSearchController.GetEmployerJobs), ApiActionName.JobPortal.GetEmployerJobs)]
        [InlineData(nameof(JobSearchController.GetEmployerLogo), ApiActionName.JobPortal.GetEmployerLogo)]
        [InlineData(nameof(JobSearchController.GetJobsForYou), AlertActionName.GetJobsForYou)]
        public void Action_IsAGetWithItsCatalogName(string action, string name)
        {
            var verbs = ActionResults.AttributesOf<HttpMethodAttribute>(typeof(JobSearchController), action);

            Assert.Equal("GET", Assert.Single(Assert.Single(verbs).HttpMethods));
            Assert.Equal(name, Assert.Single(ActionResults.AttributesOf<ActionNameAttribute>(typeof(JobSearchController), action)).Name);
        }

        [Fact]
        public async Task ListsAndPages_ServiceSucceeds_ReturnOkAndPassTheArgument()
        {
            var controller = Controller();
            var query = new FindJobsQueryDTO { Search = "teacher", EmploymentTypeIds = [1, 2] };
            var key = new EmployerKeyDTO { UnitKind = 2, UnitId = 9 };
            var jobs = new EmployerJobsQueryDTO { UnitKind = 2, UnitId = 9 };

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(await controller.GetJobFilters()));
            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(await controller.FindJobs(query)));
            Assert.Same(query, _service.LastArgument);
            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(await controller.GetJobDetail(5)));
            Assert.Equal(5, _service.LastArgument);
            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(await controller.GetEmployer(key)));
            Assert.Same(key, _service.LastArgument);
            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(await controller.GetEmployerJobs(jobs)));
            Assert.Same(jobs, _service.LastArgument);
            Assert.Equal([nameof(IJobSearchService.GetJobFiltersAsync), nameof(IJobSearchService.FindJobsAsync), nameof(IJobSearchService.GetJobDetailAsync), nameof(IJobSearchService.GetEmployerAsync), nameof(IJobSearchService.GetEmployerJobsAsync)], _service.Calls);
        }

        [Fact]
        public async Task GetJobsForYou_ServiceSucceeds_ReturnsOkAndPassesThePaging()
        {
            var query = new SeekerPageQueryDTO { PageNumber = 2, PageSize = 10 };

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(await Controller().GetJobsForYou(query)));
            Assert.Same(query, _service.LastArgument);
            Assert.Equal([nameof(IJobSearchService.GetJobsForYouAsync)], _service.Calls);
        }

        [Fact]
        public async Task JobOrEmployerOutOfReach_Returns404()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = JobPortalMessages.JobNotFound };
            var controller = Controller();

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(await controller.GetJobDetail(5)));
            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(await controller.GetJobCover(5)));
            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(await controller.GetJobDescriptionFile(5)));
            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(await controller.GetEmployer(new EmployerKeyDTO())));
            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(await controller.GetEmployerLogo(new EmployerKeyDTO())));
        }

        [Fact]
        public async Task Files_ServiceAnswersAFile_ReturnTheFile()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.DataRetrievedSuccessfully, ResultData = new FileDownloadResult { Content = [1, 2], ContentType = UploadLimits.PngContentType, FileName = "cover.png" } };
            var controller = Controller();

            Assert.Equal(UploadLimits.PngContentType, Assert.IsType<FileContentResult>(await controller.GetJobCover(3)).ContentType);
            Assert.IsType<FileContentResult>(await controller.GetJobDescriptionFile(3));
            Assert.IsType<FileContentResult>(await controller.GetEmployerLogo(new EmployerKeyDTO { UnitKind = 1, UnitId = 2 }));
        }
    }
}
