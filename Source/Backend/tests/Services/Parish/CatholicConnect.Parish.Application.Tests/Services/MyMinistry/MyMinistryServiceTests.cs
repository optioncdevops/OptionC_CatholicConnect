namespace CatholicConnect.Parish.Application.Tests.Services.MyMinistry
{
    /// <summary>
    /// Tests for <see cref="MyMinistryService"/>: the reads of the Groups page (found, not found, a non-positive id without a database call), the attachment read
    /// from the meeting attachment folder (no row, a missing file logged as a warning, the PDF file), the unauthenticated refusal, the logged exception paths and
    /// the null queries.
    /// </summary>
    public class MyMinistryServiceTests
    {
        private static readonly byte[] _pdf = [0x25, 0x50, 0x44, 0x46, 0x2D, 0x31, 0x2E, 0x37, 1, 2, 3];

        private readonly FakeMyMinistryRepository _repository = new();
        private readonly FakeFileHandlerService _files = new();
        private readonly RecordingLogger<MyMinistryService> _logger = new();

        /// <summary>Creates the service over the fakes.</summary>
        /// <param name="user">The user, or null for the signed-in test user.</param>
        /// <returns>The service.</returns>
        private MyMinistryService Service(UserContextData? user = null)
        {
            return new MyMinistryService(_repository, _files, user ?? TestUsers.SignedIn(), _logger);
        }

        /// <summary>The templates of the entries written at one level, in order.</summary>
        /// <param name="level">The level.</param>
        /// <returns>The templates (an empty text for an entry without one).</returns>
        private string[] Logged(LogLevel level)
        {
            return [.. _logger.Entries.Where(entry => entry.Level == level).Select(entry => entry.Template ?? string.Empty)];
        }

        /// <summary>The list answers the cards of the user's ministries.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetMyMinistriesAsync_Cards_ReturnsSuccessWithTheCards()
        {
            var result = await Service().GetMyMinistriesAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Cards, result.ResultData);
            Assert.Equal([nameof(IMyMinistryRepository.GetListAsync)], _repository.Calls);
        }

        /// <summary>A user without ministries gets an empty list with Success.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetMyMinistriesAsync_NoMinistry_ReturnsSuccessWithAnEmptyList()
        {
            _repository.Cards = [];

            var result = await Service().GetMyMinistriesAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Empty(Assert.IsType<List<MyMinistryCardResult>>(result.ResultData));
        }

        /// <summary>The ministry read answers the ministry, or NotFound when it is not the user's.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetMyMinistryAsync_FoundAndNotFound_ReturnTheirStatus()
        {
            var found = await Service().GetMyMinistryAsync(3);
            var ministry = _repository.Ministry;
            _repository.Ministry = null;
            var missing = await Service().GetMyMinistryAsync(3);

            Assert.Equal(ErrorCodes.Success, found.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, found.StatusMessage);
            Assert.Same(ministry, found.ResultData);
            Assert.Equal(ErrorCodes.NotFound, missing.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, missing.StatusMessage);
            Assert.Null(missing.ResultData);
            Assert.Equal(3, _repository.ReceivedArgument);
            Assert.Equal([nameof(IMyMinistryRepository.GetByIdAsync), nameof(IMyMinistryRepository.GetByIdAsync)], _repository.Calls);
        }

        /// <summary>The activities pass the query on and answer the page.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetActivitiesAsync_Page_ReturnsSuccessAndPassesTheQuery()
        {
            var query = new MyMinistryQueryDTO { Id = 3, Search = "Fe" };

            var result = await Service().GetActivitiesAsync(query);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Activities, result.ResultData);
            Assert.Same(query, _repository.ReceivedArgument);
            Assert.Equal([nameof(IMyMinistryRepository.GetActivitiesAsync)], _repository.Calls);
        }

        /// <summary>The meetings pass the query on and answer the page.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetMeetingsAsync_Page_ReturnsSuccessAndPassesTheQuery()
        {
            var query = new MyMinistryQueryDTO { Id = 3, Search = "Mo" };

            var result = await Service().GetMeetingsAsync(query);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Meetings, result.ResultData);
            Assert.Same(query, _repository.ReceivedArgument);
            Assert.Equal([nameof(IMyMinistryRepository.GetMeetingsAsync)], _repository.Calls);
        }

        /// <summary>The meeting read passes the ministry and the meeting on and answers the meeting, or NotFound when there is none.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetMeetingAsync_FoundAndNotFound_ReturnTheirStatus()
        {
            var found = await Service().GetMeetingAsync(3, 5);
            var meeting = _repository.Meeting;
            _repository.Meeting = null;
            var missing = await Service().GetMeetingAsync(3, 5);

            Assert.Equal(ErrorCodes.Success, found.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, found.StatusMessage);
            Assert.Same(meeting, found.ResultData);
            Assert.Equal(ErrorCodes.NotFound, missing.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, missing.StatusMessage);
            Assert.Null(missing.ResultData);
            Assert.Equal(3, _repository.ReceivedMinistryId);
            Assert.Equal(5, _repository.ReceivedArgument);
        }

        /// <summary>A non-positive id answers NotFound without a database call or a file read in every method that takes one.</summary>
        /// <param name="id">The identifier.</param>
        /// <returns>A task.</returns>
        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        public async Task EveryIdMethod_NonPositiveId_ReturnsNotFoundWithoutReading(int id)
        {
            _files.Files[$"{ParishFilePaths.MeetingAttachmentFolder}/stored.pdf"] = _pdf;
            _repository.AttachmentFile = new MeetingAttachmentFileResult { StoredFileName = "stored.pdf", OriginalFileName = "minutes.pdf" };
            var service = Service();

            ResultArgs[] results =
            [
                await service.GetMyMinistryAsync(id), await service.GetMeetingAsync(id, 5), await service.GetMeetingAsync(3, id),
                await service.GetAttachmentAsync(id, 5, 8), await service.GetAttachmentAsync(3, id, 8), await service.GetAttachmentAsync(3, 5, id)
            ];

            Assert.All(results, result => Assert.Equal(ErrorCodes.NotFound, result.StatusCode));
            Assert.All(results, result => Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage));
            Assert.All(results, result => Assert.Null(result.ResultData));
            Assert.Empty(_repository.Calls);
            Assert.Empty(_logger.Entries);
        }

        /// <summary>A stored attachment is read from the meeting attachment folder and answered as a PDF file.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetAttachmentAsync_FileStored_ReturnsThePdfFile()
        {
            _repository.AttachmentFile = new MeetingAttachmentFileResult { StoredFileName = "stored.pdf", OriginalFileName = "minutes.pdf" };
            _files.Files[$"{ParishFilePaths.MeetingAttachmentFolder}/stored.pdf"] = _pdf;

            var result = await Service().GetAttachmentAsync(3, 5, 8);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            var file = Assert.IsType<FileDownloadResult>(result.ResultData);
            Assert.Equal(ParishFilePaths.PdfContentType, file.ContentType);
            Assert.Equal("application/pdf", file.ContentType);
            Assert.Equal(_pdf, file.Content);
            Assert.Equal(3, _repository.ReceivedMinistryId);
            Assert.Equal(5, _repository.ReceivedMeetingId);
            Assert.Equal(8, _repository.ReceivedArgument);
            Assert.Equal([nameof(IMyMinistryRepository.GetAttachmentFileAsync)], _repository.Calls);
            Assert.Empty(_logger.Entries);
        }

        /// <summary>A file stored under the same name in another folder is not served.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetAttachmentAsync_FileOnlyInAnotherFolder_ReturnsNotFound()
        {
            _repository.AttachmentFile = new MeetingAttachmentFileResult { StoredFileName = "stored.pdf", OriginalFileName = "minutes.pdf" };
            _files.Files["Other/stored.pdf"] = _pdf;

            var result = await Service().GetAttachmentAsync(3, 5, 8);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Null(result.ResultData);
        }

        /// <summary>An attachment the user may not see answers NotFound without a warning.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetAttachmentAsync_NoSuchAttachment_ReturnsNotFound()
        {
            var result = await Service().GetAttachmentAsync(3, 5, 8);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
            Assert.Null(result.ResultData);
            Assert.Equal([nameof(IMyMinistryRepository.GetAttachmentFileAsync)], _repository.Calls);
            Assert.Empty(_logger.Entries);
        }

        /// <summary>A row whose file is missing answers NotFound and logs the missing file.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetAttachmentAsync_RowWithoutAFile_ReturnsNotFoundAndLogsAWarning()
        {
            _repository.AttachmentFile = new MeetingAttachmentFileResult { StoredFileName = "missing.pdf", OriginalFileName = "minutes.pdf" };

            var result = await Service().GetAttachmentAsync(3, 5, 8);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
            Assert.Null(result.ResultData);
            Assert.Equal([ParishLogMessages.MeetingAttachmentMissing], Logged(LogLevel.Warning));
            Assert.Empty(Logged(LogLevel.Error));
        }

        /// <summary>Every method refuses a request without a user, without a database call.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task EveryMethod_NoUser_ReturnsUnAuthorizedWithoutReading()
        {
            var service = Service(TestUsers.Anonymous());

            ResultArgs[] results =
            [
                await service.GetMyMinistriesAsync(), await service.GetMyMinistryAsync(3), await service.GetActivitiesAsync(new MyMinistryQueryDTO { Id = 3 }),
                await service.GetMeetingsAsync(new MyMinistryQueryDTO { Id = 3 }), await service.GetMeetingAsync(3, 5), await service.GetAttachmentAsync(3, 5, 8)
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
                await service.GetMyMinistriesAsync(), await service.GetMyMinistryAsync(3), await service.GetActivitiesAsync(new MyMinistryQueryDTO { Id = 3 }),
                await service.GetMeetingsAsync(new MyMinistryQueryDTO { Id = 3 }), await service.GetMeetingAsync(3, 5), await service.GetAttachmentAsync(3, 5, 8)
            ];

            Assert.All(results, result => Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode));
            Assert.All(results, result => Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage));
            Assert.All(results, result => Assert.Null(result.ResultData));
            Assert.Equal(
                [
                    ParishLogMessages.GetMyMinistriesFailed, ParishLogMessages.GetMyMinistriesFailed, ParishLogMessages.GetMyMinistriesFailed,
                    ParishLogMessages.GetMyMinistriesFailed, ParishLogMessages.GetMyMinistriesFailed, ParishLogMessages.GetMeetingAttachmentFailed
                ],
                Logged(LogLevel.Error));
            Assert.All(_logger.Entries.Where(entry => entry.Level == LogLevel.Error), entry => Assert.IsType<InvalidOperationException>(entry.Exception));
        }

        /// <summary>The methods that take a query refuse a null one.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Methods_NullQuery_Throw()
        {
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().GetActivitiesAsync(null!));
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().GetMeetingsAsync(null!));
            Assert.Empty(_repository.Calls);
        }
    }
}
