namespace CatholicConnect.Parish.Application.Tests.Services.ParishCalendar
{
    /// <summary>
    /// Tests for <see cref="ParishCalendarService"/>: every method's success, not found, business refusals (inactive or activity category 422, location conflict 409),
    /// the unauthenticated refusal without a database call, and the logged exception path with its template.
    /// </summary>
    public class ParishCalendarServiceTests
    {
        private readonly FakeParishCalendarRepository _repository = new();
        private readonly RecordingLogger<ParishCalendarService> _logger = new();

        /// <summary>Gets the refused outcomes of an add or update with their status code and message.</summary>
        public static TheoryData<int, int, string> Refusals { get; } = new()
        {
            { (int)CalendarItemSaveStatus.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound },
            { (int)CalendarItemSaveStatus.CategoryInactive, ErrorCodes.UnprocessableEntity, ParishMessages.CalendarItemCategoryInvalid },
            { (int)CalendarItemSaveStatus.ActivityCategory, ErrorCodes.UnprocessableEntity, ParishMessages.CalendarItemActivityCategory },
            { (int)CalendarItemSaveStatus.Conflict, ErrorCodes.Conflict, ParishMessages.CalendarItemConflict },
            { -77, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed }
        };

        /// <summary>Creates the service over the fakes.</summary>
        /// <param name="user">The user, or null for the signed-in test user.</param>
        /// <returns>The service.</returns>
        private ParishCalendarService Service(UserContextData? user = null)
        {
            return new ParishCalendarService(_repository, user ?? TestUsers.SignedIn(), _logger);
        }

        /// <summary>The calendar read passes the query on and answers the entries.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetCalendarAsync_Range_ReturnsSuccessAndTheEntries()
        {
            var query = new ParishCalendarQueryDTO { FromDate = new DateTime(2026, 11, 29), ToDate = new DateTime(2027, 1, 9) };

            var result = await Service().GetCalendarAsync(query);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Entries, result.ResultData);
            Assert.Same(query, _repository.ReceivedArgument);
        }

        /// <summary>The categories read answers the categories.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetCategoriesAsync_ReturnsSuccessAndTheCategories()
        {
            var result = await Service().GetCategoriesAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Categories, result.ResultData);
        }

        /// <summary>An item of the parish is answered.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetCalendarItemAsync_Found_ReturnsSuccess()
        {
            var result = await Service().GetCalendarItemAsync(3);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Same(_repository.Item, result.ResultData);
            Assert.Equal(3, _repository.ReceivedArgument);
        }

        /// <summary>An unknown item is not found; a non-positive id is not found without a database call.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetCalendarItemAsync_Missing_ReturnsNotFound()
        {
            _repository.Item = null;

            var missing = await Service().GetCalendarItemAsync(3);
            var zero = await Service().GetCalendarItemAsync(0);

            Assert.Equal(ErrorCodes.NotFound, missing.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, missing.StatusMessage);
            Assert.Equal(ErrorCodes.NotFound, zero.StatusCode);
            Assert.Equal([nameof(IParishCalendarRepository.GetByIdAsync)], _repository.Calls);
        }

        /// <summary>An add answers Created with the new id.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task AddCalendarItemAsync_Saved_ReturnsCreatedAndTheId()
        {
            _repository.SaveResult = 42;
            var input = new CalendarItemDTO { CategoryId = 2, Title = "Bible Study" };

            var result = await Service().AddCalendarItemAsync(input);

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(ErrorMessages.SavedSuccessfully, result.StatusMessage);
            Assert.Equal(42, result.ResultData);
            Assert.Same(input, _repository.ReceivedArgument);
        }

        /// <summary>A refused add answers the mapped status and message.</summary>
        /// <param name="outcome">The procedure outcome.</param>
        /// <param name="code">The expected status code.</param>
        /// <param name="message">The expected message.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(Refusals))]
        public async Task AddCalendarItemAsync_Refused_ReturnsTheMappedStatus(int outcome, int code, string message)
        {
            _repository.SaveResult = outcome;

            var result = await Service().AddCalendarItemAsync(new CalendarItemDTO());

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        /// <summary>An update answers Updated Successfully.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task UpdateCalendarItemAsync_Saved_ReturnsSuccess()
        {
            var result = await Service().UpdateCalendarItemAsync(new CalendarItemUpdateDTO { Id = 3 });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.UpdatedSuccessfully, result.StatusMessage);
        }

        /// <summary>A refused update answers the mapped status and message.</summary>
        /// <param name="outcome">The procedure outcome.</param>
        /// <param name="code">The expected status code.</param>
        /// <param name="message">The expected message.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(Refusals))]
        public async Task UpdateCalendarItemAsync_Refused_ReturnsTheMappedStatus(int outcome, int code, string message)
        {
            _repository.SaveResult = outcome;

            var result = await Service().UpdateCalendarItemAsync(new CalendarItemUpdateDTO { Id = 3 });

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
        }

        /// <summary>A delete answers Deleted Successfully; a missing item or a non-positive id is not found.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task DeleteCalendarItemAsync_AnswersByOutcome()
        {
            var deleted = await Service().DeleteCalendarItemAsync(3);
            _repository.SaveResult = 0;
            var missing = await Service().DeleteCalendarItemAsync(3);
            var zero = await Service().DeleteCalendarItemAsync(0);

            Assert.Equal(ErrorCodes.Success, deleted.StatusCode);
            Assert.Equal(ErrorMessages.DeleteSuccess, deleted.StatusMessage);
            Assert.Equal(ErrorCodes.NotFound, missing.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, missing.StatusMessage);
            Assert.Equal(ErrorCodes.NotFound, zero.StatusCode);
            Assert.Equal(2, _repository.Calls.Count);
        }

        /// <summary>Every method refuses a request without a user, without a database call.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task AllMethods_NoUser_ReturnUnAuthorizedWithoutReading()
        {
            var service = Service(TestUsers.Anonymous());

            ResultArgs[] results =
            [
                await service.GetCalendarAsync(new ParishCalendarQueryDTO()),
                await service.GetCategoriesAsync(),
                await service.GetCalendarItemAsync(3),
                await service.AddCalendarItemAsync(new CalendarItemDTO()),
                await service.UpdateCalendarItemAsync(new CalendarItemUpdateDTO()),
                await service.DeleteCalendarItemAsync(3)
            ];

            Assert.All(results, result => Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode));
            Assert.All(results, result => Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage));
            Assert.Empty(_repository.Calls);
        }

        /// <summary>Every method answers InternalServerError when the repository throws, and logs the error with its template.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task AllMethods_RepositoryThrows_ReturnInternalServerErrorAndLog()
        {
            _repository.Throws = true;
            var service = Service();

            ResultArgs[] results =
            [
                await service.GetCalendarAsync(new ParishCalendarQueryDTO()),
                await service.GetCategoriesAsync(),
                await service.GetCalendarItemAsync(3),
                await service.AddCalendarItemAsync(new CalendarItemDTO()),
                await service.UpdateCalendarItemAsync(new CalendarItemUpdateDTO()),
                await service.DeleteCalendarItemAsync(3)
            ];

            Assert.All(results, result => Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode));
            Assert.All(results, result => Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage));
            Assert.Equal(
                [ParishLogMessages.GetParishCalendarFailed, ParishLogMessages.GetParishCalendarFailed, ParishLogMessages.GetParishCalendarFailed,
                 ParishLogMessages.SaveCalendarItemFailed, ParishLogMessages.SaveCalendarItemFailed, ParishLogMessages.DeleteCalendarItemFailed],
                _logger.Entries.Select(entry => entry.Template));
            Assert.All(_logger.Entries, entry => Assert.Equal(LogLevel.Error, entry.Level));
        }

        /// <summary>A null argument is refused without a database call.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task NullArguments_Throw()
        {
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().GetCalendarAsync(null!));
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().AddCalendarItemAsync(null!));
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().UpdateCalendarItemAsync(null!));
            Assert.Empty(_repository.Calls);
        }
    }
}
