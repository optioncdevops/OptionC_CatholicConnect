namespace CatholicConnect.JobPortal.Application.Tests.Services.JobSearch
{
    /// <summary>
    /// Hand-written fake of IJobSearchRepository: answers what a test sets and records what it was given.
    /// </summary>
    public sealed class FakeJobSearchRepository: IJobSearchRepository
    {
        /// <summary>Gets or sets the job page (null = out of reach).</summary>
        public JobDetailResult? Detail { get; set; }

        /// <summary>Gets or sets the employer (null = out of reach).</summary>
        public EmployerProfileResult? Employer { get; set; }

        /// <summary>Gets or sets the stored files of a job (null = out of reach).</summary>
        public JobFilesResult? Files { get; set; }

        /// <summary>Gets or sets the stored logo (null = out of reach).</summary>
        public EmployerLogoResult? Logo { get; set; }

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets or sets the answer of Jobs for You.</summary>
        public JobsForYouResult ForYou { get; set; } = new() { HasSignals = true };

        /// <summary>Gets the last query received.</summary>
        public object? LastQuery { get; private set; }

        /// <summary>Answers empty filters.</summary>
        /// <returns>The filters.</returns>
        public Task<JobFiltersResult> GetJobFiltersAsync()
        {
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(new JobFiltersResult());
        }

        /// <summary>Records the query and answers an empty page.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The page.</returns>
        public Task<PagedResult<JobCardResult>> FindJobsAsync(FindJobsQueryDTO query)
        {
            LastQuery = query;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(new PagedResult<JobCardResult>());
        }

        /// <summary>Answers the configured job page.</summary>
        /// <param name="id">The job id.</param>
        /// <returns>The job page, or null.</returns>
        public Task<JobDetailResult?> GetJobDetailAsync(int id)
        {
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Detail);
        }

        /// <summary>Answers the configured employer.</summary>
        /// <param name="key">The keys.</param>
        /// <returns>The employer, or null.</returns>
        public Task<EmployerProfileResult?> GetEmployerAsync(EmployerKeyDTO key)
        {
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Employer);
        }

        /// <summary>Records the query and answers an empty page.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The page.</returns>
        public Task<PagedResult<JobCardResult>> GetEmployerJobsAsync(EmployerJobsQueryDTO query)
        {
            LastQuery = query;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(new PagedResult<JobCardResult>());
        }

        /// <summary>Answers the configured stored files.</summary>
        /// <param name="id">The job id.</param>
        /// <returns>The files, or null.</returns>
        public Task<JobFilesResult?> GetJobFilesAsync(int id)
        {
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Files);
        }

        /// <summary>Answers the configured logo.</summary>
        /// <param name="key">The keys.</param>
        /// <returns>The logo, or null.</returns>
        public Task<EmployerLogoResult?> GetEmployerLogoAsync(EmployerKeyDTO key)
        {
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Logo);
        }

        /// <summary>Records the query and answers the configured Jobs for You.</summary>
        /// <param name="query">The paging.</param>
        /// <returns>The page.</returns>
        public Task<JobsForYouResult> GetJobsForYouAsync(SeekerPageQueryDTO query)
        {
            LastQuery = query;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(ForYou);
        }
    }

    /// <summary>
    /// Tests for <see cref="JobSearchService"/> (PHASE.md D4-1 to D4-4): a job or an employer out of reach answers 404 with its own text, a visible one without
    /// the file answers "File not found.", the files are served under fixed names with the content type of their extension, and an exception answers 500.
    /// </summary>
    public class JobSearchServiceTests
    {
        private readonly FakeJobSearchRepository _repository = new();

        private readonly FakeFileHandlerService _files = new();

        private readonly RecordingLogger<JobSearchService> _logger = new();

        /// <summary>Builds the service for account 7.</summary>
        /// <returns>The service.</returns>
        private JobSearchService Service()
        {
            return new JobSearchService(_repository, _files, new UserContextData { UserId = 7 }, _logger);
        }

        [Fact]
        public async Task Lists_ReturnTheRepositoryAnswer()
        {
            var query = new FindJobsQueryDTO { Search = "x" };

            var filters = await Service().GetJobFiltersAsync();
            var jobs = await Service().FindJobsAsync(query);
            object? lastQuery = _repository.LastQuery;
            var employerJobs = await Service().GetEmployerJobsAsync(new EmployerJobsQueryDTO());

            Assert.Equal((ErrorCodes.Success, ErrorMessages.DataRetrievedSuccessfully), (filters.StatusCode, filters.StatusMessage));
            Assert.IsType<PagedResult<JobCardResult>>(jobs.ResultData);
            Assert.Equal((ErrorCodes.Success, ErrorMessages.DataRetrievedSuccessfully), (jobs.StatusCode, jobs.StatusMessage));
            Assert.Same(query, lastQuery);
            Assert.Equal((ErrorCodes.Success, ErrorMessages.DataRetrievedSuccessfully), (employerJobs.StatusCode, employerJobs.StatusMessage));
        }

        [Fact]
        public async Task GetJobsForYouAsync_ReturnsTheRankedPageWithHasSignals()
        {
            var query = new SeekerPageQueryDTO { PageSize = 10 };

            var result = await Service().GetJobsForYouAsync(query);

            Assert.Equal((ErrorCodes.Success, ErrorMessages.DataRetrievedSuccessfully), (result.StatusCode, result.StatusMessage));
            Assert.Same(_repository.ForYou, result.ResultData);
            Assert.Same(query, _repository.LastQuery);
        }

        [Fact]
        public async Task GetJobDetailAsync_OutOfReach_Returns404AndVisible_Returns200()
        {
            var missing = await Service().GetJobDetailAsync(5);
            _repository.Detail = new JobDetailResult { Id = 5, Title = "Teacher" };
            var found = await Service().GetJobDetailAsync(5);

            Assert.Equal((ErrorCodes.NotFound, JobPortalMessages.JobNotFound), (missing.StatusCode, missing.StatusMessage));
            Assert.Equal(ErrorCodes.Success, found.StatusCode);
            Assert.Same(_repository.Detail, found.ResultData);
        }

        [Fact]
        public async Task GetJobDetailAsync_GroupLimitedJob_KeepsLimitedToGroups()
        {
            _repository.Detail = new JobDetailResult { Id = 5, Title = "Teacher", LimitedToGroups = true };

            var found = await Service().GetJobDetailAsync(5);

            Assert.Equal(ErrorCodes.Success, found.StatusCode);
            Assert.True(Assert.IsType<JobDetailResult>(found.ResultData).LimitedToGroups);
        }

        [Fact]
        public async Task GetJobCoverAsync_EachCase()
        {
            var outOfReach = await Service().GetJobCoverAsync(5);
            _repository.Files = new JobFilesResult();
            var noCover = await Service().GetJobCoverAsync(5);
            _repository.Files = new JobFilesResult { CoverFileName = "abc.png" };
            var missingOnDisk = await Service().GetJobCoverAsync(5);
            _files.Add(JobPortalFilePaths.JobCoverFolder, "abc.png", [1, 2]);
            var served = await Service().GetJobCoverAsync(5);

            Assert.Equal(JobPortalMessages.JobNotFound, outOfReach.StatusMessage);
            Assert.Equal((ErrorCodes.NotFound, JobPortalMessages.FileNotFound), (noCover.StatusCode, noCover.StatusMessage));
            Assert.Equal(JobPortalMessages.FileNotFound, missingOnDisk.StatusMessage);
            var file = Assert.IsType<FileDownloadResult>(served.ResultData);
            Assert.Equal(UploadLimits.PngContentType, file.ContentType);
            Assert.Equal(JobPortalFilePaths.CoverDownloadName + UploadLimits.PngExtension, file.FileName);
        }

        [Fact]
        public async Task GetJobDescriptionFileAsync_ServedAsAPdfUnderItsTitle()
        {
            _repository.Files = new JobFilesResult { DescriptionFileName = "d.pdf", DescriptionFileTitle = "Role.pdf" };
            _files.Add(JobPortalFilePaths.JobFileFolder, "d.pdf", [1]);

            var file = Assert.IsType<FileDownloadResult>((await Service().GetJobDescriptionFileAsync(5)).ResultData);
            _repository.Files.DescriptionFileTitle = null;
            var untitled = Assert.IsType<FileDownloadResult>((await Service().GetJobDescriptionFileAsync(5)).ResultData);

            Assert.Equal("Role.pdf", file.FileName);
            Assert.Equal(UploadLimits.PdfContentType, file.ContentType);
            Assert.Equal(JobPortalFilePaths.DescriptionDownloadName, untitled.FileName);
        }

        [Fact]
        public async Task GetEmployerAsync_OutOfReach_Returns404()
        {
            var result = await Service().GetEmployerAsync(new EmployerKeyDTO { UnitKind = 1, UnitId = 2 });
            _repository.Employer = new EmployerProfileResult { UnitKind = 1, UnitId = 2, Name = "Diocese" };
            var found = await Service().GetEmployerAsync(new EmployerKeyDTO { UnitKind = 1, UnitId = 2 });

            Assert.Equal((ErrorCodes.NotFound, JobPortalMessages.EmployerNotFound), (result.StatusCode, result.StatusMessage));
            Assert.Same(_repository.Employer, found.ResultData);
        }

        [Fact]
        public async Task GetEmployerLogoAsync_EachCase()
        {
            var key = new EmployerKeyDTO { UnitKind = 2, UnitId = 3 };
            var outOfReach = await Service().GetEmployerLogoAsync(key);
            _repository.Logo = new EmployerLogoResult();
            var noLogo = await Service().GetEmployerLogoAsync(key);
            _repository.Logo = new EmployerLogoResult { LogoFileName = "l.webp" };
            _files.Add(JobPortalFilePaths.EmployerLogoFolder, "l.webp", [1]);
            var served = await Service().GetEmployerLogoAsync(key);

            Assert.Equal(JobPortalMessages.EmployerNotFound, outOfReach.StatusMessage);
            Assert.Equal(JobPortalMessages.FileNotFound, noLogo.StatusMessage);
            var file = Assert.IsType<FileDownloadResult>(served.ResultData);
            Assert.Equal(UploadLimits.WebpContentType, file.ContentType);
            Assert.Equal(JobPortalFilePaths.LogoDownloadName + UploadLimits.WebpExtension, file.FileName);
        }

        [Fact]
        public async Task EveryMethod_RepositoryThrows_Returns500WithTheCatalogMessageAndLogsTheError()
        {
            _repository.Throws = true;
            var service = Service();

            ResultArgs[] results =
            [
                await service.GetJobFiltersAsync(),
                await service.FindJobsAsync(new FindJobsQueryDTO()),
                await service.GetJobDetailAsync(1),
                await service.GetJobCoverAsync(1),
                await service.GetJobDescriptionFileAsync(1),
                await service.GetEmployerAsync(new EmployerKeyDTO()),
                await service.GetEmployerJobsAsync(new EmployerJobsQueryDTO()),
                await service.GetEmployerLogoAsync(new EmployerKeyDTO()),
                await service.GetJobsForYouAsync(new SeekerPageQueryDTO())
            ];

            Assert.All(results, result => Assert.Equal((ErrorCodes.InternalServerError, ErrorMessages.InternalServerError), (result.StatusCode, result.StatusMessage)));
            Assert.Equal(results.Length, _logger.Entries.Count);
            Assert.All(_logger.Entries, entry => Assert.Equal((LogLevel.Error, typeof(InvalidOperationException)), (entry.Level, entry.Exception?.GetType())));
        }
    }
}
