namespace CatholicConnect.Parish.Application.Tests.Services.Post
{
    /// <summary>
    /// Tests for <see cref="PostService"/>: the kind passed on to every repository call; the list, the read, the options and the image read (found, not found, a
    /// row whose file is missing, a non-positive id without a database call, the content type from the stored extension); the add and the update that refuse an
    /// image on a forum post before anything is stored, check a blog image's signature (JPEG or PNG, else 422 with nothing stored), store it under a
    /// server-chosen name with the extension of its signature before the row, remove it when the row is refused or fails, and remove the replaced or removed
    /// image after a done update; the delete that keeps the image; every outcome of MapRefusal; the unauthenticated refusal without a database call; the logged
    /// exception paths with the kind and the context's values; the null inputs; and the repository that sends the parish, the user, the role and the kind.
    /// </summary>
    public class PostServiceTests
    {
        private static readonly byte[] _png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 4, 5, 6, 7];
        private static readonly byte[] _jpeg = [0xFF, 0xD8, 0xFF, 0xDB, 0x00, 0x43, 0x00, 0x08];

        private static readonly Dictionary<string, byte[]> _notImages = new()
        {
            ["pdf"] = [0x25, 0x50, 0x44, 0x46, 0x2D, 0x31, 0x2E, 0x37],
            ["gif"] = [0x47, 0x49, 0x46, 0x38, 0x37, 0x61, 1, 2],
            ["short png"] = [0x89, 0x50, 0x4E],
            ["text"] = [.. Encoding.ASCII.GetBytes("not an image")]
        };

        private readonly FakePostRepository _repository = new();
        private readonly FakeFileHandlerService _files = new();
        private readonly MessageLogger<PostService> _logger = new();

        /// <summary>Gets every refused outcome of the procedure with the status code and message MapRefusal gives it.</summary>
        public static TheoryData<PostSaveStatus, int, string> Refusals { get; } = new()
        {
            { PostSaveStatus.Exists, ErrorCodes.Conflict, ParishMessages.PostTitleExists },
            { PostSaveStatus.ImageNotAllowed, ErrorCodes.UnprocessableEntity, ParishMessages.PostImageNotAllowed },
            { PostSaveStatus.NotAuthor, ErrorCodes.Forbidden, ErrorMessages.Forbidden },
            { PostSaveStatus.TagInvalid, ErrorCodes.UnprocessableEntity, ParishMessages.PostTagInvalid },
            { PostSaveStatus.CategoryInvalid, ErrorCodes.UnprocessableEntity, ParishMessages.PostCategoryInvalid },
            { PostSaveStatus.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound }
        };

        /// <summary>Gets both post kinds.</summary>
        public static TheoryData<PostKind> Kinds { get; } = [PostKind.Blog, PostKind.Forum];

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
        private PostService Service(UserContextData? user = null)
        {
            return new PostService(_repository, _files, user ?? TestUsers.SignedIn(), _logger);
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
            return new FormFile(new MemoryStream(content), 0, content.Length, "image", name);
        }

        /// <summary>A valid add form.</summary>
        /// <param name="image">The image, or null for none.</param>
        /// <returns>The form.</returns>
        private static PostDTO Form(IFormFile? image = null)
        {
            return new PostDTO { Title = "Advent Thoughts", PostDate = new DateTime(2026, 11, 29), Content = "Prepare the way.", MediaLink = "https://example.com/v", CategoryId = 3, IsActive = true, TagIds = [1, 2, 1], Image = image };
        }

        /// <summary>A valid edit form.</summary>
        /// <param name="image">The new image, or null to keep the current one.</param>
        /// <returns>The form.</returns>
        private static PostUpdateDTO UpdateForm(IFormFile? image = null)
        {
            return new PostUpdateDTO { Id = 7, Title = "Advent Thoughts", PostDate = new DateTime(2026, 11, 30), Content = "Prepare the way!", CategoryId = 3, TagIds = [2], Image = image };
        }

        /// <summary>The path of a stored file under the post folder.</summary>
        /// <param name="fileName">The stored file name.</param>
        /// <returns>The path the fake file handler keys it by.</returns>
        private static string Stored(string fileName)
        {
            return $"{ParishFilePaths.PostFolder}/{fileName}";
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

        /// <summary>Asserts the procedure, the action, the kind and the parish, user and role of <see cref="OtherUser"/> of one recorded call.</summary>
        /// <param name="call">The recorded call.</param>
        /// <param name="action">The expected ActionId.</param>
        /// <param name="kind">The expected kind.</param>
        private static void AssertScope((string Method, string Sql, DynamicParameters Parameters, CommandType CommandType) call, DefaultNumber action, PostKind kind)
        {
            Assert.Equal(StoredProcedure.PostManage, call.Sql);
            Assert.Equal(CommandType.StoredProcedure, call.CommandType);
            Assert.Equal((int)action, call.Parameters.Get<int>(Params.Common.ActionId));
            Assert.Equal(44, call.Parameters.Get<int>(Params.Common.ParishId));
            Assert.Equal((byte)kind, call.Parameters.Get<byte>(Params.Post.Kind));
            Assert.Equal(31, call.Parameters.Get<int>(Params.Authentication.UserId));
            Assert.Equal(5, call.Parameters.Get<int>(Params.Common.RoleId));
        }

        #region Reads

        /// <summary>The list passes the kind and the query on and answers the page.</summary>
        /// <param name="kind">The post kind.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(Kinds))]
        public async Task GetPostsAsync_Page_ReturnsSuccessAndPassesTheKind(PostKind kind)
        {
            var query = new PostQueryDTO { Search = "Ad", CategoryId = 3, TagId = 1 };

            var result = await Service().GetPostsAsync(kind, query);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Page, result.ResultData);
            Assert.Same(query, _repository.ReceivedArgument);
            Assert.Equal([kind], _repository.Kinds);
        }

        /// <summary>The read answers the post, or NotFound when the parish has none of the kind with the id.</summary>
        /// <param name="kind">The post kind.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(Kinds))]
        public async Task GetPostAsync_FoundAndNotFound_ReturnTheirStatus(PostKind kind)
        {
            var post = _repository.Post;
            var found = await Service().GetPostAsync(kind, 7);
            _repository.Post = null;
            var missing = await Service().GetPostAsync(kind, 7);

            Assert.Equal(ErrorCodes.Success, found.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, found.StatusMessage);
            Assert.Same(post, found.ResultData);
            Assert.Equal(ErrorCodes.NotFound, missing.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, missing.StatusMessage);
            Assert.Null(missing.ResultData);
            Assert.Equal(7, _repository.ReceivedArgument);
            Assert.Equal([kind, kind], _repository.Kinds);
        }

        /// <summary>The options read answers the categories and the tags of the kind.</summary>
        /// <param name="kind">The post kind.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(Kinds))]
        public async Task GetOptionsAsync_Lists_ReturnsSuccessWithTheLists(PostKind kind)
        {
            var result = await Service().GetOptionsAsync(kind);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Options, result.ResultData);
            Assert.Equal([kind], _repository.Kinds);
        }

        /// <summary>A non-positive id answers NotFound without a database call in the read, the image read and the delete.</summary>
        /// <param name="id">The identifier.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(NonPositive))]
        public async Task IdMethods_NonPositiveId_ReturnNotFoundWithoutReading(int id)
        {
            var service = Service();

            ResultArgs[] results = [await service.GetPostAsync(PostKind.Blog, id), await service.GetImageAsync(PostKind.Blog, id), await service.DeletePostAsync(PostKind.Forum, id)];

            Assert.All(results, result => Assert.Equal(ErrorCodes.NotFound, result.StatusCode));
            Assert.All(results, result => Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage));
            Assert.All(results, result => Assert.Null(result.ResultData));
            Assert.Empty(_repository.Calls);
            Assert.Empty(_logger.Entries);
        }

        /// <summary>A stored image is answered with the content type of its stored extension, in any case.</summary>
        /// <param name="storedName">The stored file name.</param>
        /// <param name="contentType">The expected content type.</param>
        /// <returns>A task.</returns>
        [Theory]
        [InlineData("stored.png", ParishFilePaths.PngContentType)]
        [InlineData("stored.Png", ParishFilePaths.PngContentType)]
        [InlineData("stored.jpg", ParishFilePaths.JpegContentType)]
        public async Task GetImageAsync_FileStored_ReturnsTheImage(string storedName, string contentType)
        {
            _repository.ImageFile = new PostFileResult { StoredFileName = storedName, OriginalFileName = "photo" };
            _files.Files[Stored(storedName)] = _png;

            var result = await Service().GetImageAsync(PostKind.Blog, 7);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            var file = Assert.IsType<FileDownloadResult>(result.ResultData);
            Assert.Equal(contentType, file.ContentType);
            Assert.Equal(_png, file.Content);
            Assert.Equal(7, _repository.ReceivedArgument);
            Assert.Equal([PostKind.Blog], _repository.Kinds);
            Assert.Empty(_logger.Entries);
        }

        /// <summary>A post without an image answers NotFound without a log entry.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetImageAsync_NoImage_ReturnsNotFound()
        {
            var result = await Service().GetImageAsync(PostKind.Forum, 7);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
            Assert.Null(result.ResultData);
            Assert.Empty(_logger.Entries);
        }

        /// <summary>A row whose file is missing from the folder answers NotFound and logs the missing image with the kind as a warning.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetImageAsync_RowWithoutAFile_ReturnsNotFoundAndLogsAWarning()
        {
            _repository.ImageFile = new PostFileResult { StoredFileName = "missing.png" };

            var result = await Service().GetImageAsync(PostKind.Blog, 7);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Null(result.ResultData);
            Assert.Equal([ParishLogMessages.PostImageMissing], Logged(LogLevel.Warning));
            Assert.Equal("The image of Blog post 7 is missing from the file folder", Assert.Single(_logger.Entries).Message);
        }

        #endregion Reads

        #region Add

        /// <summary>A new blog post stores the image under a server-chosen name with the extension of its signature, then records it, and answers Created.</summary>
        /// <param name="kind">The kind of image.</param>
        /// <param name="extension">The expected stored extension.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(Signatures))]
        public async Task AddPostAsync_BlogWithAnImage_StoresItAndReturnsCreated(string kind, string extension)
        {
            _repository.Outcome = new PostSaveResult { Result = 21 };
            byte[] content = Content(kind);
            var input = Form(Upload(content, "C:\\photos\\Advent Wreath.webp"));

            var result = await Service().AddPostAsync(PostKind.Blog, input);

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(ErrorMessages.SavedSuccessfully, result.StatusMessage);
            Assert.Equal("Saved successfully.", result.StatusMessage);
            Assert.Equal(21, result.ResultData);
            Assert.Same(input, _repository.ReceivedArgument);
            Assert.Equal([PostKind.Blog], _repository.Kinds);
            var image = Assert.IsType<PostFileDTO>(_repository.ReceivedImage);
            Assert.Matches("^[0-9a-f]{32}\\" + extension + "$", image.StoredFileName);
            Assert.True(image.StoredFileName.Length <= PostLimits.StoredFileNameMaxLength);
            var stored = Assert.Single(_files.Files);
            Assert.Equal(Stored(image.StoredFileName), stored.Key);
            Assert.Equal(content, stored.Value);
            Assert.Empty(_files.Deleted);
        }

        /// <summary>A post of either kind without an image, or with an empty one, stores nothing and sends no image.</summary>
        /// <param name="kind">The post kind.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(Kinds))]
        public async Task AddPostAsync_NoImage_StoresNothing(PostKind kind)
        {
            _repository.Outcome = new PostSaveResult { Result = 22 };

            var without = await Service().AddPostAsync(kind, Form());
            var empty = await Service().AddPostAsync(kind, Form(Upload([], "photo.png")));

            Assert.Equal(ErrorCodes.Created, without.StatusCode);
            Assert.Equal(ErrorCodes.Created, empty.StatusCode);
            Assert.Equal(22, without.ResultData);
            Assert.Null(_repository.ReceivedImage);
            Assert.Equal([kind, kind], _repository.Kinds);
            Assert.Empty(_files.Files);
        }

        /// <summary>A forum post with an image is refused before anything is stored or recorded, whatever the image's bytes.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task AddPostAsync_ForumWithAnImage_ReturnsUnprocessableWithNothingStored()
        {
            ResultArgs[] results =
            [
                await Service().AddPostAsync(PostKind.Forum, Form(Upload(_png, "photo.png"))),
                await Service().AddPostAsync(PostKind.Forum, Form(Upload(_notImages["text"], "photo.png")))
            ];

            Assert.All(results, result => Assert.Equal(ErrorCodes.UnprocessableEntity, result.StatusCode));
            Assert.All(results, result => Assert.Equal(ParishMessages.PostImageNotAllowed, result.StatusMessage));
            Assert.All(results, result => Assert.Null(result.ResultData));
            Assert.Empty(_repository.Calls);
            Assert.Empty(_files.Files);
            Assert.Empty(_files.Deleted);
        }

        /// <summary>A blog image whose bytes are not a JPEG or PNG image answers UnprocessableEntity with nothing stored or recorded.</summary>
        /// <param name="content">The name of the content.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(NotImages))]
        public async Task AddPostAsync_NotAnImage_ReturnsUnprocessableWithNothingStored(string content)
        {
            var result = await Service().AddPostAsync(PostKind.Blog, Form(Upload(_notImages[content], "photo.jpg")));

            Assert.Equal(ErrorCodes.UnprocessableEntity, result.StatusCode);
            Assert.Equal(ParishMessages.PostImageInvalid, result.StatusMessage);
            Assert.Empty(_repository.Calls);
            Assert.Empty(_files.Files);
            Assert.Empty(_files.Deleted);
        }

        /// <summary>A refused insert answers the mapped status without data and removes the image it stored.</summary>
        /// <param name="status">The procedure outcome.</param>
        /// <param name="code">The expected status code.</param>
        /// <param name="message">The expected message.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(Refusals))]
        public async Task AddPostAsync_Refused_ReturnsTheMappedStatusAndRemovesTheImage(PostSaveStatus status, int code, string message)
        {
            _repository.Outcome = new PostSaveResult { Result = (int)status };

            var result = await Service().AddPostAsync(PostKind.Blog, Form(Upload(_png, "photo.png")));

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Null(result.ResultData);
            Assert.Empty(_files.Files);
            Assert.Equal([Stored(_repository.ReceivedImage!.StoredFileName)], _files.Deleted);
            Assert.Empty(_logger.Entries);
        }

        /// <summary>A refused insert without an image removes nothing.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task AddPostAsync_RefusedWithoutAnImage_RemovesNothing()
        {
            _repository.Outcome = new PostSaveResult { Result = (int)PostSaveStatus.Exists };

            var result = await Service().AddPostAsync(PostKind.Forum, Form());

            Assert.Equal(ErrorCodes.Conflict, result.StatusCode);
            Assert.Equal(ParishMessages.PostTitleExists, result.StatusMessage);
            Assert.Empty(_files.Deleted);
        }

        /// <summary>An add outcome that is neither an identifier nor a known refusal is a failed save and removes the image.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task AddPostAsync_UnknownOutcome_IsAFailedSave()
        {
            _repository.Outcome = new PostSaveResult { Result = -50 };

            var result = await Service().AddPostAsync(PostKind.Blog, Form(Upload(_jpeg, "photo.jpg")));

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.SaveFailed, result.StatusMessage);
            Assert.Single(_files.Deleted);
        }

        /// <summary>A failed insert answers InternalServerError, logs the error with the kind and removes the image.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task AddPostAsync_RepositoryThrows_ReturnsInternalServerErrorAndRemovesTheImage()
        {
            _repository.Throws = true;

            var result = await Service().AddPostAsync(PostKind.Blog, Form(Upload(_png, "photo.png")));

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
            Assert.Empty(_files.Files);
            Assert.Equal([Stored(_repository.ReceivedImage!.StoredFileName)], _files.Deleted);
            Assert.Equal([ParishLogMessages.SavePostFailed], Logged(LogLevel.Error));
            Assert.Equal("Error while saving a Blog post of parish 12 by user 7", Assert.Single(_logger.Entries).Message);
        }

        /// <summary>An image that cannot be stored answers InternalServerError without a database call or a removal.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task AddPostAsync_StoreFails_ReturnsInternalServerErrorWithoutRecording()
        {
            _files.SaveThrows = true;

            var result = await Service().AddPostAsync(PostKind.Blog, Form(Upload(_png, "photo.png")));

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Empty(_repository.Calls);
            Assert.Empty(_files.Deleted);
        }

        /// <summary>A removal of the stale image that fails still answers the refusal and logs a warning.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task AddPostAsync_CleanupFails_StillAnswersTheRefusal()
        {
            _repository.Outcome = new PostSaveResult { Result = (int)PostSaveStatus.CategoryInvalid };
            _files.DeleteThrows = true;

            var result = await Service().AddPostAsync(PostKind.Blog, Form(Upload(_png, "photo.png")));

            Assert.Equal(ErrorCodes.UnprocessableEntity, result.StatusCode);
            Assert.Equal(ParishMessages.PostCategoryInvalid, result.StatusMessage);
            Assert.Equal([ParishLogMessages.PostFileCleanupFailed], Logged(LogLevel.Warning));
            Assert.Empty(Logged(LogLevel.Error));
        }

        #endregion Add

        #region Update

        /// <summary>An update without a new image keeps the current one: nothing is stored or removed and the repository gets no image.</summary>
        /// <param name="kind">The post kind.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(Kinds))]
        public async Task UpdatePostAsync_NoNewImage_KeepsTheCurrentOne(PostKind kind)
        {
            var input = UpdateForm();

            var result = await Service().UpdatePostAsync(kind, input);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.UpdatedSuccessfully, result.StatusMessage);
            Assert.Equal("Updated successfully.", result.StatusMessage);
            Assert.Null(result.ResultData);
            Assert.Same(input, _repository.ReceivedArgument);
            Assert.Null(_repository.ReceivedImage);
            Assert.Equal([kind], _repository.Kinds);
            Assert.Empty(_files.Files);
            Assert.Empty(_files.Deleted);
        }

        /// <summary>A done update with a new blog image stores it first, sends it with the row, and removes the replaced image the procedure names.</summary>
        /// <param name="kind">The kind of image.</param>
        /// <param name="extension">The expected stored extension.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(Signatures))]
        public async Task UpdatePostAsync_NewImage_StoresItAndRemovesThePrevious(string kind, string extension)
        {
            _files.Files[Stored("old.png")] = _png;
            _repository.Outcome = new PostSaveResult { Result = (int)PostSaveStatus.Done, PreviousFileName = "old.png" };

            var result = await Service().UpdatePostAsync(PostKind.Blog, UpdateForm(Upload(Content(kind), "new" + extension)));

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            var image = Assert.IsType<PostFileDTO>(_repository.ReceivedImage);
            Assert.Equal("new" + extension, image.OriginalFileName);
            Assert.EndsWith(extension, image.StoredFileName, StringComparison.Ordinal);
            Assert.Equal([Stored(image.StoredFileName)], _files.Files.Keys);
            Assert.Equal([Stored("old.png")], _files.Deleted);
        }

        /// <summary>A done update that removed the image (RemoveImage) deletes the file the procedure names.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task UpdatePostAsync_ImageRemoved_DeletesTheNamedFile()
        {
            _files.Files[Stored("old.jpg")] = _jpeg;
            _repository.Outcome = new PostSaveResult { Result = (int)PostSaveStatus.Done, PreviousFileName = "old.jpg" };
            var input = UpdateForm();
            input.RemoveImage = true;

            var result = await Service().UpdatePostAsync(PostKind.Blog, input);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Null(_repository.ReceivedImage);
            Assert.Empty(_files.Files);
            Assert.Equal([Stored("old.jpg")], _files.Deleted);
        }

        /// <summary>A forum update with an image is refused before anything is stored or recorded.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task UpdatePostAsync_ForumWithAnImage_ReturnsUnprocessableWithNothingStored()
        {
            var result = await Service().UpdatePostAsync(PostKind.Forum, UpdateForm(Upload(_png, "photo.png")));

            Assert.Equal(ErrorCodes.UnprocessableEntity, result.StatusCode);
            Assert.Equal(ParishMessages.PostImageNotAllowed, result.StatusMessage);
            Assert.Empty(_repository.Calls);
            Assert.Empty(_files.Files);
        }

        /// <summary>A new blog image whose bytes are not a JPEG or PNG image answers UnprocessableEntity with nothing stored, recorded or removed.</summary>
        /// <param name="content">The name of the content.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(NotImages))]
        public async Task UpdatePostAsync_NotAnImage_ReturnsUnprocessableWithNothingChanged(string content)
        {
            var result = await Service().UpdatePostAsync(PostKind.Blog, UpdateForm(Upload(_notImages[content], "new.png")));

            Assert.Equal(ErrorCodes.UnprocessableEntity, result.StatusCode);
            Assert.Equal(ParishMessages.PostImageInvalid, result.StatusMessage);
            Assert.Empty(_repository.Calls);
            Assert.Empty(_files.Files);
            Assert.Empty(_files.Deleted);
        }

        /// <summary>A refused update with a new image removes the new file and never the one the procedure names.</summary>
        /// <param name="status">The procedure outcome.</param>
        /// <param name="code">The expected status code.</param>
        /// <param name="message">The expected message.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(Refusals))]
        public async Task UpdatePostAsync_RefusedWithANewImage_RemovesTheNewFile(PostSaveStatus status, int code, string message)
        {
            _files.Files[Stored("old.png")] = _png;
            _repository.Outcome = new PostSaveResult { Result = (int)status, PreviousFileName = "old.png" };

            var result = await Service().UpdatePostAsync(PostKind.Blog, UpdateForm(Upload(_png, "new.png")));

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Equal([Stored(_repository.ReceivedImage!.StoredFileName)], _files.Deleted);
            Assert.Equal([Stored("old.png")], _files.Files.Keys);
        }

        /// <summary>A refused update without a new image removes nothing.</summary>
        /// <param name="status">The procedure outcome.</param>
        /// <param name="code">The expected status code.</param>
        /// <param name="message">The expected message.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(Refusals))]
        public async Task UpdatePostAsync_RefusedWithoutANewImage_RemovesNothing(PostSaveStatus status, int code, string message)
        {
            _repository.Outcome = new PostSaveResult { Result = (int)status, PreviousFileName = "old.png" };

            var result = await Service().UpdatePostAsync(PostKind.Forum, UpdateForm());

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Empty(_files.Deleted);
        }

        /// <summary>A failed update answers InternalServerError, logs the error and removes the new image.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task UpdatePostAsync_RepositoryThrows_ReturnsInternalServerErrorAndRemovesTheNewFile()
        {
            _repository.Throws = true;

            var result = await Service().UpdatePostAsync(PostKind.Blog, UpdateForm(Upload(_jpeg, "new.jpg")));

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Empty(_files.Files);
            Assert.Equal([Stored(_repository.ReceivedImage!.StoredFileName)], _files.Deleted);
            Assert.Equal([ParishLogMessages.SavePostFailed], Logged(LogLevel.Error));
        }

        /// <summary>An update outcome that is neither Done nor a known refusal is a failed save.</summary>
        /// <param name="outcome">The procedure outcome.</param>
        /// <returns>A task.</returns>
        [Theory]
        [InlineData(2)]
        [InlineData(-50)]
        public async Task UpdatePostAsync_UnknownOutcome_IsAFailedSave(int outcome)
        {
            _repository.Outcome = new PostSaveResult { Result = outcome };

            var result = await Service().UpdatePostAsync(PostKind.Blog, UpdateForm());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.SaveFailed, result.StatusMessage);
        }

        #endregion Update

        #region Delete

        /// <summary>A done delete answers Success with "Deleted successfully." and keeps the image with the row.</summary>
        /// <param name="kind">The post kind.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(Kinds))]
        public async Task DeletePostAsync_Done_ReturnsDeletedAndKeepsTheImage(PostKind kind)
        {
            _files.Files[Stored("photo.png")] = _png;

            var result = await Service().DeletePostAsync(kind, 7);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DeleteSuccess, result.StatusMessage);
            Assert.Equal("Deleted successfully.", result.StatusMessage);
            Assert.Equal(7, _repository.ReceivedArgument);
            Assert.Equal([kind], _repository.Kinds);
            Assert.Empty(_files.Deleted);
            Assert.Single(_files.Files);
        }

        /// <summary>A refused delete answers the mapped status.</summary>
        /// <param name="status">The procedure outcome.</param>
        /// <param name="code">The expected status code.</param>
        /// <param name="message">The expected message.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(Refusals))]
        public async Task DeletePostAsync_Refused_ReturnsTheMappedStatus(PostSaveStatus status, int code, string message)
        {
            _repository.DeleteOutcome = new PostOutcomeResult { Result = (int)status };

            var result = await Service().DeletePostAsync(PostKind.Blog, 7);

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
        }

        #endregion Delete

        #region Guards and failures

        /// <summary>Every method refuses a request without a user, without a database call or a file written, a forum image included.</summary>
        /// <param name="userId">The user of the context.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(NoUsers))]
        public async Task EveryMethod_NoUser_ReturnsUnAuthorizedWithoutReading(int userId)
        {
            var service = Service(new UserContextData { UserId = userId, ParishId = 12, RoleId = 1 });

            ResultArgs[] results =
            [
                await service.GetPostsAsync(PostKind.Blog, new PostQueryDTO()), await service.GetPostAsync(PostKind.Blog, 7), await service.GetOptionsAsync(PostKind.Forum),
                await service.GetImageAsync(PostKind.Blog, 7), await service.AddPostAsync(PostKind.Blog, Form(Upload(_png, "photo.png"))),
                await service.AddPostAsync(PostKind.Forum, Form(Upload(_png, "photo.png"))), await service.UpdatePostAsync(PostKind.Blog, UpdateForm(Upload(_png, "new.png"))),
                await service.DeletePostAsync(PostKind.Forum, 7), await service.GetPostAsync(PostKind.Blog, 0)
            ];

            Assert.All(results, result => Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode));
            Assert.All(results, result => Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage));
            Assert.All(results, result => Assert.Null(result.ResultData));
            Assert.Empty(_repository.Calls);
            Assert.Empty(_files.Files);
            Assert.Empty(_logger.Entries);
        }

        /// <summary>Every method answers InternalServerError when the repository throws, and logs the error with its template, the kind and the context's values.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task EveryMethod_RepositoryThrows_ReturnsInternalServerErrorAndLogs()
        {
            _repository.Throws = true;
            var service = Service();

            ResultArgs[] results =
            [
                await service.GetPostsAsync(PostKind.Blog, new PostQueryDTO()), await service.GetPostAsync(PostKind.Forum, 7), await service.GetOptionsAsync(PostKind.Blog),
                await service.GetImageAsync(PostKind.Blog, 7), await service.AddPostAsync(PostKind.Forum, Form()), await service.UpdatePostAsync(PostKind.Blog, UpdateForm()),
                await service.DeletePostAsync(PostKind.Forum, 7)
            ];

            Assert.All(results, result => Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode));
            Assert.All(results, result => Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage));
            Assert.All(results, result => Assert.Null(result.ResultData));
            Assert.Equal(
                [
                    ParishLogMessages.GetPostsFailed, ParishLogMessages.GetPostsFailed, ParishLogMessages.GetPostsFailed, ParishLogMessages.GetPostImageFailed,
                    ParishLogMessages.SavePostFailed, ParishLogMessages.SavePostFailed, ParishLogMessages.DeletePostFailed
                ],
                Logged(LogLevel.Error));
            Assert.Equal(
                [
                    "Error while reading the Blog posts of parish 12", "Error while reading the Forum posts of parish 12", "Error while reading the Blog posts of parish 12",
                    "Error while reading the image of Blog post 7", "Error while saving a Forum post of parish 12 by user 7", "Error while saving a Blog post of parish 12 by user 7",
                    "Error while deleting Forum post 7 by user 7"
                ],
                _logger.Entries.Select(entry => entry.Message));
            Assert.All(_logger.Entries, entry => Assert.IsType<InvalidOperationException>(entry.Exception));
        }

        /// <summary>The methods that take a form or a query refuse a null one, without a database call.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Methods_NullInput_Throw()
        {
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().GetPostsAsync(PostKind.Blog, null!));
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().AddPostAsync(PostKind.Blog, null!));
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().UpdatePostAsync(PostKind.Forum, null!));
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
        public void MapRefusal_EveryRefusal_MapsToItsStatusAndMessage(PostSaveStatus status, int code, string message)
        {
            var (statusCode, statusMessage) = PostService.MapRefusal(status);

            Assert.Equal(code, statusCode);
            Assert.Equal(message, statusMessage);
        }

        /// <summary>MapRefusal answers a failed save for Done (not a refusal) and for an unknown outcome.</summary>
        /// <param name="status">The procedure outcome.</param>
        [Theory]
        [InlineData(PostSaveStatus.Done)]
        [InlineData((PostSaveStatus)(-50))]
        [InlineData((PostSaveStatus)2)]
        public void MapRefusal_DoneOrUnknown_IsAFailedSave(PostSaveStatus status)
        {
            var (statusCode, statusMessage) = PostService.MapRefusal(status);

            Assert.Equal(ErrorCodes.InternalServerError, statusCode);
            Assert.Equal(ErrorMessages.SaveFailed, statusMessage);
        }

        /// <summary>Every value of PostSaveStatus is covered by the refusal rows or is Done, with the procedures' codes.</summary>
        [Fact]
        public void Refusals_CoverEveryOutcome()
        {
            PostSaveStatus[] covered = [.. Refusals.Select(row => (PostSaveStatus)row[0]), PostSaveStatus.Done];

            Assert.Equal(Enum.GetValues<PostSaveStatus>().Order(), covered.Order());
            Assert.Equal([-99, -8, -7, -6, -5, 0, 1], Enum.GetValues<PostSaveStatus>().Select(status => (int)status).Order());
        }

        /// <summary>The refusal messages are the catalog texts.</summary>
        [Fact]
        public void RefusalMessages_AreTheCatalogTexts()
        {
            Assert.Equal("Post Title Already Exists.", ParishMessages.PostTitleExists);
            Assert.Equal("A Forum Post Cannot Have An Image.", ParishMessages.PostImageNotAllowed);
            Assert.Equal("The Selected Category Is Not Valid.", ParishMessages.PostCategoryInvalid);
            Assert.Equal("A Selected Tag Is Not Valid.", ParishMessages.PostTagInvalid);
            Assert.Equal("Choose A JPEG Or PNG Image.", ParishMessages.PostImageInvalid);
            Assert.Equal("Posts", ParishFilePaths.PostFolder);
        }

        #endregion MapRefusal

        #region Repository

        /// <summary>The repository takes the user, the parish and the role from the context: no method of its interface takes one or an audit value.</summary>
        [Fact]
        public void Repository_TakesTheUserParishAndRoleFromTheContext()
        {
            Assert.Contains(typeof(PostRepository).GetConstructors().Single().GetParameters(), parameter => parameter.ParameterType == typeof(UserContextData));
            Assert.All(
                typeof(IPostRepository).GetMethods().SelectMany(method => method.GetParameters()),
                parameter => Assert.False(parameter.Name is "parishId" or "userId" or "roleId" or "authorId" or "createdBy" or "updatedBy"));
        }

        /// <summary>The list sends the context's parish, user and role, the kind, ActionId 5, the filters and the paging values.</summary>
        /// <param name="kind">The post kind.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(Kinds))]
        public async Task Repository_GetList_SendsTheContextTheKindAndTheQuery(PostKind kind)
        {
            var handler = new RecordingDapperHandler();
            var query = new PostQueryDTO { PageNumber = 2, PageSize = 25, Search = "Ad", SortBy = "title", SortDescending = true, CategoryId = 3, TagId = 1 };

            await new PostRepository(handler, OtherUser()).GetListAsync(kind, query);

            var call = Assert.Single(handler.Calls);
            AssertScope(call, DefaultNumber.Five, kind);
            Assert.Equal(3, call.Parameters.Get<int?>(Params.Post.CategoryId));
            Assert.Equal(1, call.Parameters.Get<int?>(Params.Post.TagId));
            Assert.Equal(2, call.Parameters.Get<int>(Params.Common.PageNumber));
            Assert.Equal(25, call.Parameters.Get<int>(Params.Common.PageSize));
            Assert.Equal("Ad", call.Parameters.Get<string>(Params.Common.Search));
            Assert.Equal("title", call.Parameters.Get<string>(Params.Common.SortBy));
            Assert.True(call.Parameters.Get<bool>(Params.Common.SortDescending));
        }

        /// <summary>The reads send the context's parish, user and role and the kind with their ActionIds (4 post, 6 options, 7 image) and their ids.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Repository_Reads_SendTheContextAndTheIds()
        {
            var handler = new RecordingDapperHandler();
            var repository = new PostRepository(handler, OtherUser());

            await repository.GetByIdAsync(PostKind.Forum, 7);
            await repository.GetOptionsAsync(PostKind.Blog);
            await repository.GetImageFileAsync(PostKind.Blog, 8);

            Assert.Equal(3, handler.Calls.Count);
            AssertScope(handler.Calls[0], DefaultNumber.Four, PostKind.Forum);
            Assert.Equal(7, handler.Calls[0].Parameters.Get<int>(Params.Common.Id));
            AssertScope(handler.Calls[1], DefaultNumber.Six, PostKind.Blog);
            AssertScope(handler.Calls[2], DefaultNumber.Seven, PostKind.Blog);
            Assert.Equal(8, handler.Calls[2].Parameters.Get<int>(Params.Common.Id));
        }

        /// <summary>The add sends the context's parish, user (the author) and role, the kind, ActionId 1, the form, the tags and the stored image.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Repository_Add_SendsTheContextTheFormAndTheImage()
        {
            var handler = new RecordingDapperHandler();

            await new PostRepository(handler, OtherUser()).AddAsync(PostKind.Blog, Form(), new PostFileDTO { OriginalFileName = "photo.png", StoredFileName = "stored.png" });

            var call = Assert.Single(handler.Calls);
            AssertScope(call, DefaultNumber.One, PostKind.Blog);
            Assert.Equal("Advent Thoughts", call.Parameters.Get<string>(Params.Post.Title));
            Assert.Equal(new DateTime(2026, 11, 29), call.Parameters.Get<DateTime?>(Params.Post.PostDate));
            Assert.Equal("Prepare the way.", call.Parameters.Get<string>(Params.Post.Content));
            Assert.Equal("https://example.com/v", call.Parameters.Get<string>(Params.Post.MediaLink));
            Assert.Equal(3, call.Parameters.Get<int>(Params.Post.CategoryId));
            Assert.True(call.Parameters.Get<bool>(Params.Common.IsActive));
            Assert.Equal("photo.png", call.Parameters.Get<string>(Params.Post.ImageOriginalName));
            Assert.Equal("stored.png", call.Parameters.Get<string>(Params.Post.ImageStoredName));
            Assert.Contains(Params.Post.Tags.TrimStart('@'), call.Parameters.ParameterNames);
            Assert.DoesNotContain(Params.Common.Id.TrimStart('@'), call.Parameters.ParameterNames);
        }

        /// <summary>The update sends ActionId 2, the identifier, the removal and the tags, and the image columns only when an image was stored.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Repository_Update_SendsTheImageOnlyWhenStored()
        {
            var handler = new RecordingDapperHandler();
            var repository = new PostRepository(handler, OtherUser());
            var input = UpdateForm();
            input.RemoveImage = true;

            await repository.UpdateAsync(PostKind.Forum, input, null);
            await repository.UpdateAsync(PostKind.Blog, UpdateForm(), new PostFileDTO { OriginalFileName = "new.jpg", StoredFileName = "stored.jpg" });

            Assert.Equal(2, handler.Calls.Count);
            AssertScope(handler.Calls[0], DefaultNumber.Two, PostKind.Forum);
            AssertScope(handler.Calls[1], DefaultNumber.Two, PostKind.Blog);
            Assert.All(handler.Calls, call => Assert.Equal(7, call.Parameters.Get<int>(Params.Common.Id)));
            Assert.All(handler.Calls, call => Assert.Contains(Params.Post.Tags.TrimStart('@'), call.Parameters.ParameterNames));
            Assert.True(handler.Calls[0].Parameters.Get<bool>(Params.Post.RemoveImage));
            Assert.DoesNotContain(Params.Post.ImageStoredName.TrimStart('@'), handler.Calls[0].Parameters.ParameterNames);
            Assert.DoesNotContain(Params.Post.ImageOriginalName.TrimStart('@'), handler.Calls[0].Parameters.ParameterNames);
            Assert.Null(handler.Calls[0].Parameters.Get<string>(Params.Post.MediaLink));
            Assert.False(handler.Calls[1].Parameters.Get<bool>(Params.Post.RemoveImage));
            Assert.Equal("stored.jpg", handler.Calls[1].Parameters.Get<string>(Params.Post.ImageStoredName));
        }

        /// <summary>The delete sends the context's parish, user and role, the kind, ActionId 3 and the identifier.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Repository_Delete_SendsTheContextAndTheId()
        {
            var handler = new RecordingDapperHandler();

            await new PostRepository(handler, OtherUser()).DeleteAsync(PostKind.Forum, 7);

            var call = Assert.Single(handler.Calls);
            AssertScope(call, DefaultNumber.Three, PostKind.Forum);
            Assert.Equal(7, call.Parameters.Get<int>(Params.Common.Id));
        }

        /// <summary>The tag table holds each tag once, in one column, and is empty for no tag.</summary>
        [Fact]
        public void Repository_TagTable_HoldsEachTagOnce()
        {
            using var table = PostRepository.ToTagTable([1, 2, 1]);
            using var empty = PostRepository.ToTagTable([]);

            Assert.Equal(nameof(PostQueryDTO.TagId), Assert.Single(table.Columns.Cast<DataColumn>()).ColumnName);
            Assert.Equal([1, 2], table.Rows.Cast<DataRow>().Select(row => (int)row[0]));
            Assert.Empty(empty.Rows);
        }

        #endregion Repository

        /// <summary>An add stores the rich text reduced to the allow-list (P67): the script and the event attribute are gone before the repository is called.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task AddPostAsync_RichText_PassesTheSanitisedHtml()
        {
            var input = Form();
            input.Content = "<p onclick=\"steal()\">Mass at <strong>nine</strong><script>alert(1)</script></p>";

            await Service().AddPostAsync(PostKind.Forum, input);

            Assert.Equal("<p>Mass at <strong>nine</strong></p>", input.Content);
            Assert.Same(input, _repository.ReceivedArgument);
        }

        /// <summary>An update stores the rich text reduced to the allow-list (P67).</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task UpdatePostAsync_RichText_PassesTheSanitisedHtml()
        {
            var input = UpdateForm();
            input.Content = "<p onclick=\"steal()\">Mass at <strong>nine</strong><script>alert(1)</script></p>";

            await Service().UpdatePostAsync(PostKind.Forum, input);

            Assert.Equal("<p>Mass at <strong>nine</strong></p>", input.Content);
            Assert.Same(input, _repository.ReceivedArgument);
        }
    }
}
