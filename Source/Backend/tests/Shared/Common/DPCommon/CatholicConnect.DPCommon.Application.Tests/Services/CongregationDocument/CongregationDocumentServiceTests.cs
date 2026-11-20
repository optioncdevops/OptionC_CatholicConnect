namespace CatholicConnect.DPCommon.Application.Tests.Services.CongregationDocument
{
    /// <summary>
    /// Tests for <see cref="CongregationDocumentService"/>: the list, the types, the download (file of the row, stored content type, original name, missing file), the
    /// upload (server-chosen name in the documents folder, content type from the file, stale file removed on a refusal or a failure, a file of another kind refused
    /// without being stored) and the delete (file removed only when the row was deleted), the refusal of a request without a user or a diocese, and the exception path.
    /// </summary>
    public class CongregationDocumentServiceTests
    {
        private static readonly byte[] _pdf = [.. "%PDF-1.7 test"u8];
        private static readonly byte[] _png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0x00];
        private static readonly byte[] _jpeg = [0xFF, 0xD8, 0xFF, 0xE0, 0x00];

        private readonly FakeCongregationDocumentRepository _repository = new();
        private readonly FakeFileHandlerService _files = new();

        private CongregationDocumentService Service(UserContextData? user = null)
        {
            return new CongregationDocumentService(_repository, _files, user ?? TestUsers.SignedIn(), NullLogger<CongregationDocumentService>.Instance);
        }

        private static CongregationDocumentDTO Upload(byte[] content, string name)
        {
            return new CongregationDocumentDTO { PresenceId = 3, DocumentTypeId = 1, Title = "Agreement", File = new FormFile(new MemoryStream(content), 0, content.Length, "file", name) };
        }

        /// <summary>Gets the users the service must refuse: no user, and a user without a diocese.</summary>
        public static TheoryData<int, int> RefusedUsers { get; } = new() { { 0, 1 }, { 7, 0 } };

        [Theory]
        [MemberData(nameof(RefusedUsers))]
        public async Task EveryMethod_NoUserOrNoDiocese_ReturnsUnAuthorizedWithoutReadingData(int userId, int dioceseId)
        {
            var service = Service(new UserContextData { UserId = userId, DioceseId = dioceseId });

            ResultArgs[] results =
            [
                await service.GetListAsync(CongregationType.Men, new CongregationDocumentQueryDTO { PresenceId = 3 }),
                await service.GetTypeOptionsAsync(CongregationType.Men),
                await service.GetFileAsync(CongregationType.Men, 9),
                await service.AddAsync(CongregationType.Men, Upload(_pdf, "a.pdf")),
                await service.DeleteAsync(CongregationType.Men, 9)
            ];

            Assert.All(results, result => Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode));
            Assert.Equal(0, _repository.Calls);
            Assert.Empty(_files.Files);
        }

        [Fact]
        public async Task EveryMethod_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;
            var service = Service();

            ResultArgs[] results =
            [
                await service.GetListAsync(CongregationType.Men, new CongregationDocumentQueryDTO { PresenceId = 3 }),
                await service.GetTypeOptionsAsync(CongregationType.Men),
                await service.GetFileAsync(CongregationType.Men, 9),
                await service.AddAsync(CongregationType.Men, Upload(_pdf, "a.pdf")),
                await service.DeleteAsync(CongregationType.Men, 9)
            ];

            Assert.All(results, result => Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode));
            Assert.Empty(_files.Files);
        }

        [Fact]
        public async Task NullArguments_Throw()
        {
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().GetListAsync(CongregationType.Men, null!));
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().AddAsync(CongregationType.Men, null!));
            Assert.Throws<ArgumentNullException>(() => CongregationDocumentService.ContentTypeOf(null!));
        }

        [Fact]
        public async Task GetListAsync_Page_ReturnsSuccessAndPassesTheTypeAndQuery()
        {
            _repository.Page = new PagedResult<CongregationDocumentListResult> { Items = [new CongregationDocumentListResult { Id = 9 }], TotalCount = 1 };
            var query = new CongregationDocumentQueryDTO { PresenceId = 3, DocumentTypeId = 2 };

            var result = await Service().GetListAsync(CongregationType.Women, query);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Same(_repository.Page, result.ResultData);
            Assert.Same(query, _repository.ReceivedArgument);
            Assert.Equal(CongregationType.Women, _repository.ReceivedType);
        }

        [Fact]
        public async Task GetTypeOptionsAsync_ReturnsTheTypes()
        {
            _repository.Types = [new CongregationLookupOptionResult { Id = 1, Name = "Agreement With The Diocese" }];

            var result = await Service().GetTypeOptionsAsync(CongregationType.Men);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Same(_repository.Types, result.ResultData);
        }

        [Fact]
        public async Task GetFileAsync_StoredFile_ReturnsItWithTheStoredTypeAndOriginalName()
        {
            _files.Files[$"{DPCommonFilePaths.CongregationDocumentFolder}/abc.pdf"] = _pdf;
            _repository.File = new CongregationDocumentFileResult { Id = 9, FileName = "abc.pdf", OriginalFileName = "Agreement 2020.pdf", ContentType = CongregationLimits.PdfContentType };

            var result = await Service().GetFileAsync(CongregationType.Men, 9);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            var file = Assert.IsType<FileDownloadResult>(result.ResultData);
            Assert.Equal(_pdf, file.Content);
            Assert.Equal(CongregationLimits.PdfContentType, file.ContentType);
            Assert.Equal("Agreement 2020.pdf", file.FileName);
            Assert.Equal(9, _repository.ReceivedArgument);
        }

        [Fact]
        public async Task GetFileAsync_NoRowOrMissingFile_ReturnsNotFound()
        {
            var noRow = await Service().GetFileAsync(CongregationType.Men, 9);
            _repository.File = new CongregationDocumentFileResult { Id = 9, FileName = "gone.pdf", ContentType = CongregationLimits.PdfContentType };
            var missing = await Service().GetFileAsync(CongregationType.Men, 9);

            Assert.Equal(ErrorCodes.NotFound, noRow.StatusCode);
            Assert.Equal(ErrorCodes.NotFound, missing.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, missing.StatusMessage);
        }

        [Theory]
        [InlineData("Agreement.PDF", ".pdf", CongregationLimits.PdfContentType)]
        [InlineData("Consent.png", ".png", CongregationLimits.PngContentType)]
        [InlineData("Decree.jpeg", ".jpeg", CongregationLimits.JpegContentType)]
        public async Task AddAsync_ValidFile_StoresItServerNamedAndTheRowWithTheFoundType(string name, string extension, string contentType)
        {
            _repository.Outcome = 71;
            byte[] content = extension == ".pdf" ? _pdf : extension == ".png" ? _png : _jpeg;

            var result = await Service().AddAsync(CongregationType.Men, Upload(content, name));

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(ErrorMessages.SavedSuccessfully, result.StatusMessage);
            Assert.Equal(71, result.ResultData);
            var record = Assert.IsType<CongregationDocumentRecordDTO>(_repository.ReceivedArgument);
            Assert.Equal(contentType, record.ContentType);
            Assert.Equal(name, record.OriginalFileName);
            Assert.Equal(content.Length, record.SizeBytes);
            Assert.Matches("^[0-9a-f]{32}\\" + extension + "$", record.FileName);
            Assert.True(_files.Files.ContainsKey($"{DPCommonFilePaths.CongregationDocumentFolder}/{record.FileName}"));
            Assert.Empty(_files.Deleted);
        }

        [Fact]
        public async Task AddAsync_NoFileOrOtherKind_IsBadRequestWithoutStoring()
        {
            var noFile = await Service().AddAsync(CongregationType.Men, new CongregationDocumentDTO { PresenceId = 3, DocumentTypeId = 1, Title = "A" });
            var renamed = await Service().AddAsync(CongregationType.Men, Upload(_png, "fake.pdf"));

            Assert.Equal(ErrorCodes.BadRequest, noFile.StatusCode);
            Assert.Equal(DPCommonMessages.DocumentFileRequired, noFile.StatusMessage);
            Assert.Equal(ErrorCodes.BadRequest, renamed.StatusCode);
            Assert.Equal(DPCommonMessages.DocumentFileInvalidType, renamed.StatusMessage);
            Assert.Equal(0, _repository.Calls);
            Assert.Empty(_files.Files);
        }

        [Theory]
        [InlineData(0, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(-5, ErrorCodes.UnprocessableEntity, DPCommonMessages.DocumentHouseInvalid)]
        [InlineData(-6, ErrorCodes.UnprocessableEntity, DPCommonMessages.DocumentTypeInvalid)]
        [InlineData(-7, ErrorCodes.BadRequest, DPCommonMessages.DocumentValidToBeforeDate)]
        [InlineData(-50, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        public async Task AddAsync_RowRefused_MapsTheOutcomeAndRemovesTheStoredFile(int outcome, int code, string message)
        {
            _repository.Outcome = outcome;

            var result = await Service().AddAsync(CongregationType.Women, Upload(_pdf, "a.pdf"));

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Empty(_files.Files);
            Assert.Single(_files.Deleted);
        }

        [Fact]
        public async Task AddAsync_SaveOfTheFileFails_ReturnsInternalServerErrorWithoutARow()
        {
            _files.SaveThrows = true;

            var result = await Service().AddAsync(CongregationType.Men, Upload(_pdf, "a.pdf"));

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task DeleteAsync_Done_RemovesTheStoredFile()
        {
            _files.Files[$"{DPCommonFilePaths.CongregationDocumentFolder}/abc.pdf"] = _pdf;
            _repository.DeletedFileName = "abc.pdf";

            var result = await Service().DeleteAsync(CongregationType.Men, 9);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DeleteSuccess, result.StatusMessage);
            Assert.Equal([$"{DPCommonFilePaths.CongregationDocumentFolder}/abc.pdf"], _files.Deleted);
            Assert.Empty(_files.Files);
        }

        [Fact]
        public async Task DeleteAsync_NotFound_KeepsEveryFile()
        {
            _repository.Outcome = 0;

            var result = await Service().DeleteAsync(CongregationType.Men, 9);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Empty(_files.Deleted);
        }

        [Fact]
        public async Task DeleteAsync_FileRemovalFails_StillAnswersDeleted()
        {
            _files.DeleteThrows = true;
            _repository.DeletedFileName = "abc.pdf";

            var result = await Service().DeleteAsync(CongregationType.Men, 9);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
        }

        [Fact]
        public void MapRefusal_Done_IsAnUnexpectedOutcome()
        {
            Assert.Equal((ErrorCodes.InternalServerError, ErrorMessages.SaveFailed), CongregationDocumentService.MapRefusal(CongregationDocumentOutcome.Done));
        }
    }
}
