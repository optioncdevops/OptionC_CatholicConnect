namespace CatholicConnect.Event.Application.Tests.Services.CheckIn
{
    /// <summary>
    /// Tests for <see cref="CheckInService"/>: the list, the check-in by code (trimmed) and by row and its undo with every procedure code (an attendee already checked in
    /// is answered with the attendee), the unauthenticated refusals and the exception paths.
    /// </summary>
    public class CheckInServiceTests
    {
        private readonly FakeAttendeeRepository _repository = new();

        private CheckInService Service(UserContextData? user = null)
        {
            return new CheckInService(_repository, user ?? TestUsers.SignedIn(), NullLogger<CheckInService>.Instance);
        }

        [Fact]
        public async Task GetCheckInListAsync_EventOfTheParish_ReturnsThePage()
        {
            var query = new AttendeeQueryDTO { EventId = 5, CheckedIn = false };

            var result = await Service().GetCheckInListAsync(query);

            Assert.Equal((ErrorCodes.Success, ErrorMessages.DataRetrievedSuccessfully), (result.StatusCode, result.StatusMessage));
            Assert.Same(_repository.Page, result.ResultData);
            Assert.Same(query, _repository.ReceivedArgument);
        }

        [Fact]
        public async Task GetCheckInListAsync_NotOfTheParishNoUserOrException_AnswersNotFoundUnAuthorizedOrInternalServerError()
        {
            var anonymous = await Service(TestUsers.Anonymous()).GetCheckInListAsync(new AttendeeQueryDTO { EventId = 5 });
            _repository.Page = null;
            var missing = await Service().GetCheckInListAsync(new AttendeeQueryDTO { EventId = 5 });
            _repository.Throws = true;
            var failed = await Service().GetCheckInListAsync(new AttendeeQueryDTO { EventId = 5 });

            Assert.Equal(ErrorCodes.UnAuthorized, anonymous.StatusCode);
            Assert.Equal((ErrorCodes.NotFound, ErrorMessages.NoRecordFound), (missing.StatusCode, missing.StatusMessage));
            Assert.Equal(ErrorCodes.InternalServerError, failed.StatusCode);
        }

        [Fact]
        public async Task CheckInAsync_Code_ChecksInByTheTrimmedCodeAndReturnsTheAttendee()
        {
            var result = await Service().CheckInAsync(5, new CheckInDTO { AttendeeCode = "  ATK3M9Q2W7XD " });

            Assert.Equal((ErrorCodes.Success, EventMessages.AttendeeCheckedIn), (result.StatusCode, result.StatusMessage));
            Assert.Same(_repository.CheckIn, result.ResultData);
            Assert.Equal("ATK3M9Q2W7XD", _repository.ReceivedArgument);
            Assert.Equal(5, _repository.ReceivedEventId);
        }

        [Fact]
        public async Task CheckInAsync_AlreadyCheckedIn_AnswersConflictWithTheAttendee()
        {
            _repository.CheckIn = new CheckInOutcomeResult { Result = -15, Id = 41, FirstName = "Mary" };

            var result = await Service().CheckInAsync(5, new CheckInDTO { AttendeeCode = "AT1" });

            Assert.Equal((ErrorCodes.Conflict, EventMessages.AttendeeAlreadyCheckedIn), (result.StatusCode, result.StatusMessage));
            Assert.Same(_repository.CheckIn, result.ResultData);
        }

        [Theory]
        [InlineData(0, ErrorCodes.NotFound, EventMessages.AttendeeCodeNotFound)]
        [InlineData(-6, ErrorCodes.Conflict, EventMessages.EventCompleted)]
        [InlineData(-21, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        public async Task CheckInAsync_ProcedureRefuses_AnswersItsStatusWithoutAnAttendee(int code, long status, string message)
        {
            _repository.CheckIn = new CheckInOutcomeResult { Result = code };

            var result = await Service().CheckInAsync(5, new CheckInDTO { AttendeeCode = "AT1" });

            Assert.Equal((status, message), (result.StatusCode, result.StatusMessage));
            Assert.Null(result.ResultData);
        }

        [Fact]
        public async Task CheckInAsync_NoUserOrException_AnswersUnAuthorizedOrInternalServerError()
        {
            var anonymous = await Service(TestUsers.Anonymous()).CheckInAsync(5, new CheckInDTO { AttendeeCode = "AT1" });
            Assert.Empty(_repository.CallNames);
            _repository.Throws = true;
            var failed = await Service().CheckInAsync(5, new CheckInDTO { AttendeeCode = "AT1" });

            Assert.Equal(ErrorCodes.UnAuthorized, anonymous.StatusCode);
            Assert.Equal((ErrorCodes.InternalServerError, ErrorMessages.InternalServerError), (failed.StatusCode, failed.StatusMessage));
        }

        [Theory]
        [InlineData(1, ErrorCodes.Success, EventMessages.AttendeeCheckedIn)]
        [InlineData(-15, ErrorCodes.Conflict, EventMessages.AttendeeAlreadyCheckedIn)]
        [InlineData(-6, ErrorCodes.Conflict, EventMessages.EventCompleted)]
        [InlineData(0, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        public async Task CheckInAttendeeAsync_ProcedureOutcome_AnswersItsStatusAndMessage(int code, long status, string message)
        {
            _repository.CheckIn = new CheckInOutcomeResult { Result = code, Id = code == 0 ? 0 : 41 };

            var result = await Service().CheckInAttendeeAsync(5, 41);

            Assert.Equal((status, message), (result.StatusCode, result.StatusMessage));
            Assert.Equal((5, 41), (_repository.ReceivedEventId, _repository.ReceivedId));
            Assert.Equal([nameof(IAttendeeRepository.CheckInByIdAsync)], _repository.CallNames);
        }

        [Theory]
        [InlineData(0, 41)]
        [InlineData(5, 0)]
        [InlineData(5, -3)]
        public async Task CheckInAndUndoAsync_IdBelowOne_AnswerBadRequest(int eventId, int id)
        {
            var checkedIn = await Service().CheckInAttendeeAsync(eventId, id);
            var undone = await Service().UndoCheckInAsync(eventId, id);

            Assert.Equal((ErrorCodes.BadRequest, ErrorMessages.BadRequest), (checkedIn.StatusCode, checkedIn.StatusMessage));
            Assert.Equal((ErrorCodes.BadRequest, ErrorMessages.BadRequest), (undone.StatusCode, undone.StatusMessage));
        }

        [Fact]
        public async Task CheckInAttendeeAsync_NoUserOrException_AnswersUnAuthorizedOrInternalServerError()
        {
            var anonymous = await Service(TestUsers.Anonymous()).CheckInAttendeeAsync(5, 41);
            _repository.Throws = true;
            var failed = await Service().CheckInAttendeeAsync(5, 41);

            Assert.Equal(ErrorCodes.UnAuthorized, anonymous.StatusCode);
            Assert.Equal(ErrorCodes.InternalServerError, failed.StatusCode);
        }

        [Theory]
        [InlineData(1, ErrorCodes.Success, EventMessages.AttendeeCheckInUndone)]
        [InlineData(-21, ErrorCodes.Conflict, EventMessages.AttendeeNotCheckedIn)]
        [InlineData(-6, ErrorCodes.Conflict, EventMessages.EventCompleted)]
        [InlineData(0, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(-15, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        public async Task UndoCheckInAsync_ProcedureOutcome_AnswersItsStatusAndMessage(int code, long status, string message)
        {
            _repository.CheckIn = new CheckInOutcomeResult { Result = code, Id = 41 };

            var result = await Service().UndoCheckInAsync(5, 41);

            Assert.Equal((status, message), (result.StatusCode, result.StatusMessage));
            Assert.Equal([nameof(IAttendeeRepository.UndoCheckInAsync)], _repository.CallNames);
        }

        [Fact]
        public async Task UndoCheckInAsync_NoUserOrException_AnswersUnAuthorizedOrInternalServerError()
        {
            var anonymous = await Service(TestUsers.Anonymous()).UndoCheckInAsync(5, 41);
            _repository.Throws = true;
            var failed = await Service().UndoCheckInAsync(5, 41);

            Assert.Equal(ErrorCodes.UnAuthorized, anonymous.StatusCode);
            Assert.Equal(ErrorCodes.InternalServerError, failed.StatusCode);
        }
    }
}
