namespace CatholicConnect.JobPortal.Application.Tests.Services.SavedJob
{
    /// <summary>
    /// Hand-written fake of ISavedJobRepository: answers what a test sets and records what it was given.
    /// </summary>
    public sealed class FakeSavedJobRepository: ISavedJobRepository
    {
        /// <summary>Gets or sets the answer of save and unsave.</summary>
        public SeekerResult Answer { get; set; } = new() { Result = (int)SeekerJobStatus.Done };

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the job ids received, in order.</summary>
        public List<int> Ids { get; } = [];

        /// <summary>Answers an empty page.</summary>
        /// <param name="query">The paging.</param>
        /// <returns>The page.</returns>
        public Task<PagedResult<SavedJobCardResult>> GetSavedJobsAsync(SeekerPageQueryDTO query)
        {
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(new PagedResult<SavedJobCardResult>());
        }

        /// <summary>Answers an empty page.</summary>
        /// <param name="query">The paging.</param>
        /// <returns>The page.</returns>
        public Task<PagedResult<ViewedJobCardResult>> GetRecentlyViewedAsync(SeekerPageQueryDTO query)
        {
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(new PagedResult<ViewedJobCardResult>());
        }

        /// <summary>Records the id and answers the configured result.</summary>
        /// <param name="jobId">The job id.</param>
        /// <returns>The configured result.</returns>
        public Task<SeekerResult> SaveJobAsync(int jobId)
        {
            Ids.Add(jobId);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Answer);
        }

        /// <summary>Records the id and answers the configured result.</summary>
        /// <param name="jobId">The job id.</param>
        /// <returns>The configured result.</returns>
        public Task<SeekerResult> UnsaveJobAsync(int jobId)
        {
            Ids.Add(jobId);
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Answer);
        }
    }

    /// <summary>
    /// Tests for <see cref="SavedJobService"/> (PHASE.md D4-5, D4-6): every SeekerJobStatus of save and unsave is mapped to its status and catalog message, the
    /// lists answer the repository page, and an exception answers 500.
    /// </summary>
    public class SavedJobServiceTests
    {
        private readonly FakeSavedJobRepository _repository = new();

        private readonly RecordingLogger<SavedJobService> _logger = new();

        /// <summary>Builds the service for account 7.</summary>
        /// <returns>The service.</returns>
        private SavedJobService Service()
        {
            return new SavedJobService(_repository, new UserContextData { UserId = 7 }, _logger);
        }

        [Theory]
        [InlineData(SeekerJobStatus.Done, ErrorCodes.Success, JobPortalMessages.JobSaved)]
        [InlineData(SeekerJobStatus.NotFound, ErrorCodes.NotFound, JobPortalMessages.JobNotFound)]
        [InlineData(SeekerJobStatus.NotSeeker, ErrorCodes.Forbidden, JobPortalMessages.SeekerOnly)]
        [InlineData(SeekerJobStatus.SavedLimit, ErrorCodes.UnprocessableEntity, JobPortalMessages.SavedJobLimitReached)]
        [InlineData(SeekerJobStatus.NotClicked, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        public async Task SaveJobAsync_MapsEveryOutcome(SeekerJobStatus status, int code, string message)
        {
            _repository.Answer = new SeekerResult { Result = (int)status };

            var result = await Service().SaveJobAsync(4);

            Assert.Equal((code, message), (result.StatusCode, result.StatusMessage));
            Assert.Equal(status == SeekerJobStatus.Done ? 4 : null, result.ResultData);
            Assert.Equal([4], _repository.Ids);
        }

        [Theory]
        [InlineData(SeekerJobStatus.Done, ErrorCodes.Success, JobPortalMessages.JobUnsaved)]
        [InlineData(SeekerJobStatus.NotSeeker, ErrorCodes.Forbidden, JobPortalMessages.SeekerOnly)]
        [InlineData(SeekerJobStatus.NotFound, ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed)]
        public async Task UnsaveJobAsync_MapsEveryOutcome(SeekerJobStatus status, int code, string message)
        {
            _repository.Answer = new SeekerResult { Result = (int)status };

            var result = await Service().UnsaveJobAsync(4);

            Assert.Equal((code, message), (result.StatusCode, result.StatusMessage));
        }

        [Fact]
        public async Task Lists_ReturnThePage()
        {
            var saved = await Service().GetSavedJobsAsync(new SeekerPageQueryDTO());
            var viewed = await Service().GetRecentlyViewedAsync(new SeekerPageQueryDTO());

            Assert.IsType<PagedResult<SavedJobCardResult>>(saved.ResultData);
            Assert.IsType<PagedResult<ViewedJobCardResult>>(viewed.ResultData);
            Assert.Equal((ErrorCodes.Success, ErrorMessages.DataRetrievedSuccessfully), (saved.StatusCode, saved.StatusMessage));
            Assert.Equal((ErrorCodes.Success, ErrorMessages.DataRetrievedSuccessfully), (viewed.StatusCode, viewed.StatusMessage));
        }

        [Fact]
        public async Task EveryMethod_RepositoryThrows_Returns500WithTheCatalogMessageAndLogsTheError()
        {
            _repository.Throws = true;

            ResultArgs[] results =
            [
                await Service().GetSavedJobsAsync(new SeekerPageQueryDTO()),
                await Service().GetRecentlyViewedAsync(new SeekerPageQueryDTO()),
                await Service().SaveJobAsync(1),
                await Service().UnsaveJobAsync(1)
            ];

            Assert.All(results, result => Assert.Equal((ErrorCodes.InternalServerError, ErrorMessages.InternalServerError), (result.StatusCode, result.StatusMessage)));
            Assert.Equal(results.Length, _logger.Entries.Count);
            Assert.All(_logger.Entries, entry => Assert.Equal((LogLevel.Error, typeof(InvalidOperationException)), (entry.Level, entry.Exception?.GetType())));
        }
    }
}
