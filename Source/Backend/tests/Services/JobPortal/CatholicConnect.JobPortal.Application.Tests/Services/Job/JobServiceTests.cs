namespace CatholicConnect.JobPortal.Application.Tests.Services.Job
{
    /// <summary>
    /// Hand-written fake of IFileHandlerService: keeps the files in a dictionary keyed by their relative path and records every save and delete.
    /// </summary>
    public sealed class FakeFileHandlerService: IFileHandlerService
    {
        /// <summary>Gets the stored files by relative path.</summary>
        public Dictionary<string, byte[]> Files { get; } = [];

        /// <summary>Gets the relative paths deleted, in order.</summary>
        public List<string> Deleted { get; } = [];

        /// <summary>Gets the relative paths saved, in order.</summary>
        public List<string> Saved { get; } = [];

        /// <summary>Gets or sets a value indicating whether DeleteFile throws (after recording the path), as a locked file would.</summary>
        public bool DeleteThrows { get; set; }

        /// <summary>Adds a file to the store.</summary>
        /// <param name="directoryPath">The folder.</param>
        /// <param name="fileName">The file name.</param>
        /// <param name="content">The bytes.</param>
        public void Add(string directoryPath, string fileName, byte[] content)
        {
            Files[Path.Combine(directoryPath, fileName)] = content;
        }

        /// <summary>Not used by the Job Portal services.</summary>
        /// <param name="file">The file.</param>
        /// <param name="directoryPath">The folder.</param>
        /// <param name="fileName">The name.</param>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns>Never returns.</returns>
        public Task<string> SaveUniqueFileAsync(IFormFile file, string directoryPath, string? fileName = null, CancellationToken cancellationToken = default)
        {
            throw new NotSupportedException();
        }

        /// <summary>Stores the stream under a new unique name in the folder.</summary>
        /// <param name="stream">The content.</param>
        /// <param name="directoryPath">The folder.</param>
        /// <param name="fileName">The base name, or null.</param>
        /// <param name="fileExtension">The extension.</param>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns>The relative path of the new file.</returns>
        public async Task<string> SaveUniqueFileAsync(Stream stream, string directoryPath, string? fileName, string fileExtension, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(stream);
            using var copy = new MemoryStream();
            await stream.CopyToAsync(copy, cancellationToken);
            string path = Path.Combine(directoryPath, $"copy-{Saved.Count + 1}{fileExtension}");
            Files[path] = copy.ToArray();
            Saved.Add(path);
            return path;
        }

        /// <summary>Not used by the Job Portal services.</summary>
        /// <param name="file">The file.</param>
        /// <param name="directoryPath">The folder.</param>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns>Never returns.</returns>
        public Task<string> SaveFileWithOriginalNameAsync(IFormFile file, string directoryPath, CancellationToken cancellationToken = default)
        {
            throw new NotSupportedException();
        }

        /// <summary>Stores the upload under the given name in the folder.</summary>
        /// <param name="file">The upload.</param>
        /// <param name="directoryPath">The folder.</param>
        /// <param name="fileName">The name.</param>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns>The name the file was saved under, as the real handler answers.</returns>
        public async Task<string> SaveFileAsAsync(IFormFile file, string directoryPath, string fileName, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(file);
            using var copy = new MemoryStream();
            await file.CopyToAsync(copy, cancellationToken);
            string path = Path.Combine(directoryPath, fileName);
            Files[path] = copy.ToArray();
            Saved.Add(path);
            return fileName;
        }

        /// <summary>Not used by the Job Portal services.</summary>
        /// <param name="file">The file.</param>
        /// <param name="filePath">The path.</param>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns>Never returns.</returns>
        public Task<string> ReplaceFileAsync(IFormFile file, string filePath, CancellationToken cancellationToken = default)
        {
            throw new NotSupportedException();
        }

        /// <summary>Answers the stored bytes, or null when the file is not there.</summary>
        /// <param name="directoryPath">The folder.</param>
        /// <param name="fileName">The name.</param>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns>The bytes, or null.</returns>
        public Task<byte[]?> GetFileAsync(string directoryPath, string fileName, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(Files.TryGetValue(Path.Combine(directoryPath, fileName), out byte[]? content) ? content : null);
        }

        /// <summary>Records the delete and removes the file, or throws when DeleteThrows is set.</summary>
        /// <param name="filePath">The relative path.</param>
        /// <returns>True when the file was there.</returns>
        public bool DeleteFile(string filePath)
        {
            Deleted.Add(filePath);
            return DeleteThrows ? throw new IOException("test") : Files.Remove(filePath);
        }

        /// <summary>Not used by the Job Portal services.</summary>
        /// <param name="sourcePath">The source.</param>
        /// <param name="destinationDirectory">The destination.</param>
        /// <returns>Never returns.</returns>
        public string? MoveFile(string sourcePath, string destinationDirectory)
        {
            throw new NotSupportedException();
        }
    }

    /// <summary>
    /// Hand-written fake of IJobRepository: answers what a test sets and records what it was given.
    /// </summary>
    public sealed class FakeJobRepository: IJobRepository
    {
        /// <summary>Gets or sets the options of the job form.</summary>
        public JobOptionsResult Options { get; set; } = new();

        /// <summary>Gets or sets the page of My Jobs.</summary>
        public PagedResult<JobListResult> Page { get; set; } = new();

        /// <summary>Gets or sets the job read by id.</summary>
        public JobResult? Job { get; set; }

        /// <summary>Gets or sets the answer of save, publish, close, reopen, duplicate and delete.</summary>
        public JobManageResult Manage { get; set; } = new() { Result = (int)JobManageStatus.Done };

        /// <summary>Gets or sets the answer of the file write.</summary>
        public JobManageResult FileAnswer { get; set; } = new() { Result = (int)JobManageStatus.Done };

        /// <summary>Gets or sets the application form read by job id.</summary>
        public JobFormResult? Form { get; set; }

        /// <summary>Gets or sets the audience read by job id.</summary>
        public JobAudienceResult? Audience { get; set; }

        /// <summary>Gets or sets the page of the place picker.</summary>
        public PagedResult<AudiencePlaceResult> Places { get; set; } = new();

        /// <summary>Gets or sets the answer of the group picker.</summary>
        public AudienceGroupPageResult Groups { get; set; } = new() { Result = (int)JobManageStatus.Done };

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets or sets a value indicating whether the file write throws.</summary>
        public bool FileWriteThrows { get; set; }

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the job the save received.</summary>
        public JobDTO? SavedJob { get; private set; }

        /// <summary>Gets the application form the form save received.</summary>
        public JobFormDTO? SavedForm { get; private set; }

        /// <summary>Gets the audience the audience save received.</summary>
        public JobAudienceDTO? SavedAudience { get; private set; }

        /// <summary>Gets the file writes received, in order.</summary>
        public List<JobStoredFileDTO> FileWrites { get; } = [];

        /// <summary>Answers the configured options.</summary>
        /// <returns>The options.</returns>
        public Task<JobOptionsResult> GetJobOptionsAsync()
        {
            return Answer(nameof(GetJobOptionsAsync), Options);
        }

        /// <summary>Answers the configured page.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The page.</returns>
        public Task<PagedResult<JobListResult>> GetMyJobsAsync(JobQueryDTO query)
        {
            return Answer(nameof(GetMyJobsAsync), Page);
        }

        /// <summary>Answers the configured job.</summary>
        /// <param name="id">The job id.</param>
        /// <returns>The job, or null.</returns>
        public Task<JobResult?> GetJobAsync(int id)
        {
            return Answer(nameof(GetJobAsync), Job);
        }

        /// <summary>Records the save and answers the configured result.</summary>
        /// <param name="input">The job.</param>
        /// <returns>The configured result.</returns>
        public Task<JobManageResult> SaveJobAsync(JobDTO input)
        {
            SavedJob = input;
            return Answer(nameof(SaveJobAsync), Manage);
        }

        /// <summary>Answers the configured result.</summary>
        /// <param name="input">The publish request.</param>
        /// <returns>The configured result.</returns>
        public Task<JobManageResult> PublishJobAsync(JobPublishDTO input)
        {
            return Answer(nameof(PublishJobAsync), Manage);
        }

        /// <summary>Answers the configured result.</summary>
        /// <param name="id">The job id.</param>
        /// <returns>The configured result.</returns>
        public Task<JobManageResult> CloseJobAsync(int id)
        {
            return Answer(nameof(CloseJobAsync), Manage);
        }

        /// <summary>Answers the configured result.</summary>
        /// <param name="input">The reopen request.</param>
        /// <returns>The configured result.</returns>
        public Task<JobManageResult> ReopenJobAsync(JobReopenDTO input)
        {
            return Answer(nameof(ReopenJobAsync), Manage);
        }

        /// <summary>Answers the configured result.</summary>
        /// <param name="id">The job id.</param>
        /// <returns>The configured result.</returns>
        public Task<JobManageResult> DuplicateJobAsync(int id)
        {
            return Answer(nameof(DuplicateJobAsync), Manage);
        }

        /// <summary>Records the file write and answers the configured file result.</summary>
        /// <param name="input">The file write.</param>
        /// <returns>The configured file result.</returns>
        public Task<JobManageResult> SetJobFileAsync(JobStoredFileDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            FileWrites.Add(input);
            return FileWriteThrows ? throw new InvalidOperationException("test") : Answer(nameof(SetJobFileAsync), FileAnswer);
        }

        /// <summary>Answers the configured result.</summary>
        /// <param name="id">The job id.</param>
        /// <returns>The configured result.</returns>
        public Task<JobManageResult> DeleteJobAsync(int id)
        {
            return Answer(nameof(DeleteJobAsync), Manage);
        }

        /// <summary>Answers the configured application form.</summary>
        /// <param name="id">The job id.</param>
        /// <returns>The form, or null.</returns>
        public Task<JobFormResult?> GetJobFormAsync(int id)
        {
            return Answer(nameof(GetJobFormAsync), Form);
        }

        /// <summary>Records the form save and answers the configured result.</summary>
        /// <param name="input">The job and its questions.</param>
        /// <returns>The configured result.</returns>
        public Task<JobManageResult> SaveJobFormAsync(JobFormDTO input)
        {
            SavedForm = input;
            return Answer(nameof(SaveJobFormAsync), Manage);
        }

        /// <summary>Answers the configured audience.</summary>
        /// <param name="id">The job id.</param>
        /// <returns>The audience, or null.</returns>
        public Task<JobAudienceResult?> GetJobAudienceAsync(int id)
        {
            return Answer(nameof(GetJobAudienceAsync), Audience);
        }

        /// <summary>Answers the configured page of places.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The page.</returns>
        public Task<PagedResult<AudiencePlaceResult>> GetAudiencePlacesAsync(AudiencePlaceQueryDTO query)
        {
            return Answer(nameof(GetAudiencePlacesAsync), Places);
        }

        /// <summary>Answers the configured page of groups.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The Result code and the page.</returns>
        public Task<AudienceGroupPageResult> GetAudienceGroupsAsync(AudienceGroupQueryDTO query)
        {
            return Answer(nameof(GetAudienceGroupsAsync), Groups);
        }

        /// <summary>Records the audience save and answers the configured result.</summary>
        /// <param name="input">The job, the flag and its places.</param>
        /// <returns>The configured result.</returns>
        public Task<JobManageResult> SaveJobAudienceAsync(JobAudienceDTO input)
        {
            SavedAudience = input;
            return Answer(nameof(SaveJobAudienceAsync), Manage);
        }

        /// <summary>Records a call and answers the value, or throws when the test asks.</summary>
        /// <typeparam name="T">The answer type.</typeparam>
        /// <param name="name">The method name.</param>
        /// <param name="value">The answer.</param>
        /// <returns>The answer.</returns>
        private Task<T> Answer<T>(string name, T value)
        {
            Calls.Add(name);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(value);
        }
    }

    /// <summary>
    /// Tests for <see cref="JobService"/>: the status of every procedure outcome, the rich text made safe and the empty optional parts nulled, and the files kept
    /// in step with the database (the new file kept and the old one removed on success, the new file removed on a refusal or an error).
    /// </summary>
    public class JobServiceTests
    {
        /// <summary>The fake repository of the test.</summary>
        private readonly FakeJobRepository _repository = new();

        /// <summary>The fake file store of the test.</summary>
        private readonly FakeFileHandlerService _files = new();

        /// <summary>Creates the service under test with the fakes of the test, signed in as account 7.</summary>
        /// <returns>The service.</returns>
        private JobService Service()
        {
            return new JobService(_repository, _files, new UserContextData { UserId = 7 }, NullLogger<JobService>.Instance);
        }

        /// <summary>Builds a job as the form sends it.</summary>
        /// <returns>The job.</returns>
        private static JobDTO NewJob()
        {
            return new JobDTO { HiringKind = (int)HiringKind.Parish, HiringId = 12, Title = " Music Director ", CategoryId = 1, EmploymentTypeId = 2, AboutRole = "<p>Lead the parish choir.</p>", WorkplaceTypeId = 1, Location = " Springfield ", ClosingDate = DateTime.UtcNow.Date.AddDays(30) };
        }

        /// <summary>Builds an uploaded file.</summary>
        /// <param name="name">The file name.</param>
        /// <returns>The upload.</returns>
        private static FormFile Upload(string name)
        {
            byte[] content = [1, 2, 3, 4];
            return new FormFile(new MemoryStream(content), 0, content.Length, "File", name);
        }

        [Fact]
        public async Task GetJobOptionsAsync_HiringUnits_ReturnsTheOptions()
        {
            _repository.Options = new JobOptionsResult { HiringUnits = [new HiringUnitResult { HiringKind = 2, HiringId = 12, HiringName = "St. Example Parish" }] };

            var result = await Service().GetJobOptionsAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Same(_repository.Options, result.ResultData);
        }

        [Fact]
        public async Task GetJobOptionsAsync_ListedSkills_ReturnsThemUnchanged()
        {
            _repository.Options = new JobOptionsResult { HiringUnits = [new HiringUnitResult { HiringKind = 1, HiringId = 3, HiringName = "Diocese" }], Skills = [new OptionResult { Id = 45, Name = "Accounting" }, new OptionResult { Id = 52, Name = "Bookkeeping" }] };

            var result = await Service().GetJobOptionsAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal([45, 52], ((JobOptionsResult)result.ResultData!).Skills.Select(skill => skill.Id));
        }

        [Fact]
        public async Task GetJobOptionsAsync_NoHiringUnits_ReturnsForbidden()
        {
            var result = await Service().GetJobOptionsAsync();

            Assert.Equal(ErrorCodes.Forbidden, result.StatusCode);
            Assert.Equal(JobPortalMessages.PosterOnly, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        [Fact]
        public async Task GetJobOptionsAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetJobOptionsAsync();

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task GetMyJobsAsync_ReturnsThePage()
        {
            var result = await Service().GetMyJobsAsync(new JobQueryDTO());

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Same(_repository.Page, result.ResultData);
        }

        [Fact]
        public async Task GetMyJobsAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetMyJobsAsync(new JobQueryDTO());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Fact]
        public async Task GetJobAsync_Found_ReturnsTheJob()
        {
            _repository.Job = new JobResult { Id = 5 };

            var result = await Service().GetJobAsync(5);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Same(_repository.Job, result.ResultData);
        }

        [Fact]
        public async Task GetJobAsync_SkillNoLongerListed_ReturnsItMarkedInactive()
        {
            _repository.Job = new JobResult { Id = 5, Skills = [new JobSkillResult { Id = 138, Name = "Pastoral Care", IsActive = false }, new JobSkillResult { Id = 52, Name = "Bookkeeping", IsActive = true }] };

            var result = await Service().GetJobAsync(5);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal([false, true], ((JobResult)result.ResultData!).Skills.Select(skill => skill.IsActive));
        }

        [Fact]
        public async Task GetJobAsync_NotFound_ReturnsNotFound()
        {
            var result = await Service().GetJobAsync(5);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(JobPortalMessages.JobNotFound, result.StatusMessage);
        }

        [Theory]
        [InlineData("cover.png", "image/png")]
        [InlineData("cover.webp", "image/webp")]
        [InlineData("cover.jpg", "image/jpeg")]
        public async Task GetJobCoverAsync_FileStored_ReturnsItWithItsContentType(string fileName, string contentType)
        {
            _repository.Job = new JobResult { Id = 5, CoverFileName = fileName };
            _files.Add(JobPortalFilePaths.JobCoverFolder, fileName, [9, 9]);

            var result = await Service().GetJobCoverAsync(5);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            var file = Assert.IsType<FileDownloadResult>(result.ResultData);
            Assert.Equal(contentType, file.ContentType);
            Assert.Equal([9, 9], file.Content);
            Assert.Equal(JobPortalFilePaths.CoverDownloadName + Path.GetExtension(fileName), file.FileName);
        }

        [Fact]
        public async Task GetJobCoverAsync_NoCover_ReturnsNotFound()
        {
            _repository.Job = new JobResult { Id = 5 };

            var result = await Service().GetJobCoverAsync(5);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(JobPortalMessages.FileNotFound, result.StatusMessage);
        }

        [Fact]
        public async Task GetJobCoverAsync_FileMissingOnDisk_ReturnsNotFound()
        {
            _repository.Job = new JobResult { Id = 5, CoverFileName = "gone.png" };

            var result = await Service().GetJobCoverAsync(5);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
        }

        [Fact]
        public async Task GetJobFileAsync_FileStored_ReturnsThePdfUnderItsTitle()
        {
            _repository.Job = new JobResult { Id = 5, DescriptionFileName = "stored.pdf", DescriptionFileTitle = "Job Description.pdf" };
            _files.Add(JobPortalFilePaths.JobFileFolder, "stored.pdf", [1]);

            var result = await Service().GetJobFileAsync(5);

            var file = Assert.IsType<FileDownloadResult>(result.ResultData);
            Assert.Equal(UploadLimits.PdfContentType, file.ContentType);
            Assert.Equal("Job Description.pdf", file.FileName);
        }

        [Fact]
        public async Task SaveJobAsync_NewJob_ReturnsCreatedWithTheNewId()
        {
            _repository.Manage = new JobManageResult { Result = 42 };

            var result = await Service().SaveJobAsync(NewJob());

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(ErrorMessages.SavedSuccessfully, result.StatusMessage);
            Assert.Equal(42, result.ResultData);
        }

        [Fact]
        public async Task SaveJobAsync_ExistingJob_ReturnsSuccessWithItsId()
        {
            _repository.Manage = new JobManageResult { Result = 5 };
            var input = new JobUpdateDTO { Id = 5, HiringKind = 2, HiringId = 12, Title = "Music Director", AboutRole = "<p>Lead.</p>", Location = "Springfield" };

            var result = await Service().SaveJobAsync(input);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.UpdatedSuccessfully, result.StatusMessage);
            Assert.Equal(5, result.ResultData);
        }

        [Theory]
        [InlineData(JobManageStatus.NotFound, ErrorCodes.NotFound)]
        [InlineData(JobManageStatus.NotPoster, ErrorCodes.Forbidden)]
        [InlineData(JobManageStatus.HiringNotAllowed, ErrorCodes.UnprocessableEntity)]
        [InlineData(JobManageStatus.LookupInvalid, ErrorCodes.UnprocessableEntity)]
        [InlineData(JobManageStatus.WrongState, ErrorCodes.Conflict)]
        [InlineData(JobManageStatus.ClosingDatePassed, ErrorCodes.UnprocessableEntity)]
        public async Task SaveJobAsync_ProcedureRefuses_ReturnsTheMatchingStatusWithoutData(JobManageStatus status, int expected)
        {
            _repository.Manage = new JobManageResult { Result = (int)status };

            var result = await Service().SaveJobAsync(NewJob());

            Assert.Equal(expected, result.StatusCode);
            Assert.Null(result.ResultData);
        }

        [Fact]
        public async Task SaveJobAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().SaveJobAsync(NewJob());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        [Fact]
        public async Task SaveJobAsync_RichTextAndBlanks_SanitisesAndNullsBeforeSaving()
        {
            _repository.Manage = new JobManageResult { Result = 42 };
            var input = NewJob();
            input.AboutRole = "<p onclick=\"steal()\">Lead the choir.</p><script>alert(1)</script>";
            input.Benefits = "<p>Housing <script>alert(2)</script></p>";
            input.Responsibilities = "<p><br></p>";
            input.RequiredQualifications = "   ";
            input.ContactName = "  ";
            input.ContactEmail = " office@example.org ";
            input.ApplyUrl = " ";
            input.CurrencyCode = null;
            input.SkillIds = [12, 7];

            await Service().SaveJobAsync(input);

            var saved = _repository.SavedJob!;
            Assert.DoesNotContain("script", saved.AboutRole, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("onclick", saved.AboutRole, StringComparison.OrdinalIgnoreCase);
            Assert.Contains("Lead the choir.", saved.AboutRole, StringComparison.Ordinal);
            Assert.DoesNotContain("script", saved.Benefits, StringComparison.OrdinalIgnoreCase);
            Assert.Null(saved.Responsibilities);
            Assert.Null(saved.RequiredQualifications);
            Assert.Null(saved.PreferredQualifications);
            Assert.Null(saved.ContactName);
            Assert.Equal("office@example.org", saved.ContactEmail);
            Assert.Null(saved.ApplyUrl);
            Assert.Equal(JobLimits.DefaultCurrency, saved.CurrencyCode);
            Assert.Equal("Music Director", saved.Title);
            Assert.Equal("Springfield", saved.Location);
            Assert.Equal([12, 7], saved.SkillIds);
        }

        [Fact]
        public async Task SaveJobAsync_AboutRoleOnlyAScript_ReturnsBadRequestWithoutSaving()
        {
            var input = NewJob();
            input.AboutRole = "<p><script>alert(1)</script></p>";

            var result = await Service().SaveJobAsync(input);

            Assert.Equal(ErrorCodes.BadRequest, result.StatusCode);
            Assert.Equal(JobPortalMessages.AboutRoleRequired, result.StatusMessage);
            Assert.Empty(_repository.Calls);
        }

        [Fact]
        public async Task PublishJobAsync_Now_ReturnsPublished()
        {
            var result = await Service().PublishJobAsync(new JobPublishDTO { Id = 5 });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(JobPortalMessages.JobPublished, result.StatusMessage);
            Assert.Equal(5, result.ResultData);
        }

        [Fact]
        public async Task PublishJobAsync_FutureDate_ReturnsScheduled()
        {
            var result = await Service().PublishJobAsync(new JobPublishDTO { Id = 5, PublishAt = DateTime.UtcNow.AddDays(3) });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(JobPortalMessages.JobScheduled, result.StatusMessage);
        }

        [Theory]
        [InlineData(JobManageStatus.NotFound, ErrorCodes.NotFound)]
        [InlineData(JobManageStatus.NotPoster, ErrorCodes.Forbidden)]
        [InlineData(JobManageStatus.WrongState, ErrorCodes.Conflict)]
        [InlineData(JobManageStatus.ClosingDatePassed, ErrorCodes.UnprocessableEntity)]
        [InlineData(JobManageStatus.HiringNotAllowed, ErrorCodes.UnprocessableEntity)]
        [InlineData(JobManageStatus.LookupInvalid, ErrorCodes.UnprocessableEntity)]
        public async Task PublishJobAsync_ProcedureRefuses_ReturnsTheMatchingStatus(JobManageStatus status, int expected)
        {
            _repository.Manage = new JobManageResult { Result = (int)status };

            var result = await Service().PublishJobAsync(new JobPublishDTO { Id = 5 });

            Assert.Equal(expected, result.StatusCode);
            Assert.Null(result.ResultData);
        }

        [Theory]
        [InlineData(JobManageStatus.Done, ErrorCodes.Success)]
        [InlineData(JobManageStatus.NotFound, ErrorCodes.NotFound)]
        [InlineData(JobManageStatus.NotPoster, ErrorCodes.Forbidden)]
        [InlineData(JobManageStatus.WrongState, ErrorCodes.Conflict)]
        public async Task CloseJobAsync_ProcedureOutcome_ReturnsTheMatchingStatus(JobManageStatus status, int expected)
        {
            _repository.Manage = new JobManageResult { Result = (int)status };

            var result = await Service().CloseJobAsync(new JobIdDTO { Id = 5 });

            Assert.Equal(expected, result.StatusCode);
        }

        [Fact]
        public async Task CloseJobAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().CloseJobAsync(new JobIdDTO { Id = 5 });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Theory]
        [InlineData(JobManageStatus.Done, ErrorCodes.Success)]
        [InlineData(JobManageStatus.WrongState, ErrorCodes.Conflict)]
        [InlineData(JobManageStatus.ClosingDatePassed, ErrorCodes.UnprocessableEntity)]
        public async Task ReopenJobAsync_ProcedureOutcome_ReturnsTheMatchingStatus(JobManageStatus status, int expected)
        {
            _repository.Manage = new JobManageResult { Result = (int)status };

            var result = await Service().ReopenJobAsync(new JobReopenDTO { Id = 5, ClosingDate = DateTime.UtcNow.Date.AddDays(10) });

            Assert.Equal(expected, result.StatusCode);
        }

        [Fact]
        public async Task SaveJobCoverAsync_Done_KeepsTheNewFileAndDeletesTheOld()
        {
            _files.Add(JobPortalFilePaths.JobCoverFolder, "old.png", [1]);
            _repository.FileAnswer = new JobManageResult { Result = (int)JobManageStatus.Done, OldFileName = "old.png" };

            var result = await Service().SaveJobCoverAsync(new JobCoverDTO { JobId = 5, File = Upload("Cover.PNG") });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.UpdatedSuccessfully, result.StatusMessage);
            var write = Assert.Single(_repository.FileWrites);
            Assert.True(write.IsCover);
            Assert.Equal(5, write.JobId);
            Assert.EndsWith(".png", write.FileName, StringComparison.Ordinal);
            Assert.Equal([Path.Combine(JobPortalFilePaths.JobCoverFolder, "old.png")], _files.Deleted);
            Assert.True(_files.Files.ContainsKey(Path.Combine(JobPortalFilePaths.JobCoverFolder, write.FileName!)));
        }

        [Theory]
        [InlineData(JobManageStatus.NotFound, ErrorCodes.NotFound)]
        [InlineData(JobManageStatus.NotPoster, ErrorCodes.Forbidden)]
        [InlineData(JobManageStatus.WrongState, ErrorCodes.Conflict)]
        public async Task SaveJobCoverAsync_Refused_DeletesTheNewFile(JobManageStatus status, int expected)
        {
            _repository.FileAnswer = new JobManageResult { Result = (int)status };

            var result = await Service().SaveJobCoverAsync(new JobCoverDTO { JobId = 5, File = Upload("cover.png") });

            Assert.Equal(expected, result.StatusCode);
            string newFile = Path.Combine(JobPortalFilePaths.JobCoverFolder, Assert.Single(_repository.FileWrites).FileName!);
            Assert.Equal([newFile], _files.Deleted);
            Assert.Empty(_files.Files);
        }

        [Fact]
        public async Task SaveJobCoverAsync_RepositoryThrows_DeletesTheNewFileAndReturnsInternalServerError()
        {
            _repository.FileWriteThrows = true;

            var result = await Service().SaveJobCoverAsync(new JobCoverDTO { JobId = 5, File = Upload("cover.png") });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
            string newFile = Path.Combine(JobPortalFilePaths.JobCoverFolder, Assert.Single(_repository.FileWrites).FileName!);
            Assert.Equal([newFile], _files.Deleted);
            Assert.Empty(_files.Files);
        }

        [Fact]
        public async Task SaveJobFileAsync_Done_StoresThePdfWithItsTitleAndDeletesTheOld()
        {
            _files.Add(JobPortalFilePaths.JobFileFolder, "old.pdf", [1]);
            _repository.FileAnswer = new JobManageResult { Result = (int)JobManageStatus.Done, OldFileName = "old.pdf" };

            var result = await Service().SaveJobFileAsync(new JobDescriptionFileDTO { JobId = 5, File = Upload("Job Description.pdf") });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            var write = Assert.Single(_repository.FileWrites);
            Assert.False(write.IsCover);
            Assert.Equal("Job Description.pdf", write.FileTitle);
            Assert.Equal([Path.Combine(JobPortalFilePaths.JobFileFolder, "old.pdf")], _files.Deleted);
            Assert.True(_files.Files.ContainsKey(Path.Combine(JobPortalFilePaths.JobFileFolder, write.FileName!)));
        }

        [Fact]
        public async Task SaveJobFileAsync_RepositoryThrows_DeletesTheNewFile()
        {
            _repository.FileWriteThrows = true;

            var result = await Service().SaveJobFileAsync(new JobDescriptionFileDTO { JobId = 5, File = Upload("job.pdf") });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Single(_files.Deleted);
            Assert.Empty(_files.Files);
        }

        [Fact]
        public async Task DeleteJobCoverAsync_CoverRemoved_DeletesTheFile()
        {
            _files.Add(JobPortalFilePaths.JobCoverFolder, "old.png", [1]);
            _repository.FileAnswer = new JobManageResult { Result = (int)JobManageStatus.Done, OldFileName = "old.png" };

            var result = await Service().DeleteJobCoverAsync(5);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(JobPortalMessages.FileRemoved, result.StatusMessage);
            Assert.Equal(5, result.ResultData);
            var write = Assert.Single(_repository.FileWrites);
            Assert.True(write.IsCover);
            Assert.Null(write.FileName);
            Assert.Empty(_files.Files);
        }

        [Fact]
        public async Task DeleteJobCoverAsync_NoCover_ReturnsNotFoundAndDeletesNothing()
        {
            var result = await Service().DeleteJobCoverAsync(5);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(JobPortalMessages.FileNotFound, result.StatusMessage);
            Assert.Null(result.ResultData);
            Assert.Empty(_files.Deleted);
        }

        [Fact]
        public async Task DeleteJobFileAsync_FileRemoved_DeletesTheFile()
        {
            _repository.FileAnswer = new JobManageResult { Result = (int)JobManageStatus.Done, OldFileName = "old.pdf" };

            var result = await Service().DeleteJobFileAsync(5);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.False(Assert.Single(_repository.FileWrites).IsCover);
            Assert.Equal([Path.Combine(JobPortalFilePaths.JobFileFolder, "old.pdf")], _files.Deleted);
        }

        [Fact]
        public async Task DeleteJobAsync_Done_DeletesBothFiles()
        {
            _repository.Manage = new JobManageResult { Result = (int)JobManageStatus.Done, CoverFileName = "cover.png", DescriptionFileName = "job.pdf" };

            var result = await Service().DeleteJobAsync(5);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DeleteSuccess, result.StatusMessage);
            Assert.Equal([Path.Combine(JobPortalFilePaths.JobCoverFolder, "cover.png"), Path.Combine(JobPortalFilePaths.JobFileFolder, "job.pdf")], _files.Deleted);
        }

        [Theory]
        [InlineData(JobManageStatus.NotFound, ErrorCodes.NotFound)]
        [InlineData(JobManageStatus.NotPoster, ErrorCodes.Forbidden)]
        [InlineData(JobManageStatus.WrongState, ErrorCodes.Conflict)]
        public async Task DeleteJobAsync_Refused_ReturnsTheMatchingStatusAndDeletesNothing(JobManageStatus status, int expected)
        {
            _repository.Manage = new JobManageResult { Result = (int)status, CoverFileName = "cover.png", DescriptionFileName = "job.pdf" };

            var result = await Service().DeleteJobAsync(5);

            Assert.Equal(expected, result.StatusCode);
            Assert.Empty(_files.Deleted);
        }

        [Fact]
        public async Task DuplicateJobAsync_JobWithFiles_CopiesBothFilesToTheNewJob()
        {
            _files.Add(JobPortalFilePaths.JobCoverFolder, "source.webp", [1, 1]);
            _files.Add(JobPortalFilePaths.JobFileFolder, "source.pdf", [2, 2]);
            _repository.Manage = new JobManageResult { Result = 99, CoverFileName = "source.webp", DescriptionFileName = "source.pdf", DescriptionFileTitle = "Job Description.pdf" };

            var result = await Service().DuplicateJobAsync(new JobIdDTO { Id = 5 });

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(JobPortalMessages.JobDuplicated, result.StatusMessage);
            Assert.Equal(99, result.ResultData);
            Assert.Equal(2, _repository.FileWrites.Count);
            Assert.All(_repository.FileWrites, write => Assert.Equal(99, write.JobId));
            Assert.True(_repository.FileWrites[0].IsCover);
            Assert.EndsWith(".webp", _repository.FileWrites[0].FileName, StringComparison.Ordinal);
            Assert.False(_repository.FileWrites[1].IsCover);
            Assert.Equal("Job Description.pdf", _repository.FileWrites[1].FileTitle);
            Assert.Equal(4, _files.Files.Count);
            Assert.Empty(_files.Deleted);
        }

        [Fact]
        public async Task DuplicateJobAsync_FileRecordThrows_KeepsTheCopyAndRemovesTheCopiedFile()
        {
            _files.Add(JobPortalFilePaths.JobCoverFolder, "source.png", [1, 1]);
            _repository.Manage = new JobManageResult { Result = 99, CoverFileName = "source.png" };
            _repository.FileWriteThrows = true;

            var result = await Service().DuplicateJobAsync(new JobIdDTO { Id = 5 });

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(99, result.ResultData);
            Assert.Single(_files.Deleted);
            Assert.Single(_files.Files);
        }

        [Fact]
        public async Task DuplicateJobAsync_FileRecordRefused_RemovesTheCopiedFile()
        {
            _files.Add(JobPortalFilePaths.JobFileFolder, "source.pdf", [2, 2]);
            _repository.Manage = new JobManageResult { Result = 99, DescriptionFileName = "source.pdf" };
            _repository.FileAnswer = new JobManageResult { Result = (int)JobManageStatus.NotFound };

            var result = await Service().DuplicateJobAsync(new JobIdDTO { Id = 5 });

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal([Path.Combine(JobPortalFilePaths.JobFileFolder, Assert.Single(_repository.FileWrites).FileName!)], _files.Deleted);
            Assert.Single(_files.Files);
        }

        [Fact]
        public async Task DuplicateJobAsync_SourceFilesMissing_CreatesTheCopyWithoutFiles()
        {
            _repository.Manage = new JobManageResult { Result = 99, CoverFileName = "gone.png" };

            var result = await Service().DuplicateJobAsync(new JobIdDTO { Id = 5 });

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Empty(_repository.FileWrites);
        }

        [Theory]
        [InlineData(JobManageStatus.NotFound, ErrorCodes.NotFound)]
        [InlineData(JobManageStatus.NotPoster, ErrorCodes.Forbidden)]
        [InlineData(JobManageStatus.HiringNotAllowed, ErrorCodes.UnprocessableEntity)]
        [InlineData(JobManageStatus.LookupInvalid, ErrorCodes.UnprocessableEntity)]
        public async Task DuplicateJobAsync_Refused_ReturnsTheMatchingStatusAndCopiesNothing(JobManageStatus status, int expected)
        {
            _files.Add(JobPortalFilePaths.JobCoverFolder, "source.png", [1]);
            _repository.Manage = new JobManageResult { Result = (int)status, CoverFileName = "source.png" };

            var result = await Service().DuplicateJobAsync(new JobIdDTO { Id = 5 });

            Assert.Equal(expected, result.StatusCode);
            Assert.Null(result.ResultData);
            Assert.Empty(_files.Saved);
        }

        [Fact]
        public async Task GetJobFormAsync_FormFound_ReturnsTheForm()
        {
            _repository.Form = new JobFormResult { JobId = 5, IsLocked = true, Questions = [new FormQuestionResult { Id = 1, Kind = (int)QuestionKind.ShortText, Text = "Why?" }] };

            var result = await Service().GetJobFormAsync(5);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Form, result.ResultData);
        }

        [Fact]
        public async Task GetJobFormAsync_NoForm_ReturnsNotFound()
        {
            var result = await Service().GetJobFormAsync(5);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(JobPortalMessages.JobNotFound, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        [Fact]
        public async Task GetJobFormAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetJobFormAsync(5);

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task SaveJobFormAsync_Done_ReturnsUpdatedAndTheJobId()
        {
            var form = new JobFormDTO { JobId = 5, Questions = [new FormQuestionDTO { Kind = (int)QuestionKind.ShortText, Text = "Why?" }] };

            var result = await Service().SaveJobFormAsync(form);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.UpdatedSuccessfully, result.StatusMessage);
            Assert.Equal(5, result.ResultData);
            Assert.Same(form, _repository.SavedForm);
        }

        [Theory]
        [InlineData(JobManageStatus.NotFound, ErrorCodes.NotFound, JobPortalMessages.JobNotFound)]
        [InlineData(JobManageStatus.NotPoster, ErrorCodes.Forbidden, JobPortalMessages.PosterOnly)]
        [InlineData(JobManageStatus.WrongState, ErrorCodes.Conflict, JobPortalMessages.JobNotEditable)]
        [InlineData(JobManageStatus.LookupInvalid, ErrorCodes.UnprocessableEntity, JobPortalMessages.FormInvalid)]
        [InlineData(JobManageStatus.FormLocked, ErrorCodes.Conflict, JobPortalMessages.FormLocked)]
        [InlineData(JobManageStatus.NameTaken, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        [InlineData(JobManageStatus.HiringNotAllowed, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        public async Task SaveJobFormAsync_Refused_ReturnsTheMatchingStatusAndMessage(JobManageStatus status, int expected, string message)
        {
            _repository.Manage = new JobManageResult { Result = (int)status };

            var result = await Service().SaveJobFormAsync(new JobFormDTO { JobId = 5 });

            Assert.Equal(expected, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        [Fact]
        public async Task SaveJobFormAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().SaveJobFormAsync(new JobFormDTO { JobId = 5 });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Theory]
        [InlineData(JobManageStatus.FormLocked)]
        [InlineData(JobManageStatus.NameTaken)]
        public async Task PublishJobAsync_FormStatuses_ReturnInternalServerError(JobManageStatus status)
        {
            _repository.Manage = new JobManageResult { Result = (int)status };

            var result = await Service().PublishJobAsync(new JobPublishDTO { Id = 5 });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.SaveFailed, result.StatusMessage);
        }

        [Fact]
        public async Task ReopenJobAsync_NoAudience_ReturnsUnprocessableEntityWithTheMessage()
        {
            _repository.Manage = new JobManageResult { Result = (int)JobManageStatus.AudienceMissing };

            var result = await Service().ReopenJobAsync(new JobReopenDTO { Id = 5, ClosingDate = DateTime.UtcNow.Date.AddDays(10) });

            Assert.Equal(ErrorCodes.UnprocessableEntity, result.StatusCode);
            Assert.Equal(JobPortalMessages.AudienceMissing, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        [Fact]
        public async Task PublishJobAsync_NoAudience_ReturnsUnprocessableEntityWithTheMessage()
        {
            _repository.Manage = new JobManageResult { Result = (int)JobManageStatus.AudienceMissing };

            var result = await Service().PublishJobAsync(new JobPublishDTO { Id = 5 });

            Assert.Equal(ErrorCodes.UnprocessableEntity, result.StatusCode);
            Assert.Equal(JobPortalMessages.AudienceMissing, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        [Fact]
        public async Task PublishJobAsync_AudienceNoLongerAllowed_ReturnsUnprocessableEntityWithTheMessage()
        {
            _repository.Manage = new JobManageResult { Result = (int)JobManageStatus.AudienceNotAllowed };

            var result = await Service().PublishJobAsync(new JobPublishDTO { Id = 5 });

            Assert.Equal(ErrorCodes.UnprocessableEntity, result.StatusCode);
            Assert.Equal(JobPortalMessages.AudienceNotAllowed, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        [Fact]
        public async Task ReopenJobAsync_AudienceNoLongerAllowed_ReturnsUnprocessableEntityWithTheMessage()
        {
            _repository.Manage = new JobManageResult { Result = (int)JobManageStatus.AudienceNotAllowed };

            var result = await Service().ReopenJobAsync(new JobReopenDTO { Id = 5, ClosingDate = DateTime.UtcNow.Date.AddDays(10) });

            Assert.Equal(ErrorCodes.UnprocessableEntity, result.StatusCode);
            Assert.Equal(JobPortalMessages.AudienceNotAllowed, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        [Theory]
        [InlineData(JobManageStatus.AudienceMissing)]
        [InlineData(JobManageStatus.AudienceNotAllowed)]
        public async Task OtherActions_AudienceStatuses_ReturnInternalServerError(JobManageStatus status)
        {
            _repository.Manage = new JobManageResult { Result = (int)status };

            var service = Service();
            ResultArgs[] results = [await service.CloseJobAsync(new JobIdDTO { Id = 5 }), await service.SaveJobFormAsync(new JobFormDTO { JobId = 5 }), await service.DeleteJobAsync(5), await service.SaveJobAudienceAsync(new JobAudienceDTO { JobId = 5 })];

            Assert.All(results, result => Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode));
        }

        [Fact]
        public async Task GetJobAudienceAsync_Found_ReturnsTheAudience()
        {
            _repository.Audience = new JobAudienceResult { JobId = 5, AnyPlace = true, Places = [new AudiencePlaceResult { PlaceKind = (int)AudienceKind.Everyone, Name = "Everyone" }] };

            var result = await Service().GetJobAudienceAsync(5);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Audience, result.ResultData);
        }

        [Fact]
        public async Task GetJobAudienceAsync_NotFound_ReturnsNotFound()
        {
            var result = await Service().GetJobAudienceAsync(5);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(JobPortalMessages.JobNotFound, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        [Fact]
        public async Task GetJobAudienceAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetJobAudienceAsync(5);

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task GetAudiencePlacesAsync_ReturnsThePage()
        {
            _repository.Places = new PagedResult<AudiencePlaceResult> { Items = [new AudiencePlaceResult { PlaceKind = (int)AudienceKind.Diocese, PlaceId = 21, Name = "Brooklyn" }], TotalCount = 1, PageNumber = 1, PageSize = 10 };

            var result = await Service().GetAudiencePlacesAsync(new AudiencePlaceQueryDTO { PlaceKind = (int)AudienceKind.Diocese });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Same(_repository.Places, result.ResultData);
        }

        [Fact]
        public async Task GetAudiencePlacesAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetAudiencePlacesAsync(new AudiencePlaceQueryDTO { PlaceKind = (int)AudienceKind.Diocese });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task SaveJobAudienceAsync_Done_ReturnsUpdatedAndTheJobId()
        {
            var audience = new JobAudienceDTO { JobId = 5, OpenToMovers = true, Places = [new AudiencePlaceDTO { PlaceKind = (int)AudienceKind.Diocese, PlaceId = 21 }] };

            var result = await Service().SaveJobAudienceAsync(audience);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.UpdatedSuccessfully, result.StatusMessage);
            Assert.Equal(5, result.ResultData);
            Assert.Same(audience, _repository.SavedAudience);
        }

        [Theory]
        [InlineData(JobManageStatus.NotFound, ErrorCodes.NotFound, JobPortalMessages.JobNotFound)]
        [InlineData(JobManageStatus.NotPoster, ErrorCodes.Forbidden, JobPortalMessages.PosterOnly)]
        [InlineData(JobManageStatus.WrongState, ErrorCodes.Conflict, JobPortalMessages.JobNotEditable)]
        [InlineData(JobManageStatus.LookupInvalid, ErrorCodes.UnprocessableEntity, JobPortalMessages.AudienceInvalid)]
        [InlineData(JobManageStatus.HiringNotAllowed, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        [InlineData(JobManageStatus.ClosingDatePassed, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        [InlineData(JobManageStatus.FormLocked, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        [InlineData(JobManageStatus.NameTaken, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        [InlineData(JobManageStatus.AudienceMissing, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        [InlineData(JobManageStatus.AudienceNotAllowed, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        [InlineData(JobManageStatus.AudienceGroupNotAllowed, ErrorCodes.UnprocessableEntity, JobPortalMessages.AudienceGroupInvalid)]
        [InlineData(JobManageStatus.AudienceChanged, ErrorCodes.Conflict, JobPortalMessages.AudienceChanged)]
        public async Task SaveJobAudienceAsync_Refused_ReturnsTheMatchingStatusAndMessage(JobManageStatus status, int expected, string message)
        {
            _repository.Manage = new JobManageResult { Result = (int)status };

            var result = await Service().SaveJobAudienceAsync(new JobAudienceDTO { JobId = 5 });

            Assert.Equal(expected, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        [Fact]
        public async Task SaveJobAudienceAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().SaveJobAudienceAsync(new JobAudienceDTO { JobId = 5 });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task PublishJobAsync_GroupNoLongerAllowed_ReturnsUnprocessableEntityWithTheMessage()
        {
            _repository.Manage = new JobManageResult { Result = (int)JobManageStatus.AudienceGroupNotAllowed };

            var result = await Service().PublishJobAsync(new JobPublishDTO { Id = 5 });

            Assert.Equal(ErrorCodes.UnprocessableEntity, result.StatusCode);
            Assert.Equal(JobPortalMessages.AudienceGroupNotAllowed, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        [Fact]
        public async Task ReopenJobAsync_GroupNoLongerAllowed_ReturnsUnprocessableEntityWithTheMessage()
        {
            _repository.Manage = new JobManageResult { Result = (int)JobManageStatus.AudienceGroupNotAllowed };

            var result = await Service().ReopenJobAsync(new JobReopenDTO { Id = 5, ClosingDate = DateTime.UtcNow.Date.AddDays(10) });

            Assert.Equal(ErrorCodes.UnprocessableEntity, result.StatusCode);
            Assert.Equal(JobPortalMessages.AudienceGroupNotAllowed, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        [Fact]
        public async Task OtherActions_GroupNotAllowed_ReturnInternalServerError()
        {
            _repository.Manage = new JobManageResult { Result = (int)JobManageStatus.AudienceGroupNotAllowed };

            var service = Service();
            ResultArgs[] results = [await service.CloseJobAsync(new JobIdDTO { Id = 5 }), await service.SaveJobFormAsync(new JobFormDTO { JobId = 5 }), await service.DeleteJobAsync(5)];

            Assert.All(results, result => Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode));
        }

        [Fact]
        public async Task GetAudienceGroupsAsync_Done_ReturnsThePage()
        {
            _repository.Groups = new AudienceGroupPageResult { Result = (int)JobManageStatus.Done, Page = new PagedResult<AudienceGroupResult> { Items = [new AudienceGroupResult { GroupKind = 4, GroupId = 7, Name = "Youth Council", ParentName = "Council, Diocese of X" }], TotalCount = 1, PageNumber = 1, PageSize = 20 } };

            var result = await Service().GetAudienceGroupsAsync(new AudienceGroupQueryDTO { GroupKind = 4 });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Groups.Page, result.ResultData);
        }

        [Theory]
        [InlineData(JobManageStatus.NotPoster, ErrorCodes.Forbidden, JobPortalMessages.PosterOnly)]
        [InlineData(JobManageStatus.LookupInvalid, ErrorCodes.UnprocessableEntity, JobPortalMessages.AudienceGroupInvalid)]
        [InlineData(JobManageStatus.NotFound, ErrorCodes.InternalServerError, ErrorMessages.InternalServerError)]
        public async Task GetAudienceGroupsAsync_Refused_ReturnsTheMatchingStatusAndMessage(JobManageStatus status, int expected, string message)
        {
            _repository.Groups = new AudienceGroupPageResult { Result = (int)status };

            var result = await Service().GetAudienceGroupsAsync(new AudienceGroupQueryDTO { GroupKind = 1 });

            Assert.Equal(expected, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        [Fact]
        public async Task GetAudienceGroupsAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetAudienceGroupsAsync(new AudienceGroupQueryDTO { GroupKind = 4 });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public void GroupsToSqlJson_WritesThePascalCaseNamesAndNullWhenMissing()
        {
            var audience = new JobAudienceDTO { JobId = 5, Groups = [new AudienceGroupDTO { GroupKind = 1 }, new AudienceGroupDTO { GroupKind = 5, GroupId = 12 }] };

            Assert.Equal("[{\"GroupKind\":1,\"GroupId\":0},{\"GroupKind\":5,\"GroupId\":12}]", audience.ToSqlGroupsJson());
            Assert.Null(new JobAudienceDTO { JobId = 5 }.ToSqlGroupsJson());
        }

        [Fact]
        public void GroupMessages_AreSentenceCaseSentences()
        {
            string[] texts = [JobPortalMessages.AudienceGroupsRequired, JobPortalMessages.AudienceTooManyGroups, JobPortalMessages.AudienceGroupsNotUnique, JobPortalMessages.AudienceGroupInvalid, JobPortalMessages.AudienceGroupNotAllowed, JobPortalMessages.GroupKindInvalid, JobPortalMessages.GroupPageSizeInvalid, JobPortalMessages.InvitationGroupLimitedJob];

            Assert.All(texts, text => Assert.EndsWith(".", text, StringComparison.Ordinal));
            Assert.All(texts, text => Assert.True(char.IsUpper(text[0])));
        }

        [Fact]
        public void AudienceMessages_SayDeaneryNeverVicariate()
        {
            string[] texts = [JobPortalMessages.AudienceRequired, JobPortalMessages.AudienceTooManyPlaces, JobPortalMessages.AudienceEveryoneExclusive, JobPortalMessages.AudienceInvalid, JobPortalMessages.AudiencePlacesNotUnique, JobPortalMessages.AudienceMissing, JobPortalMessages.AudienceNotAllowed, JobPortalMessages.PlaceKindInvalid, JobPortalMessages.DioceseFilterInvalid];

            Assert.All(texts, text => Assert.DoesNotContain("vicariate", text, StringComparison.OrdinalIgnoreCase));
        }

        [Fact]
        public void FormQuestionsToSqlJson_TrimsTheTextsAndLeavesTheRequestUnchanged()
        {
            var form = new JobFormDTO { JobId = 5, Questions = [new FormQuestionDTO { Id = 3, Kind = (int)QuestionKind.SingleChoice, Text = "\t Shift \r\n", HelpText = "\n", IsRequired = true, Options = [new FormOptionDTO { Text = "\tDay ", IsScreenOut = true }, new FormOptionDTO { Id = 9, Text = "Night" }] }] };

            string json = form.ToSqlJson();

            Assert.Equal("[{\"Id\":3,\"Kind\":4,\"Text\":\"Shift\",\"HelpText\":\"\",\"IsRequired\":true,\"Options\":[{\"Id\":null,\"Text\":\"Day\",\"IsScreenOut\":true},{\"Id\":9,\"Text\":\"Night\",\"IsScreenOut\":false}]}]", json);
            Assert.Equal("\t Shift \r\n", form.Questions[0].Text);
            Assert.Equal("\tDay ", form.Questions[0].Options[0].Text);
        }
    }
}
