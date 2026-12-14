namespace CatholicConnect.DPCommon.Application.Tests.Services.News
{
    /// <summary>
    /// Tests for <see cref="NewsService.ConvertEventAsync"/>: every outcome of converting an event into a news item with its exact status code, message and data (converted,
    /// already converted with the existing id, not published, not finished, category, not found); the two rights (News and Events Read/Write) read before anything is
    /// written; the files copied (never moved) from the Events folder into the News folder under new names and registered as the banner, a gallery image or an attachment;
    /// a missing, too large or refused file skipped and its copy removed; a copy failure logged without undoing the conversion; the unauthenticated, wrong-portal and
    /// exception paths.
    /// </summary>
    public class NewsServiceConvertEventTests
    {
        private const NewsPortal Portal = NewsPortal.Parish;

        private static readonly byte[] _png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 1, 2, 3];

        private static readonly byte[] _pdf = [0x25, 0x50, 0x44, 0x46, 0x2D, 0x31, 0x2E, 0x37];

        private readonly FakeNewsRepository _repository = new();

        private readonly FakeFileHandlerService _files = new();
        private readonly FakeSmtpMailService _mail = new();

        private NewsService Service(UserContextData? user = null)
        {
            return new NewsService(_repository, _files, _mail, user ?? TestUsers.SignedIn(), NullLogger<NewsService>.Instance);
        }

        private static NewsConvertEventDTO Input()
        {
            return new NewsConvertEventDTO { EventId = 9, CategoryId = 3 };
        }

        private void EventFiles()
        {
            _files.Files["Events/banner1.png"] = _png;
            _files.Files["Events/gallery1.png"] = _png;
            _files.Files["Events/flyer1.pdf"] = _pdf;
            _repository.SourceFiles =
            [
                new NewsSourceFileResult { Kind = NewsLimits.SourceBannerKind, OriginalName = "banner.png", StoredName = "banner1.png", ContentType = DPCommonFilePaths.PngContentType },
                new NewsSourceFileResult { Kind = (int)ChurchEventFileKind.Image, OriginalName = "gallery.png", StoredName = "gallery1.png", ContentType = DPCommonFilePaths.PngContentType, SizeBytes = _png.Length },
                new NewsSourceFileResult { Kind = (int)ChurchEventFileKind.Flyer, OriginalName = "flyer.pdf", StoredName = "flyer1.pdf", ContentType = DPCommonFilePaths.PdfContentType, SizeBytes = _pdf.Length }
            ];
        }

        [Fact]
        public async Task ConvertEventAsync_Converted_ReturnsCreatedWithTheNewIdAndCopiesEveryFile()
        {
            EventFiles();
            var input = Input();

            var result = await Service().ConvertEventAsync(Portal, input);

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(DPCommonMessages.NewsConvertedFromEvent, result.StatusMessage);
            Assert.Equal(40, result.ResultData);
            Assert.Equal(["ConvertEventAsync", "GetSourceFilesAsync", "SetBannerAsync", "AddFileAsync", "AddFileAsync"], _repository.Calls);
            Assert.True(_repository.ReceivedCanManage);
            Assert.Equal(Portal, _repository.ReceivedPortal);
            Assert.Equal(3, _repository.StoredFiles.Count);
            Assert.All(_repository.StoredFiles, stored => Assert.Equal(40, stored.NewsId));
            Assert.Equal("banner.png", _repository.StoredFiles[0].OriginalName);
            Assert.Equal((int)NewsFileKind.Image, _repository.StoredFiles[1].Kind);
            Assert.Equal((int)NewsFileKind.Attachment, _repository.StoredFiles[2].Kind);
            Assert.Equal(DPCommonFilePaths.PdfContentType, _repository.StoredFiles[2].ContentType);
            Assert.Equal(_pdf.Length, _repository.StoredFiles[2].SizeBytes);
            Assert.All(_repository.StoredFiles, stored => Assert.Equal(_files.Files[$"News/{stored.StoredName}"].Length, stored.SizeBytes));
            Assert.Equal(".png", Path.GetExtension(_repository.StoredFiles[0].StoredName));
            Assert.Equal(".pdf", Path.GetExtension(_repository.StoredFiles[2].StoredName));
            Assert.True(_files.Files.ContainsKey("Events/banner1.png"));
            Assert.True(_files.Files.ContainsKey("Events/flyer1.pdf"));
            Assert.Empty(_files.Deleted);
        }

        [Fact]
        public async Task ConvertEventAsync_ConvertedWithoutFiles_ReturnsCreatedAndRegistersNothing()
        {
            var result = await Service().ConvertEventAsync(Portal, Input());

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(DPCommonMessages.NewsConvertedFromEvent, result.StatusMessage);
            Assert.Equal(["ConvertEventAsync", "GetSourceFilesAsync"], _repository.Calls);
        }

        [Fact]
        public async Task ConvertEventAsync_ImageFlyerWithAFullGallery_SkipsItRemovesTheCopyAndSaysSo()
        {
            _files.Files["Events/flyer1.png"] = _png;
            _repository.SourceFiles = [new NewsSourceFileResult { Kind = (int)ChurchEventFileKind.Flyer, OriginalName = "flyer.png", StoredName = "flyer1.png", ContentType = DPCommonFilePaths.PngContentType, SizeBytes = _png.Length }];
            _repository.AddFileResults.Enqueue((int)NewsSaveStatus.TooManyFiles);

            var result = await Service().ConvertEventAsync(Portal, Input());

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(DPCommonMessages.NewsConvertedFilesSkipped, result.StatusMessage);
            Assert.Equal(40, result.ResultData);
            Assert.Equal((int)NewsFileKind.Image, _repository.StoredFiles[0].Kind);
            Assert.Equal([$"News/{_repository.StoredFiles[0].StoredName}"], _files.Deleted);
        }

        [Fact]
        public async Task ConvertEventAsync_MissingOrTooLargeFile_IsSkippedWithoutACopy()
        {
            _files.Files["Events/big.png"] = new byte[NewsLimits.MaxImageBytes + 1];
            _repository.SourceFiles =
            [
                new NewsSourceFileResult { Kind = (int)ChurchEventFileKind.Image, OriginalName = "gone.png", StoredName = "gone.png", ContentType = DPCommonFilePaths.PngContentType },
                new NewsSourceFileResult { Kind = (int)ChurchEventFileKind.Flyer, OriginalName = "big.png", StoredName = "big.png", ContentType = DPCommonFilePaths.PngContentType }
            ];

            var result = await Service().ConvertEventAsync(Portal, Input());

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(DPCommonMessages.NewsConvertedFilesSkipped, result.StatusMessage);
            Assert.Empty(_repository.StoredFiles);
            Assert.DoesNotContain(_files.Files.Keys, key => key.StartsWith("News/", StringComparison.Ordinal));
        }

        [Fact]
        public async Task ConvertEventAsync_CopyFails_KeepsTheConversionAndCopiesTheOtherFiles()
        {
            EventFiles();
            _files.StreamSavesBeforeThrow = 1;

            var result = await Service().ConvertEventAsync(Portal, Input());

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(DPCommonMessages.NewsConvertedFilesSkipped, result.StatusMessage);
            Assert.Equal(40, result.ResultData);
            Assert.Single(_repository.StoredFiles);
        }

        [Fact]
        public async Task ConvertEventAsync_AlreadyConverted_ReturnsConflictWithTheExistingIdAndCopiesNothing()
        {
            _repository.ConversionOutcome = new NewsConversionResult { Result = (int)NewsSaveStatus.AlreadyConverted, NewsId = 31 };
            EventFiles();

            var result = await Service().ConvertEventAsync(Portal, Input());

            Assert.Equal(ErrorCodes.Conflict, result.StatusCode);
            Assert.Equal(DPCommonMessages.NewsEventAlreadyConverted, result.StatusMessage);
            Assert.Equal(31, result.ResultData);
            Assert.Equal(["ConvertEventAsync"], _repository.Calls);
        }

        [Theory]
        [InlineData((int)NewsSaveStatus.EventNotPublished, ErrorCodes.UnprocessableEntity, DPCommonMessages.NewsEventNotPublished)]
        [InlineData((int)NewsSaveStatus.EventNotFinished, ErrorCodes.UnprocessableEntity, DPCommonMessages.NewsEventNotFinished)]
        [InlineData((int)NewsSaveStatus.CategoryInvalid, ErrorCodes.UnprocessableEntity, DPCommonMessages.NewsCategoryInvalid)]
        [InlineData((int)NewsSaveStatus.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        public async Task ConvertEventAsync_Refused_MapsTheOutcomeAndCopiesNothing(int outcome, int statusCode, string message)
        {
            _repository.ConversionOutcome = new NewsConversionResult { Result = outcome };

            var result = await Service().ConvertEventAsync(Portal, Input());

            Assert.Equal(statusCode, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Null(result.ResultData);
            Assert.Equal(["ConvertEventAsync"], _repository.Calls);
        }

        [Theory]
        [InlineData(2, 1)]
        [InlineData(1, 2)]
        [InlineData(0, 1)]
        [InlineData(1, 0)]
        public async Task ConvertEventAsync_NoReadWriteOnNewsOrEvents_ReturnsForbiddenWithoutWriting(int newsRight, int eventRight)
        {
            _repository.AccessRight = newsRight;
            _repository.EventAccessRight = eventRight;

            var result = await Service().ConvertEventAsync(Portal, Input());

            Assert.Equal(ErrorCodes.Forbidden, result.StatusCode);
            Assert.Equal(ErrorMessages.Forbidden, result.StatusMessage);
            Assert.Empty(_repository.Calls);
        }

        [Fact]
        public async Task ConvertEventAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).ConvertEventAsync(Portal, Input());

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
            Assert.Empty(_repository.Calls);
        }

        [Fact]
        public async Task ConvertEventAsync_TokenOfTheOtherPortal_ReturnsForbidden()
        {
            var result = await Service().ConvertEventAsync(NewsPortal.Diocese, Input());

            Assert.Equal(ErrorCodes.Forbidden, result.StatusCode);
            Assert.Equal(ErrorMessages.Forbidden, result.StatusMessage);
            Assert.Empty(_repository.Calls);
        }

        [Fact]
        public async Task ConvertEventAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().ConvertEventAsync(Portal, Input());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        [Fact]
        public async Task ConvertEventAsync_NullInput_Throws()
        {
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().ConvertEventAsync(Portal, null!));
        }
    }
}
