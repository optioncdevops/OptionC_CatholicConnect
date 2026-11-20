namespace CatholicConnect.Event.Application.Tests.Services.Attendee
{
    /// <summary>
    /// Tests for <see cref="AttendeeService"/>: the list, the detail and the blank add form, the import template, staff add, update and delete with every procedure
    /// code, the import (file failures, row errors, capacity, success with the counts), the unauthenticated refusals and the exception paths.
    /// </summary>
    public class AttendeeServiceTests
    {
        private readonly FakeAttendeeRepository _repository = new();
        private readonly FakeAttendeeImportService _import = new();

        private AttendeeService Service(UserContextData? user = null)
        {
            return new AttendeeService(_repository, _import, user ?? TestUsers.SignedIn(), NullLogger<AttendeeService>.Instance);
        }

        private static AttendeeImportDTO Upload()
        {
            byte[] bytes = [0x50, 0x4B, 0x03, 0x04];
            return new AttendeeImportDTO { File = new FormFile(new MemoryStream(bytes), 0, bytes.Length, "file", "a.xlsx") };
        }

        [Fact]
        public async Task GetAttendeeListAsync_EventOfTheParish_ReturnsThePage()
        {
            var query = new AttendeeQueryDTO { EventId = 5 };

            var result = await Service().GetAttendeeListAsync(query);

            Assert.Equal((ErrorCodes.Success, ErrorMessages.DataRetrievedSuccessfully), (result.StatusCode, result.StatusMessage));
            Assert.Same(_repository.Page, result.ResultData);
            Assert.Same(query, _repository.ReceivedArgument);
        }

        [Fact]
        public async Task GetAttendeeListAsync_NotOfTheParishNoUserOrException_AnswersNotFoundUnAuthorizedOrInternalServerError()
        {
            var anonymous = await Service(TestUsers.Anonymous()).GetAttendeeListAsync(new AttendeeQueryDTO { EventId = 5 });
            Assert.Empty(_repository.CallNames);
            _repository.Page = null;
            var missing = await Service().GetAttendeeListAsync(new AttendeeQueryDTO { EventId = 5 });
            _repository.Throws = true;
            var failed = await Service().GetAttendeeListAsync(new AttendeeQueryDTO { EventId = 5 });

            Assert.Equal((ErrorCodes.UnAuthorized, ErrorMessages.UnAuthorized), (anonymous.StatusCode, anonymous.StatusMessage));
            Assert.Equal((ErrorCodes.NotFound, ErrorMessages.NoRecordFound), (missing.StatusCode, missing.StatusMessage));
            Assert.Equal((ErrorCodes.InternalServerError, ErrorMessages.InternalServerError), (failed.StatusCode, failed.StatusMessage));
        }

        [Fact]
        public async Task GetAttendeeByIdAsync_Attendee_ReturnsTheDetail()
        {
            var result = await Service().GetAttendeeByIdAsync(5, 41);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Same(_repository.Detail, result.ResultData);
            Assert.Equal((5, 41), (_repository.ReceivedEventId, _repository.ReceivedId));
        }

        [Fact]
        public async Task GetAttendeeByIdAsync_IdZero_ReturnsTheBlankForm()
        {
            _repository.Detail = new AttendeeDetailResult { EventName = "Feast" };

            var result = await Service().GetAttendeeByIdAsync(5, 0);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Same(_repository.Detail, result.ResultData);
        }

        [Theory]
        [InlineData(0, 41)]
        [InlineData(-1, 41)]
        [InlineData(5, -1)]
        public async Task GetAttendeeByIdAsync_IdBelowTheLimit_AnswersBadRequest(int eventId, int id)
        {
            _repository.Detail = new AttendeeDetailResult { EventName = "Feast" };

            var result = await Service().GetAttendeeByIdAsync(eventId, id);

            Assert.Equal((ErrorCodes.BadRequest, ErrorMessages.BadRequest), (result.StatusCode, result.StatusMessage));
            Assert.Null(result.ResultData);
        }

        [Fact]
        public async Task GetAttendeeByIdAsync_AttendeeNotOfTheEventOrNoEvent_AnswersNotFound()
        {
            _repository.Detail = new AttendeeDetailResult { EventName = "Feast" };
            var notOfEvent = await Service().GetAttendeeByIdAsync(5, 41);
            _repository.Detail = null;
            var noEvent = await Service().GetAttendeeByIdAsync(5, 0);
            _repository.Throws = true;
            var failed = await Service().GetAttendeeByIdAsync(5, 41);

            Assert.Equal((ErrorCodes.NotFound, ErrorMessages.NoRecordFound), (notOfEvent.StatusCode, notOfEvent.StatusMessage));
            Assert.Null(notOfEvent.ResultData);
            Assert.Equal(ErrorCodes.NotFound, noEvent.StatusCode);
            Assert.Equal(ErrorCodes.InternalServerError, failed.StatusCode);
        }

        [Fact]
        public async Task GetImportTemplateAsync_Event_ReturnsTheWorkbookFile()
        {
            var result = await Service().GetImportTemplateAsync(5);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            var file = Assert.IsType<FileDownloadResult>(result.ResultData);
            Assert.Equal(AttendeeLimits.XlsxContentType, file.ContentType);
            Assert.Equal(AttendeeLimits.ImportTemplateFileName, file.FileName);
            Assert.Equal([0x50, 0x4B], file.Content);
            Assert.Equal([nameof(IAttendeeImportService.BuildTemplate)], _import.CallNames);
        }

        [Fact]
        public async Task GetImportTemplateAsync_NoEventNoUserOrException_AnswersNotFoundUnAuthorizedOrInternalServerError()
        {
            var anonymous = await Service(TestUsers.Anonymous()).GetImportTemplateAsync(5);
            _repository.Template = null;
            var missing = await Service().GetImportTemplateAsync(5);
            _repository.Throws = true;
            var failed = await Service().GetImportTemplateAsync(5);

            Assert.Equal(ErrorCodes.UnAuthorized, anonymous.StatusCode);
            Assert.Equal((ErrorCodes.NotFound, ErrorMessages.NoRecordFound), (missing.StatusCode, missing.StatusMessage));
            Assert.Equal(ErrorCodes.InternalServerError, failed.StatusCode);
            Assert.Empty(_import.CallNames);
        }

        [Fact]
        public async Task AddAttendeeAsync_Saved_AnswersCreatedWithTheNewId()
        {
            _repository.SaveResult = 41;
            var input = new AttendeeDTO { TicketId = 7, FirstName = "Mary", LastName = "Jones" };

            var result = await Service().AddAttendeeAsync(5, input);

            Assert.Equal((ErrorCodes.Created, ErrorMessages.SavedSuccessfully), (result.StatusCode, result.StatusMessage));
            Assert.Equal(41, result.ResultData);
            Assert.Same(input, _repository.ReceivedArgument);
            Assert.Equal(5, _repository.ReceivedEventId);
        }

        [Theory]
        [InlineData(0, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(-6, ErrorCodes.Conflict, EventMessages.EventCompleted)]
        [InlineData(-16, ErrorCodes.UnprocessableEntity, EventMessages.AttendeeTicketInvalid)]
        [InlineData(-17, ErrorCodes.UnprocessableEntity, EventMessages.AttendeeSoldOut)]
        [InlineData(-18, ErrorCodes.UnprocessableEntity, EventMessages.AnswerMissing)]
        [InlineData(-19, ErrorCodes.UnprocessableEntity, EventMessages.AnswerInvalid)]
        [InlineData(-99, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        public async Task AddAttendeeAsync_ProcedureRefuses_AnswersItsStatusAndMessage(int code, long status, string message)
        {
            _repository.SaveResult = code;

            var result = await Service().AddAttendeeAsync(5, new AttendeeDTO());

            Assert.Equal((status, message), (result.StatusCode, result.StatusMessage));
            Assert.Null(result.ResultData);
        }

        [Fact]
        public async Task AddAttendeeAsync_NoUserOrException_AnswersUnAuthorizedOrInternalServerError()
        {
            var anonymous = await Service(TestUsers.Anonymous()).AddAttendeeAsync(5, new AttendeeDTO());
            Assert.Empty(_repository.CallNames);
            _repository.Throws = true;
            var failed = await Service().AddAttendeeAsync(5, new AttendeeDTO());

            Assert.Equal(ErrorCodes.UnAuthorized, anonymous.StatusCode);
            Assert.Equal((ErrorCodes.InternalServerError, ErrorMessages.InternalServerError), (failed.StatusCode, failed.StatusMessage));
        }

        [Theory]
        [InlineData(1, ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully)]
        [InlineData(0, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(-6, ErrorCodes.Conflict, EventMessages.EventCompleted)]
        [InlineData(-18, ErrorCodes.UnprocessableEntity, EventMessages.AnswerMissing)]
        [InlineData(-19, ErrorCodes.UnprocessableEntity, EventMessages.AnswerInvalid)]
        [InlineData(-14, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        public async Task UpdateAttendeeAsync_ProcedureOutcome_AnswersItsStatusAndMessage(int code, long status, string message)
        {
            _repository.SaveResult = code;
            var input = new AttendeeBaseDTO { FirstName = "Mary", LastName = "Jones" };

            var result = await Service().UpdateAttendeeAsync(5, 41, input);

            Assert.Equal((status, message), (result.StatusCode, result.StatusMessage));
            Assert.Equal((5, 41), (_repository.ReceivedEventId, _repository.ReceivedId));
            Assert.Same(input, _repository.ReceivedArgument);
        }

        [Fact]
        public async Task UpdateAttendeeAsync_NoUserOrException_AnswersUnAuthorizedOrInternalServerError()
        {
            var anonymous = await Service(TestUsers.Anonymous()).UpdateAttendeeAsync(5, 41, new AttendeeBaseDTO());
            _repository.Throws = true;
            var failed = await Service().UpdateAttendeeAsync(5, 41, new AttendeeBaseDTO());

            Assert.Equal(ErrorCodes.UnAuthorized, anonymous.StatusCode);
            Assert.Equal(ErrorCodes.InternalServerError, failed.StatusCode);
        }

        [Theory]
        [InlineData(1, ErrorCodes.Success, ErrorMessages.DeleteSuccess)]
        [InlineData(0, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(-6, ErrorCodes.Conflict, EventMessages.EventCompleted)]
        [InlineData(-14, ErrorCodes.Conflict, EventMessages.AttendeeParticipantBooking)]
        [InlineData(-15, ErrorCodes.Conflict, EventMessages.AttendeeCheckedInDelete)]
        [InlineData(-17, ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed)]
        public async Task DeleteAttendeeAsync_ProcedureOutcome_AnswersItsStatusAndMessage(int code, long status, string message)
        {
            _repository.SaveResult = code;

            var result = await Service().DeleteAttendeeAsync(5, 41);

            Assert.Equal((status, message), (result.StatusCode, result.StatusMessage));
            Assert.Equal((5, 41), (_repository.ReceivedEventId, _repository.ReceivedId));
        }

        [Fact]
        public async Task DeleteAttendeeAsync_NoUserOrException_AnswersUnAuthorizedOrInternalServerError()
        {
            var anonymous = await Service(TestUsers.Anonymous()).DeleteAttendeeAsync(5, 41);
            _repository.Throws = true;
            var failed = await Service().DeleteAttendeeAsync(5, 41);

            Assert.Equal(ErrorCodes.UnAuthorized, anonymous.StatusCode);
            Assert.Equal(ErrorCodes.InternalServerError, failed.StatusCode);
        }

        [Fact]
        public async Task ImportAttendeesAsync_ValidFile_ImportsTheRowsAndAnswersTheCounts()
        {
            var result = await Service().ImportAttendeesAsync(5, Upload());

            Assert.Equal((ErrorCodes.Created, EventMessages.AttendeeImported), (result.StatusCode, result.StatusMessage));
            var counts = Assert.IsType<AttendeeImportResult>(result.ResultData);
            Assert.Equal((2, 1), (counts.ImportedCount, counts.DuplicateEmailCount));
            Assert.Equal([nameof(IAttendeeRepository.GetImportTemplateAsync), nameof(IAttendeeRepository.ImportAttendeesAsync)], _repository.CallNames);
            Assert.Equal(_import.Plan.RowsJson, _repository.ReceivedArgument);
            Assert.Equal([0x50, 0x4B, 0x03, 0x04], _import.ParsedBytes);
        }

        [Fact]
        public async Task ImportAttendeesAsync_RowErrors_AnswersUnprocessableWithTheRowsAndWritesNothing()
        {
            _import.Plan = new AttendeeImportPlan { RowCount = 2, Errors = [new AttendeeImportRowResult { Row = 3, Message = EventMessages.ImportTicketUnknown }] };

            var result = await Service().ImportAttendeesAsync(5, Upload());

            Assert.Equal((ErrorCodes.UnprocessableEntity, EventMessages.ImportRowErrors), (result.StatusCode, result.StatusMessage));
            Assert.Same(_import.Plan.Errors, result.ResultData);
            Assert.DoesNotContain(nameof(IAttendeeRepository.ImportAttendeesAsync), _repository.CallNames);
        }

        [Fact]
        public async Task ImportAttendeesAsync_FileFailure_AnswersUnprocessableWithItsMessageAndAnEmptyList()
        {
            _import.Plan = new AttendeeImportPlan { FailureMessage = EventMessages.ImportColumnsMismatch };

            var result = await Service().ImportAttendeesAsync(5, Upload());

            Assert.Equal((ErrorCodes.UnprocessableEntity, EventMessages.ImportColumnsMismatch), (result.StatusCode, result.StatusMessage));
            Assert.Empty(Assert.IsType<List<AttendeeImportRowResult>>(result.ResultData));
            Assert.DoesNotContain(nameof(IAttendeeRepository.ImportAttendeesAsync), _repository.CallNames);
        }

        [Fact]
        public async Task ImportAttendeesAsync_CompletedEventOrNoEvent_AnswersConflictOrNotFoundWithoutParsing()
        {
            _repository.Template = new AttendeeImportTemplateResult { IsCompleted = true };
            var completed = await Service().ImportAttendeesAsync(5, Upload());
            _repository.Template = null;
            var missing = await Service().ImportAttendeesAsync(5, Upload());

            Assert.Equal((ErrorCodes.Conflict, EventMessages.EventCompleted), (completed.StatusCode, completed.StatusMessage));
            Assert.Equal((ErrorCodes.NotFound, ErrorMessages.NoRecordFound), (missing.StatusCode, missing.StatusMessage));
            Assert.Empty(_import.CallNames);
        }

        [Fact]
        public async Task ImportAttendeesAsync_NoFile_AnswersBadRequest()
        {
            var result = await Service().ImportAttendeesAsync(5, new AttendeeImportDTO());

            Assert.Equal((ErrorCodes.BadRequest, EventMessages.ImportFileRequired), (result.StatusCode, result.StatusMessage));
            Assert.Empty(_repository.CallNames);
        }

        [Theory]
        [InlineData(-17, ErrorCodes.UnprocessableEntity, EventMessages.AttendeeSoldOut)]
        [InlineData(-6, ErrorCodes.Conflict, EventMessages.EventCompleted)]
        [InlineData(0, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(-18, ErrorCodes.UnprocessableEntity, EventMessages.AnswerMissing)]
        [InlineData(-19, ErrorCodes.UnprocessableEntity, EventMessages.AnswerInvalid)]
        public async Task ImportAttendeesAsync_ProcedureRefuses_AnswersItsStatusAndMessage(int code, long status, string message)
        {
            _repository.Import = new AttendeeImportOutcomeResult { Result = code };

            var result = await Service().ImportAttendeesAsync(5, Upload());

            Assert.Equal((status, message), (result.StatusCode, result.StatusMessage));
            Assert.Null(result.ResultData);
        }

        [Fact]
        public async Task ImportAttendeesAsync_ProcedureRowErrors_AnswersTheRowsOfTheProcedure()
        {
            _repository.Import = new AttendeeImportOutcomeResult { Result = -22, Errors = [new AttendeeImportRowResult { Row = 4, Message = EventMessages.ImportAnswerInvalid }] };

            var result = await Service().ImportAttendeesAsync(5, Upload());

            Assert.Equal((ErrorCodes.UnprocessableEntity, EventMessages.ImportRowErrors), (result.StatusCode, result.StatusMessage));
            Assert.Same(_repository.Import.Errors, result.ResultData);
        }

        [Fact]
        public async Task ImportAttendeesAsync_NoUserOrException_AnswersUnAuthorizedOrInternalServerError()
        {
            var anonymous = await Service(TestUsers.Anonymous()).ImportAttendeesAsync(5, Upload());
            Assert.Empty(_repository.CallNames);
            _repository.Throws = true;
            var failed = await Service().ImportAttendeesAsync(5, Upload());

            Assert.Equal(ErrorCodes.UnAuthorized, anonymous.StatusCode);
            Assert.Equal((ErrorCodes.InternalServerError, ErrorMessages.InternalServerError), (failed.StatusCode, failed.StatusMessage));
        }
    }
}
