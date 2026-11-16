namespace CatholicConnect.Parish.Application.Tests.Services.ParishProgram
{
    /// <summary>
    /// Tests for <see cref="ParishProgramService"/>: the reads (found, not found, an id 0 without a database call), the writes with the new id or the done
    /// outcome, every outcome of MapRefusal, the unauthenticated refusal, the exception paths and the null inputs.
    /// </summary>
    public class ParishProgramServiceTests
    {
        private readonly FakeParishProgramRepository _repository = new();

        private ParishProgramService Service(UserContextData? user = null)
        {
            return new ParishProgramService(_repository, user ?? TestUsers.SignedIn(), NullLogger<ParishProgramService>.Instance);
        }

        [Fact]
        public async Task GetProgramsAsync_Page_ReturnsSuccessAndPassesTheQuery()
        {
            var query = new ParishProgramQueryDTO { Search = "Yo" };

            var result = await Service().GetProgramsAsync(query);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Page, result.ResultData);
            Assert.Same(query, _repository.ReceivedArgument);
        }

        [Fact]
        public async Task GetProgramAsync_FoundAndNotFound_ReturnTheirStatus()
        {
            var found = await Service().GetProgramAsync(3);
            _repository.Program = null;
            var missing = await Service().GetProgramAsync(3);

            Assert.Equal(ErrorCodes.Success, found.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, found.StatusMessage);
            Assert.NotNull(found.ResultData);
            Assert.Equal(ErrorCodes.NotFound, missing.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, missing.StatusMessage);
            Assert.Equal(3, _repository.ReceivedArgument);
        }

        [Fact]
        public async Task GetProgramAndDelete_IdZero_ReturnNotFoundWithoutReading()
        {
            var program = await Service().GetProgramAsync(0);
            var deleted = await Service().DeleteProgramAsync(0);

            Assert.Equal(ErrorCodes.NotFound, program.StatusCode);
            Assert.Equal(ErrorCodes.NotFound, deleted.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, deleted.StatusMessage);
            Assert.Empty(_repository.Calls);
        }

        [Fact]
        public async Task AddProgramAsync_Saved_ReturnsCreatedWithTheId()
        {
            _repository.Outcome = new ParishProgramSaveResult { Result = 12 };
            var input = new ParishProgramDTO { Name = "Youth Camp" };

            var result = await Service().AddProgramAsync(input);

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(ErrorMessages.SavedSuccessfully, result.StatusMessage);
            Assert.Equal(12, result.ResultData);
            Assert.Same(input, _repository.ReceivedArgument);
        }

        [Theory]
        [InlineData(ParishProgramSaveStatus.Exists, ErrorCodes.Conflict, ParishMessages.ProgramNameExists)]
        [InlineData(ParishProgramSaveStatus.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        public async Task AddProgramAsync_Refused_ReturnsTheStatusAndMessage(ParishProgramSaveStatus status, int code, string message)
        {
            _repository.Outcome = new ParishProgramSaveResult { Result = (int)status };

            var result = await Service().AddProgramAsync(new ParishProgramDTO());

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        [Theory]
        [InlineData(ParishProgramSaveStatus.Done, ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully)]
        [InlineData(ParishProgramSaveStatus.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(ParishProgramSaveStatus.Exists, ErrorCodes.Conflict, ParishMessages.ProgramNameExists)]
        public async Task UpdateProgramAsync_Outcome_ReturnsTheStatusAndMessage(ParishProgramSaveStatus status, int code, string message)
        {
            _repository.Outcome = new ParishProgramSaveResult { Result = (int)status };
            var input = new ParishProgramUpdateDTO { Id = 3 };

            var result = await Service().UpdateProgramAsync(input);

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Same(input, _repository.ReceivedArgument);
        }

        [Theory]
        [InlineData(ParishProgramSaveStatus.Done, ErrorCodes.Success, ErrorMessages.DeleteSuccess)]
        [InlineData(ParishProgramSaveStatus.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        public async Task DeleteProgramAsync_Outcome_ReturnsTheStatusAndMessage(ParishProgramSaveStatus status, int code, string message)
        {
            _repository.Outcome = new ParishProgramSaveResult { Result = (int)status };

            var result = await Service().DeleteProgramAsync(3);

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Equal(3, _repository.ReceivedArgument);
        }

        [Fact]
        public async Task EveryMethod_NoUser_ReturnsUnAuthorizedWithoutReading()
        {
            var service = Service(TestUsers.Anonymous());

            ResultArgs[] results =
            [
                await service.GetProgramsAsync(new ParishProgramQueryDTO()), await service.GetProgramAsync(3), await service.AddProgramAsync(new ParishProgramDTO()),
                await service.UpdateProgramAsync(new ParishProgramUpdateDTO()), await service.DeleteProgramAsync(3)
            ];

            Assert.All(results, result => Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode));
            Assert.All(results, result => Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage));
            Assert.Empty(_repository.Calls);
        }

        [Fact]
        public async Task EveryMethod_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;
            var service = Service();

            ResultArgs[] results =
            [
                await service.GetProgramsAsync(new ParishProgramQueryDTO()), await service.GetProgramAsync(3), await service.AddProgramAsync(new ParishProgramDTO()),
                await service.UpdateProgramAsync(new ParishProgramUpdateDTO()), await service.DeleteProgramAsync(3)
            ];

            Assert.All(results, result => Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode));
            Assert.All(results, result => Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage));
        }

        [Fact]
        public async Task Methods_NullInput_Throw()
        {
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().GetProgramsAsync(null!));
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().AddProgramAsync(null!));
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().UpdateProgramAsync(null!));
        }

        [Theory]
        [InlineData(ParishProgramSaveStatus.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(ParishProgramSaveStatus.Exists, ErrorCodes.Conflict, ParishMessages.ProgramNameExists)]
        [InlineData(ParishProgramSaveStatus.Done, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        [InlineData((ParishProgramSaveStatus)(-50), ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        public void MapRefusal_EveryOutcome_MapsToItsStatusAndMessage(ParishProgramSaveStatus status, int code, string message)
        {
            var (statusCode, statusMessage) = ParishProgramService.MapRefusal(status);

            Assert.Equal(code, statusCode);
            Assert.Equal(message, statusMessage);
        }
    }
}
