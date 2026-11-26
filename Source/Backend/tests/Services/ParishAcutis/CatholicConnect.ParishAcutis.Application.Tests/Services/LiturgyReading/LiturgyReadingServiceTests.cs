namespace CatholicConnect.ParishAcutis.Application.Tests.Services.LiturgyReading
{
    /// <summary>
    /// Tests for <see cref="LiturgyReadingService"/>: every outcome of the grid, calendar, read, add, update and delete operations with its exact status code and message, the
    /// unauthenticated refusal and the exception path.
    /// </summary>
    public class LiturgyReadingServiceTests
    {
        private readonly FakeLiturgyReadingRepository _repository = new();

        private LiturgyReadingService Service(UserContextData? user = null)
        {
            return new LiturgyReadingService(_repository, user ?? TestUsers.SignedIn(), NullLogger<LiturgyReadingService>.Instance);
        }

        private static LiturgyReadingSaveResult Outcome(int result)
        {
            return new LiturgyReadingSaveResult { Result = result };
        }

        private static LiturgyReadingDTO Save()
        {
            return new LiturgyReadingDTO { LiturgyDate = new DateOnly(2027, 12, 25), LiturgyTitle = "Christmas Day", FirstReading = "Isaiah", Alleluia = "Alleluia", Gospel = "John" };
        }

        private static LiturgyReadingUpdateDTO Update()
        {
            return new LiturgyReadingUpdateDTO { Id = 3, LiturgyDate = new DateOnly(2027, 12, 25), LiturgyTitle = "Christmas Day", FirstReading = "Isaiah", Alleluia = "Alleluia", Gospel = "John" };
        }

        [Fact]
        public async Task GetReadingListAsync_Page_ReturnsSuccessWithThePage()
        {
            _repository.Page = new PagedResult<LiturgyReadingListResult> { Items = [new LiturgyReadingListResult { LiturgyId = 3, LiturgyTitle = "Christmas Day" }], TotalCount = 1 };
            var query = new LiturgyReadingQueryDTO { PageNumber = 2, PageSize = 5, Search = "Chr", SortBy = "title" };

            var result = await Service().GetReadingListAsync(query);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Page, result.ResultData);
            Assert.Same(query, _repository.ReceivedArgument);
        }

        [Fact]
        public async Task GetReadingListAsync_NoUser_ReturnsUnAuthorizedWithoutReadingData()
        {
            var result = await Service(TestUsers.Anonymous()).GetReadingListAsync(new LiturgyReadingQueryDTO());

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task GetReadingListAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetReadingListAsync(new LiturgyReadingQueryDTO());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task GetCalendarAsync_Events_ReturnsSuccessWithTheEvents()
        {
            _repository.Events = [new LiturgyReadingCalendarResult { LiturgyId = 3, LiturgyDate = new DateOnly(2027, 12, 25), LiturgyTitle = "Christmas Day" }];
            var query = new LiturgyCalendarQueryDTO { From = new DateOnly(2027, 12, 1), To = new DateOnly(2027, 12, 31) };

            var result = await Service().GetCalendarAsync(query);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Events, result.ResultData);
            Assert.Same(query, _repository.ReceivedArgument);
        }

        [Fact]
        public async Task GetCalendarAsync_WindowWithoutReadings_ReturnsSuccessWithAnEmptyList()
        {
            var result = await Service().GetCalendarAsync(new LiturgyCalendarQueryDTO { From = new DateOnly(2027, 1, 1), To = new DateOnly(2027, 1, 31) });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Empty(Assert.IsType<List<LiturgyReadingCalendarResult>>(result.ResultData));
        }

        [Fact]
        public async Task GetCalendarAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).GetCalendarAsync(new LiturgyCalendarQueryDTO());

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task GetCalendarAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetCalendarAsync(new LiturgyCalendarQueryDTO());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task GetReadingByIdAsync_Reading_ReturnsSuccessWithTheReading()
        {
            var result = await Service().GetReadingByIdAsync(3);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Reading, result.ResultData);
            Assert.Equal(3, _repository.ReceivedArgument);
        }

        [Fact]
        public async Task GetReadingByIdAsync_NoReading_ReturnsNotFound()
        {
            _repository.Reading = null;

            var result = await Service().GetReadingByIdAsync(99);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        [Fact]
        public async Task GetReadingByIdAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).GetReadingByIdAsync(3);

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task GetReadingByIdAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetReadingByIdAsync(3);

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task AddReadingAsync_NewDate_ReturnsCreatedWithTheNewId()
        {
            _repository.Outcome = Outcome(11);
            var input = Save();

            var result = await Service().AddReadingAsync(input);

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(ErrorMessages.SavedSuccessfully, result.StatusMessage);
            Assert.Equal(11, result.ResultData);
            Assert.Same(input, _repository.ReceivedArgument);
        }

        [Fact]
        public async Task AddReadingAsync_DateAlreadyHasAReading_ReturnsConflict()
        {
            _repository.Outcome = Outcome((int)LiturgyReadingSaveStatus.DateExists);

            var result = await Service().AddReadingAsync(Save());

            Assert.Equal(ErrorCodes.Conflict, result.StatusCode);
            Assert.Equal(ParishAcutisMessages.ReadingDateExists, result.StatusMessage);
            Assert.Equal("A Reading Already Exists For This Date.", result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        [Fact]
        public async Task AddReadingAsync_UnexpectedOutcome_ReturnsSaveFailed()
        {
            _repository.Outcome = Outcome((int)LiturgyReadingSaveStatus.NotFound);

            var result = await Service().AddReadingAsync(Save());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.SaveFailed, result.StatusMessage);
        }

        [Fact]
        public async Task AddReadingAsync_NoUser_ReturnsUnAuthorizedWithoutSaving()
        {
            var result = await Service(TestUsers.Anonymous()).AddReadingAsync(Save());

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task AddReadingAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().AddReadingAsync(Save());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task UpdateReadingAsync_Done_ReturnsSuccessWithUpdatedSuccessfully()
        {
            _repository.Outcome = Outcome((int)LiturgyReadingSaveStatus.Done);
            var input = Update();

            var result = await Service().UpdateReadingAsync(input);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.UpdatedSuccessfully, result.StatusMessage);
            Assert.Same(input, _repository.ReceivedArgument);
        }

        [Fact]
        public async Task UpdateReadingAsync_NoSuchReading_ReturnsNotFound()
        {
            _repository.Outcome = Outcome((int)LiturgyReadingSaveStatus.NotFound);

            var result = await Service().UpdateReadingAsync(Update());

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
        }

        [Fact]
        public async Task UpdateReadingAsync_AnotherReadingHasTheDate_ReturnsConflict()
        {
            _repository.Outcome = Outcome((int)LiturgyReadingSaveStatus.DateExists);

            var result = await Service().UpdateReadingAsync(Update());

            Assert.Equal(ErrorCodes.Conflict, result.StatusCode);
            Assert.Equal(ParishAcutisMessages.ReadingDateExists, result.StatusMessage);
        }

        [Fact]
        public async Task UpdateReadingAsync_UnexpectedOutcome_ReturnsSaveFailed()
        {
            _repository.Outcome = Outcome(42);

            var result = await Service().UpdateReadingAsync(Update());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.SaveFailed, result.StatusMessage);
        }

        [Fact]
        public async Task UpdateReadingAsync_NoUser_ReturnsUnAuthorizedWithoutSaving()
        {
            var result = await Service(TestUsers.Anonymous()).UpdateReadingAsync(Update());

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task UpdateReadingAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().UpdateReadingAsync(Update());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task DeleteReadingAsync_Done_ReturnsSuccessWithDeletedSuccessfully()
        {
            _repository.Outcome = Outcome((int)LiturgyReadingSaveStatus.Done);

            var result = await Service().DeleteReadingAsync(3);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DeleteSuccess, result.StatusMessage);
            Assert.Equal(3, _repository.ReceivedArgument);
        }

        [Fact]
        public async Task DeleteReadingAsync_NoSuchReading_ReturnsNotFound()
        {
            _repository.Outcome = Outcome((int)LiturgyReadingSaveStatus.NotFound);

            var result = await Service().DeleteReadingAsync(99);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
        }

        [Fact]
        public async Task DeleteReadingAsync_UnexpectedOutcome_ReturnsDeleteFailed()
        {
            _repository.Outcome = Outcome((int)LiturgyReadingSaveStatus.DateExists);

            var result = await Service().DeleteReadingAsync(3);

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.DeleteFailed, result.StatusMessage);
        }

        [Fact]
        public async Task DeleteReadingAsync_NoUser_ReturnsUnAuthorizedWithoutDeleting()
        {
            var result = await Service(TestUsers.Anonymous()).DeleteReadingAsync(3);

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task DeleteReadingAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().DeleteReadingAsync(3);

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task Methods_NullInput_ThrowArgumentNullException()
        {
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().GetReadingListAsync(null!));
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().GetCalendarAsync(null!));
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().AddReadingAsync(null!));
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().UpdateReadingAsync(null!));
        }
    }
}
