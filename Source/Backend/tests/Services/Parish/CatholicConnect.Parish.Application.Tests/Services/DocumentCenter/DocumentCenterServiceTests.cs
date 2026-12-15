namespace CatholicConnect.Parish.Application.Tests.Services.DocumentCenter
{
    /// <summary>
    /// Tests for <see cref="DocumentCenterService"/> and <see cref="DocumentCenterRepository"/>: no user gives 401; the overview and the list answer 200; the
    /// preview answers the file inline and records a preview; the download answers an attachment under the original name and records a download; a View
    /// Only document refuses the download with 403, a Link document has no file (422), a missing document or file gives 404; a failure gives 500 and is
    /// logged; the repository sends the token's parish and user with the ActionId of each call.
    /// </summary>
    public class DocumentCenterServiceTests
    {
        /// <summary>The first bytes of a PDF file.</summary>
        private static readonly byte[] _pdf = [0x25, 0x50, 0x44, 0x46, 0x2D, 0x31, 0x2E, 0x37];

        /// <summary>The fake repository.</summary>
        private readonly FakeDocumentCenterRepository _repository = new();

        /// <summary>The fake file store.</summary>
        private readonly FakeFileHandlerService _files = new();

        /// <summary>The recording logger.</summary>
        private readonly MessageLogger<DocumentCenterService> _logger = new();

        /// <summary>Creates the service over the fakes.</summary>
        /// <param name="user">The signed-in user, or null for the default user of parish 12.</param>
        /// <returns>The service.</returns>
        private DocumentCenterService Service(UserContextData? user = null)
        {
            return new DocumentCenterService(_repository, _files, new FakePdfFormFiller(), new FakePdfWatermarker(), Options.Create(new DocumentWatermarkSetting()), user ?? TestUsers.SignedIn(), _logger);
        }

        /// <summary>Stores the PDF of the fake file row.</summary>
        private void StoreFile()
        {
            _files.Files[$"{Path.Combine(ParishFilePaths.DocumentFolder, "12")}/stored.pdf"] = _pdf;
        }

        /// <summary>No user gives 401 without a repository call.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task NoUser_Every_Returns401()
        {
            var service = Service(TestUsers.Anonymous());

            ResultArgs[] results =
            [
                await service.GetSummaryAsync(), await service.GetDocumentsAsync(new CenterDocumentQueryDTO()), await service.PreviewDocumentAsync(4, null),
                await service.DownloadDocumentAsync(4, null)
            ];

            Assert.All(results, result => Assert.Equal((ErrorCodes.UnAuthorized, ErrorMessages.UnAuthorized), (result.StatusCode, result.StatusMessage)));
            Assert.Empty(_repository.Calls);
        }

        /// <summary>A parishioner (role 10) reads the overview and the list.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Reads_Return200()
        {
            var service = Service(new UserContextData { UserId = 7, ParishId = 12, RoleId = 10 });

            var summary = await service.GetSummaryAsync();
            var list = await service.GetDocumentsAsync(new CenterDocumentQueryDTO());

            Assert.Same(_repository.Summary, summary.ResultData);
            Assert.Same(_repository.Page, list.ResultData);
            Assert.All([summary, list], result => Assert.Equal((ErrorCodes.Success, ErrorMessages.DataRetrievedSuccessfully), (result.StatusCode, result.StatusMessage)));
        }

        /// <summary>The preview answers the file inline (no file name) and records a preview.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Preview_Allowed_ReturnsInlineAndRecords()
        {
            StoreFile();

            var result = await Service().PreviewDocumentAsync(4, 3);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            var file = Assert.IsType<FileDownloadResult>(result.ResultData);
            Assert.Equal(_pdf, file.Content);
            Assert.Equal(DocumentLimits.PdfContentType, file.ContentType);
            Assert.Equal(string.Empty, file.FileName);
            Assert.Equal(3, _repository.ReceivedLanguageId);
            Assert.Equal([nameof(IDocumentCenterRepository.GetFileAsync), nameof(IDocumentCenterRepository.RecordActivityAsync)], _repository.Calls);
            Assert.Equal([DocumentLimits.ActivityPreview, DocumentLimits.ActivityPreview], _repository.ActivityTypes);
        }

        /// <summary>The download answers an attachment under the original name and records a download.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Download_Allowed_ReturnsAttachmentAndRecords()
        {
            StoreFile();

            var result = await Service().DownloadDocumentAsync(4, null);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal("baptism.pdf", Assert.IsType<FileDownloadResult>(result.ResultData).FileName);
            Assert.Null(_repository.ReceivedLanguageId);
            Assert.Equal([DocumentLimits.ActivityDownload, DocumentLimits.ActivityDownload], _repository.ActivityTypes);
        }

        /// <summary>A View Only document refuses the download with 403 and records nothing.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Download_ViewOnly_Returns403()
        {
            StoreFile();
            _repository.File = new CenterDocumentFileResult { Result = (int)DocumentFileAccess.ViewOnly, DocumentId = 4 };

            var result = await Service().DownloadDocumentAsync(4, null);

            Assert.Equal((ErrorCodes.Forbidden, ParishMessages.DocumentDownloadNotAllowed), (result.StatusCode, result.StatusMessage));
            Assert.Null(result.ResultData);
            Assert.DoesNotContain(nameof(IDocumentCenterRepository.RecordActivityAsync), _repository.Calls);
        }

        /// <summary>A Link document has no file to preview or download (422).</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Link_Returns422()
        {
            _repository.File = new CenterDocumentFileResult { Result = (int)DocumentFileAccess.LinkDocument, DocumentId = 4 };

            ResultArgs[] results = [await Service().PreviewDocumentAsync(4, null), await Service().DownloadDocumentAsync(4, null)];

            Assert.All(results, result => Assert.Equal((ErrorCodes.UnprocessableEntity, ParishMessages.DocumentLinkHasNoFile), (result.StatusCode, result.StatusMessage)));
            Assert.DoesNotContain(nameof(IDocumentCenterRepository.RecordActivityAsync), _repository.Calls);
        }

        /// <summary>No live document, a missing file on disk or invalid identifiers give 404; a missing file is a warning.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Missing_Returns404()
        {
            var missingOnDisk = await Service().PreviewDocumentAsync(4, null);
            var badDocument = await Service().PreviewDocumentAsync(0, null);
            var badLanguage = await Service().DownloadDocumentAsync(4, 0);
            _repository.File = null;
            var noRow = await Service().DownloadDocumentAsync(4, null);

            Assert.All([missingOnDisk, badDocument, badLanguage, noRow], result => Assert.Equal((ErrorCodes.NotFound, ErrorMessages.NoRecordFound), (result.StatusCode, result.StatusMessage)));
            Assert.Equal(2, _repository.Calls.Count(call => call == nameof(IDocumentCenterRepository.GetFileAsync)));
            Assert.DoesNotContain(nameof(IDocumentCenterRepository.RecordActivityAsync), _repository.Calls);
            Assert.Equal([ParishLogMessages.DocumentFileMissing], _logger.Entries.Where(entry => entry.Level == LogLevel.Warning).Select(entry => entry.Template ?? string.Empty));
        }

        /// <summary>A failure gives 500 and is logged.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Throws_Returns500()
        {
            _repository.Throws = true;

            ResultArgs[] results = [await Service().GetSummaryAsync(), await Service().DownloadDocumentAsync(4, null)];

            Assert.All(results, result => Assert.Equal((ErrorCodes.InternalServerError, ErrorMessages.InternalServerError), (result.StatusCode, result.StatusMessage)));
            Assert.Equal([ParishLogMessages.GetDocumentCenterFailed, ParishLogMessages.GetDocumentFileFailed], _logger.Entries.Where(entry => entry.Level == LogLevel.Error).Select(entry => entry.Template ?? string.Empty));
        }

        /// <summary>The repository sends the token's parish and user with ActionIds 1 to 4 and the request values.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Repository_SendsTheTokenScopeAndTheActionIds()
        {
            var handler = new RecordingDapperHandler();
            var repository = new DocumentCenterRepository(handler, new UserContextData { UserId = 44, ParishId = 33, RoleId = 10 });

            await repository.GetSummaryAsync();
            await repository.GetListAsync(new CenterDocumentQueryDTO { CategoryId = 2, LanguageId = 3, FileType = DocumentLimits.FileTypeWord, Search = "form" });
            await repository.GetFileAsync(4, 3, DocumentLimits.ActivityDownload);
            await repository.RecordActivityAsync(new CenterDocumentFileResult { DocumentId = 4, FileId = 9 }, DocumentLimits.ActivityPreview);

            Assert.Equal(4, handler.Calls.Count);
            for (int index = 0; index < 4; index++)
            {
                var call = handler.Calls[index];
                Assert.Equal(StoredProcedure.DocumentCenterManage, call.Sql);
                Assert.Equal(CommandType.StoredProcedure, call.CommandType);
                Assert.Equal(index + 1, call.Parameters.Get<int>(Params.Common.ActionId));
                Assert.Equal(33, call.Parameters.Get<int>(Params.Common.ParishId));
                Assert.Equal(44, call.Parameters.Get<int>(Params.Authentication.UserId));
            }

            Assert.Equal("word", handler.Calls[1].Parameters.Get<string>(Params.DocumentCenter.FileType));
            Assert.Equal(3, handler.Calls[1].Parameters.Get<int?>(Params.Common.LanguageId));
            Assert.Equal(4, handler.Calls[2].Parameters.Get<int>(Params.Common.Id));
            Assert.Equal(DocumentLimits.ActivityDownload, handler.Calls[2].Parameters.Get<byte>(Params.Common.ActivityType));
            Assert.Equal(9, handler.Calls[3].Parameters.Get<int>(Params.Common.FileId));
        }
    }
}
