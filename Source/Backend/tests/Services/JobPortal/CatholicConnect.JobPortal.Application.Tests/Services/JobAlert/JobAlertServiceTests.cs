namespace CatholicConnect.JobPortal.Application.Tests.Services.JobAlert
{
    /// <summary>
    /// Hand-written fake of IJobAlertRepository: answers what a test sets and records the last input.
    /// </summary>
    public sealed class FakeJobAlertRepository: IJobAlertRepository
    {
        /// <summary>Gets or sets the list.</summary>
        public List<JobAlertRowResult> Alerts { get; set; } = [new JobAlertRowResult { Id = 1, Name = "Organist" }];

        /// <summary>Gets or sets the alert of GetJobAlertAsync.</summary>
        public JobAlertDetailResult? Alert { get; set; }

        /// <summary>Gets or sets the answer of GetJobAlertJobsAsync.</summary>
        public JobAlertJobsResult Jobs { get; set; } = new();

        /// <summary>Gets or sets the answer of every write.</summary>
        public AlertResult Write { get; set; } = new() { Result = (int)AlertStatus.Done };

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the last input received.</summary>
        public object? LastInput { get; private set; }

        /// <summary>Answers the configured list.</summary>
        /// <returns>The list.</returns>
        public Task<List<JobAlertRowResult>> GetJobAlertsAsync()
        {
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Alerts);
        }

        /// <summary>Answers the configured alert.</summary>
        /// <param name="id">The alert id.</param>
        /// <returns>The alert.</returns>
        public Task<JobAlertDetailResult?> GetJobAlertAsync(int id)
        {
            LastInput = id;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Alert);
        }

        /// <summary>Answers the configured jobs.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The jobs.</returns>
        public Task<JobAlertJobsResult> GetJobAlertJobsAsync(JobAlertJobsQueryDTO query)
        {
            LastInput = query;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Jobs);
        }

        /// <summary>Answers the configured write.</summary>
        /// <param name="input">The input.</param>
        /// <returns>The write.</returns>
        public Task<AlertResult> AddJobAlertAsync(JobAlertDTO input)
        {
            LastInput = input;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Write);
        }

        /// <summary>Answers the configured write.</summary>
        /// <param name="input">The input.</param>
        /// <returns>The write.</returns>
        public Task<AlertResult> UpdateJobAlertAsync(JobAlertUpdateDTO input)
        {
            LastInput = input;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Write);
        }

        /// <summary>Answers the configured write.</summary>
        /// <param name="input">The input.</param>
        /// <returns>The write.</returns>
        public Task<AlertResult> SetJobAlertPausedAsync(JobAlertPauseDTO input)
        {
            LastInput = input;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Write);
        }

        /// <summary>Answers the configured write.</summary>
        /// <param name="id">The alert id.</param>
        /// <returns>The write.</returns>
        public Task<AlertResult> DeleteJobAlertAsync(int id)
        {
            LastInput = id;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Write);
        }
    }

    /// <summary>
    /// Tests for <see cref="JobAlertService"/> (PHASE.md A1, A3, D6-1 to D6-4): every AlertStatus of each write mapped to its status and catalog text, 404 for
    /// another account's alert, the { id } of an insert, the paused / resumed texts and every exception path logged.
    /// </summary>
    public class JobAlertServiceTests
    {
        private readonly FakeJobAlertRepository _repository = new();

        private readonly RecordingLogger<JobAlertService> _logger = new();

        /// <summary>Builds the service for account 7.</summary>
        /// <returns>The service.</returns>
        private JobAlertService Service()
        {
            return new JobAlertService(_repository, new UserContextData { UserId = 7 }, _logger);
        }

        [Fact]
        public async Task GetJobAlertsAsync_ReturnsTheList()
        {
            var result = await Service().GetJobAlertsAsync();

            Assert.Equal((ErrorCodes.Success, ErrorMessages.DataRetrievedSuccessfully), (result.StatusCode, result.StatusMessage));
            Assert.Same(_repository.Alerts, result.ResultData);
        }

        [Fact]
        public async Task GetJobAlertAsync_NotTheSeekers_Returns404_Own_Returns200()
        {
            var missing = await Service().GetJobAlertAsync(5);
            _repository.Alert = new JobAlertDetailResult { Id = 5, Name = "Organist" };
            var found = await Service().GetJobAlertAsync(5);

            Assert.Equal((ErrorCodes.NotFound, JobPortalMessages.JobAlertNotFound, null), (missing.StatusCode, missing.StatusMessage, missing.ResultData));
            Assert.Equal((ErrorCodes.Success, ErrorMessages.DataRetrievedSuccessfully), (found.StatusCode, found.StatusMessage));
            Assert.Same(_repository.Alert, found.ResultData);
        }

        [Fact]
        public async Task GetJobAlertJobsAsync_NotTheSeekers_Returns404_Own_ReturnsThePage()
        {
            var query = new JobAlertJobsQueryDTO { Id = 3 };
            var missing = await Service().GetJobAlertJobsAsync(query);
            _repository.Jobs = new JobAlertJobsResult { Alert = new JobAlertRefResult { Id = 3, Name = "Organist" } };
            var found = await Service().GetJobAlertJobsAsync(query);

            Assert.Equal((ErrorCodes.NotFound, JobPortalMessages.JobAlertNotFound, null), (missing.StatusCode, missing.StatusMessage, missing.ResultData));
            Assert.Equal((ErrorCodes.Success, ErrorMessages.DataRetrievedSuccessfully), (found.StatusCode, found.StatusMessage));
            Assert.Same(_repository.Jobs, found.ResultData);
            Assert.Same(query, _repository.LastInput);
        }

        [Theory]
        [InlineData(42, ErrorCodes.Created, JobPortalMessages.JobAlertSaved)]
        [InlineData((int)AlertStatus.NotSeeker, ErrorCodes.Forbidden, JobPortalMessages.SeekerOnly)]
        [InlineData((int)AlertStatus.FilterInvalid, ErrorCodes.UnprocessableEntity, JobPortalMessages.JobAlertFiltersInvalid)]
        [InlineData((int)AlertStatus.NameTaken, ErrorCodes.Conflict, JobPortalMessages.JobAlertNameTaken)]
        [InlineData((int)AlertStatus.LimitReached, ErrorCodes.UnprocessableEntity, JobPortalMessages.JobAlertLimitReached)]
        [InlineData((int)AlertStatus.NotFound, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        [InlineData((int)AlertStatus.LeaseHeld, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        [InlineData(0, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        public async Task AddJobAlertAsync_MapsEveryResult(int code, int status, string message)
        {
            _repository.Write = new AlertResult { Result = code };
            var input = new JobAlertDTO { Name = "Organist", Frequency = 1 };

            var result = await Service().AddJobAlertAsync(input);

            Assert.Equal((status, message), (result.StatusCode, result.StatusMessage));
            Assert.Same(input, _repository.LastInput);
            Assert.Equal(code > 0 ? code : null, (result.ResultData as JobAlertSavedResult)?.Id);
        }

        [Theory]
        [InlineData(AlertStatus.Done, ErrorCodes.Success, JobPortalMessages.JobAlertUpdated)]
        [InlineData(AlertStatus.NotFound, ErrorCodes.NotFound, JobPortalMessages.JobAlertNotFound)]
        [InlineData(AlertStatus.NotSeeker, ErrorCodes.Forbidden, JobPortalMessages.SeekerOnly)]
        [InlineData(AlertStatus.FilterInvalid, ErrorCodes.UnprocessableEntity, JobPortalMessages.JobAlertFiltersInvalid)]
        [InlineData(AlertStatus.NameTaken, ErrorCodes.Conflict, JobPortalMessages.JobAlertNameTaken)]
        [InlineData(AlertStatus.LimitReached, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        [InlineData(AlertStatus.LeaseHeld, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        public async Task UpdateJobAlertAsync_MapsEveryResult(AlertStatus code, int status, string message)
        {
            _repository.Write = new AlertResult { Result = (int)code };

            var result = await Service().UpdateJobAlertAsync(new JobAlertUpdateDTO { Id = 3, Name = "Organist", Frequency = 2 });

            Assert.Equal((status, message), (result.StatusCode, result.StatusMessage));
        }

        [Theory]
        [InlineData(true, AlertStatus.Done, ErrorCodes.Success, JobPortalMessages.JobAlertPaused)]
        [InlineData(false, AlertStatus.Done, ErrorCodes.Success, JobPortalMessages.JobAlertResumed)]
        [InlineData(true, AlertStatus.NotFound, ErrorCodes.NotFound, JobPortalMessages.JobAlertNotFound)]
        [InlineData(true, AlertStatus.NotSeeker, ErrorCodes.Forbidden, JobPortalMessages.SeekerOnly)]
        [InlineData(true, AlertStatus.FilterInvalid, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        [InlineData(true, AlertStatus.LeaseHeld, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        public async Task SetJobAlertPausedAsync_MapsEveryResult(bool isPaused, AlertStatus code, int status, string message)
        {
            _repository.Write = new AlertResult { Result = (int)code };

            var result = await Service().SetJobAlertPausedAsync(new JobAlertPauseDTO { Id = 3, IsPaused = isPaused });

            Assert.Equal((status, message), (result.StatusCode, result.StatusMessage));
        }

        [Theory]
        [InlineData(AlertStatus.Done, ErrorCodes.Success, JobPortalMessages.JobAlertDeleted)]
        [InlineData(AlertStatus.NotFound, ErrorCodes.NotFound, JobPortalMessages.JobAlertNotFound)]
        [InlineData(AlertStatus.NotSeeker, ErrorCodes.Forbidden, JobPortalMessages.SeekerOnly)]
        [InlineData(AlertStatus.NameTaken, ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed)]
        public async Task DeleteJobAlertAsync_MapsEveryResult(AlertStatus code, int status, string message)
        {
            _repository.Write = new AlertResult { Result = (int)code };

            var result = await Service().DeleteJobAlertAsync(3);

            Assert.Equal((status, message), (result.StatusCode, result.StatusMessage));
            Assert.Equal(3, _repository.LastInput);
        }

        [Fact]
        public async Task EveryMethod_RepositoryThrows_Returns500AndLogsTheError()
        {
            _repository.Throws = true;
            var service = Service();

            ResultArgs[] results =
            [
                await service.GetJobAlertsAsync(),
                await service.GetJobAlertAsync(1),
                await service.GetJobAlertJobsAsync(new JobAlertJobsQueryDTO { Id = 1 }),
                await service.AddJobAlertAsync(new JobAlertDTO()),
                await service.UpdateJobAlertAsync(new JobAlertUpdateDTO()),
                await service.SetJobAlertPausedAsync(new JobAlertPauseDTO()),
                await service.DeleteJobAlertAsync(1)
            ];

            Assert.All(results, result => Assert.Equal((ErrorCodes.InternalServerError, ErrorMessages.InternalServerError), (result.StatusCode, result.StatusMessage)));
            Assert.Equal(results.Length, _logger.Entries.Count);
            Assert.All(_logger.Entries, entry => Assert.Equal((LogLevel.Error, typeof(InvalidOperationException)), (entry.Level, entry.Exception?.GetType())));
        }
    }
}
