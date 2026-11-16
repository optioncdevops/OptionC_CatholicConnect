namespace CatholicConnect.Parish.Application.Tests.Services.Newsletter
{
    /// <summary>
    /// Tests for <see cref="NewsletterService"/>: the list, the read and the file read (found, not found, a row whose file is missing, a non-positive id
    /// without a database call); the add that checks the file's signature (PDF, JPEG or PNG, else 422 with nothing stored), stores the file under a
    /// server-chosen name with the extension and content type of its signature before the row, and removes it when the row is refused or fails; the update
    /// that keeps the file without a new one, stores a new one first, removes the replaced file after a done update and the new file after a refused or failed
    /// one; the delete that keeps the file; every outcome of MapRefusal; the unauthenticated refusal without a database call; the logged exception paths with
    /// the context's values; the null inputs; and the repository that sends the parish and the user of the context.
    /// </summary>
    public class NewsletterServiceTests
    {
        private static readonly byte[] _pdf = [0x25, 0x50, 0x44, 0x46, 0x2D, 0x31, 0x2E, 0x37, 1, 2, 3];
        private static readonly byte[] _png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 4, 5, 6, 7];
        private static readonly byte[] _jpeg = [0xFF, 0xD8, 0xFF, 0xE0, 0x00, 0x10, 0x4A, 0x46, 0x49, 0x46];

        private static readonly Dictionary<string, byte[]> _notAccepted = new()
        {
            ["gif"] = [0x47, 0x49, 0x46, 0x38, 0x39, 0x61, 1, 2],
            ["zip"] = [0x50, 0x4B, 0x03, 0x04, 0x14, 0x00, 0x06, 0x00],
            ["short pdf"] = [0x25, 0x50, 0x44, 0x46],
            ["short png"] = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A],
            ["short jpeg"] = [0xFF, 0xD8],
            ["pdf after a space"] = [0x20, 0x25, 0x50, 0x44, 0x46, 0x2D, 0x31],
            ["text"] = [.. Encoding.ASCII.GetBytes("Hello, parish")]
        };

        private readonly FakeNewsletterRepository _repository = new();
        private readonly FakeFileHandlerService _files = new();
        private readonly MessageLogger<NewsletterService> _logger = new();

        /// <summary>Gets every refused outcome of the procedure with the status code and message MapRefusal gives it.</summary>
        public static TheoryData<NewsletterSaveStatus, int, string> Refusals { get; } = new()
        {
            { NewsletterSaveStatus.Exists, ErrorCodes.Conflict, ParishMessages.NewsletterNameExists },
            { NewsletterSaveStatus.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound }
        };

        /// <summary>Gets each accepted signature with its stored extension and content type.</summary>
        public static TheoryData<string, string, string> Signatures { get; } = new()
        {
            { "pdf", ".pdf", ParishFilePaths.PdfContentType },
            { "png", ".png", ParishFilePaths.PngContentType },
            { "jpeg", ".jpg", ParishFilePaths.JpegContentType }
        };

        /// <summary>Gets the names of contents that are not a PDF, JPEG or PNG file by their first bytes.</summary>
        public static TheoryData<string> NotAccepted { get; } = [.. _notAccepted.Keys];

        /// <summary>Gets identifiers that are not positive.</summary>
        public static TheoryData<int> NonPositive { get; } = [0, -1];

        /// <summary>Gets users that are not signed in (no user, or a non-positive one).</summary>
        public static TheoryData<int> NoUsers { get; } = [0, -1];

        /// <summary>Creates the service over the fakes.</summary>
        /// <param name="user">The user, or null for the signed-in test user.</param>
        /// <returns>The service.</returns>
        private NewsletterService Service(UserContextData? user = null)
        {
            return new NewsletterService(_repository, _files, user ?? TestUsers.SignedIn(), _logger);
        }

        /// <summary>The content of a kind of file.</summary>
        /// <param name="kind">pdf, png or jpeg.</param>
        /// <returns>The content.</returns>
        private static byte[] Content(string kind)
        {
            return kind switch
            {
                "png" => _png,
                "jpeg" => _jpeg,
                _ => _pdf
            };
        }

        /// <summary>An uploaded file.</summary>
        /// <param name="content">The content.</param>
        /// <param name="name">The file name.</param>
        /// <returns>The file.</returns>
        private static FormFile Upload(byte[] content, string name)
        {
            return new FormFile(new MemoryStream(content), 0, content.Length, "file", name);
        }

        /// <summary>A valid add form with a PDF file.</summary>
        /// <param name="file">The file, or null for a PDF.</param>
        /// <returns>The form.</returns>
        private static NewsletterDTO Form(IFormFile? file = null)
        {
            return new NewsletterDTO { Name = "November Bulletin", DateFrom = new DateTime(2026, 11, 1), DateTo = new DateTime(2026, 11, 30), File = file ?? Upload(_pdf, "bulletin.pdf") };
        }

        /// <summary>A valid edit form.</summary>
        /// <param name="file">The new file, or null to keep the current one.</param>
        /// <returns>The form.</returns>
        private static NewsletterUpdateDTO UpdateForm(IFormFile? file = null)
        {
            return new NewsletterUpdateDTO { Id = 3, Name = "November Bulletin", DateFrom = new DateTime(2026, 11, 2), File = file };
        }

        /// <summary>A user of another parish and role, to show the repository sends the context's values and not fixed ones.</summary>
        /// <returns>The user context.</returns>
        private static UserContextData OtherUser()
        {
            return new UserContextData { UserId = 31, DioceseId = 2, ParishId = 44, RoleId = 5 };
        }

        /// <summary>The templates of the entries written at one level, in order.</summary>
        /// <param name="level">The level.</param>
        /// <returns>The templates (an empty text for an entry without one).</returns>
        private string[] Logged(LogLevel level)
        {
            return [.. _logger.Entries.Where(entry => entry.Level == level).Select(entry => entry.Template ?? string.Empty)];
        }

        /// <summary>Asserts the procedure, the action and the parish of <see cref="OtherUser"/> of one recorded call.</summary>
        /// <param name="call">The recorded call.</param>
        /// <param name="action">The expected ActionId.</param>
        private static void AssertScope((string Method, string Sql, DynamicParameters Parameters, CommandType CommandType) call, DefaultNumber action)
        {
            Assert.Equal(StoredProcedure.NewsletterManage, call.Sql);
            Assert.Equal(CommandType.StoredProcedure, call.CommandType);
            Assert.Equal((int)action, call.Parameters.Get<int>(Params.Common.ActionId));
            Assert.Equal(44, call.Parameters.Get<int>(Params.Common.ParishId));
        }

        #region Reads

        /// <summary>The list passes the query on and answers the page.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetNewslettersAsync_Page_ReturnsSuccessAndPassesTheQuery()
        {
            var query = new NewsletterQueryDTO { Search = "No", FromDate = new DateTime(2026, 11, 1), ToDate = new DateTime(2026, 11, 30) };

            var result = await Service().GetNewslettersAsync(query);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Page, result.ResultData);
            Assert.Same(query, _repository.ReceivedArgument);
            Assert.Equal([nameof(INewsletterRepository.GetListAsync)], _repository.Calls);
        }

        /// <summary>The read answers the newsletter, or NotFound when the parish has none with the id.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetNewsletterAsync_FoundAndNotFound_ReturnTheirStatus()
        {
            var newsletter = _repository.Newsletter;
            var found = await Service().GetNewsletterAsync(3);
            _repository.Newsletter = null;
            var missing = await Service().GetNewsletterAsync(3);

            Assert.Equal(ErrorCodes.Success, found.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, found.StatusMessage);
            Assert.Same(newsletter, found.ResultData);
            Assert.Equal(ErrorCodes.NotFound, missing.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, missing.StatusMessage);
            Assert.Null(missing.ResultData);
            Assert.Equal(3, _repository.ReceivedArgument);
        }

        /// <summary>A non-positive id answers NotFound without a database call or a file read in the read, the file read and the delete.</summary>
        /// <param name="id">The identifier.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(NonPositive))]
        public async Task IdMethods_NonPositiveId_ReturnNotFoundWithoutReading(int id)
        {
            var service = Service();

            ResultArgs[] results = [await service.GetNewsletterAsync(id), await service.GetNewsletterFileAsync(id), await service.DeleteNewsletterAsync(id)];

            Assert.All(results, result => Assert.Equal(ErrorCodes.NotFound, result.StatusCode));
            Assert.All(results, result => Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage));
            Assert.All(results, result => Assert.Null(result.ResultData));
            Assert.Empty(_repository.Calls);
            Assert.Empty(_logger.Entries);
        }

        /// <summary>A stored file is answered with the content type stored for it.</summary>
        /// <param name="kind">The kind of file.</param>
        /// <param name="extension">The stored extension.</param>
        /// <param name="contentType">The stored content type.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(Signatures))]
        public async Task GetNewsletterFileAsync_FileStored_ReturnsTheFile(string kind, string extension, string contentType)
        {
            _repository.File = new NewsletterFileResult { StoredFileName = "stored" + extension, OriginalFileName = "bulletin" + extension, ContentType = contentType };
            _files.Files[$"{ParishFilePaths.NewsletterFolder}/stored{extension}"] = Content(kind);

            var result = await Service().GetNewsletterFileAsync(3);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            var file = Assert.IsType<FileDownloadResult>(result.ResultData);
            Assert.Equal(contentType, file.ContentType);
            Assert.Equal(Content(kind), file.Content);
            Assert.Equal(3, _repository.ReceivedArgument);
            Assert.Equal([nameof(INewsletterRepository.GetFileAsync)], _repository.Calls);
            Assert.Empty(_logger.Entries);
        }

        /// <summary>A newsletter the parish does not have answers NotFound without a log entry.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetNewsletterFileAsync_NoSuchNewsletter_ReturnsNotFound()
        {
            var result = await Service().GetNewsletterFileAsync(3);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
            Assert.Null(result.ResultData);
            Assert.Empty(_logger.Entries);
        }

        /// <summary>A row whose file is missing from the folder answers NotFound and logs the missing file as a warning.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetNewsletterFileAsync_RowWithoutAFile_ReturnsNotFoundAndLogsAWarning()
        {
            _repository.File = new NewsletterFileResult { StoredFileName = "missing.pdf", OriginalFileName = "bulletin.pdf", ContentType = ParishFilePaths.PdfContentType };

            var result = await Service().GetNewsletterFileAsync(3);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
            Assert.Null(result.ResultData);
            Assert.Equal([ParishLogMessages.NewsletterFileMissing], Logged(LogLevel.Warning));
            Assert.Equal("The file of newsletter 3 is missing from the file folder", Assert.Single(_logger.Entries).Message);
        }

        #endregion Reads

        #region Add

        /// <summary>A new newsletter stores the file under a server-chosen name with the extension and content type of its signature, then records it, and
        /// answers Created with the new id.</summary>
        /// <param name="kind">The kind of file.</param>
        /// <param name="extension">The expected stored extension.</param>
        /// <param name="contentType">The expected content type.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(Signatures))]
        public async Task AddNewsletterAsync_AcceptedFile_StoresItAndReturnsCreated(string kind, string extension, string contentType)
        {
            _repository.Outcome = new NewsletterSaveResult { Result = 21 };
            byte[] content = Content(kind);
            var input = Form(Upload(content, "folder/My Bulletin.bin"));

            var result = await Service().AddNewsletterAsync(input);

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(ErrorMessages.SavedSuccessfully, result.StatusMessage);
            Assert.Equal("Saved Successfully.", result.StatusMessage);
            Assert.Equal(21, result.ResultData);
            Assert.Same(input, _repository.ReceivedArgument);
            var file = Assert.IsType<NewsletterFileDTO>(_repository.ReceivedFile);
            Assert.Equal("My Bulletin.bin", file.OriginalFileName);
            Assert.Equal(contentType, file.ContentType);
            Assert.Equal(content.Length, file.SizeBytes);
            Assert.Matches("^[0-9a-f]{32}\\" + extension + "$", file.StoredFileName);
            Assert.True(file.StoredFileName.Length <= NewsletterLimits.StoredFileNameMaxLength);
            var stored = Assert.Single(_files.Files);
            Assert.Equal($"{ParishFilePaths.NewsletterFolder}/{file.StoredFileName}", stored.Key);
            Assert.Equal(content, stored.Value);
            Assert.Empty(_files.Deleted);
            Assert.Empty(_logger.Entries);
        }

        /// <summary>The smallest accepted file, a bare JPEG signature shorter than the header read, is a JPEG.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task AddNewsletterAsync_BareJpegSignature_IsAJpeg()
        {
            _repository.Outcome = new NewsletterSaveResult { Result = 21 };

            var result = await Service().AddNewsletterAsync(Form(Upload([0xFF, 0xD8, 0xFF], "cover.jpg")));

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(ParishFilePaths.JpegContentType, _repository.ReceivedFile!.ContentType);
            Assert.EndsWith(".jpg", _repository.ReceivedFile.StoredFileName, StringComparison.Ordinal);
        }

        /// <summary>Two uploads get two different stored names.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task AddNewsletterAsync_TwoUploads_GetTwoStoredNames()
        {
            _repository.Outcome = new NewsletterSaveResult { Result = 21 };

            await Service().AddNewsletterAsync(Form());
            await Service().AddNewsletterAsync(Form());

            Assert.Equal(2, _files.Files.Count);
        }

        /// <summary>A file whose bytes are not a PDF, JPEG or PNG file answers UnprocessableEntity, whatever its name, with nothing stored or recorded.</summary>
        /// <param name="content">The name of the content.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(NotAccepted))]
        public async Task AddNewsletterAsync_NotAcceptedContent_ReturnsUnprocessableWithNothingStored(string content)
        {
            var result = await Service().AddNewsletterAsync(Form(Upload(_notAccepted[content], "bulletin.pdf")));

            Assert.Equal(ErrorCodes.UnprocessableEntity, result.StatusCode);
            Assert.Equal(ParishMessages.NewsletterFileInvalid, result.StatusMessage);
            Assert.Null(result.ResultData);
            Assert.Empty(_repository.Calls);
            Assert.Empty(_files.Files);
            Assert.Empty(_files.Deleted);
            Assert.Empty(_logger.Entries);
        }

        /// <summary>An add without a file, or with an empty one, answers BadRequest without writing.</summary>
        /// <param name="empty">True for an empty file, false for no file.</param>
        /// <returns>A task.</returns>
        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public async Task AddNewsletterAsync_NoFileOrEmpty_ReturnsBadRequestWithoutWriting(bool empty)
        {
            var input = Form();
            input.File = empty ? Upload([], "bulletin.pdf") : null;

            var result = await Service().AddNewsletterAsync(input);

            Assert.Equal(ErrorCodes.BadRequest, result.StatusCode);
            Assert.Equal(ParishMessages.NewsletterFileRequired, result.StatusMessage);
            Assert.Empty(_repository.Calls);
            Assert.Empty(_files.Files);
            Assert.Empty(_files.Deleted);
        }

        /// <summary>A refused insert answers the mapped status without data and removes the file it stored.</summary>
        /// <param name="status">The procedure outcome.</param>
        /// <param name="code">The expected status code.</param>
        /// <param name="message">The expected message.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(Refusals))]
        public async Task AddNewsletterAsync_Refused_ReturnsTheMappedStatusAndRemovesTheFile(NewsletterSaveStatus status, int code, string message)
        {
            _repository.Outcome = new NewsletterSaveResult { Result = (int)status };

            var result = await Service().AddNewsletterAsync(Form());

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Null(result.ResultData);
            Assert.Empty(_files.Files);
            Assert.Equal([$"{ParishFilePaths.NewsletterFolder}/{_repository.ReceivedFile!.StoredFileName}"], _files.Deleted);
            Assert.Empty(_logger.Entries);
        }

        /// <summary>An add outcome that is neither an identifier nor a known refusal is a failed save and removes the stored file.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task AddNewsletterAsync_UnknownOutcome_IsAFailedSaveAndRemovesTheFile()
        {
            _repository.Outcome = new NewsletterSaveResult { Result = -50 };

            var result = await Service().AddNewsletterAsync(Form());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.SaveFailed, result.StatusMessage);
            Assert.Null(result.ResultData);
            Assert.Empty(_files.Files);
            Assert.Single(_files.Deleted);
        }

        /// <summary>A failed insert answers InternalServerError, logs the error and removes the stored file.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task AddNewsletterAsync_RepositoryThrows_ReturnsInternalServerErrorAndRemovesTheFile()
        {
            _repository.Throws = true;

            var result = await Service().AddNewsletterAsync(Form());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
            Assert.Null(result.ResultData);
            Assert.Empty(_files.Files);
            Assert.Equal([$"{ParishFilePaths.NewsletterFolder}/{_repository.ReceivedFile!.StoredFileName}"], _files.Deleted);
            Assert.Equal([ParishLogMessages.SaveNewsletterFailed], Logged(LogLevel.Error));
            Assert.Equal("Error while saving a newsletter of parish 12 by user 7", Assert.Single(_logger.Entries).Message);
        }

        /// <summary>A file that cannot be stored answers InternalServerError without a database call or a removal.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task AddNewsletterAsync_StoreFails_ReturnsInternalServerErrorWithoutRecording()
        {
            _files.SaveThrows = true;

            var result = await Service().AddNewsletterAsync(Form());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Empty(_repository.Calls);
            Assert.Empty(_files.Deleted);
            Assert.Equal([ParishLogMessages.SaveNewsletterFailed], Logged(LogLevel.Error));
        }

        /// <summary>A removal of the stale file that fails still answers the refusal and logs a warning.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task AddNewsletterAsync_CleanupFails_StillAnswersTheRefusal()
        {
            _repository.Outcome = new NewsletterSaveResult { Result = (int)NewsletterSaveStatus.Exists };
            _files.DeleteThrows = true;

            var result = await Service().AddNewsletterAsync(Form());

            Assert.Equal(ErrorCodes.Conflict, result.StatusCode);
            Assert.Equal(ParishMessages.NewsletterNameExists, result.StatusMessage);
            Assert.Equal([ParishLogMessages.NewsletterFileCleanupFailed], Logged(LogLevel.Warning));
            Assert.Empty(Logged(LogLevel.Error));
        }

        #endregion Add

        #region Update

        /// <summary>An update without a new file keeps the current one: nothing is stored, the repository gets no file and nothing is removed.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task UpdateNewsletterAsync_NoNewFile_KeepsTheCurrentFile()
        {
            var input = UpdateForm();

            var result = await Service().UpdateNewsletterAsync(input);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.UpdatedSuccessfully, result.StatusMessage);
            Assert.Equal("Updated Successfully.", result.StatusMessage);
            Assert.Null(result.ResultData);
            Assert.Same(input, _repository.ReceivedArgument);
            Assert.Null(_repository.ReceivedFile);
            Assert.Empty(_files.Files);
            Assert.Empty(_files.Deleted);
        }

        /// <summary>An empty new file counts as none: the current file is kept.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task UpdateNewsletterAsync_EmptyNewFile_KeepsTheCurrentFile()
        {
            var result = await Service().UpdateNewsletterAsync(UpdateForm(Upload([], "bulletin.pdf")));

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Null(_repository.ReceivedFile);
            Assert.Empty(_files.Files);
        }

        /// <summary>A done update with a new file stores it first, sends it with the row, and removes the replaced file the procedure names.</summary>
        /// <param name="kind">The kind of file.</param>
        /// <param name="extension">The expected stored extension.</param>
        /// <param name="contentType">The expected content type.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(Signatures))]
        public async Task UpdateNewsletterAsync_NewFile_StoresItAndRemovesThePreviousFile(string kind, string extension, string contentType)
        {
            _files.Files[$"{ParishFilePaths.NewsletterFolder}/old.pdf"] = _pdf;
            _repository.Outcome = new NewsletterSaveResult { Result = (int)NewsletterSaveStatus.Done, PreviousFileName = "old.pdf" };
            byte[] content = Content(kind);

            var result = await Service().UpdateNewsletterAsync(UpdateForm(Upload(content, "C:\\files\\new" + extension)));

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.UpdatedSuccessfully, result.StatusMessage);
            var file = Assert.IsType<NewsletterFileDTO>(_repository.ReceivedFile);
            Assert.Equal(contentType, file.ContentType);
            Assert.Equal(content.Length, file.SizeBytes);
            Assert.EndsWith(extension, file.StoredFileName, StringComparison.Ordinal);
            var stored = Assert.Single(_files.Files);
            Assert.Equal($"{ParishFilePaths.NewsletterFolder}/{file.StoredFileName}", stored.Key);
            Assert.Equal([$"{ParishFilePaths.NewsletterFolder}/old.pdf"], _files.Deleted);
        }

        /// <summary>A done update without a replaced file name deletes nothing.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task UpdateNewsletterAsync_DoneWithoutAPreviousFile_DeletesNothing()
        {
            var result = await Service().UpdateNewsletterAsync(UpdateForm(Upload(_png, "cover.png")));

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Single(_files.Files);
            Assert.Empty(_files.Deleted);
        }

        /// <summary>A new file whose bytes are not a PDF, JPEG or PNG file answers UnprocessableEntity with nothing stored, recorded or removed.</summary>
        /// <param name="content">The name of the content.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(NotAccepted))]
        public async Task UpdateNewsletterAsync_NotAcceptedContent_ReturnsUnprocessableWithNothingChanged(string content)
        {
            var result = await Service().UpdateNewsletterAsync(UpdateForm(Upload(_notAccepted[content], "cover.png")));

            Assert.Equal(ErrorCodes.UnprocessableEntity, result.StatusCode);
            Assert.Equal(ParishMessages.NewsletterFileInvalid, result.StatusMessage);
            Assert.Empty(_repository.Calls);
            Assert.Empty(_files.Files);
            Assert.Empty(_files.Deleted);
        }

        /// <summary>A refused update with a new file removes the new file and never the one the procedure names.</summary>
        /// <param name="status">The procedure outcome.</param>
        /// <param name="code">The expected status code.</param>
        /// <param name="message">The expected message.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(Refusals))]
        public async Task UpdateNewsletterAsync_RefusedWithANewFile_RemovesTheNewFile(NewsletterSaveStatus status, int code, string message)
        {
            _files.Files[$"{ParishFilePaths.NewsletterFolder}/old.pdf"] = _pdf;
            _repository.Outcome = new NewsletterSaveResult { Result = (int)status, PreviousFileName = "old.pdf" };

            var result = await Service().UpdateNewsletterAsync(UpdateForm(Upload(_pdf, "new.pdf")));

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Equal([$"{ParishFilePaths.NewsletterFolder}/{_repository.ReceivedFile!.StoredFileName}"], _files.Deleted);
            Assert.Equal([$"{ParishFilePaths.NewsletterFolder}/old.pdf"], _files.Files.Keys);
        }

        /// <summary>A refused update without a new file answers the mapped status and removes nothing.</summary>
        /// <param name="status">The procedure outcome.</param>
        /// <param name="code">The expected status code.</param>
        /// <param name="message">The expected message.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(Refusals))]
        public async Task UpdateNewsletterAsync_RefusedWithoutANewFile_RemovesNothing(NewsletterSaveStatus status, int code, string message)
        {
            _repository.Outcome = new NewsletterSaveResult { Result = (int)status };

            var result = await Service().UpdateNewsletterAsync(UpdateForm());

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Empty(_files.Deleted);
            Assert.Empty(_logger.Entries);
        }

        /// <summary>An update outcome that is neither Done nor a known refusal is a failed save and removes the new file.</summary>
        /// <param name="outcome">The procedure outcome.</param>
        /// <returns>A task.</returns>
        [Theory]
        [InlineData(2)]
        [InlineData(-50)]
        public async Task UpdateNewsletterAsync_UnknownOutcome_IsAFailedSave(int outcome)
        {
            _repository.Outcome = new NewsletterSaveResult { Result = outcome, PreviousFileName = "old.pdf" };

            var result = await Service().UpdateNewsletterAsync(UpdateForm(Upload(_pdf, "new.pdf")));

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.SaveFailed, result.StatusMessage);
            Assert.Equal([$"{ParishFilePaths.NewsletterFolder}/{_repository.ReceivedFile!.StoredFileName}"], _files.Deleted);
        }

        /// <summary>A failed update answers InternalServerError, logs the error and removes the new file.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task UpdateNewsletterAsync_RepositoryThrows_ReturnsInternalServerErrorAndRemovesTheNewFile()
        {
            _repository.Throws = true;

            var result = await Service().UpdateNewsletterAsync(UpdateForm(Upload(_jpeg, "cover.jpg")));

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
            Assert.Empty(_files.Files);
            Assert.Equal([$"{ParishFilePaths.NewsletterFolder}/{_repository.ReceivedFile!.StoredFileName}"], _files.Deleted);
            Assert.Equal([ParishLogMessages.SaveNewsletterFailed], Logged(LogLevel.Error));
        }

        /// <summary>A failed update without a new file removes nothing.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task UpdateNewsletterAsync_RepositoryThrowsWithoutANewFile_RemovesNothing()
        {
            _repository.Throws = true;

            var result = await Service().UpdateNewsletterAsync(UpdateForm());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Empty(_files.Deleted);
        }

        /// <summary>A replaced file that cannot be removed does not fail the update and is logged as a warning.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task UpdateNewsletterAsync_PreviousFileCannotBeRemoved_StillAnswersSuccess()
        {
            _repository.Outcome = new NewsletterSaveResult { Result = (int)NewsletterSaveStatus.Done, PreviousFileName = "old.pdf" };
            _files.DeleteThrows = true;

            var result = await Service().UpdateNewsletterAsync(UpdateForm(Upload(_pdf, "new.pdf")));

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.UpdatedSuccessfully, result.StatusMessage);
            Assert.Equal([ParishLogMessages.NewsletterFileCleanupFailed], Logged(LogLevel.Warning));
            Assert.Equal("The newsletter file old.pdf could not be removed", Assert.Single(_logger.Entries).Message);
        }

        #endregion Update

        #region Delete

        /// <summary>A done delete answers Success with "Deleted Successfully." and keeps the file with the row.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task DeleteNewsletterAsync_Done_ReturnsDeletedAndKeepsTheFile()
        {
            _files.Files[$"{ParishFilePaths.NewsletterFolder}/old.pdf"] = _pdf;
            _repository.Outcome = new NewsletterSaveResult { Result = (int)NewsletterSaveStatus.Done, PreviousFileName = "old.pdf" };

            var result = await Service().DeleteNewsletterAsync(3);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DeleteSuccess, result.StatusMessage);
            Assert.Equal("Deleted Successfully.", result.StatusMessage);
            Assert.Null(result.ResultData);
            Assert.Equal(3, _repository.ReceivedArgument);
            Assert.Equal([nameof(INewsletterRepository.DeleteAsync)], _repository.Calls);
            Assert.Empty(_files.Deleted);
            Assert.Single(_files.Files);
        }

        /// <summary>A refused delete answers the mapped status and removes nothing.</summary>
        /// <param name="status">The procedure outcome.</param>
        /// <param name="code">The expected status code.</param>
        /// <param name="message">The expected message.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(Refusals))]
        public async Task DeleteNewsletterAsync_Refused_ReturnsTheMappedStatus(NewsletterSaveStatus status, int code, string message)
        {
            _repository.Outcome = new NewsletterSaveResult { Result = (int)status };

            var result = await Service().DeleteNewsletterAsync(3);

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Empty(_files.Deleted);
        }

        /// <summary>A delete outcome that is neither Done nor a known refusal is a failed save.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task DeleteNewsletterAsync_UnknownOutcome_IsAFailedSave()
        {
            _repository.Outcome = new NewsletterSaveResult { Result = -50 };

            var result = await Service().DeleteNewsletterAsync(3);

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.SaveFailed, result.StatusMessage);
        }

        #endregion Delete

        #region Guards and failures

        /// <summary>Every method refuses a request without a user, without a database call or a file written.</summary>
        /// <param name="userId">The user of the context.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(NoUsers))]
        public async Task EveryMethod_NoUser_ReturnsUnAuthorizedWithoutReading(int userId)
        {
            var service = Service(new UserContextData { UserId = userId, ParishId = 12, RoleId = 1 });

            ResultArgs[] results =
            [
                await service.GetNewslettersAsync(new NewsletterQueryDTO()), await service.GetNewsletterAsync(3), await service.GetNewsletterFileAsync(3),
                await service.AddNewsletterAsync(Form()), await service.UpdateNewsletterAsync(UpdateForm(Upload(_pdf, "new.pdf"))), await service.DeleteNewsletterAsync(3)
            ];

            Assert.All(results, result => Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode));
            Assert.All(results, result => Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage));
            Assert.All(results, result => Assert.Null(result.ResultData));
            Assert.Empty(_repository.Calls);
            Assert.Empty(_files.Files);
            Assert.Empty(_files.Deleted);
            Assert.Empty(_logger.Entries);
        }

        /// <summary>The unauthenticated refusal comes first: an add without a file and a non-positive id without a user are 401.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Guards_NoUser_ComesBeforeTheOtherGuards()
        {
            var service = Service(TestUsers.Anonymous());
            var noFile = Form();
            noFile.File = null;

            ResultArgs[] results = [await service.AddNewsletterAsync(noFile), await service.GetNewsletterAsync(0), await service.GetNewsletterFileAsync(0), await service.DeleteNewsletterAsync(0)];

            Assert.All(results, result => Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode));
            Assert.Empty(_repository.Calls);
        }

        /// <summary>Every method answers InternalServerError when the repository throws, and logs the error with its template and the context's values.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task EveryMethod_RepositoryThrows_ReturnsInternalServerErrorAndLogs()
        {
            _repository.Throws = true;
            var service = Service();

            ResultArgs[] results =
            [
                await service.GetNewslettersAsync(new NewsletterQueryDTO()), await service.GetNewsletterAsync(3), await service.GetNewsletterFileAsync(3),
                await service.AddNewsletterAsync(Form()), await service.UpdateNewsletterAsync(UpdateForm()), await service.DeleteNewsletterAsync(3)
            ];

            Assert.All(results, result => Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode));
            Assert.All(results, result => Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage));
            Assert.All(results, result => Assert.Null(result.ResultData));
            Assert.Equal(
                [
                    ParishLogMessages.GetNewslettersFailed, ParishLogMessages.GetNewslettersFailed, ParishLogMessages.GetNewsletterFileFailed,
                    ParishLogMessages.SaveNewsletterFailed, ParishLogMessages.SaveNewsletterFailed, ParishLogMessages.DeleteNewsletterFailed
                ],
                Logged(LogLevel.Error));
            Assert.Equal(
                [
                    "Error while reading the newsletters of parish 12", "Error while reading the newsletters of parish 12", "Error while reading the file of newsletter 3",
                    "Error while saving a newsletter of parish 12 by user 7", "Error while saving a newsletter of parish 12 by user 7", "Error while deleting newsletter 3 by user 7"
                ],
                _logger.Entries.Where(entry => entry.Level == LogLevel.Error).Select(entry => entry.Message));
            Assert.All(_logger.Entries.Where(entry => entry.Level == LogLevel.Error), entry => Assert.IsType<InvalidOperationException>(entry.Exception));
            Assert.Empty(_files.Files);
        }

        /// <summary>The methods that take a form or a query refuse a null one, without a database call.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Methods_NullInput_Throw()
        {
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().GetNewslettersAsync(null!));
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().AddNewsletterAsync(null!));
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().UpdateNewsletterAsync(null!));
            Assert.Empty(_repository.Calls);
        }

        #endregion Guards and failures

        #region MapRefusal

        /// <summary>MapRefusal maps every refused outcome to its status and message.</summary>
        /// <param name="status">The procedure outcome.</param>
        /// <param name="code">The expected status code.</param>
        /// <param name="message">The expected message.</param>
        [Theory]
        [MemberData(nameof(Refusals))]
        public void MapRefusal_EveryRefusal_MapsToItsStatusAndMessage(NewsletterSaveStatus status, int code, string message)
        {
            var (statusCode, statusMessage) = NewsletterService.MapRefusal(status);

            Assert.Equal(code, statusCode);
            Assert.Equal(message, statusMessage);
        }

        /// <summary>MapRefusal answers a failed save for Done (not a refusal) and for an unknown outcome.</summary>
        /// <param name="status">The procedure outcome.</param>
        [Theory]
        [InlineData(NewsletterSaveStatus.Done)]
        [InlineData((NewsletterSaveStatus)(-50))]
        [InlineData((NewsletterSaveStatus)2)]
        public void MapRefusal_DoneOrUnknown_IsAFailedSave(NewsletterSaveStatus status)
        {
            var (statusCode, statusMessage) = NewsletterService.MapRefusal(status);

            Assert.Equal(ErrorCodes.InternalServerError, statusCode);
            Assert.Equal(ErrorMessages.SaveFailed, statusMessage);
        }

        /// <summary>Every value of NewsletterSaveStatus is covered by the refusal rows or is Done, with the procedure's codes.</summary>
        [Fact]
        public void Refusals_CoverEveryOutcome()
        {
            NewsletterSaveStatus[] covered = [.. Refusals.Select(row => (NewsletterSaveStatus)row[0]), NewsletterSaveStatus.Done];

            Assert.Equal(Enum.GetValues<NewsletterSaveStatus>().Order(), covered.Order());
            Assert.Equal([-99, 0, 1], Enum.GetValues<NewsletterSaveStatus>().Select(status => (int)status).Order());
        }

        /// <summary>The service messages are the catalog texts.</summary>
        [Fact]
        public void Messages_AreTheCatalogTexts()
        {
            Assert.Equal("Newsletter Name Already Exists.", ParishMessages.NewsletterNameExists);
            Assert.Equal("Choose A PDF, JPEG Or PNG File.", ParishMessages.NewsletterFileInvalid);
            Assert.Equal("File Is Required.", ParishMessages.NewsletterFileRequired);
            Assert.Equal("Newsletters", ParishFilePaths.NewsletterFolder);
        }

        #endregion MapRefusal

        #region Repository

        /// <summary>The repository takes the parish and the user from the context: no method of its interface takes one or an audit value.</summary>
        [Fact]
        public void Repository_TakesTheParishAndUserFromTheContext()
        {
            Assert.Contains(typeof(NewsletterRepository).GetConstructors().Single().GetParameters(), parameter => parameter.ParameterType == typeof(UserContextData));
            Assert.All(
                typeof(INewsletterRepository).GetMethods().SelectMany(method => method.GetParameters()),
                parameter => Assert.False(parameter.Name is "parishId" or "userId" or "roleId" or "createdBy" or "updatedBy"));
        }

        /// <summary>The list sends the context's parish with ActionId 5, the range and the paging values.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Repository_GetList_SendsTheContextAndTheQuery()
        {
            var handler = new RecordingDapperHandler();
            var query = new NewsletterQueryDTO { PageNumber = 2, PageSize = 25, Search = "No", SortBy = "name", SortDescending = true, FromDate = new DateTime(2026, 11, 1), ToDate = new DateTime(2026, 11, 30) };

            await new NewsletterRepository(handler, OtherUser()).GetListAsync(query);

            var call = Assert.Single(handler.Calls);
            AssertScope(call, DefaultNumber.Five);
            Assert.Equal(nameof(IDapperHandler.QueryMultipleAsync), call.Method);
            Assert.Equal(new DateTime(2026, 11, 1), call.Parameters.Get<DateTime?>(Params.Newsletter.FromDate));
            Assert.Equal(new DateTime(2026, 11, 30), call.Parameters.Get<DateTime?>(Params.Newsletter.ToDate));
            Assert.Equal(2, call.Parameters.Get<int>(Params.Common.PageNumber));
            Assert.Equal(25, call.Parameters.Get<int>(Params.Common.PageSize));
            Assert.Equal("No", call.Parameters.Get<string>(Params.Common.Search));
            Assert.Equal("name", call.Parameters.Get<string>(Params.Common.SortBy));
            Assert.True(call.Parameters.Get<bool>(Params.Common.SortDescending));
        }

        /// <summary>The read and the file read send the context's parish with ActionId 4 and 6 and the identifier.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Repository_GetByIdAndFile_SendTheContextAndTheId()
        {
            var handler = new RecordingDapperHandler();
            var repository = new NewsletterRepository(handler, OtherUser());

            await repository.GetByIdAsync(3);
            await repository.GetFileAsync(4);

            Assert.Equal(2, handler.Calls.Count);
            AssertScope(handler.Calls[0], DefaultNumber.Four);
            Assert.Equal(3, handler.Calls[0].Parameters.Get<int>(Params.Common.Id));
            AssertScope(handler.Calls[1], DefaultNumber.Six);
            Assert.Equal(4, handler.Calls[1].Parameters.Get<int>(Params.Common.Id));
        }

        /// <summary>The add sends the context's parish and user (CreatedBy) with ActionId 1, the form and the stored file.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Repository_Add_SendsTheContextTheFormAndTheFile()
        {
            var handler = new RecordingDapperHandler();
            var file = new NewsletterFileDTO { OriginalFileName = "bulletin.pdf", StoredFileName = "stored.pdf", ContentType = ParishFilePaths.PdfContentType, SizeBytes = 11 };

            await new NewsletterRepository(handler, OtherUser()).AddAsync(Form(), file);

            var call = Assert.Single(handler.Calls);
            AssertScope(call, DefaultNumber.One);
            Assert.Equal(31, call.Parameters.Get<int>(Params.Common.CreatedBy));
            Assert.Equal("November Bulletin", call.Parameters.Get<string>(Params.Common.Name));
            Assert.Equal(new DateTime(2026, 11, 1), call.Parameters.Get<DateTime?>(Params.Newsletter.DateFrom));
            Assert.Equal(new DateTime(2026, 11, 30), call.Parameters.Get<DateTime?>(Params.Newsletter.DateTo));
            Assert.Equal("bulletin.pdf", call.Parameters.Get<string>(Params.Newsletter.OriginalFileName));
            Assert.Equal("stored.pdf", call.Parameters.Get<string>(Params.Newsletter.StoredFileName));
            Assert.Equal("application/pdf", call.Parameters.Get<string>(Params.Newsletter.ContentType));
            Assert.Equal(11, call.Parameters.Get<int>(Params.Newsletter.SizeBytes));
            Assert.DoesNotContain(Params.Common.Id.TrimStart('@'), call.Parameters.ParameterNames);
        }

        /// <summary>The update sends the context's parish and user (UpdatedBy) with ActionId 2 and the identifier, and the file columns only with a new file.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Repository_Update_SendsTheFileColumnsOnlyWithANewFile()
        {
            var handler = new RecordingDapperHandler();
            var repository = new NewsletterRepository(handler, OtherUser());

            await repository.UpdateAsync(UpdateForm(), null);
            await repository.UpdateAsync(UpdateForm(), new NewsletterFileDTO { OriginalFileName = "new.png", StoredFileName = "stored.png", ContentType = ParishFilePaths.PngContentType, SizeBytes = 12 });

            Assert.Equal(2, handler.Calls.Count);
            foreach (var call in handler.Calls)
            {
                AssertScope(call, DefaultNumber.Two);
                Assert.Equal(3, call.Parameters.Get<int>(Params.Common.Id));
                Assert.Equal(31, call.Parameters.Get<int>(Params.Common.UpdatedBy));
                Assert.Null(call.Parameters.Get<DateTime?>(Params.Newsletter.DateTo));
            }

            string[] fileColumns = [Params.Newsletter.OriginalFileName, Params.Newsletter.StoredFileName, Params.Newsletter.ContentType, Params.Newsletter.SizeBytes];
            Assert.All(fileColumns, column => Assert.DoesNotContain(column.TrimStart('@'), handler.Calls[0].Parameters.ParameterNames));
            Assert.All(fileColumns, column => Assert.Contains(column.TrimStart('@'), handler.Calls[1].Parameters.ParameterNames));
            Assert.Equal("stored.png", handler.Calls[1].Parameters.Get<string>(Params.Newsletter.StoredFileName));
            Assert.Equal("image/png", handler.Calls[1].Parameters.Get<string>(Params.Newsletter.ContentType));
        }

        /// <summary>The delete sends the context's parish and user (UpdatedBy) with ActionId 3 and the identifier.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Repository_Delete_SendsTheContextAndTheId()
        {
            var handler = new RecordingDapperHandler();

            await new NewsletterRepository(handler, OtherUser()).DeleteAsync(3);

            var call = Assert.Single(handler.Calls);
            AssertScope(call, DefaultNumber.Three);
            Assert.Equal(3, call.Parameters.Get<int>(Params.Common.Id));
            Assert.Equal(31, call.Parameters.Get<int>(Params.Common.UpdatedBy));
        }

        #endregion Repository
    }
}
