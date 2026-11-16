namespace CatholicConnect.Parish.Application.Tests.Services.DailyReading
{
    /// <summary>
    /// Tests for <see cref="DailyReadingService"/>: the reads (found, not found, a non-positive id without a database call), the add with the new id, the update
    /// and delete outcomes, every outcome of MapRefusal (the song-only outcomes CategoryInvalid and InUse are a failed save here), the unauthenticated refusal
    /// without a database call, the logged exception paths with their templates and the null inputs.
    /// </summary>
    public class DailyReadingServiceTests
    {
        private readonly FakeDailyReadingRepository _repository = new();
        private readonly RecordingLogger<DailyReadingService> _logger = new();

        /// <summary>Gets every outcome of the procedure with the status code and message MapRefusal gives it.</summary>
        public static TheoryData<WorshipContentSaveStatus, int, string> Refusals { get; } = new()
        {
            { WorshipContentSaveStatus.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound },
            { WorshipContentSaveStatus.Exists, ErrorCodes.Conflict, ParishMessages.DailyReadingTitleExists },
            { WorshipContentSaveStatus.CategoryInvalid, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed },
            { WorshipContentSaveStatus.InUse, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed }
        };

        /// <summary>Creates the service over the fakes.</summary>
        /// <param name="user">The user, or null for the signed-in test user.</param>
        /// <returns>The service.</returns>
        private DailyReadingService Service(UserContextData? user = null)
        {
            return new DailyReadingService(_repository, user ?? TestUsers.SignedIn(), _logger);
        }

        /// <summary>The templates of the entries written at one level, in order.</summary>
        /// <param name="level">The level.</param>
        /// <returns>The templates (an empty text for an entry without one).</returns>
        private string[] Logged(LogLevel level)
        {
            return [.. _logger.Entries.Where(entry => entry.Level == level).Select(entry => entry.Template ?? string.Empty)];
        }

        /// <summary>The list passes the query on and answers the page.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetReadingsAsync_Page_ReturnsSuccessAndPassesTheQuery()
        {
            var query = new DailyReadingQueryDTO { Search = "Ad" };

            var result = await Service().GetReadingsAsync(query);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Page, result.ResultData);
            Assert.Same(query, _repository.ReceivedArgument);
            Assert.Equal([nameof(IDailyReadingRepository.GetListAsync)], _repository.Calls);
        }

        /// <summary>The read answers the reading, or NotFound when it is not of the parish.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetReadingAsync_FoundAndNotFound_ReturnTheirStatus()
        {
            var reading = _repository.Reading;
            var found = await Service().GetReadingAsync(3);
            _repository.Reading = null;
            var missing = await Service().GetReadingAsync(3);

            Assert.Equal(ErrorCodes.Success, found.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, found.StatusMessage);
            Assert.Same(reading, found.ResultData);
            Assert.Equal(ErrorCodes.NotFound, missing.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, missing.StatusMessage);
            Assert.Null(missing.ResultData);
            Assert.Equal(3, _repository.ReceivedArgument);
            Assert.Equal([nameof(IDailyReadingRepository.GetByIdAsync), nameof(IDailyReadingRepository.GetByIdAsync)], _repository.Calls);
        }

        /// <summary>A non-positive id answers NotFound without a database call in the read and the delete.</summary>
        /// <param name="id">The identifier.</param>
        /// <returns>A task.</returns>
        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        public async Task GetAndDelete_NonPositiveId_ReturnNotFoundWithoutReading(int id)
        {
            var service = Service();

            ResultArgs[] results = [await service.GetReadingAsync(id), await service.DeleteReadingAsync(id)];

            Assert.All(results, result => Assert.Equal(ErrorCodes.NotFound, result.StatusCode));
            Assert.All(results, result => Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage));
            Assert.All(results, result => Assert.Null(result.ResultData));
            Assert.Empty(_repository.Calls);
            Assert.Empty(_logger.Entries);
        }

        /// <summary>A saved reading answers Created with the new identifier.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task AddReadingAsync_Saved_ReturnsCreatedWithTheId()
        {
            _repository.Outcome = new WorshipContentSaveResult { Result = 12 };
            var input = new DailyReadingDTO { Title = "Advent" };

            var result = await Service().AddReadingAsync(input);

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(ErrorMessages.SavedSuccessfully, result.StatusMessage);
            Assert.Equal(12, result.ResultData);
            Assert.Same(input, _repository.ReceivedArgument);
            Assert.Equal([nameof(IDailyReadingRepository.AddAsync)], _repository.Calls);
        }

        /// <summary>A refused add answers the status and message of MapRefusal, without an identifier.</summary>
        /// <param name="status">The procedure outcome.</param>
        /// <param name="code">The expected status code.</param>
        /// <param name="message">The expected message.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(Refusals))]
        public async Task AddReadingAsync_Refused_ReturnsTheStatusAndMessage(WorshipContentSaveStatus status, int code, string message)
        {
            _repository.Outcome = new WorshipContentSaveResult { Result = (int)status };

            var result = await Service().AddReadingAsync(new DailyReadingDTO());

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Null(result.ResultData);
            Assert.Empty(_logger.Entries);
        }

        /// <summary>A done update answers Success with "Updated Successfully.".</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task UpdateReadingAsync_Done_ReturnsUpdatedAndPassesTheForm()
        {
            var input = new DailyReadingUpdateDTO { Id = 3, Title = "Advent" };

            var result = await Service().UpdateReadingAsync(input);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.UpdatedSuccessfully, result.StatusMessage);
            Assert.Equal("Updated Successfully.", result.StatusMessage);
            Assert.Same(input, _repository.ReceivedArgument);
            Assert.Equal([nameof(IDailyReadingRepository.UpdateAsync)], _repository.Calls);
        }

        /// <summary>A refused update answers the status and message of MapRefusal.</summary>
        /// <param name="status">The procedure outcome.</param>
        /// <param name="code">The expected status code.</param>
        /// <param name="message">The expected message.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(Refusals))]
        public async Task UpdateReadingAsync_Refused_ReturnsTheStatusAndMessage(WorshipContentSaveStatus status, int code, string message)
        {
            _repository.Outcome = new WorshipContentSaveResult { Result = (int)status };

            var result = await Service().UpdateReadingAsync(new DailyReadingUpdateDTO { Id = 3 });

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
        }

        /// <summary>A done delete answers Success with "Deleted Successfully." and passes the identifier.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task DeleteReadingAsync_Done_ReturnsDeletedAndPassesTheId()
        {
            var result = await Service().DeleteReadingAsync(3);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DeleteSuccess, result.StatusMessage);
            Assert.Equal("Deleted Successfully.", result.StatusMessage);
            Assert.Equal(3, _repository.ReceivedArgument);
            Assert.Equal([nameof(IDailyReadingRepository.DeleteAsync)], _repository.Calls);
        }

        /// <summary>A refused delete answers the status and message of MapRefusal.</summary>
        /// <param name="status">The procedure outcome.</param>
        /// <param name="code">The expected status code.</param>
        /// <param name="message">The expected message.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(Refusals))]
        public async Task DeleteReadingAsync_Refused_ReturnsTheStatusAndMessage(WorshipContentSaveStatus status, int code, string message)
        {
            _repository.Outcome = new WorshipContentSaveResult { Result = (int)status };

            var result = await Service().DeleteReadingAsync(3);

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
        }

        /// <summary>Every method refuses a request without a user, without a database call.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task EveryMethod_NoUser_ReturnsUnAuthorizedWithoutReading()
        {
            var service = Service(TestUsers.Anonymous());

            ResultArgs[] results =
            [
                await service.GetReadingsAsync(new DailyReadingQueryDTO()), await service.GetReadingAsync(3), await service.AddReadingAsync(new DailyReadingDTO()),
                await service.UpdateReadingAsync(new DailyReadingUpdateDTO { Id = 3 }), await service.DeleteReadingAsync(3)
            ];

            Assert.All(results, result => Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode));
            Assert.All(results, result => Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage));
            Assert.All(results, result => Assert.Null(result.ResultData));
            Assert.Empty(_repository.Calls);
            Assert.Empty(_logger.Entries);
        }

        /// <summary>Every method answers InternalServerError when the repository throws, and logs the error with its template.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task EveryMethod_RepositoryThrows_ReturnsInternalServerErrorAndLogs()
        {
            _repository.Throws = true;
            var service = Service();

            ResultArgs[] results =
            [
                await service.GetReadingsAsync(new DailyReadingQueryDTO()), await service.GetReadingAsync(3), await service.AddReadingAsync(new DailyReadingDTO()),
                await service.UpdateReadingAsync(new DailyReadingUpdateDTO { Id = 3 }), await service.DeleteReadingAsync(3)
            ];

            Assert.All(results, result => Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode));
            Assert.All(results, result => Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage));
            Assert.All(results, result => Assert.Null(result.ResultData));
            Assert.Equal(
                [
                    ParishLogMessages.GetDailyReadingsFailed, ParishLogMessages.GetDailyReadingsFailed, ParishLogMessages.SaveDailyReadingFailed,
                    ParishLogMessages.SaveDailyReadingFailed, ParishLogMessages.DeleteDailyReadingFailed
                ],
                Logged(LogLevel.Error));
            Assert.All(_logger.Entries, entry => Assert.IsType<InvalidOperationException>(entry.Exception));
        }

        /// <summary>The methods that take a form or a query refuse a null one, without a database call.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Methods_NullInput_Throw()
        {
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().GetReadingsAsync(null!));
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().AddReadingAsync(null!));
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().UpdateReadingAsync(null!));
            Assert.Empty(_repository.Calls);
        }

        /// <summary>MapRefusal maps every refused outcome to its status and message.</summary>
        /// <param name="status">The procedure outcome.</param>
        /// <param name="code">The expected status code.</param>
        /// <param name="message">The expected message.</param>
        [Theory]
        [MemberData(nameof(Refusals))]
        public void MapRefusal_EveryRefusal_MapsToItsStatusAndMessage(WorshipContentSaveStatus status, int code, string message)
        {
            var (statusCode, statusMessage) = DailyReadingService.MapRefusal(status);

            Assert.Equal(code, statusCode);
            Assert.Equal(message, statusMessage);
        }

        /// <summary>MapRefusal answers a failed save for Done (not a refusal) and for an unknown outcome.</summary>
        /// <param name="status">The procedure outcome.</param>
        [Theory]
        [InlineData(WorshipContentSaveStatus.Done)]
        [InlineData((WorshipContentSaveStatus)(-50))]
        public void MapRefusal_DoneOrUnknown_IsAFailedSave(WorshipContentSaveStatus status)
        {
            var (statusCode, statusMessage) = DailyReadingService.MapRefusal(status);

            Assert.Equal(ErrorCodes.InternalServerError, statusCode);
            Assert.Equal(ErrorMessages.SaveFailed, statusMessage);
        }

        /// <summary>The title conflict message is the catalog text.</summary>
        [Fact]
        public void TitleExists_IsTheCatalogText()
        {
            Assert.Equal("A Reading With This Title Already Exists.", ParishMessages.DailyReadingTitleExists);
        }
    }
}
