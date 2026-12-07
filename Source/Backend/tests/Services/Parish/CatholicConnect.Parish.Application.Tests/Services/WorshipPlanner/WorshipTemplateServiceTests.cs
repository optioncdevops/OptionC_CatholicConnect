namespace CatholicConnect.Parish.Application.Tests.Services.WorshipPlanner
{
    /// <summary>
    /// Tests for <see cref="WorshipTemplateService"/>: the templates list passes the query on to the templates read (the default templatedAt sort is the
    /// repository's), the remove answers "Deleted successfully." or the refusal MapRefusal gives (404 NotFound, a failed save otherwise), a non-positive id answers
    /// NotFound without a database call, the unauthenticated refusal without a database call, the logged exception paths with the context's parish and user,
    /// the null query and the repository that takes the user and the parish from the context.
    /// </summary>
    public class WorshipTemplateServiceTests
    {
        private readonly FakeWorshipServiceRepository _repository = new();
        private readonly MessageLogger<WorshipTemplateService> _logger = new();

        /// <summary>Gets every refused outcome of the remove with the status code and message MapRefusal gives it.</summary>
        public static TheoryData<WorshipPlannerSaveStatus, int, string> Refusals { get; } = new()
        {
            { WorshipPlannerSaveStatus.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound },
            { WorshipPlannerSaveStatus.Exists, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed },
            { WorshipPlannerSaveStatus.StartTaken, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed },
            { WorshipPlannerSaveStatus.SongInvalid, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed },
            { WorshipPlannerSaveStatus.RoleInvalid, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed },
            { WorshipPlannerSaveStatus.ReferenceInvalid, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed },
            { WorshipPlannerSaveStatus.InUse, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed }
        };

        /// <summary>Creates the service over the fakes.</summary>
        /// <param name="user">The user, or null for the signed-in test user.</param>
        /// <returns>The service.</returns>
        private WorshipTemplateService Service(UserContextData? user = null)
        {
            return new WorshipTemplateService(_repository, user ?? TestUsers.SignedIn(), _logger);
        }

        /// <summary>The list reads the templates (not the services), passes the query on unchanged and answers the page.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetTemplatesAsync_Query_ReturnsSuccessWithTheTemplates()
        {
            var query = new WorshipTemplateQueryDTO { Search = "Eas", SortBy = WorshipPlannerLimits.SortByTitle };

            var result = await Service().GetTemplatesAsync(query);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Templates, result.ResultData);
            Assert.Same(query, _repository.ReceivedArgument);
            Assert.Equal([nameof(IWorshipServiceRepository.GetTemplatesAsync)], _repository.Calls);
        }

        /// <summary>A query without a sort column is passed on without one: the templatedAt default (latest first) is applied by the repository.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetTemplatesAsync_NoSort_LeavesTheDefaultToTheRepository()
        {
            var query = new WorshipTemplateQueryDTO();

            await Service().GetTemplatesAsync(query);

            var received = Assert.IsType<WorshipTemplateQueryDTO>(_repository.ReceivedArgument);
            Assert.Null(received.SortBy);
            Assert.False(received.SortDescending);
            Assert.Equal("templatedAt", WorshipPlannerLimits.SortByTemplatedAt);
        }

        /// <summary>A done remove answers Success with "Deleted successfully." and passes the identifier.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task RemoveTemplateAsync_Done_ReturnsDeletedAndPassesTheId()
        {
            var result = await Service().RemoveTemplateAsync(6);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DeleteSuccess, result.StatusMessage);
            Assert.Equal("Deleted successfully.", result.StatusMessage);
            Assert.Null(result.ResultData);
            Assert.Equal(6, _repository.ReceivedArgument);
            Assert.Equal([nameof(IWorshipServiceRepository.RemoveTemplateAsync)], _repository.Calls);
        }

        /// <summary>A non-positive id answers NotFound without a database call.</summary>
        /// <param name="id">The identifier.</param>
        /// <returns>A task.</returns>
        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        public async Task RemoveTemplateAsync_NonPositiveId_ReturnsNotFoundWithoutReading(int id)
        {
            var result = await Service().RemoveTemplateAsync(id);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
            Assert.Empty(_repository.Calls);
            Assert.Empty(_logger.Entries);
        }

        /// <summary>A refused remove answers the status and message of MapRefusal.</summary>
        /// <param name="status">The procedure outcome.</param>
        /// <param name="code">The expected status code.</param>
        /// <param name="message">The expected message.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(Refusals))]
        public async Task RemoveTemplateAsync_Refused_ReturnsTheStatusAndMessage(WorshipPlannerSaveStatus status, int code, string message)
        {
            _repository.Outcome = new WorshipPlannerSaveResult { Result = (int)status };

            var result = await Service().RemoveTemplateAsync(6);

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Null(result.ResultData);
            Assert.Empty(_logger.Entries);
        }

        /// <summary>Every method refuses a request without a user, without a database call.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task EveryMethod_NoUser_ReturnsUnAuthorizedWithoutReading()
        {
            var service = Service(TestUsers.Anonymous());

            ResultArgs[] results = [await service.GetTemplatesAsync(new WorshipTemplateQueryDTO()), await service.RemoveTemplateAsync(6)];

            Assert.All(results, result => Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode));
            Assert.All(results, result => Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage));
            Assert.Empty(_repository.Calls);
            Assert.Empty(_logger.Entries);
        }

        /// <summary>Every method answers InternalServerError when the repository throws, and logs the error with the context's parish and user.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task EveryMethod_RepositoryThrows_ReturnsInternalServerErrorAndLogs()
        {
            _repository.Throws = true;
            var service = Service();

            ResultArgs[] results = [await service.GetTemplatesAsync(new WorshipTemplateQueryDTO()), await service.RemoveTemplateAsync(6)];

            Assert.All(results, result => Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode));
            Assert.All(results, result => Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage));
            Assert.All(results, result => Assert.Null(result.ResultData));
            Assert.Equal([ParishLogMessages.GetWorshipPlannerFailed, ParishLogMessages.DeleteWorshipPlannerFailed], _logger.Entries.Select(entry => entry.Template));
            Assert.Equal(["Error while reading the worship planner of parish 12", "Error while deleting worship planner item 6 by user 7"], _logger.Entries.Select(entry => entry.Message));
            Assert.All(_logger.Entries, entry => Assert.IsType<InvalidOperationException>(entry.Exception));
        }

        /// <summary>The list refuses a null query, without a database call.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetTemplatesAsync_NullQuery_Throws()
        {
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().GetTemplatesAsync(null!));
            Assert.Empty(_repository.Calls);
        }

        /// <summary>MapRefusal maps every refused outcome to its status and message.</summary>
        /// <param name="status">The procedure outcome.</param>
        /// <param name="code">The expected status code.</param>
        /// <param name="message">The expected message.</param>
        [Theory]
        [MemberData(nameof(Refusals))]
        public void MapRefusal_EveryRefusal_MapsToItsStatusAndMessage(WorshipPlannerSaveStatus status, int code, string message)
        {
            var (statusCode, statusMessage) = WorshipTemplateService.MapRefusal(status);

            Assert.Equal(code, statusCode);
            Assert.Equal(message, statusMessage);
        }

        /// <summary>MapRefusal answers a failed save for Done (not a refusal) and for an unknown outcome.</summary>
        /// <param name="status">The procedure outcome.</param>
        [Theory]
        [InlineData(WorshipPlannerSaveStatus.Done)]
        [InlineData((WorshipPlannerSaveStatus)(-50))]
        public void MapRefusal_DoneOrUnknown_IsAFailedSave(WorshipPlannerSaveStatus status)
        {
            var (statusCode, statusMessage) = WorshipTemplateService.MapRefusal(status);

            Assert.Equal(ErrorCodes.InternalServerError, statusCode);
            Assert.Equal(ErrorMessages.SaveFailed, statusMessage);
        }

        /// <summary>Every value of WorshipPlannerSaveStatus is covered by the refusal rows or is Done.</summary>
        [Fact]
        public void Refusals_CoverEveryOutcome()
        {
            WorshipPlannerSaveStatus[] covered = [.. Refusals.Select(row => (WorshipPlannerSaveStatus)row[0]), WorshipPlannerSaveStatus.Done];

            Assert.Equal(Enum.GetValues<WorshipPlannerSaveStatus>().Order(), covered.Order());
        }
    }
}
