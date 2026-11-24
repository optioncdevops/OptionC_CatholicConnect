namespace CatholicConnect.Diocese.Application.Tests.Services.BishopMessage
{
    /// <summary>
    /// Tests of the version history of the Bishop's message in BishopMessageService: the change summary worked out from the real difference, the save outcomes, the history and version reads and the restore outcomes.
    /// </summary>
    public class BishopMessageHistoryServiceTests
    {
        private readonly FakeBishopMessageRepository _repository = new();

        /// <summary>Creates the service under test for a user.</summary>
        /// <param name="user">The user, or null for a signed-in one.</param>
        /// <returns>The service.</returns>
        private BishopMessageService Service(UserContextData? user = null)
        {
            return new BishopMessageService(_repository, user ?? TestUsers.SignedIn(), NullLogger<BishopMessageService>.Instance);
        }

        /// <summary>The very first message gets the "created" summary.</summary>
        /// <returns>The task.</returns>
        [Fact]
        public async Task SaveMessageAsync_FirstMessage_UsesTheCreatedSummary()
        {
            await Service().SaveMessageAsync(new BishopMessageDTO { Message = "<p>Peace be with you.</p>" });

            Assert.Equal(DioceseMessages.BishopMessageCreatedSummary, _repository.ReceivedSummary);
        }

        /// <summary>The summary counts the words that really were added and removed.</summary>
        /// <returns>The task.</returns>
        [Fact]
        public async Task SaveMessageAsync_EditedText_SummaryCountsAddedAndRemovedWords()
        {
            _repository.Message = new BishopMessageResult { Message = "<p>Peace be with you all.</p>", VersionNo = 1 };

            await Service().SaveMessageAsync(new BishopMessageDTO { Message = "<p>Peace be with you and your families today.</p>" });

            Assert.Equal("4 Words Added, 1 Words Removed", _repository.ReceivedSummary);
        }

        /// <summary>A change that only touches the tags is reported as a formatting update.</summary>
        /// <returns>The task.</returns>
        [Fact]
        public async Task SaveMessageAsync_OnlyFormattingChanged_UsesTheFormattingSummary()
        {
            _repository.Message = new BishopMessageResult { Message = "<p>Peace be with you.</p>", VersionNo = 2 };

            await Service().SaveMessageAsync(new BishopMessageDTO { Message = "<p><strong>Peace be with you.</strong></p>" });

            Assert.Equal(DioceseMessages.BishopMessageFormattingSummary, _repository.ReceivedSummary);
        }

        /// <summary>The procedure answers 2 for the same text: it succeeds and writes no version.</summary>
        /// <returns>The task.</returns>
        [Fact]
        public async Task SaveMessageAsync_ProcedureAnswersUnchanged_ReturnsSavedSuccessfully()
        {
            _repository.SaveResult = BishopMessageProcedureResult.UnchangedOrNotFound;

            var result = await Service().SaveMessageAsync(new BishopMessageDTO { Message = "<p>Peace.</p>" });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.SavedSuccessfully, result.StatusMessage);
        }

        /// <summary>A newer version saved by another administrator is a conflict.</summary>
        /// <returns>The task.</returns>
        [Fact]
        public async Task SaveMessageAsync_ProcedureAnswersConflict_ReturnsConflict()
        {
            _repository.SaveResult = BishopMessageProcedureResult.Conflict;

            var result = await Service().SaveMessageAsync(new BishopMessageDTO { Message = "<p>Peace.</p>", ExpectedVersionNo = 3 });

            Assert.Equal(ErrorCodes.Conflict, result.StatusCode);
            Assert.Equal(DioceseMessages.BishopMessageConflict, result.StatusMessage);
        }

        /// <summary>A save without an expected version falls back to the version the service read, so the procedure always gets one.</summary>
        /// <returns>The task.</returns>
        [Fact]
        public async Task SaveMessageAsync_NoExpectedVersion_UsesTheVersionItRead()
        {
            _repository.Message = new BishopMessageResult { Message = "<p>Peace.</p>", VersionNo = 5 };

            await Service().SaveMessageAsync(new BishopMessageDTO { Message = "<p>Peace and joy.</p>" });

            Assert.Equal(5, _repository.ReceivedExpectedVersionNo);
        }

        /// <summary>The first message with no history at all is saved with expected version 0.</summary>
        /// <returns>The task.</returns>
        [Fact]
        public async Task SaveMessageAsync_NothingSavedYet_ExpectsVersionZero()
        {
            await Service().SaveMessageAsync(new BishopMessageDTO { Message = "<p>Peace.</p>" });

            Assert.Equal(0, _repository.ReceivedExpectedVersionNo);
        }

        /// <summary>The summary is worked out against the version the administrator saw, not against a newer current message.</summary>
        /// <returns>The task.</returns>
        [Fact]
        public async Task SaveMessageAsync_ExpectedVersionGiven_SummaryIsAgainstThatVersion()
        {
            _repository.Message = new BishopMessageResult { Message = "<p>A completely newer text here.</p>", VersionNo = 9 };
            _repository.Version = new BishopMessageVersionResult { VersionNo = 3, Message = "<p>Peace be with you</p>" };

            await Service().SaveMessageAsync(new BishopMessageDTO { Message = "<p>Peace be with you all</p>", ExpectedVersionNo = 3 });

            Assert.Equal("1 Words Added, 0 Words Removed", _repository.ReceivedSummary);
            Assert.Equal(3, _repository.ReceivedExpectedVersionNo);
        }

        /// <summary>The history is read with UTC bounds from the diocese-local days: Central Time in November is UTC-6.</summary>
        /// <returns>The task.</returns>
        [Fact]
        public async Task GetMessageHistoryAsync_ConfiguredZone_ConvertsLocalDaysToUtcBounds()
        {
            _repository.TimeZoneId = "America/Chicago";

            await Service().GetMessageHistoryAsync(new BishopMessageHistoryQueryDTO { DateFrom = new DateTime(2026, 11, 10), DateTo = new DateTime(2026, 11, 10), TimeZoneId = "Asia/Kolkata" });

            Assert.Equal(new DateTime(2026, 11, 10, 6, 0, 0, DateTimeKind.Utc), _repository.ReceivedFromUtc);
            Assert.Equal(new DateTime(2026, 11, 11, 6, 0, 0, DateTimeKind.Utc), _repository.ReceivedToUtc);
        }

        /// <summary>A diocese without a zone uses the zone of the viewer browser, and UTC when that is missing too.</summary>
        /// <returns>The task.</returns>
        [Fact]
        public async Task GetMessageHistoryAsync_NoConfiguredZone_FallsBackToBrowserZoneThenUtc()
        {
            await Service().GetMessageHistoryAsync(new BishopMessageHistoryQueryDTO { DateFrom = new DateTime(2026, 11, 10), TimeZoneId = "America/Los_Angeles" });
            Assert.Equal(new DateTime(2026, 11, 10, 8, 0, 0, DateTimeKind.Utc), _repository.ReceivedFromUtc);

            await Service().GetMessageHistoryAsync(new BishopMessageHistoryQueryDTO { DateFrom = new DateTime(2026, 11, 10) });
            Assert.Equal(new DateTime(2026, 11, 10, 0, 0, 0, DateTimeKind.Utc), _repository.ReceivedFromUtc);
        }

        /// <summary>From-only and To-only filters leave the other bound open.</summary>
        /// <returns>The task.</returns>
        [Fact]
        public async Task GetMessageHistoryAsync_OneSidedRange_LeavesTheOtherBoundOpen()
        {
            _repository.TimeZoneId = "America/New_York";

            await Service().GetMessageHistoryAsync(new BishopMessageHistoryQueryDTO { DateTo = new DateTime(2026, 11, 10) });

            Assert.Null(_repository.ReceivedFromUtc);
            Assert.Equal(new DateTime(2026, 11, 11, 5, 0, 0, DateTimeKind.Utc), _repository.ReceivedToUtc);
        }

        /// <summary>The history of a signed-in user is the repository page.</summary>
        /// <returns>The task.</returns>
        [Fact]
        public async Task GetMessageHistoryAsync_SignedIn_ReturnsThePage()
        {
            _repository.History = new PagedResult<BishopMessageVersionRowResult> { Items = [new BishopMessageVersionRowResult { VersionNo = 2, IsCurrent = true }], TotalCount = 1 };

            var result = await Service().GetMessageHistoryAsync(new BishopMessageHistoryQueryDTO());

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.History, result.ResultData);
        }

        /// <summary>Without a user nothing is read.</summary>
        /// <returns>The task.</returns>
        [Fact]
        public async Task GetMessageHistoryAsync_NoUser_ReturnsUnAuthorizedWithoutReadingData()
        {
            var result = await Service(TestUsers.Anonymous()).GetMessageHistoryAsync(new BishopMessageHistoryQueryDTO());

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        /// <summary>An exception becomes a 500 with the standard message.</summary>
        /// <returns>The task.</returns>
        [Fact]
        public async Task GetMessageHistoryAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetMessageHistoryAsync(new BishopMessageHistoryQueryDTO());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        /// <summary>A version that exists is returned with its text.</summary>
        /// <returns>The task.</returns>
        [Fact]
        public async Task GetMessageVersionAsync_Found_ReturnsTheVersion()
        {
            _repository.Version = new BishopMessageVersionResult { VersionNo = 2, Message = "<p>Peace.</p>" };

            var result = await Service().GetMessageVersionAsync(new BishopMessageVersionQueryDTO { VersionNo = 2 });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Same(_repository.Version, result.ResultData);
        }

        /// <summary>A version of this diocese that does not exist is NoRecordFound.</summary>
        /// <returns>The task.</returns>
        [Fact]
        public async Task GetMessageVersionAsync_Missing_ReturnsNoRecordFound()
        {
            var result = await Service().GetMessageVersionAsync(new BishopMessageVersionQueryDTO { VersionNo = 9 });

            Assert.Equal(ErrorCodes.NoRecordFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
        }

        /// <summary>Without a user nothing is read.</summary>
        /// <returns>The task.</returns>
        [Fact]
        public async Task GetMessageVersionAsync_NoUser_ReturnsUnAuthorizedWithoutReadingData()
        {
            var result = await Service(TestUsers.Anonymous()).GetMessageVersionAsync(new BishopMessageVersionQueryDTO { VersionNo = 1 });

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        /// <summary>A restore writes the summary that names its source version.</summary>
        /// <returns>The task.</returns>
        [Fact]
        public async Task RestoreMessageVersionAsync_Restored_ReturnsRestoredWithTheSourceInTheSummary()
        {
            var result = await Service().RestoreMessageVersionAsync(new BishopMessageRestoreDTO { VersionNo = 2, ExpectedVersionNo = 4 });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(DioceseMessages.BishopMessageRestored, result.StatusMessage);
            Assert.Equal("Restored From Version 2", _repository.ReceivedRestoreSummary);
            Assert.Equal(4, _repository.ReceivedRestore!.ExpectedVersionNo);
        }

        /// <summary>A version that does not exist cannot be restored.</summary>
        /// <returns>The task.</returns>
        [Fact]
        public async Task RestoreMessageVersionAsync_VersionMissing_ReturnsNoRecordFound()
        {
            _repository.RestoreResult = BishopMessageProcedureResult.UnchangedOrNotFound;

            var result = await Service().RestoreMessageVersionAsync(new BishopMessageRestoreDTO { VersionNo = 9 });

            Assert.Equal(ErrorCodes.NoRecordFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
        }

        /// <summary>A newer version by another administrator is a conflict.</summary>
        /// <returns>The task.</returns>
        [Fact]
        public async Task RestoreMessageVersionAsync_NewerVersionExists_ReturnsConflict()
        {
            _repository.RestoreResult = BishopMessageProcedureResult.Conflict;

            var result = await Service().RestoreMessageVersionAsync(new BishopMessageRestoreDTO { VersionNo = 1, ExpectedVersionNo = 1 });

            Assert.Equal(ErrorCodes.Conflict, result.StatusCode);
            Assert.Equal(DioceseMessages.BishopMessageConflict, result.StatusMessage);
        }

        /// <summary>Restoring the text that is already current changes nothing and says so.</summary>
        /// <returns>The task.</returns>
        [Fact]
        public async Task RestoreMessageVersionAsync_AlreadyCurrent_ReturnsConflictWithItsOwnMessage()
        {
            _repository.RestoreResult = BishopMessageProcedureResult.AlreadyCurrent;

            var result = await Service().RestoreMessageVersionAsync(new BishopMessageRestoreDTO { VersionNo = 3 });

            Assert.Equal(ErrorCodes.Conflict, result.StatusCode);
            Assert.Equal(DioceseMessages.BishopMessageAlreadyCurrent, result.StatusMessage);
        }

        /// <summary>Without a user nothing is restored.</summary>
        /// <returns>The task.</returns>
        [Fact]
        public async Task RestoreMessageVersionAsync_NoUser_ReturnsUnAuthorizedWithoutRestoring()
        {
            var result = await Service(TestUsers.Anonymous()).RestoreMessageVersionAsync(new BishopMessageRestoreDTO { VersionNo = 1 });

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        /// <summary>An exception becomes a 500 with the standard message.</summary>
        /// <returns>The task.</returns>
        [Fact]
        public async Task RestoreMessageVersionAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().RestoreMessageVersionAsync(new BishopMessageRestoreDTO { VersionNo = 1 });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }
    }
}
