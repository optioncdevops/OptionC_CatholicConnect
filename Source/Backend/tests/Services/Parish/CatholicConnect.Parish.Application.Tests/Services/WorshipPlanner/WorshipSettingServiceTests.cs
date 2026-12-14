namespace CatholicConnect.Parish.Application.Tests.Services.WorshipPlanner
{
    /// <summary>
    /// Tests for <see cref="WorshipSettingService"/>: the read answers the saved settings or, when the parish has saved none, every time null with Success; the
    /// save answers "Saved successfully." (200, not 201: one row per parish) or the refusal MapRefusal gives (404 when the parish is gone, a failed save
    /// otherwise), the unauthenticated refusal without a database call, the logged exception paths with the context's parish and user, the null input and the
    /// repository that takes the user and the parish from the context.
    /// </summary>
    public class WorshipSettingServiceTests
    {
        private readonly FakeWorshipSettingRepository _repository = new();
        private readonly MessageLogger<WorshipSettingService> _logger = new();

        /// <summary>Gets every refused outcome of the save with the status code and message MapRefusal gives it.</summary>
        public static TheoryData<WorshipPlannerSaveStatus, int, string> Refusals { get; } = new()
        {
            { WorshipPlannerSaveStatus.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound },
            { WorshipPlannerSaveStatus.Exists, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed },
            { WorshipPlannerSaveStatus.StartTaken, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed },
            { WorshipPlannerSaveStatus.SongInvalid, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed },
            { WorshipPlannerSaveStatus.RoleInvalid, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed },
            { WorshipPlannerSaveStatus.ReferenceInvalid, ErrorCodes.UnprocessableEntity, ParishMessages.OfficeTimingInvalid },
            { WorshipPlannerSaveStatus.InUse, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed }
        };

        /// <summary>Creates the service over the fakes.</summary>
        /// <param name="user">The user, or null for the signed-in test user.</param>
        /// <returns>The service.</returns>
        private WorshipSettingService Service(UserContextData? user = null)
        {
            return new WorshipSettingService(_repository, user ?? TestUsers.SignedIn(), _logger);
        }

        /// <summary>The read answers the saved settings.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetSettingAsync_Saved_ReturnsSuccessWithTheSettings()
        {
            var result = await Service().GetSettingAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Setting, result.ResultData);
            Assert.Equal([nameof(IWorshipSettingRepository.GetAsync)], _repository.Calls);
        }

        /// <summary>A parish without saved settings gets Success with every one of the twelve times null, not NotFound.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetSettingAsync_NoneSaved_ReturnsEveryTimeNull()
        {
            _repository.Setting = null;

            var result = await Service().GetSettingAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            var settings = Assert.IsType<WorshipSettingResult>(result.ResultData);
            var properties = typeof(WorshipSettingResult).GetProperties().Where(property => property.Name != nameof(WorshipSettingResult.OfficeTimings)).ToArray();
            Assert.Equal(12, properties.Length);
            Assert.All(properties, property => Assert.Null(property.GetValue(settings)));
            Assert.Empty(settings.OfficeTimings);
        }

        /// <summary>A done save answers Success (200) with "Saved successfully.", no identifier, and passes the settings.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task SaveSettingAsync_Done_ReturnsSavedAndPassesTheSettings()
        {
            var input = new WorshipSettingDTO { WeekdayMassStartsAt = new TimeSpan(7, 0, 0), WeekdayMassEndsAt = new TimeSpan(8, 0, 0) };

            var result = await Service().SaveSettingAsync(input);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.SavedSuccessfully, result.StatusMessage);
            Assert.Equal("Saved successfully.", result.StatusMessage);
            Assert.Null(result.ResultData);
            Assert.Same(input, _repository.ReceivedArgument);
            Assert.Equal([nameof(IWorshipSettingRepository.SaveAsync)], _repository.Calls);
        }

        /// <summary>A refused save answers the status and message of MapRefusal.</summary>
        /// <param name="status">The procedure outcome.</param>
        /// <param name="code">The expected status code.</param>
        /// <param name="message">The expected message.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(Refusals))]
        public async Task SaveSettingAsync_Refused_ReturnsTheStatusAndMessage(WorshipPlannerSaveStatus status, int code, string message)
        {
            _repository.Outcome = new WorshipPlannerSaveResult { Result = (int)status };

            var result = await Service().SaveSettingAsync(new WorshipSettingDTO());

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Null(result.ResultData);
            Assert.Empty(_logger.Entries);
        }

        /// <summary>A save outcome that is neither Done nor a known refusal is a failed save.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task SaveSettingAsync_UnknownOutcome_IsAFailedSave()
        {
            _repository.Outcome = new WorshipPlannerSaveResult { Result = 2 };

            var result = await Service().SaveSettingAsync(new WorshipSettingDTO());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.SaveFailed, result.StatusMessage);
        }

        /// <summary>Every method refuses a request without a user, without a database call.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task EveryMethod_NoUser_ReturnsUnAuthorizedWithoutReading()
        {
            var service = Service(TestUsers.Anonymous());

            ResultArgs[] results = [await service.GetSettingAsync(), await service.SaveSettingAsync(new WorshipSettingDTO())];

            Assert.All(results, result => Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode));
            Assert.All(results, result => Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage));
            Assert.All(results, result => Assert.Null(result.ResultData));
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

            ResultArgs[] results = [await service.GetSettingAsync(), await service.SaveSettingAsync(new WorshipSettingDTO())];

            Assert.All(results, result => Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode));
            Assert.All(results, result => Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage));
            Assert.Equal([ParishLogMessages.GetWorshipPlannerFailed, ParishLogMessages.SaveWorshipPlannerFailed], _logger.Entries.Select(entry => entry.Template));
            Assert.Equal(["Error while reading the worship planner of parish 12", "Error while saving the worship planner of parish 12 by user 7"], _logger.Entries.Select(entry => entry.Message));
            Assert.All(_logger.Entries, entry => Assert.IsType<InvalidOperationException>(entry.Exception));
        }

        /// <summary>The save refuses null settings, without a database call.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task SaveSettingAsync_NullInput_Throws()
        {
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().SaveSettingAsync(null!));
            Assert.Empty(_repository.Calls);
        }

        /// <summary>The repository takes the user and the parish from the context: no method of its interface takes a parish, a user or an audit value.</summary>
        [Fact]
        public void Repository_TakesTheUserAndParishFromTheContext()
        {
            Assert.Contains(typeof(WorshipSettingRepository).GetConstructors().Single().GetParameters(), parameter => parameter.ParameterType == typeof(UserContextData));
            Assert.All(
                typeof(IWorshipSettingRepository).GetMethods().SelectMany(method => method.GetParameters()),
                parameter => Assert.False(parameter.Name is "parishId" or "userId" or "createdBy" or "updatedBy"));
        }

        /// <summary>MapRefusal maps every refused outcome to its status and message.</summary>
        /// <param name="status">The procedure outcome.</param>
        /// <param name="code">The expected status code.</param>
        /// <param name="message">The expected message.</param>
        [Theory]
        [MemberData(nameof(Refusals))]
        public void MapRefusal_EveryRefusal_MapsToItsStatusAndMessage(WorshipPlannerSaveStatus status, int code, string message)
        {
            var (statusCode, statusMessage) = WorshipSettingService.MapRefusal(status);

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
            var (statusCode, statusMessage) = WorshipSettingService.MapRefusal(status);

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
