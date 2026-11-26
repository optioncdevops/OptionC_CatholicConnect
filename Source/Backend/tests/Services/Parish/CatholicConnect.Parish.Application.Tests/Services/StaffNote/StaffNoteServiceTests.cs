namespace CatholicConnect.Parish.Application.Tests.Services.StaffNote
{
    /// <summary>
    /// Tests for <see cref="StaffNoteService"/>: every outcome of the list, the read, the add, the update and the delete with its exact status code and
    /// message, the unauthenticated refusal and the exception path.
    /// </summary>
    public class StaffNoteServiceTests
    {
        private readonly FakeStaffNoteRepository _repository = new();

        private StaffNoteService Service(UserContextData? user = null)
        {
            return new StaffNoteService(_repository, user ?? TestUsers.SignedIn(), NullLogger<StaffNoteService>.Instance);
        }

        private static StaffNoteSaveResult Outcome(StaffNoteStatus status)
        {
            return new StaffNoteSaveResult { Result = (int)status };
        }

        [Fact]
        public async Task GetNotesAsync_Notes_ReturnsSuccessAndPassesTheMember()
        {
            _repository.Notes = [new StaffNoteResult { Id = 2 }];

            var result = await Service().GetNotesAsync(5);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Notes, result.ResultData);
            Assert.Equal(5, _repository.ReceivedArgument);
        }

        [Fact]
        public async Task GetNotesAsync_NoUser_ReturnsUnAuthorizedWithoutReadingData()
        {
            var result = await Service(TestUsers.Anonymous()).GetNotesAsync(5);

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task GetNoteByIdAsync_Found_ReturnsSuccess()
        {
            _repository.Note = new StaffNoteResult { Id = 2 };

            var result = await Service().GetNoteByIdAsync(2);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Same(_repository.Note, result.ResultData);
        }

        [Fact]
        public async Task GetNoteByIdAsync_NotFound_ReturnsNotFound()
        {
            var result = await Service().GetNoteByIdAsync(99);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
        }

        [Fact]
        public async Task AddNoteAsync_NewRow_ReturnsCreatedWithTheNewId()
        {
            _repository.Outcome = new StaffNoteSaveResult { Result = 21 };
            var input = new StaffNoteDTO { StaffId = 5, Notes = "Visited." };

            var result = await Service().AddNoteAsync(input);

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(ErrorMessages.SavedSuccessfully, result.StatusMessage);
            Assert.Equal(21, result.ResultData);
            Assert.Same(input, _repository.ReceivedArgument);
        }

        [Theory]
        [InlineData(StaffNoteStatus.Duplicate, ErrorCodes.Conflict, ParishMessages.NoteDuplicate)]
        [InlineData(StaffNoteStatus.StaffInvalid, ErrorCodes.UnprocessableEntity, ParishMessages.StaffInvalid)]
        public async Task AddNoteAsync_Refused_ReturnsTheStatusAndMessage(StaffNoteStatus status, int code, string message)
        {
            _repository.Outcome = Outcome(status);

            var result = await Service().AddNoteAsync(new StaffNoteDTO { StaffId = 5, Notes = "Visited." });

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        [Theory]
        [InlineData(StaffNoteStatus.Done, ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully)]
        [InlineData(StaffNoteStatus.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(StaffNoteStatus.Duplicate, ErrorCodes.Conflict, ParishMessages.NoteDuplicate)]
        public async Task UpdateNoteAsync_Outcome_ReturnsTheStatusAndMessage(StaffNoteStatus status, int code, string message)
        {
            _repository.Outcome = Outcome(status);
            var input = new StaffNoteUpdateDTO { Id = 2, StaffId = 5, Notes = "Visited." };

            var result = await Service().UpdateNoteAsync(input);

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Same(input, _repository.ReceivedArgument);
        }

        [Theory]
        [InlineData(StaffNoteStatus.Done, ErrorCodes.Success, ErrorMessages.DeleteSuccess)]
        [InlineData(StaffNoteStatus.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        public async Task DeleteNoteAsync_Outcome_ReturnsTheStatusAndMessage(StaffNoteStatus status, int code, string message)
        {
            _repository.Outcome = Outcome(status);

            var result = await Service().DeleteNoteAsync(2);

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Equal(2, _repository.ReceivedArgument);
        }

        [Fact]
        public async Task DeleteNoteAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().DeleteNoteAsync(2);

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Fact]
        public async Task GetNotesAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetNotesAsync(5);

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task GetNoteByIdAsync_NoUser_ReturnsUnAuthorizedWithoutReadingData()
        {
            var result = await Service(TestUsers.Anonymous()).GetNoteByIdAsync(2);

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task GetNoteByIdAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetNoteByIdAsync(2);

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task AddNoteAsync_NoUser_ReturnsUnAuthorizedWithoutWriting()
        {
            var result = await Service(TestUsers.Anonymous()).AddNoteAsync(new StaffNoteDTO { StaffId = 5, Notes = "Visited." });

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task AddNoteAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().AddNoteAsync(new StaffNoteDTO { StaffId = 5, Notes = "Visited." });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task UpdateNoteAsync_NoUser_ReturnsUnAuthorizedWithoutWriting()
        {
            var result = await Service(TestUsers.Anonymous()).UpdateNoteAsync(new StaffNoteUpdateDTO { Id = 2, StaffId = 5, Notes = "Visited." });

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task UpdateNoteAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().UpdateNoteAsync(new StaffNoteUpdateDTO { Id = 2, StaffId = 5, Notes = "Visited." });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task DeleteNoteAsync_NoUser_ReturnsUnAuthorizedWithoutWriting()
        {
            var result = await Service(TestUsers.Anonymous()).DeleteNoteAsync(2);

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }
    }
}
