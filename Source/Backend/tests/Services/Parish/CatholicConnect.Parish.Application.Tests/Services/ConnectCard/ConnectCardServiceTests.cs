namespace CatholicConnect.Parish.Application.Tests.Services.ConnectCard
{
    /// <summary>
    /// Tests for <see cref="ConnectCardService"/>: the list, the read, the options and the background and gallery image reads (found, not found, a row whose file
    /// is missing, non-positive ids without a database call, the content type from the stored extension); the add and the update that check the background's
    /// signature (JPEG or PNG, else 422 with nothing stored), store it under a server-chosen name with the extension of its signature before the row, remove it
    /// when the row is refused or fails, and remove the replaced or removed background after a done update; the gallery image upload and removal with their
    /// files; the delete that keeps the files; every outcome of MapRefusal (the author rule 403, the type fields -6, the ten images -3); the unauthenticated
    /// refusal without a database call; the logged exception paths with the context's values; the null inputs; and the repository that sends the parish, the
    /// user and the role of the context on every action.
    /// </summary>
    public class ConnectCardServiceTests
    {
        private static readonly byte[] _png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 4, 5, 6, 7];
        private static readonly byte[] _jpeg = [0xFF, 0xD8, 0xFF, 0xE1, 0x00, 0x10, 0x45, 0x78, 0x69, 0x66];

        private static readonly Dictionary<string, byte[]> _notImages = new()
        {
            ["pdf"] = [0x25, 0x50, 0x44, 0x46, 0x2D, 0x31, 0x2E, 0x37],
            ["gif"] = [0x47, 0x49, 0x46, 0x38, 0x39, 0x61, 1, 2],
            ["short png"] = [0x89, 0x50, 0x4E, 0x47],
            ["short jpeg"] = [0xFF, 0xD8],
            ["text"] = [.. Encoding.ASCII.GetBytes("<svg onload=alert(1)>")]
        };

        private readonly FakeConnectCardRepository _repository = new();
        private readonly FakeFileHandlerService _files = new();
        private readonly MessageLogger<ConnectCardService> _logger = new();

        /// <summary>Gets every refused outcome of the procedure with the status code and message MapRefusal gives it.</summary>
        public static TheoryData<ConnectCardSaveStatus, int, string> Refusals { get; } = new()
        {
            { ConnectCardSaveStatus.Exists, ErrorCodes.Conflict, ParishMessages.ConnectCardNameExists },
            { ConnectCardSaveStatus.NotAuthor, ErrorCodes.Forbidden, ParishMessages.ConnectCardNotAuthor },
            { ConnectCardSaveStatus.TypeFieldsInvalid, ErrorCodes.UnprocessableEntity, ParishMessages.ConnectCardTypeFieldsInvalid },
            { ConnectCardSaveStatus.RoleInvalid, ErrorCodes.UnprocessableEntity, ParishMessages.ConnectCardRoleInvalid },
            { ConnectCardSaveStatus.ImagesTooMany, ErrorCodes.Conflict, ParishMessages.ConnectCardImagesTooMany },
            { ConnectCardSaveStatus.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound }
        };

        /// <summary>Gets each accepted image signature with its stored extension.</summary>
        public static TheoryData<string, string> Signatures { get; } = new()
        {
            { "png", ".png" },
            { "jpeg", ".jpg" }
        };

        /// <summary>Gets the names of contents that are not a JPEG or PNG image by their first bytes.</summary>
        public static TheoryData<string> NotImages { get; } = [.. _notImages.Keys];

        /// <summary>Gets identifiers that are not positive.</summary>
        public static TheoryData<int> NonPositive { get; } = [0, -1];

        /// <summary>Gets users that are not signed in (no user, or a non-positive one).</summary>
        public static TheoryData<int> NoUsers { get; } = [0, -1];

        /// <summary>Creates the service over the fakes.</summary>
        /// <param name="user">The user, or null for the signed-in test user.</param>
        /// <returns>The service.</returns>
        private ConnectCardService Service(UserContextData? user = null)
        {
            return new ConnectCardService(_repository, _files, user ?? TestUsers.SignedIn(), _logger);
        }

        /// <summary>The content of a kind of image.</summary>
        /// <param name="kind">png or jpeg.</param>
        /// <returns>The content.</returns>
        private static byte[] Content(string kind)
        {
            return kind == "png" ? _png : _jpeg;
        }

        /// <summary>An uploaded file.</summary>
        /// <param name="content">The content.</param>
        /// <param name="name">The file name.</param>
        /// <returns>The file.</returns>
        private static FormFile Upload(byte[] content, string name)
        {
            return new FormFile(new MemoryStream(content), 0, content.Length, "file", name);
        }

        /// <summary>A valid add form of a Page Card with a background.</summary>
        /// <param name="background">The background, or null for none.</param>
        /// <returns>The form.</returns>
        private static ConnectCardDTO Form(IFormFile? background)
        {
            return new ConnectCardDTO { TypeId = ConnectCardLimits.PageCardTypeId, Name = "Welcome", DateFrom = new DateTime(2026, 11, 1), DateTo = new DateTime(2026, 11, 30), Content = "Welcome home.", RoleIds = [4, 5], Background = background };
        }

        /// <summary>A valid add form of a Page Card with a PNG background.</summary>
        /// <returns>The form.</returns>
        private static ConnectCardDTO Form()
        {
            return Form(Upload(_png, "cover.png"));
        }

        /// <summary>A valid edit form.</summary>
        /// <param name="background">The new background, or null to keep the current one.</param>
        /// <returns>The form.</returns>
        private static ConnectCardUpdateDTO UpdateForm(IFormFile? background = null)
        {
            return new ConnectCardUpdateDTO { Id = 5, Name = "Welcome", DateFrom = new DateTime(2026, 11, 1), DateTo = new DateTime(2026, 11, 30), Content = "Welcome back.", RoleIds = [4, 4, 6], Background = background };
        }

        /// <summary>An image upload to card 5.</summary>
        /// <param name="file">The image, or null for a PNG.</param>
        /// <returns>The upload.</returns>
        private static ConnectCardImageDTO ImageForm(IFormFile? file = null)
        {
            return new ConnectCardImageDTO { CardId = 5, File = file ?? Upload(_png, "gallery.png") };
        }

        /// <summary>The path of a stored file under the connect card folder.</summary>
        /// <param name="fileName">The stored file name.</param>
        /// <returns>The path the fake file handler keys it by.</returns>
        private static string Stored(string fileName)
        {
            return $"{ParishFilePaths.ConnectCardFolder}/{fileName}";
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

        /// <summary>Asserts the procedure, the action and the parish, user and role of <see cref="OtherUser"/> of one recorded call.</summary>
        /// <param name="call">The recorded call.</param>
        /// <param name="action">The expected ActionId.</param>
        private static void AssertScope((string Method, string Sql, DynamicParameters Parameters, CommandType CommandType) call, DefaultNumber action)
        {
            Assert.Equal(StoredProcedure.ConnectCardManage, call.Sql);
            Assert.Equal(CommandType.StoredProcedure, call.CommandType);
            Assert.Equal((int)action, call.Parameters.Get<int>(Params.Common.ActionId));
            Assert.Equal(44, call.Parameters.Get<int>(Params.Common.ParishId));
            Assert.Equal(31, call.Parameters.Get<int>(Params.Authentication.UserId));
            Assert.Equal(5, call.Parameters.Get<int>(Params.Common.RoleId));
            Assert.Contains(Params.ConnectCard.Audiences.TrimStart('@'), call.Parameters.ParameterNames);
        }

        #region Reads

        /// <summary>The list passes the query on and answers the page.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetConnectCardsAsync_Page_ReturnsSuccessAndPassesTheQuery()
        {
            var query = new ConnectCardQueryDTO { Search = "We", TypeId = ConnectCardLimits.LinkCardTypeId };

            var result = await Service().GetConnectCardsAsync(query);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Page, result.ResultData);
            Assert.Same(query, _repository.ReceivedArgument);
            Assert.Equal([nameof(IConnectCardRepository.GetListAsync)], _repository.Calls);
        }

        /// <summary>The read answers the card, or NotFound when the caller may not see it.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetConnectCardAsync_FoundAndNotFound_ReturnTheirStatus()
        {
            var card = _repository.Card;
            var found = await Service().GetConnectCardAsync(5);
            _repository.Card = null;
            var missing = await Service().GetConnectCardAsync(5);

            Assert.Equal(ErrorCodes.Success, found.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, found.StatusMessage);
            Assert.Same(card, found.ResultData);
            Assert.Equal(ErrorCodes.NotFound, missing.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, missing.StatusMessage);
            Assert.Null(missing.ResultData);
            Assert.Equal(5, _repository.ReceivedArgument);
        }

        /// <summary>The options read answers the card types and the roles.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetOptionsAsync_Lists_ReturnsSuccessWithTheLists()
        {
            var result = await Service().GetOptionsAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Options, result.ResultData);
            Assert.Equal([nameof(IConnectCardRepository.GetOptionsAsync)], _repository.Calls);
        }

        /// <summary>A non-positive id answers NotFound without a database call in every method that takes one.</summary>
        /// <param name="id">The identifier.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(NonPositive))]
        public async Task IdMethods_NonPositiveId_ReturnNotFoundWithoutReading(int id)
        {
            var service = Service();

            ResultArgs[] results =
            [
                await service.GetConnectCardAsync(id), await service.GetBackgroundAsync(id), await service.GetImageAsync(id, 9), await service.GetImageAsync(5, id),
                await service.DeleteConnectCardAsync(id), await service.RemoveImageAsync(id, 9), await service.RemoveImageAsync(5, id)
            ];

            Assert.All(results, result => Assert.Equal(ErrorCodes.NotFound, result.StatusCode));
            Assert.All(results, result => Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage));
            Assert.All(results, result => Assert.Null(result.ResultData));
            Assert.Empty(_repository.Calls);
            Assert.Empty(_files.Deleted);
            Assert.Empty(_logger.Entries);
        }

        /// <summary>A stored background is answered with the content type of its stored extension, in any case.</summary>
        /// <param name="storedName">The stored file name.</param>
        /// <param name="contentType">The expected content type.</param>
        /// <returns>A task.</returns>
        [Theory]
        [InlineData("stored.png", ParishFilePaths.PngContentType)]
        [InlineData("stored.PNG", ParishFilePaths.PngContentType)]
        [InlineData("stored.jpg", ParishFilePaths.JpegContentType)]
        public async Task GetBackgroundAsync_FileStored_ReturnsTheImage(string storedName, string contentType)
        {
            _repository.Background = new ConnectCardFileResult { StoredFileName = storedName, OriginalFileName = "cover" };
            _files.Files[Stored(storedName)] = _png;

            var result = await Service().GetBackgroundAsync(5);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            var file = Assert.IsType<FileDownloadResult>(result.ResultData);
            Assert.Equal(contentType, file.ContentType);
            Assert.Equal(_png, file.Content);
            Assert.Equal(5, _repository.ReceivedArgument);
            Assert.Equal([nameof(IConnectCardRepository.GetBackgroundFileAsync)], _repository.Calls);
            Assert.Empty(_logger.Entries);
        }

        /// <summary>A stored gallery image is answered with the content type of its stored extension, and the card and image are passed on.</summary>
        /// <param name="storedName">The stored file name.</param>
        /// <param name="contentType">The expected content type.</param>
        /// <returns>A task.</returns>
        [Theory]
        [InlineData("image.png", ParishFilePaths.PngContentType)]
        [InlineData("image.jpg", ParishFilePaths.JpegContentType)]
        public async Task GetImageAsync_FileStored_ReturnsTheImage(string storedName, string contentType)
        {
            _repository.ImageFile = new ConnectCardFileResult { StoredFileName = storedName, OriginalFileName = "a" };
            _files.Files[Stored(storedName)] = _jpeg;

            var result = await Service().GetImageAsync(5, 9);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            var file = Assert.IsType<FileDownloadResult>(result.ResultData);
            Assert.Equal(contentType, file.ContentType);
            Assert.Equal(_jpeg, file.Content);
            Assert.Equal(5, _repository.ReceivedCardId);
            Assert.Equal(9, _repository.ReceivedArgument);
            Assert.Equal([nameof(IConnectCardRepository.GetImageFileAsync)], _repository.Calls);
        }

        /// <summary>A card without a background, or an image the caller may not see, answers NotFound without a log entry.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task ImageReads_NoRow_ReturnNotFound()
        {
            var service = Service();

            ResultArgs[] results = [await service.GetBackgroundAsync(5), await service.GetImageAsync(5, 9)];

            Assert.All(results, result => Assert.Equal(ErrorCodes.NotFound, result.StatusCode));
            Assert.All(results, result => Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage));
            Assert.All(results, result => Assert.Null(result.ResultData));
            Assert.Empty(_logger.Entries);
        }

        /// <summary>A row whose file is missing from the folder answers NotFound and logs the missing file of the card as a warning.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task ImageReads_RowWithoutAFile_ReturnNotFoundAndLogAWarning()
        {
            _repository.Background = new ConnectCardFileResult { StoredFileName = "missing.png" };
            _repository.ImageFile = new ConnectCardFileResult { StoredFileName = "missing.jpg" };
            var service = Service();

            ResultArgs[] results = [await service.GetBackgroundAsync(5), await service.GetImageAsync(6, 9)];

            Assert.All(results, result => Assert.Equal(ErrorCodes.NotFound, result.StatusCode));
            Assert.Equal([ParishLogMessages.ConnectCardFileMissing, ParishLogMessages.ConnectCardFileMissing], Logged(LogLevel.Warning));
            Assert.Equal(
                ["An image of connect card 5 is missing from the file folder", "An image of connect card 6 is missing from the file folder"],
                _logger.Entries.Select(entry => entry.Message));
        }

        #endregion Reads

        #region Add

        /// <summary>A new card stores the background under a server-chosen name with the extension of its signature, then records it as the caller's, and
        /// answers Created with the new id.</summary>
        /// <param name="kind">The kind of image.</param>
        /// <param name="extension">The expected stored extension.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(Signatures))]
        public async Task AddConnectCardAsync_AcceptedBackground_StoresItAndReturnsCreated(string kind, string extension)
        {
            _repository.Outcome = new ConnectCardSaveResult { Result = 21 };
            byte[] content = Content(kind);
            var input = Form(Upload(content, "photos/My Cover.bmp"));

            var result = await Service().AddConnectCardAsync(input);

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(ErrorMessages.SavedSuccessfully, result.StatusMessage);
            Assert.Equal("Saved Successfully.", result.StatusMessage);
            Assert.Equal(21, result.ResultData);
            Assert.Same(input, _repository.ReceivedArgument);
            var background = Assert.IsType<ConnectCardFileDTO>(_repository.ReceivedBackground);
            Assert.Equal("My Cover.bmp", background.OriginalFileName);
            Assert.Matches("^[0-9a-f]{32}\\" + extension + "$", background.StoredFileName);
            Assert.True(background.StoredFileName.Length <= ConnectCardLimits.StoredFileNameMaxLength);
            var stored = Assert.Single(_files.Files);
            Assert.Equal(Stored(background.StoredFileName), stored.Key);
            Assert.Equal(content, stored.Value);
            Assert.Empty(_files.Deleted);
            Assert.Empty(_logger.Entries);
        }

        /// <summary>A card without a background, or with an empty one (a Quote Card), stores nothing and sends no background.</summary>
        /// <param name="empty">True for an empty file, false for no file.</param>
        /// <returns>A task.</returns>
        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public async Task AddConnectCardAsync_NoBackground_StoresNothing(bool empty)
        {
            _repository.Outcome = new ConnectCardSaveResult { Result = 22 };
            var input = Form(empty ? Upload([], "cover.png") : null);
            input.TypeId = ConnectCardLimits.QuoteCardTypeId;

            var result = await Service().AddConnectCardAsync(input);

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(22, result.ResultData);
            Assert.Null(_repository.ReceivedBackground);
            Assert.Empty(_files.Files);
        }

        /// <summary>A background whose bytes are not a JPEG or PNG image answers UnprocessableEntity, whatever its name, with nothing stored or recorded.</summary>
        /// <param name="content">The name of the content.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(NotImages))]
        public async Task AddConnectCardAsync_NotAnImage_ReturnsUnprocessableWithNothingStored(string content)
        {
            var result = await Service().AddConnectCardAsync(Form(Upload(_notImages[content], "cover.png")));

            Assert.Equal(ErrorCodes.UnprocessableEntity, result.StatusCode);
            Assert.Equal(ParishMessages.ConnectCardImageInvalid, result.StatusMessage);
            Assert.Null(result.ResultData);
            Assert.Empty(_repository.Calls);
            Assert.Empty(_files.Files);
            Assert.Empty(_files.Deleted);
        }

        /// <summary>A refused insert answers the mapped status without data and removes the background it stored.</summary>
        /// <param name="status">The procedure outcome.</param>
        /// <param name="code">The expected status code.</param>
        /// <param name="message">The expected message.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(Refusals))]
        public async Task AddConnectCardAsync_Refused_ReturnsTheMappedStatusAndRemovesTheBackground(ConnectCardSaveStatus status, int code, string message)
        {
            _repository.Outcome = new ConnectCardSaveResult { Result = (int)status };

            var result = await Service().AddConnectCardAsync(Form());

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Null(result.ResultData);
            Assert.Empty(_files.Files);
            Assert.Equal([Stored(_repository.ReceivedBackground!.StoredFileName)], _files.Deleted);
            Assert.Empty(_logger.Entries);
        }

        /// <summary>A refused insert without a background removes nothing.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task AddConnectCardAsync_RefusedWithoutABackground_RemovesNothing()
        {
            _repository.Outcome = new ConnectCardSaveResult { Result = (int)ConnectCardSaveStatus.TypeFieldsInvalid };

            var result = await Service().AddConnectCardAsync(Form(null));

            Assert.Equal(ErrorCodes.UnprocessableEntity, result.StatusCode);
            Assert.Equal(ParishMessages.ConnectCardTypeFieldsInvalid, result.StatusMessage);
            Assert.Empty(_files.Deleted);
        }

        /// <summary>An add outcome that is neither an identifier nor a known refusal is a failed save and removes the background.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task AddConnectCardAsync_UnknownOutcome_IsAFailedSave()
        {
            _repository.Outcome = new ConnectCardSaveResult { Result = -50 };

            var result = await Service().AddConnectCardAsync(Form());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.SaveFailed, result.StatusMessage);
            Assert.Single(_files.Deleted);
        }

        /// <summary>A failed insert answers InternalServerError, logs the error and removes the background.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task AddConnectCardAsync_RepositoryThrows_ReturnsInternalServerErrorAndRemovesTheBackground()
        {
            _repository.Throws = true;

            var result = await Service().AddConnectCardAsync(Form());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
            Assert.Empty(_files.Files);
            Assert.Equal([Stored(_repository.ReceivedBackground!.StoredFileName)], _files.Deleted);
            Assert.Equal([ParishLogMessages.SaveConnectCardFailed], Logged(LogLevel.Error));
            Assert.Equal("Error while saving a connect card of parish 12 by user 7", Assert.Single(_logger.Entries).Message);
        }

        /// <summary>A background that cannot be stored answers InternalServerError without a database call or a removal.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task AddConnectCardAsync_StoreFails_ReturnsInternalServerErrorWithoutRecording()
        {
            _files.SaveThrows = true;

            var result = await Service().AddConnectCardAsync(Form());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Empty(_repository.Calls);
            Assert.Empty(_files.Deleted);
        }

        /// <summary>A removal of the stale background that fails still answers the refusal and logs a warning.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task AddConnectCardAsync_CleanupFails_StillAnswersTheRefusal()
        {
            _repository.Outcome = new ConnectCardSaveResult { Result = (int)ConnectCardSaveStatus.Exists };
            _files.DeleteThrows = true;

            var result = await Service().AddConnectCardAsync(Form());

            Assert.Equal(ErrorCodes.Conflict, result.StatusCode);
            Assert.Equal(ParishMessages.ConnectCardNameExists, result.StatusMessage);
            Assert.Equal([ParishLogMessages.ConnectCardFileCleanupFailed], Logged(LogLevel.Warning));
            Assert.Empty(Logged(LogLevel.Error));
        }

        #endregion Add

        #region Gallery images

        /// <summary>A gallery image is stored under a server-chosen name with the extension of its signature, then recorded, and answers Created with its id.</summary>
        /// <param name="kind">The kind of image.</param>
        /// <param name="extension">The expected stored extension.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(Signatures))]
        public async Task AddImageAsync_AcceptedImage_StoresItAndReturnsCreated(string kind, string extension)
        {
            _repository.RowOutcome = new ConnectCardOutcomeResult { Result = 41 };
            byte[] content = Content(kind);

            var result = await Service().AddImageAsync(ImageForm(Upload(content, "C:\\photos\\Altar.png")));

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(ErrorMessages.SavedSuccessfully, result.StatusMessage);
            Assert.Equal(41, result.ResultData);
            var saved = Assert.IsType<ConnectCardImageSaveDTO>(_repository.ReceivedArgument);
            Assert.Equal(5, saved.CardId);
            Assert.Equal(content.Length, saved.SizeBytes);
            Assert.Matches("^[0-9a-f]{32}\\" + extension + "$", saved.StoredFileName);
            var stored = Assert.Single(_files.Files);
            Assert.Equal(Stored(saved.StoredFileName), stored.Key);
            Assert.Equal(content, stored.Value);
            Assert.Empty(_files.Deleted);
        }

        /// <summary>An upload without an image, or with an empty one, answers BadRequest without writing.</summary>
        /// <param name="empty">True for an empty file, false for no file.</param>
        /// <returns>A task.</returns>
        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public async Task AddImageAsync_NoImageOrEmpty_ReturnsBadRequestWithoutWriting(bool empty)
        {
            var input = ImageForm();
            input.File = empty ? Upload([], "gallery.png") : null;

            var result = await Service().AddImageAsync(input);

            Assert.Equal(ErrorCodes.BadRequest, result.StatusCode);
            Assert.Equal(ParishMessages.ConnectCardImageRequired, result.StatusMessage);
            Assert.Empty(_repository.Calls);
            Assert.Empty(_files.Files);
        }

        /// <summary>An upload whose bytes are not a JPEG or PNG image answers UnprocessableEntity with nothing stored or recorded.</summary>
        /// <param name="content">The name of the content.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(NotImages))]
        public async Task AddImageAsync_NotAnImage_ReturnsUnprocessableWithNothingStored(string content)
        {
            var result = await Service().AddImageAsync(ImageForm(Upload(_notImages[content], "gallery.jpg")));

            Assert.Equal(ErrorCodes.UnprocessableEntity, result.StatusCode);
            Assert.Equal(ParishMessages.ConnectCardImageInvalid, result.StatusMessage);
            Assert.Empty(_repository.Calls);
            Assert.Empty(_files.Files);
            Assert.Empty(_files.Deleted);
        }

        /// <summary>A refused image (the eleventh image -3, not a Gallery Card of the caller) answers the mapped status and removes the stored image.</summary>
        /// <param name="status">The procedure outcome.</param>
        /// <param name="code">The expected status code.</param>
        /// <param name="message">The expected message.</param>
        /// <returns>A task.</returns>
        [Theory]
        [InlineData(ConnectCardSaveStatus.ImagesTooMany, ErrorCodes.Conflict, ParishMessages.ConnectCardImagesTooMany)]
        [InlineData(ConnectCardSaveStatus.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(ConnectCardSaveStatus.NotAuthor, ErrorCodes.Forbidden, ParishMessages.ConnectCardNotAuthor)]
        public async Task AddImageAsync_Refused_ReturnsTheMappedStatusAndRemovesTheImage(ConnectCardSaveStatus status, int code, string message)
        {
            _repository.RowOutcome = new ConnectCardOutcomeResult { Result = (int)status };

            var result = await Service().AddImageAsync(ImageForm());

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Null(result.ResultData);
            Assert.Empty(_files.Files);
            Assert.Equal([Stored(Assert.IsType<ConnectCardImageSaveDTO>(_repository.ReceivedArgument).StoredFileName)], _files.Deleted);
        }

        /// <summary>A failed image insert answers InternalServerError, logs the error with the card and removes the stored image.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task AddImageAsync_RepositoryThrows_ReturnsInternalServerErrorAndRemovesTheImage()
        {
            _repository.Throws = true;

            var result = await Service().AddImageAsync(ImageForm());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Empty(_files.Files);
            Assert.Single(_files.Deleted);
            Assert.Equal([ParishLogMessages.SaveConnectCardImageFailed], Logged(LogLevel.Error));
            Assert.Equal("Error while adding an image to connect card 5 by user 7", Assert.Single(_logger.Entries).Message);
        }

        /// <summary>A removed image answers Success and deletes the file the repository named, never one from the request.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task RemoveImageAsync_Done_ReturnsSuccessAndDeletesTheNamedFile()
        {
            _files.Files[Stored("old.png")] = _png;

            var result = await Service().RemoveImageAsync(5, 9);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DeleteSuccess, result.StatusMessage);
            Assert.Equal(5, _repository.ReceivedCardId);
            Assert.Equal(9, _repository.ReceivedArgument);
            Assert.Empty(_files.Files);
            Assert.Equal([Stored("old.png")], _files.Deleted);
        }

        /// <summary>A removal without a named file answers Success and deletes nothing.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task RemoveImageAsync_DoneWithoutAFileName_DeletesNothing()
        {
            _repository.RemoveOutcome = new ConnectCardImageDeleteResult { Result = (int)ConnectCardSaveStatus.Done, StoredFileName = null };

            var result = await Service().RemoveImageAsync(5, 9);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Empty(_files.Deleted);
        }

        /// <summary>A refused removal answers the mapped status and deletes no file, even when the repository names one.</summary>
        /// <param name="status">The procedure outcome.</param>
        /// <param name="code">The expected status code.</param>
        /// <param name="message">The expected message.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(Refusals))]
        public async Task RemoveImageAsync_Refused_ReturnsTheMappedStatusAndDeletesNothing(ConnectCardSaveStatus status, int code, string message)
        {
            _repository.RemoveOutcome = new ConnectCardImageDeleteResult { Result = (int)status, StoredFileName = "old.png" };

            var result = await Service().RemoveImageAsync(5, 9);

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Empty(_files.Deleted);
        }

        /// <summary>A file that cannot be deleted does not fail the removal and is logged as a warning.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task RemoveImageAsync_FileCannotBeDeleted_StillAnswersSuccess()
        {
            _files.DeleteThrows = true;

            var result = await Service().RemoveImageAsync(5, 9);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DeleteSuccess, result.StatusMessage);
            Assert.Equal([ParishLogMessages.ConnectCardFileCleanupFailed], Logged(LogLevel.Warning));
            Assert.Equal("The connect card file old.png could not be removed", Assert.Single(_logger.Entries).Message);
        }

        #endregion Gallery images

        #region Update

        /// <summary>An update without a new background keeps the current one: nothing is stored or removed and the repository gets no background.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task UpdateConnectCardAsync_NoNewBackground_KeepsTheCurrentOne()
        {
            var input = UpdateForm();

            var result = await Service().UpdateConnectCardAsync(input);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.UpdatedSuccessfully, result.StatusMessage);
            Assert.Equal("Updated Successfully.", result.StatusMessage);
            Assert.Null(result.ResultData);
            Assert.Same(input, _repository.ReceivedArgument);
            Assert.Null(_repository.ReceivedBackground);
            Assert.Empty(_files.Files);
            Assert.Empty(_files.Deleted);
        }

        /// <summary>A done update with a new background stores it first, sends it with the row, and removes the replaced background the procedure names.</summary>
        /// <param name="kind">The kind of image.</param>
        /// <param name="extension">The expected stored extension.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(Signatures))]
        public async Task UpdateConnectCardAsync_NewBackground_StoresItAndRemovesThePrevious(string kind, string extension)
        {
            _files.Files[Stored("old.png")] = _png;
            _repository.Outcome = new ConnectCardSaveResult { Result = (int)ConnectCardSaveStatus.Done, PreviousFileName = "old.png" };

            var result = await Service().UpdateConnectCardAsync(UpdateForm(Upload(Content(kind), "new" + extension)));

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            var background = Assert.IsType<ConnectCardFileDTO>(_repository.ReceivedBackground);
            Assert.EndsWith(extension, background.StoredFileName, StringComparison.Ordinal);
            Assert.Equal("new" + extension, background.OriginalFileName);
            Assert.Equal([Stored(background.StoredFileName)], _files.Files.Keys);
            Assert.Equal([Stored("old.png")], _files.Deleted);
        }

        /// <summary>A done update that removed the background (RemoveBackground) deletes the file the procedure names.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task UpdateConnectCardAsync_BackgroundRemoved_DeletesTheNamedFile()
        {
            _files.Files[Stored("old.jpg")] = _jpeg;
            _repository.Outcome = new ConnectCardSaveResult { Result = (int)ConnectCardSaveStatus.Done, PreviousFileName = "old.jpg" };
            var input = UpdateForm();
            input.RemoveBackground = true;

            var result = await Service().UpdateConnectCardAsync(input);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Null(_repository.ReceivedBackground);
            Assert.True(Assert.IsType<ConnectCardUpdateDTO>(_repository.ReceivedArgument).RemoveBackground);
            Assert.Empty(_files.Files);
            Assert.Equal([Stored("old.jpg")], _files.Deleted);
        }

        /// <summary>A new background whose bytes are not a JPEG or PNG image answers UnprocessableEntity with nothing stored, recorded or removed.</summary>
        /// <param name="content">The name of the content.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(NotImages))]
        public async Task UpdateConnectCardAsync_NotAnImage_ReturnsUnprocessableWithNothingChanged(string content)
        {
            var result = await Service().UpdateConnectCardAsync(UpdateForm(Upload(_notImages[content], "new.png")));

            Assert.Equal(ErrorCodes.UnprocessableEntity, result.StatusCode);
            Assert.Equal(ParishMessages.ConnectCardImageInvalid, result.StatusMessage);
            Assert.Empty(_repository.Calls);
            Assert.Empty(_files.Files);
            Assert.Empty(_files.Deleted);
        }

        /// <summary>A refused update (neither the author nor the Pastor 403 among them) with a new background removes the new file and never the one the procedure names.</summary>
        /// <param name="status">The procedure outcome.</param>
        /// <param name="code">The expected status code.</param>
        /// <param name="message">The expected message.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(Refusals))]
        public async Task UpdateConnectCardAsync_RefusedWithANewBackground_RemovesTheNewFile(ConnectCardSaveStatus status, int code, string message)
        {
            _files.Files[Stored("old.png")] = _png;
            _repository.Outcome = new ConnectCardSaveResult { Result = (int)status, PreviousFileName = "old.png" };

            var result = await Service().UpdateConnectCardAsync(UpdateForm(Upload(_png, "new.png")));

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Equal([Stored(_repository.ReceivedBackground!.StoredFileName)], _files.Deleted);
            Assert.Equal([Stored("old.png")], _files.Files.Keys);
            Assert.Empty(_logger.Entries);
        }

        /// <summary>A refused update without a new background removes nothing.</summary>
        /// <param name="status">The procedure outcome.</param>
        /// <param name="code">The expected status code.</param>
        /// <param name="message">The expected message.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(Refusals))]
        public async Task UpdateConnectCardAsync_RefusedWithoutANewBackground_RemovesNothing(ConnectCardSaveStatus status, int code, string message)
        {
            _repository.Outcome = new ConnectCardSaveResult { Result = (int)status, PreviousFileName = "old.png" };

            var result = await Service().UpdateConnectCardAsync(UpdateForm());

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Empty(_files.Deleted);
        }

        /// <summary>A failed update answers InternalServerError, logs the error and removes the new background.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task UpdateConnectCardAsync_RepositoryThrows_ReturnsInternalServerErrorAndRemovesTheNewFile()
        {
            _repository.Throws = true;

            var result = await Service().UpdateConnectCardAsync(UpdateForm(Upload(_jpeg, "new.jpg")));

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Empty(_files.Files);
            Assert.Equal([Stored(_repository.ReceivedBackground!.StoredFileName)], _files.Deleted);
            Assert.Equal([ParishLogMessages.SaveConnectCardFailed], Logged(LogLevel.Error));
        }

        /// <summary>An update outcome that is neither Done nor a known refusal is a failed save and removes the new background.</summary>
        /// <param name="outcome">The procedure outcome.</param>
        /// <returns>A task.</returns>
        [Theory]
        [InlineData(2)]
        [InlineData(-50)]
        public async Task UpdateConnectCardAsync_UnknownOutcome_IsAFailedSave(int outcome)
        {
            _repository.Outcome = new ConnectCardSaveResult { Result = outcome, PreviousFileName = "old.png" };

            var result = await Service().UpdateConnectCardAsync(UpdateForm(Upload(_png, "new.png")));

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.SaveFailed, result.StatusMessage);
            Assert.Equal([Stored(_repository.ReceivedBackground!.StoredFileName)], _files.Deleted);
        }

        #endregion Update

        #region Delete

        /// <summary>A done delete answers Success with "Deleted Successfully." and keeps the background and the gallery images.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task DeleteConnectCardAsync_Done_ReturnsDeletedAndKeepsTheFiles()
        {
            _files.Files[Stored("cover.png")] = _png;

            var result = await Service().DeleteConnectCardAsync(5);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DeleteSuccess, result.StatusMessage);
            Assert.Equal("Deleted Successfully.", result.StatusMessage);
            Assert.Equal(5, _repository.ReceivedArgument);
            Assert.Equal([nameof(IConnectCardRepository.DeleteAsync)], _repository.Calls);
            Assert.Empty(_files.Deleted);
            Assert.Single(_files.Files);
        }

        /// <summary>A refused delete (neither the author nor the Pastor 403 among them) answers the mapped status.</summary>
        /// <param name="status">The procedure outcome.</param>
        /// <param name="code">The expected status code.</param>
        /// <param name="message">The expected message.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(Refusals))]
        public async Task DeleteConnectCardAsync_Refused_ReturnsTheMappedStatus(ConnectCardSaveStatus status, int code, string message)
        {
            _repository.RowOutcome = new ConnectCardOutcomeResult { Result = (int)status };

            var result = await Service().DeleteConnectCardAsync(5);

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Empty(_files.Deleted);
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
            var noImage = ImageForm();
            noImage.File = null;

            ResultArgs[] results =
            [
                await service.GetConnectCardsAsync(new ConnectCardQueryDTO()), await service.GetConnectCardAsync(5), await service.GetOptionsAsync(),
                await service.GetBackgroundAsync(5), await service.GetImageAsync(5, 9), await service.AddConnectCardAsync(Form()), await service.AddImageAsync(ImageForm()),
                await service.AddImageAsync(noImage), await service.UpdateConnectCardAsync(UpdateForm(Upload(_png, "new.png"))), await service.DeleteConnectCardAsync(5),
                await service.RemoveImageAsync(5, 9), await service.GetConnectCardAsync(0), await service.RemoveImageAsync(0, 0)
            ];

            Assert.All(results, result => Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode));
            Assert.All(results, result => Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage));
            Assert.All(results, result => Assert.Null(result.ResultData));
            Assert.Empty(_repository.Calls);
            Assert.Empty(_files.Files);
            Assert.Empty(_files.Deleted);
            Assert.Empty(_logger.Entries);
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
                await service.GetConnectCardsAsync(new ConnectCardQueryDTO()), await service.GetConnectCardAsync(5), await service.GetOptionsAsync(),
                await service.GetBackgroundAsync(5), await service.GetImageAsync(6, 9), await service.AddConnectCardAsync(Form(null)), await service.AddImageAsync(ImageForm()),
                await service.UpdateConnectCardAsync(UpdateForm()), await service.DeleteConnectCardAsync(5), await service.RemoveImageAsync(6, 9)
            ];

            Assert.All(results, result => Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode));
            Assert.All(results, result => Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage));
            Assert.All(results, result => Assert.Null(result.ResultData));
            Assert.Equal(
                [
                    ParishLogMessages.GetConnectCardsFailed, ParishLogMessages.GetConnectCardsFailed, ParishLogMessages.GetConnectCardsFailed,
                    ParishLogMessages.GetConnectCardFileFailed, ParishLogMessages.GetConnectCardFileFailed, ParishLogMessages.SaveConnectCardFailed,
                    ParishLogMessages.SaveConnectCardImageFailed, ParishLogMessages.SaveConnectCardFailed, ParishLogMessages.DeleteConnectCardFailed,
                    ParishLogMessages.DeleteConnectCardImageFailed
                ],
                Logged(LogLevel.Error));
            Assert.Equal(
                [
                    "Error while reading the connect cards of parish 12", "Error while reading the connect cards of parish 12", "Error while reading the connect cards of parish 12",
                    "Error while reading an image of connect card 5", "Error while reading an image of connect card 6", "Error while saving a connect card of parish 12 by user 7",
                    "Error while adding an image to connect card 5 by user 7", "Error while saving a connect card of parish 12 by user 7", "Error while deleting connect card 5 by user 7",
                    "Error while removing image 9 of connect card 6 by user 7"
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
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().GetConnectCardsAsync(null!));
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().AddConnectCardAsync(null!));
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().AddImageAsync(null!));
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().UpdateConnectCardAsync(null!));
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
        public void MapRefusal_EveryRefusal_MapsToItsStatusAndMessage(ConnectCardSaveStatus status, int code, string message)
        {
            var (statusCode, statusMessage) = ConnectCardService.MapRefusal(status);

            Assert.Equal(code, statusCode);
            Assert.Equal(message, statusMessage);
        }

        /// <summary>MapRefusal answers a failed save for Done (not a refusal) and for an unknown outcome.</summary>
        /// <param name="status">The procedure outcome.</param>
        [Theory]
        [InlineData(ConnectCardSaveStatus.Done)]
        [InlineData((ConnectCardSaveStatus)(-50))]
        [InlineData((ConnectCardSaveStatus)2)]
        public void MapRefusal_DoneOrUnknown_IsAFailedSave(ConnectCardSaveStatus status)
        {
            var (statusCode, statusMessage) = ConnectCardService.MapRefusal(status);

            Assert.Equal(ErrorCodes.InternalServerError, statusCode);
            Assert.Equal(ErrorMessages.SaveFailed, statusMessage);
        }

        /// <summary>Every value of ConnectCardSaveStatus is covered by the refusal rows or is Done, with the procedure's codes.</summary>
        [Fact]
        public void Refusals_CoverEveryOutcome()
        {
            ConnectCardSaveStatus[] covered = [.. Refusals.Select(row => (ConnectCardSaveStatus)row[0]), ConnectCardSaveStatus.Done];

            Assert.Equal(Enum.GetValues<ConnectCardSaveStatus>().Order(), covered.Order());
            Assert.Equal([-99, -7, -6, -5, -3, 0, 1], Enum.GetValues<ConnectCardSaveStatus>().Select(status => (int)status).Order());
        }

        /// <summary>The refusal messages are the catalog texts.</summary>
        [Fact]
        public void RefusalMessages_AreTheCatalogTexts()
        {
            Assert.Equal("Card Name Already Exists.", ParishMessages.ConnectCardNameExists);
            Assert.Equal("Only The Author Or The Pastor Can Change Or Delete This Card.", ParishMessages.ConnectCardNotAuthor);
            Assert.Equal("The Fields Do Not Fit The Card Type.", ParishMessages.ConnectCardTypeFieldsInvalid);
            Assert.Equal("A Selected Role Is Not Valid.", ParishMessages.ConnectCardRoleInvalid);
            Assert.Equal("A Gallery Card Can Have At Most 10 Images.", ParishMessages.ConnectCardImagesTooMany);
            Assert.Equal("ConnectCards", ParishFilePaths.ConnectCardFolder);
        }

        #endregion MapRefusal

        #region Repository

        /// <summary>The repository takes the user, the parish and the role from the context: no method of its interface takes one or an audit value.</summary>
        [Fact]
        public void Repository_TakesTheUserParishAndRoleFromTheContext()
        {
            Assert.Contains(typeof(ConnectCardRepository).GetConstructors().Single().GetParameters(), parameter => parameter.ParameterType == typeof(UserContextData));
            Assert.All(
                typeof(IConnectCardRepository).GetMethods().SelectMany(method => method.GetParameters()),
                parameter => Assert.False(parameter.Name is "parishId" or "userId" or "roleId" or "authorId" or "createdBy" or "updatedBy"));
        }

        /// <summary>The list sends the context's parish, user and role with ActionId 5, the type filter and the paging values.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Repository_GetList_SendsTheContextAndTheQuery()
        {
            var handler = new RecordingDapperHandler();
            var query = new ConnectCardQueryDTO { PageNumber = 2, PageSize = 25, Search = "We", SortBy = "type", SortDescending = true, TypeId = ConnectCardLimits.QuoteCardTypeId };

            await new ConnectCardRepository(handler, OtherUser()).GetListAsync(query);

            var call = Assert.Single(handler.Calls);
            AssertScope(call, DefaultNumber.Five);
            Assert.Equal((byte)6, call.Parameters.Get<byte?>(Params.ConnectCard.TypeId));
            Assert.Equal(2, call.Parameters.Get<int>(Params.Common.PageNumber));
            Assert.Equal(25, call.Parameters.Get<int>(Params.Common.PageSize));
            Assert.Equal("We", call.Parameters.Get<string>(Params.Common.Search));
            Assert.Equal("type", call.Parameters.Get<string>(Params.Common.SortBy));
            Assert.True(call.Parameters.Get<bool>(Params.Common.SortDescending));
        }

        /// <summary>The reads send the context's parish, user and role with their ActionIds (4 card, 6 options, 9 image, 10 background) and their ids.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Repository_Reads_SendTheContextAndTheIds()
        {
            var handler = new RecordingDapperHandler();
            var repository = new ConnectCardRepository(handler, OtherUser());

            await repository.GetByIdAsync(5);
            await repository.GetOptionsAsync();
            await repository.GetImageFileAsync(5, 9);
            await repository.GetBackgroundFileAsync(7);

            Assert.Equal(4, handler.Calls.Count);
            AssertScope(handler.Calls[0], DefaultNumber.Four);
            Assert.Equal(5, handler.Calls[0].Parameters.Get<int>(Params.Common.Id));
            AssertScope(handler.Calls[1], DefaultNumber.Six);
            AssertScope(handler.Calls[2], DefaultNumber.Nine);
            Assert.Equal(5, handler.Calls[2].Parameters.Get<int>(Params.Common.Id));
            Assert.Equal(9, handler.Calls[2].Parameters.Get<int>(Params.ConnectCard.ImageId));
            AssertScope(handler.Calls[3], DefaultNumber.Ten);
            Assert.Equal(7, handler.Calls[3].Parameters.Get<int>(Params.Common.Id));
        }

        /// <summary>The add sends the context's parish, user (the author) and role with ActionId 1, the type, the form and the stored background.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Repository_Add_SendsTheContextTheFormAndTheBackground()
        {
            var handler = new RecordingDapperHandler();
            var input = Form(null);
            input.Footer = "Peace";

            await new ConnectCardRepository(handler, OtherUser()).AddAsync(input, new ConnectCardFileDTO { OriginalFileName = "cover.png", StoredFileName = "stored.png" });

            var call = Assert.Single(handler.Calls);
            AssertScope(call, DefaultNumber.One);
            Assert.Equal((byte)1, call.Parameters.Get<byte>(Params.ConnectCard.TypeId));
            Assert.Equal("Welcome", call.Parameters.Get<string>(Params.Common.Name));
            Assert.Equal(new DateTime(2026, 11, 1), call.Parameters.Get<DateTime?>(Params.ConnectCard.DateFrom));
            Assert.Equal(new DateTime(2026, 11, 30), call.Parameters.Get<DateTime?>(Params.ConnectCard.DateTo));
            Assert.Equal("Welcome home.", call.Parameters.Get<string>(Params.ConnectCard.Content));
            Assert.Equal("Peace", call.Parameters.Get<string>(Params.ConnectCard.Footer));
            Assert.Null(call.Parameters.Get<string>(Params.ConnectCard.Link));
            Assert.Equal("cover.png", call.Parameters.Get<string>(Params.ConnectCard.BackgroundOriginalName));
            Assert.Equal("stored.png", call.Parameters.Get<string>(Params.ConnectCard.BackgroundStoredName));
            Assert.DoesNotContain(Params.Common.Id.TrimStart('@'), call.Parameters.ParameterNames);
        }

        /// <summary>The update sends the context's parish, user and role with ActionId 2, the identifier and the removal, and the background only when one was stored.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Repository_Update_SendsTheBackgroundOnlyWhenStored()
        {
            var handler = new RecordingDapperHandler();
            var repository = new ConnectCardRepository(handler, OtherUser());
            var input = UpdateForm();
            input.RemoveBackground = true;

            await repository.UpdateAsync(input, null);
            await repository.UpdateAsync(UpdateForm(), new ConnectCardFileDTO { OriginalFileName = "new.jpg", StoredFileName = "stored.jpg" });

            Assert.Equal(2, handler.Calls.Count);
            Assert.All(handler.Calls, call => AssertScope(call, DefaultNumber.Two));
            Assert.All(handler.Calls, call => Assert.Equal(5, call.Parameters.Get<int>(Params.Common.Id)));
            Assert.DoesNotContain(Params.ConnectCard.BackgroundStoredName.TrimStart('@'), handler.Calls[0].Parameters.ParameterNames);
            Assert.DoesNotContain(Params.ConnectCard.BackgroundOriginalName.TrimStart('@'), handler.Calls[0].Parameters.ParameterNames);
            Assert.True(handler.Calls[0].Parameters.Get<bool>(Params.ConnectCard.RemoveBackground));
            Assert.Equal("stored.jpg", handler.Calls[1].Parameters.Get<string>(Params.ConnectCard.BackgroundStoredName));
            Assert.False(handler.Calls[1].Parameters.Get<bool>(Params.ConnectCard.RemoveBackground));
            Assert.DoesNotContain(Params.ConnectCard.TypeId.TrimStart('@'), handler.Calls[1].Parameters.ParameterNames);
        }

        /// <summary>The image add, the delete and the image removal send the context's parish, user and role with ActionIds 7, 3 and 8.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Repository_Writes_SendTheContextAndTheIds()
        {
            var handler = new RecordingDapperHandler();
            var repository = new ConnectCardRepository(handler, OtherUser());

            await repository.AddImageAsync(new ConnectCardImageSaveDTO { CardId = 5, OriginalFileName = "a.png", StoredFileName = "s.png", SizeBytes = 12 });
            await repository.DeleteAsync(5);
            await repository.RemoveImageAsync(5, 9);

            Assert.Equal(3, handler.Calls.Count);
            AssertScope(handler.Calls[0], DefaultNumber.Seven);
            Assert.Equal(5, handler.Calls[0].Parameters.Get<int>(Params.Common.Id));
            Assert.Equal("a.png", handler.Calls[0].Parameters.Get<string>(Params.ConnectCard.OriginalFileName));
            Assert.Equal("s.png", handler.Calls[0].Parameters.Get<string>(Params.ConnectCard.StoredFileName));
            Assert.Equal(12, handler.Calls[0].Parameters.Get<int>(Params.ConnectCard.SizeBytes));
            AssertScope(handler.Calls[1], DefaultNumber.Three);
            Assert.Equal(5, handler.Calls[1].Parameters.Get<int>(Params.Common.Id));
            AssertScope(handler.Calls[2], DefaultNumber.Eight);
            Assert.Equal(5, handler.Calls[2].Parameters.Get<int>(Params.Common.Id));
            Assert.Equal(9, handler.Calls[2].Parameters.Get<int>(Params.ConnectCard.ImageId));
        }

        /// <summary>The role table holds each role once, in the column of Parish.ConnectCardAudienceType, and is empty for no role.</summary>
        [Fact]
        public void Repository_RoleTable_HoldsEachRoleOnce()
        {
            using var table = ConnectCardRepository.ToRoleTable([4, 4, 6]);
            using var empty = ConnectCardRepository.ToRoleTable([]);

            Assert.Equal(nameof(ConnectCardBaseDTO.RoleIds), Assert.Single(table.Columns.Cast<DataColumn>()).ColumnName);
            Assert.Equal([4, 6], table.Rows.Cast<DataRow>().Select(row => (int)row[0]));
            Assert.Empty(empty.Rows);
        }

        #endregion Repository

        /// <summary>An add stores the rich text reduced to the allow-list (P67): the script and the event attribute are gone before the repository is called.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task AddConnectCardAsync_RichText_PassesTheSanitisedHtml()
        {
            var input = Form();
            input.Content = "<p onclick=\"steal()\">Mass at <strong>nine</strong><script>alert(1)</script></p>";

            await Service().AddConnectCardAsync(input);

            Assert.Equal("<p>Mass at <strong>nine</strong></p>", input.Content);
            Assert.Same(input, _repository.ReceivedArgument);
        }

        /// <summary>An update with rich text holding no text left after sanitising sends no content (the procedure then refuses a Page Card, -6).</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task UpdateConnectCardAsync_OnlyAScript_PassesNoContent()
        {
            var input = UpdateForm();
            input.Content = "<script>alert(1)</script>";

            await Service().UpdateConnectCardAsync(input);

            Assert.Null(input.Content);
            Assert.Same(input, _repository.ReceivedArgument);
        }
    }
}
