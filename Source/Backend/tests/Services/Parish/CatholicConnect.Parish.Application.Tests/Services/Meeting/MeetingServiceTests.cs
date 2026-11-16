namespace CatholicConnect.Parish.Application.Tests.Services.Meeting
{
    /// <summary>
    /// Tests for <see cref="MeetingService"/>: the reads (found, not found, a non-positive id without a database call, options without a live ministry), the
    /// writes with the ministry kind passed on, every outcome of MapRefusal, the attachment files stored under server-chosen names and removed when a row is
    /// refused, fails or is removed, the attachment read, the unauthenticated refusal, the logged exception paths and the null inputs.
    /// </summary>
    public class MeetingServiceTests
    {
        private static readonly byte[] _pdf = [0x25, 0x50, 0x44, 0x46, 0x2D, 0x31, 0x2E, 0x37, 1, 2, 3];

        private readonly FakeMeetingRepository _repository = new();
        private readonly FakeFileHandlerService _files = new();
        private readonly RecordingLogger<MeetingService> _logger = new();

        /// <summary>Creates the service over the fakes.</summary>
        /// <param name="user">The user, or null for the signed-in test user.</param>
        /// <returns>The service.</returns>
        private MeetingService Service(UserContextData? user = null)
        {
            return new MeetingService(_repository, _files, user ?? TestUsers.SignedIn(), _logger);
        }

        /// <summary>An uploaded PDF file.</summary>
        /// <param name="name">The file name.</param>
        /// <returns>The file.</returns>
        private static FormFile Pdf(string name)
        {
            return new FormFile(new MemoryStream(_pdf), 0, _pdf.Length, "file", name);
        }

        /// <summary>The templates of the entries written at one level, in order.</summary>
        /// <param name="level">The level.</param>
        /// <returns>The templates (an empty text for an entry without one).</returns>
        private string[] Logged(LogLevel level)
        {
            return [.. _logger.Entries.Where(entry => entry.Level == level).Select(entry => entry.Template ?? string.Empty)];
        }

        /// <summary>The list passes the kind and the query on and answers the page.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetMeetingsAsync_Page_ReturnsSuccessAndPassesTheKind()
        {
            var query = new MeetingQueryDTO { MinistryId = 3, Search = "Mo" };

            var result = await Service().GetMeetingsAsync(MinistryKind.Association, query);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Page, result.ResultData);
            Assert.Equal(MinistryKind.Association, _repository.ReceivedKind);
            Assert.Same(query, _repository.ReceivedArgument);
        }

        /// <summary>The meeting read answers the meeting, or NotFound when there is none.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetMeetingAsync_FoundAndNotFound_ReturnTheirStatus()
        {
            var found = await Service().GetMeetingAsync(MinistryKind.Council, 3);
            var meeting = _repository.Meeting;
            _repository.Meeting = null;
            var missing = await Service().GetMeetingAsync(MinistryKind.Council, 3);

            Assert.Equal(ErrorCodes.Success, found.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, found.StatusMessage);
            Assert.Same(meeting, found.ResultData);
            Assert.Equal(ErrorCodes.NotFound, missing.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, missing.StatusMessage);
            Assert.Null(missing.ResultData);
            Assert.Equal(MinistryKind.Council, _repository.ReceivedKind);
            Assert.Equal(3, _repository.ReceivedArgument);
        }

        /// <summary>A non-positive id answers NotFound without a database call in every method that takes one.</summary>
        /// <param name="id">The identifier.</param>
        /// <returns>A task.</returns>
        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        public async Task EveryIdMethod_NonPositiveId_ReturnsNotFoundWithoutReading(int id)
        {
            var service = Service();

            ResultArgs[] results =
            [
                await service.GetMeetingAsync(MinistryKind.Council, id), await service.GetOptionsAsync(MinistryKind.Council, id),
                await service.GetAttachmentAsync(MinistryKind.Council, id, 4), await service.GetAttachmentAsync(MinistryKind.Council, 4, id),
                await service.DeleteMeetingAsync(MinistryKind.Council, id), await service.RemoveAttachmentAsync(MinistryKind.Council, id, 4),
                await service.RemoveAttachmentAsync(MinistryKind.Council, 4, id)
            ];

            Assert.All(results, result => Assert.Equal(ErrorCodes.NotFound, result.StatusCode));
            Assert.All(results, result => Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage));
            Assert.Empty(_repository.Calls);
            Assert.Empty(_files.Deleted);
        }

        /// <summary>The options of a live ministry answer the lists.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetOptionsAsync_ALiveMinistry_ReturnsSuccessWithTheLists()
        {
            var result = await Service().GetOptionsAsync(MinistryKind.Community, 6);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Options, result.ResultData);
            Assert.Equal(MinistryKind.Community, _repository.ReceivedKind);
            Assert.Equal(6, _repository.ReceivedArgument);
        }

        /// <summary>The options without a ministry answer NotFound without data.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetOptionsAsync_NoMinistry_ReturnsNotFoundWithoutData()
        {
            _repository.Options = new MeetingOptionsResult { Ministry = null, Responsible = [new LookupResult()] };

            var result = await Service().GetOptionsAsync(MinistryKind.Community, 99);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        /// <summary>A stored attachment is answered as a PDF file.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetAttachmentAsync_FileStored_ReturnsThePdfFile()
        {
            _repository.AttachmentFile = new MeetingAttachmentFileResult { StoredFileName = "stored.pdf", OriginalFileName = "minutes.pdf" };
            _files.Files[$"{ParishFilePaths.MeetingAttachmentFolder}/stored.pdf"] = _pdf;

            var result = await Service().GetAttachmentAsync(MinistryKind.Association, 4, 9);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            var file = Assert.IsType<FileDownloadResult>(result.ResultData);
            Assert.Equal(ParishFilePaths.PdfContentType, file.ContentType);
            Assert.Equal("application/pdf", file.ContentType);
            Assert.Equal(_pdf, file.Content);
            Assert.Equal(MinistryKind.Association, _repository.ReceivedKind);
            Assert.Equal(4, _repository.ReceivedMeetingId);
            Assert.Equal(9, _repository.ReceivedArgument);
            Assert.Empty(_logger.Entries);
        }

        /// <summary>An attachment that is not a row of the meeting answers NotFound.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetAttachmentAsync_NoSuchAttachment_ReturnsNotFound()
        {
            var result = await Service().GetAttachmentAsync(MinistryKind.Council, 4, 9);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
            Assert.Null(result.ResultData);
            Assert.Empty(_logger.Entries);
        }

        /// <summary>A row whose file is missing answers NotFound and logs the missing file.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetAttachmentAsync_RowWithoutAFile_ReturnsNotFoundAndLogsAWarning()
        {
            _repository.AttachmentFile = new MeetingAttachmentFileResult { StoredFileName = "missing.pdf", OriginalFileName = "minutes.pdf" };

            var result = await Service().GetAttachmentAsync(MinistryKind.Council, 4, 9);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
            Assert.Null(result.ResultData);
            Assert.Equal([ParishLogMessages.MeetingAttachmentMissing], Logged(LogLevel.Warning));
        }

        /// <summary>A saved meeting answers Created with its id.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task AddMeetingAsync_Saved_ReturnsCreatedWithTheId()
        {
            _repository.Outcome = new MeetingSaveResult { Result = 21 };
            var input = new MeetingDTO { Name = "Monthly Meeting", MinistryId = 5 };

            var result = await Service().AddMeetingAsync(MinistryKind.Council, input);

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(ErrorMessages.SavedSuccessfully, result.StatusMessage);
            Assert.Equal(21, result.ResultData);
            Assert.Equal(MinistryKind.Council, _repository.ReceivedKind);
            Assert.Same(input, _repository.ReceivedArgument);
        }

        /// <summary>A refused add answers the mapped status without data.</summary>
        /// <param name="status">The procedure outcome.</param>
        /// <param name="code">The expected status code.</param>
        /// <param name="message">The expected message.</param>
        /// <returns>A task.</returns>
        [Theory]
        [InlineData(MeetingSaveStatus.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(MeetingSaveStatus.Exists, ErrorCodes.Conflict, ParishMessages.MeetingExists)]
        [InlineData(MeetingSaveStatus.MinistryInactive, ErrorCodes.Conflict, ParishMessages.MeetingMinistryInactive)]
        [InlineData(MeetingSaveStatus.StartsBeforeEstablishment, ErrorCodes.UnprocessableEntity, ParishMessages.MeetingBeforeEstablishment)]
        [InlineData(MeetingSaveStatus.ResponsibleInvalid, ErrorCodes.UnprocessableEntity, ParishMessages.MeetingResponsibleInvalid)]
        public async Task AddMeetingAsync_Refused_ReturnsTheMappedStatusWithoutData(MeetingSaveStatus status, int code, string message)
        {
            _repository.Outcome = new MeetingSaveResult { Result = (int)status };

            var result = await Service().AddMeetingAsync(MinistryKind.Association, new MeetingDTO { MinistryId = 5 });

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        /// <summary>The update and the delete answer their messages and pass the kind and the values on.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task UpdateAndDelete_Done_ReturnTheirMessagesAndPassTheKind()
        {
            var input = new MeetingUpdateDTO { Id = 9 };

            var updated = await Service().UpdateMeetingAsync(MinistryKind.Community, input);
            Assert.Same(input, _repository.ReceivedArgument);
            var deleted = await Service().DeleteMeetingAsync(MinistryKind.Community, 9);

            Assert.Equal(ErrorCodes.Success, updated.StatusCode);
            Assert.Equal(ErrorMessages.UpdatedSuccessfully, updated.StatusMessage);
            Assert.Equal(ErrorCodes.Success, deleted.StatusCode);
            Assert.Equal(ErrorMessages.DeleteSuccess, deleted.StatusMessage);
            Assert.Equal(MinistryKind.Community, _repository.ReceivedKind);
            Assert.Equal(9, _repository.ReceivedArgument);
            Assert.Equal([nameof(IMeetingRepository.UpdateAsync), nameof(IMeetingRepository.DeleteAsync)], _repository.Calls);
        }

        /// <summary>A refused update answers the mapped status.</summary>
        /// <param name="status">The procedure outcome.</param>
        /// <param name="code">The expected status code.</param>
        /// <param name="message">The expected message.</param>
        /// <returns>A task.</returns>
        [Theory]
        [InlineData(MeetingSaveStatus.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(MeetingSaveStatus.Exists, ErrorCodes.Conflict, ParishMessages.MeetingExists)]
        [InlineData(MeetingSaveStatus.MinistryInactive, ErrorCodes.Conflict, ParishMessages.MeetingMinistryInactive)]
        [InlineData(MeetingSaveStatus.StartsBeforeEstablishment, ErrorCodes.UnprocessableEntity, ParishMessages.MeetingBeforeEstablishment)]
        [InlineData(MeetingSaveStatus.ResponsibleInvalid, ErrorCodes.UnprocessableEntity, ParishMessages.MeetingResponsibleInvalid)]
        public async Task UpdateMeetingAsync_Refused_ReturnsTheMappedStatus(MeetingSaveStatus status, int code, string message)
        {
            _repository.Outcome = new MeetingSaveResult { Result = (int)status };

            var result = await Service().UpdateMeetingAsync(MinistryKind.Council, new MeetingUpdateDTO { Id = 9 });

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
        }

        /// <summary>A refused delete answers the mapped status.</summary>
        /// <param name="status">The procedure outcome.</param>
        /// <param name="code">The expected status code.</param>
        /// <param name="message">The expected message.</param>
        /// <returns>A task.</returns>
        [Theory]
        [InlineData(MeetingSaveStatus.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(MeetingSaveStatus.MinistryInactive, ErrorCodes.Conflict, ParishMessages.MeetingMinistryInactive)]
        public async Task DeleteMeetingAsync_Refused_ReturnsTheMappedStatus(MeetingSaveStatus status, int code, string message)
        {
            _repository.Outcome = new MeetingSaveResult { Result = (int)status };

            var result = await Service().DeleteMeetingAsync(MinistryKind.Association, 9);

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Equal([nameof(IMeetingRepository.DeleteAsync)], _repository.Calls);
        }

        /// <summary>A new attachment is stored under a server-chosen PDF name first, then recorded, and answers Created.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task AddAttachmentAsync_NewAttachment_StoresTheFileUnderAServerNameAndReturnsCreated()
        {
            _repository.Outcome = new MeetingSaveResult { Result = 41 };

            var result = await Service().AddAttachmentAsync(MinistryKind.Council, new MeetingAttachmentDTO { MeetingId = 6, File = Pdf("folder/My Minutes.PDF") });

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(ErrorMessages.SavedSuccessfully, result.StatusMessage);
            Assert.Equal(41, result.ResultData);
            Assert.Equal(MinistryKind.Council, _repository.ReceivedKind);
            var saved = Assert.IsType<MeetingAttachmentSaveDTO>(_repository.ReceivedArgument);
            Assert.Equal(6, saved.MeetingId);
            Assert.Equal("My Minutes.PDF", saved.OriginalFileName);
            Assert.Equal(_pdf.Length, saved.SizeBytes);
            Assert.Matches("^[0-9a-f]{32}\\.pdf$", saved.StoredFileName);
            Assert.True(saved.StoredFileName.Length <= MeetingLimits.StoredFileNameMaxLength);
            var stored = Assert.Single(_files.Files);
            Assert.Equal($"{ParishFilePaths.MeetingAttachmentFolder}/{saved.StoredFileName}", stored.Key);
            Assert.Equal(_pdf, stored.Value);
            Assert.Empty(_files.Deleted);
        }

        /// <summary>Two uploads get two different stored names.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task AddAttachmentAsync_TwoUploads_GetTwoStoredNames()
        {
            _repository.Outcome = new MeetingSaveResult { Result = 41 };

            await Service().AddAttachmentAsync(MinistryKind.Council, new MeetingAttachmentDTO { MeetingId = 6, File = Pdf("minutes.pdf") });
            await Service().AddAttachmentAsync(MinistryKind.Council, new MeetingAttachmentDTO { MeetingId = 6, File = Pdf("minutes.pdf") });

            Assert.Equal(2, _files.Files.Count);
        }

        /// <summary>A refused insert answers the mapped status and removes the stored file.</summary>
        /// <param name="status">The procedure outcome.</param>
        /// <param name="code">The expected status code.</param>
        /// <param name="message">The expected message.</param>
        /// <returns>A task.</returns>
        [Theory]
        [InlineData(MeetingSaveStatus.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(MeetingSaveStatus.TooManyAttachments, ErrorCodes.Conflict, ParishMessages.MeetingAttachmentLimitReached)]
        [InlineData(MeetingSaveStatus.MinistryInactive, ErrorCodes.Conflict, ParishMessages.MeetingMinistryInactive)]
        public async Task AddAttachmentAsync_Refused_ReturnsTheMappedStatusAndRemovesTheFile(MeetingSaveStatus status, int code, string message)
        {
            _repository.Outcome = new MeetingSaveResult { Result = (int)status };

            var result = await Service().AddAttachmentAsync(MinistryKind.Association, new MeetingAttachmentDTO { MeetingId = 6, File = Pdf("minutes.pdf") });

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Null(result.ResultData);
            Assert.Empty(_files.Files);
            var saved = Assert.IsType<MeetingAttachmentSaveDTO>(_repository.ReceivedArgument);
            Assert.Equal([$"{ParishFilePaths.MeetingAttachmentFolder}/{saved.StoredFileName}"], _files.Deleted);
        }

        /// <summary>A failed insert answers InternalServerError, logs the error and removes the stored file.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task AddAttachmentAsync_RepositoryThrows_ReturnsInternalServerErrorAndRemovesTheFile()
        {
            _repository.Throws = true;

            var result = await Service().AddAttachmentAsync(MinistryKind.Community, new MeetingAttachmentDTO { MeetingId = 6, File = Pdf("minutes.pdf") });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
            Assert.Null(result.ResultData);
            Assert.Empty(_files.Files);
            Assert.Single(_files.Deleted);
            Assert.Equal([ParishLogMessages.SaveMeetingAttachmentFailed], Logged(LogLevel.Error));
        }

        /// <summary>A file that cannot be stored answers InternalServerError without a database call or a removal.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task AddAttachmentAsync_StoreFails_ReturnsInternalServerErrorWithoutRecording()
        {
            _files.SaveThrows = true;

            var result = await Service().AddAttachmentAsync(MinistryKind.Community, new MeetingAttachmentDTO { MeetingId = 6, File = Pdf("minutes.pdf") });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Empty(_repository.Calls);
            Assert.Empty(_files.Deleted);
            Assert.Equal([ParishLogMessages.SaveMeetingAttachmentFailed], Logged(LogLevel.Error));
        }

        /// <summary>A removal of the stale file that fails still answers the refusal and logs a warning.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task AddAttachmentAsync_CleanupFails_StillAnswersTheRefusal()
        {
            _repository.Outcome = new MeetingSaveResult { Result = (int)MeetingSaveStatus.TooManyAttachments };
            _files.DeleteThrows = true;

            var result = await Service().AddAttachmentAsync(MinistryKind.Council, new MeetingAttachmentDTO { MeetingId = 6, File = Pdf("minutes.pdf") });

            Assert.Equal(ErrorCodes.Conflict, result.StatusCode);
            Assert.Equal(ParishMessages.MeetingAttachmentLimitReached, result.StatusMessage);
            Assert.Equal([ParishLogMessages.MeetingAttachmentCleanupFailed], Logged(LogLevel.Warning));
        }

        /// <summary>An upload without a file, or with an empty one, answers BadRequest without writing.</summary>
        /// <param name="empty">True for an empty file, false for no file.</param>
        /// <returns>A task.</returns>
        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public async Task AddAttachmentAsync_NoFileOrEmpty_ReturnsBadRequestWithoutWriting(bool empty)
        {
            var file = empty ? new FormFile(new MemoryStream([]), 0, 0, "file", "minutes.pdf") : null;

            var result = await Service().AddAttachmentAsync(MinistryKind.Council, new MeetingAttachmentDTO { MeetingId = 6, File = file });

            Assert.Equal(ErrorCodes.BadRequest, result.StatusCode);
            Assert.Equal(ParishMessages.MeetingAttachmentRequired, result.StatusMessage);
            Assert.Empty(_repository.Calls);
            Assert.Empty(_files.Files);
            Assert.Empty(_files.Deleted);
        }

        /// <summary>A removed attachment answers Success and deletes the file the repository named.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task RemoveAttachmentAsync_Done_ReturnsSuccessAndDeletesTheNamedFile()
        {
            _files.Files[$"{ParishFilePaths.MeetingAttachmentFolder}/old.pdf"] = _pdf;

            var result = await Service().RemoveAttachmentAsync(MinistryKind.Community, 4, 9);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DeleteSuccess, result.StatusMessage);
            Assert.Equal(MinistryKind.Community, _repository.ReceivedKind);
            Assert.Equal(4, _repository.ReceivedMeetingId);
            Assert.Equal(9, _repository.ReceivedArgument);
            Assert.Empty(_files.Files);
            Assert.Equal([$"{ParishFilePaths.MeetingAttachmentFolder}/old.pdf"], _files.Deleted);
        }

        /// <summary>A refused removal answers the mapped status and deletes no file, even when the repository names one.</summary>
        /// <param name="status">The procedure outcome.</param>
        /// <param name="code">The expected status code.</param>
        /// <param name="message">The expected message.</param>
        /// <returns>A task.</returns>
        [Theory]
        [InlineData(MeetingSaveStatus.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(MeetingSaveStatus.MinistryInactive, ErrorCodes.Conflict, ParishMessages.MeetingMinistryInactive)]
        public async Task RemoveAttachmentAsync_Refused_ReturnsTheMappedStatusAndDeletesNothing(MeetingSaveStatus status, int code, string message)
        {
            _repository.RemoveOutcome = new MeetingAttachmentDeleteResult { Result = (int)status, StoredFileName = "old.pdf" };

            var result = await Service().RemoveAttachmentAsync(MinistryKind.Association, 4, 9);

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Empty(_files.Deleted);
        }

        /// <summary>A removal without a named file answers Success and deletes nothing.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task RemoveAttachmentAsync_DoneWithoutAFileName_DeletesNothing()
        {
            _repository.RemoveOutcome = new MeetingAttachmentDeleteResult { Result = (int)MeetingSaveStatus.Done, StoredFileName = null };

            var result = await Service().RemoveAttachmentAsync(MinistryKind.Council, 4, 9);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Empty(_files.Deleted);
        }

        /// <summary>A file that cannot be deleted does not fail the removal and is logged as a warning.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task RemoveAttachmentAsync_FileCannotBeDeleted_StillAnswersSuccess()
        {
            _files.DeleteThrows = true;

            var result = await Service().RemoveAttachmentAsync(MinistryKind.Council, 4, 9);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DeleteSuccess, result.StatusMessage);
            Assert.Equal([ParishLogMessages.MeetingAttachmentCleanupFailed], Logged(LogLevel.Warning));
            Assert.Empty(Logged(LogLevel.Error));
        }

        /// <summary>Every method refuses a request without a user, without a database call or a file written.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task EveryMethod_NoUser_ReturnsUnAuthorizedWithoutReading()
        {
            var service = Service(TestUsers.Anonymous());

            ResultArgs[] results =
            [
                await service.GetMeetingsAsync(MinistryKind.Council, new MeetingQueryDTO { MinistryId = 3 }), await service.GetMeetingAsync(MinistryKind.Council, 3),
                await service.GetOptionsAsync(MinistryKind.Council, 3), await service.GetAttachmentAsync(MinistryKind.Council, 3, 4),
                await service.AddMeetingAsync(MinistryKind.Council, new MeetingDTO { MinistryId = 3 }),
                await service.AddAttachmentAsync(MinistryKind.Council, new MeetingAttachmentDTO { MeetingId = 3, File = Pdf("minutes.pdf") }),
                await service.UpdateMeetingAsync(MinistryKind.Council, new MeetingUpdateDTO { Id = 3 }), await service.DeleteMeetingAsync(MinistryKind.Council, 3),
                await service.RemoveAttachmentAsync(MinistryKind.Council, 3, 4)
            ];

            Assert.All(results, result => Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode));
            Assert.All(results, result => Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage));
            Assert.All(results, result => Assert.Null(result.ResultData));
            Assert.Empty(_repository.Calls);
            Assert.Empty(_files.Files);
            Assert.Empty(_files.Deleted);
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
                await service.GetMeetingsAsync(MinistryKind.Council, new MeetingQueryDTO { MinistryId = 3 }), await service.GetMeetingAsync(MinistryKind.Council, 3),
                await service.GetOptionsAsync(MinistryKind.Council, 3), await service.GetAttachmentAsync(MinistryKind.Council, 3, 4),
                await service.AddMeetingAsync(MinistryKind.Council, new MeetingDTO { MinistryId = 3 }),
                await service.AddAttachmentAsync(MinistryKind.Council, new MeetingAttachmentDTO { MeetingId = 3, File = Pdf("minutes.pdf") }),
                await service.UpdateMeetingAsync(MinistryKind.Council, new MeetingUpdateDTO { Id = 3 }), await service.DeleteMeetingAsync(MinistryKind.Council, 3),
                await service.RemoveAttachmentAsync(MinistryKind.Council, 3, 4)
            ];

            Assert.All(results, result => Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode));
            Assert.All(results, result => Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage));
            Assert.Equal(
                [
                    ParishLogMessages.GetMeetingsFailed, ParishLogMessages.GetMeetingsFailed, ParishLogMessages.GetMeetingsFailed,
                    ParishLogMessages.GetMeetingAttachmentFailed, ParishLogMessages.SaveMeetingFailed, ParishLogMessages.SaveMeetingAttachmentFailed,
                    ParishLogMessages.SaveMeetingFailed, ParishLogMessages.DeleteMeetingFailed, ParishLogMessages.DeleteMeetingAttachmentFailed
                ],
                Logged(LogLevel.Error));
            Assert.All(_logger.Entries.Where(entry => entry.Level == LogLevel.Error), entry => Assert.IsType<InvalidOperationException>(entry.Exception));
            Assert.Empty(_files.Files);
        }

        /// <summary>The methods that take an object refuse a null one.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Methods_NullInput_Throw()
        {
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().GetMeetingsAsync(MinistryKind.Council, null!));
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().AddMeetingAsync(MinistryKind.Council, null!));
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().AddAttachmentAsync(MinistryKind.Council, null!));
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().UpdateMeetingAsync(MinistryKind.Council, null!));
        }

        /// <summary>Every procedure outcome maps to its status code and catalog message.</summary>
        /// <param name="status">The procedure outcome.</param>
        /// <param name="code">The expected status code.</param>
        /// <param name="message">The expected message.</param>
        [Theory]
        [InlineData(MeetingSaveStatus.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(MeetingSaveStatus.Exists, ErrorCodes.Conflict, ParishMessages.MeetingExists)]
        [InlineData(MeetingSaveStatus.MinistryInactive, ErrorCodes.Conflict, ParishMessages.MeetingMinistryInactive)]
        [InlineData(MeetingSaveStatus.TooManyAttachments, ErrorCodes.Conflict, ParishMessages.MeetingAttachmentLimitReached)]
        [InlineData(MeetingSaveStatus.StartsBeforeEstablishment, ErrorCodes.UnprocessableEntity, ParishMessages.MeetingBeforeEstablishment)]
        [InlineData(MeetingSaveStatus.ResponsibleInvalid, ErrorCodes.UnprocessableEntity, ParishMessages.MeetingResponsibleInvalid)]
        [InlineData(MeetingSaveStatus.Done, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        [InlineData((MeetingSaveStatus)(-50), ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        public void MapRefusal_EveryOutcome_MapsToItsStatusAndMessage(MeetingSaveStatus status, int code, string message)
        {
            var (statusCode, statusMessage) = MeetingService.MapRefusal(status);

            Assert.Equal(code, statusCode);
            Assert.Equal(message, statusMessage);
        }
    }
}
