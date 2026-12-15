namespace CatholicConnect.Seminary.Application.Tests.Services.Application
{
    /// <summary>
    /// Tests for <see cref="ApplicationService"/>: no entered seminary is refused before any data is touched; the outcomes of the procedure (not found, confidential, closed, not Ready)
    /// become their messages and status codes; a paper is recognised from its first bytes, stored under Seminary/Application/Documents/{SeminaryId} with a generated name and removed again when the row refuses
    /// it; a download answers the stored file with its content type and the client's name.
    /// </summary>
    public class ApplicationServiceTests
    {
        private static readonly byte[] _pdfBytes = [0x25, 0x50, 0x44, 0x46, 0x2D, 0x31, 0x2E, 0x37];

        private readonly FakeApplicationRepository _repository = new();

        private readonly FakeSeminaryFileHandler _files = new();

        private readonly FileLinkService _links = new(new Microsoft.AspNetCore.DataProtection.EphemeralDataProtectionProvider());

        private ApplicationService Service(UserContextData? user = null)
        {
            return new ApplicationService(_repository, _files, _links, user ?? new UserContextData { UserId = 41, SeminaryId = 3, StaffId = 70, PortalRole = 1 }, NullLogger<ApplicationService>.Instance);
        }

        private static FormFile Upload(byte[] content, string name)
        {
            return new FormFile(new MemoryStream(content), 0, content.Length, "file", name);
        }

        [Fact]
        public async Task GetListAsync_NoSeminaryEntered_Answers401AndTouchesNothing()
        {
            var result = await Service(new UserContextData { UserId = 41 }).GetListAsync(new ApplicationQueryDTO());

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Empty(_repository.Calls);
        }

        [Fact]
        public async Task GetListAsync_RepositoryThrows_Answers500()
        {
            _repository.Throw = true;

            var result = await Service().GetListAsync(new ApplicationQueryDTO());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Fact]
        public async Task GetCountsAsync_NoSeminaryEntered_Answers401AndTouchesNothing()
        {
            var result = await Service(new UserContextData { UserId = 41 }).GetCountsAsync();

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
            Assert.Empty(_repository.Calls);
        }

        [Fact]
        public async Task GetCountsAsync_Found_Answers200WithTheCounts()
        {
            _repository.Counts = new ApplicationCountsResult { AllCount = 7, NewCount = 2, MissingItemsCount = 1, ReadyCount = 3, AcceptedCount = 1 };

            var result = await Service().GetCountsAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Counts, result.ResultData);
        }

        [Fact]
        public async Task GetCountsAsync_RepositoryThrows_Answers500()
        {
            _repository.Throw = true;

            var result = await Service().GetCountsAsync();

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task GetByIdAsync_NotInTheSeminary_Answers404()
        {
            var result = await Service().GetByIdAsync(5);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
        }

        [Fact]
        public async Task GetByIdAsync_Found_Answers200WithTheDetail()
        {
            _repository.Detail = new ApplicationDetailResult();

            var result = await Service().GetByIdAsync(5);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Same(_repository.Detail, result.ResultData);
        }

        [Fact]
        public async Task LookupsAndDuplicates_Answer200()
        {
            var lookups = await Service().GetLookupsAsync();
            var duplicates = await Service().GetDuplicatesAsync(new DuplicateQueryDTO());

            Assert.Equal(ErrorCodes.Success, lookups.StatusCode);
            Assert.Equal(ErrorCodes.Success, duplicates.StatusCode);
        }

        [Fact]
        public async Task AddAsync_Added_Answers201WithTheId()
        {
            _repository.Outcome = 12;

            var result = await Service().AddAsync(new ApplicationDTO());

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(ErrorMessages.SavedSuccessfully, result.StatusMessage);
            Assert.Equal(12, result.ResultData);
        }

        [Fact]
        public async Task AddAsync_StateNotInTheCountry_Answers422()
        {
            _repository.Outcome = -12;

            var result = await Service().AddAsync(new ApplicationDTO());

            Assert.Equal(ErrorCodes.UnprocessableEntity, result.StatusCode);
            Assert.Equal(SeminaryMessages.StateNotInCountry, result.StatusMessage);
        }

        [Fact]
        public async Task AddAsync_RepositoryThrows_Answers500()
        {
            _repository.Throw = true;

            var result = await Service().AddAsync(new ApplicationDTO());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Theory]
        [InlineData(1, ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully)]
        [InlineData(-6, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(-10, ErrorCodes.UnprocessableEntity, SeminaryMessages.ApplicationClosed)]
        [InlineData(-12, ErrorCodes.UnprocessableEntity, SeminaryMessages.StateNotInCountry)]
        public async Task UpdateAsync_Outcome_AnswersItsMessage(int outcome, int status, string message)
        {
            _repository.Outcome = outcome;

            var result = await Service().UpdateAsync(new ApplicationUpdateDTO { Id = 8 });

            Assert.Equal(status, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Equal(outcome > 0 ? 8 : null, result.ResultData);
        }

        [Fact]
        public async Task UpdateAsync_NoSeminary_AnswersUnauthorizedWithoutCallingTheRepository()
        {
            var result = await Service(new UserContextData { UserId = 41 }).UpdateAsync(new ApplicationUpdateDTO { Id = 8 });

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
            Assert.DoesNotContain(nameof(IApplicationRepository.UpdateAsync), _repository.Calls);
        }

        [Fact]
        public async Task UpdateAsync_RepositoryThrows_Answers500()
        {
            _repository.Throw = true;

            var result = await Service().UpdateAsync(new ApplicationUpdateDTO { Id = 8 });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Theory]
        [InlineData(3, ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully)]
        [InlineData(-6, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(-9, ErrorCodes.Forbidden, SeminaryMessages.ConfidentialRightRequired)]
        [InlineData(-10, ErrorCodes.UnprocessableEntity, SeminaryMessages.ApplicationClosed)]
        public async Task UpdateItemAsync_Outcome_AnswersItsMessage(int outcome, int status, string message)
        {
            _repository.Outcome = outcome;

            var result = await Service().UpdateItemAsync(new ChecklistItemDTO { ItemId = 4, Status = 2 });

            Assert.Equal(status, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
        }

        [Theory]
        [InlineData(55, ErrorCodes.Success, SeminaryMessages.ApplicationAccepted)]
        [InlineData(-10, ErrorCodes.UnprocessableEntity, SeminaryMessages.ApplicationClosed)]
        [InlineData(-11, ErrorCodes.UnprocessableEntity, SeminaryMessages.ApplicationNotReady)]
        public async Task AcceptAsync_Outcome_AnswersItsMessage(int outcome, int status, string message)
        {
            _repository.Outcome = outcome;

            var result = await Service().AcceptAsync(new AcceptApplicationDTO { Id = 5 });

            Assert.Equal(status, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
        }

        [Theory]
        [InlineData(1, ErrorCodes.Success, SeminaryMessages.ApplicationReturned)]
        [InlineData(-6, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        public async Task ReturnAsync_Outcome_AnswersItsMessage(int outcome, int status, string message)
        {
            _repository.Outcome = outcome;

            var result = await Service().ReturnAsync(new ReturnApplicationDTO { Id = 5, Reason = "Incomplete" });

            Assert.Equal(status, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
        }

        [Fact]
        public async Task AttachDocumentAsync_NoFile_Answers400AndStoresNothing()
        {
            var result = await Service().AttachDocumentAsync(new ApplicationDocumentDTO { ItemId = 4 });

            Assert.Equal(ErrorCodes.BadRequest, result.StatusCode);
            Assert.Equal(SeminaryMessages.FileRequired, result.StatusMessage);
            Assert.Empty(_files.Files);
        }

        [Fact]
        public async Task AttachDocumentAsync_NotAPdfOrImage_Answers415AndStoresNothing()
        {
            var result = await Service().AttachDocumentAsync(new ApplicationDocumentDTO { ItemId = 4, File = Upload([0x4D, 0x5A, 0x90, 0x00], "letter.pdf") });

            Assert.Equal(ErrorCodes.UnsupportedMediaType, result.StatusCode);
            Assert.Equal(SeminaryMessages.FileTypeInvalid, result.StatusMessage);
            Assert.Empty(_files.Files);
            Assert.Empty(_repository.Calls);
        }

        [Fact]
        public async Task AttachDocumentAsync_Pdf_StoresAGeneratedNameAndRecordsTheType()
        {
            _repository.Outcome = 90;

            var result = await Service().AttachDocumentAsync(new ApplicationDocumentDTO { ItemId = 4, File = Upload(_pdfBytes, "scans/letter.png") });

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(90, result.ResultData);
            var record = Assert.IsType<ApplicationDocumentRecordDTO>(_repository.Record);
            Assert.EndsWith(".pdf", record.StoredFileName, StringComparison.Ordinal);
            Assert.Equal(FileSignature.PdfContentType, record.ContentType);
            Assert.Equal("letter.png", record.OriginalFileName);
            Assert.True(_files.Files.ContainsKey(FakeSeminaryFileHandler.Key(AdmissionStatusMap.DocumentDirectory(3), record.StoredFileName)));
        }

        [Fact]
        public async Task AttachDocumentAsync_Webp_StoresItWithTheWebpType()
        {
            _repository.Outcome = 91;

            var result = await Service().AttachDocumentAsync(new ApplicationDocumentDTO { ItemId = 4, File = Upload([0x52, 0x49, 0x46, 0x46, 0x24, 0x00, 0x00, 0x00, 0x57, 0x45, 0x42, 0x50, 0x56, 0x50], "baptism.webp") });

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            var record = Assert.IsType<ApplicationDocumentRecordDTO>(_repository.Record);
            Assert.EndsWith(".webp", record.StoredFileName, StringComparison.Ordinal);
            Assert.Equal(FileSignature.WebpContentType, record.ContentType);
        }

        [Fact]
        public async Task AttachDocumentAsync_RowRefused_RemovesTheStoredFile()
        {
            _repository.Outcome = -9;

            var result = await Service().AttachDocumentAsync(new ApplicationDocumentDTO { ItemId = 4, File = Upload(_pdfBytes, "medical.pdf") });

            Assert.Equal(ErrorCodes.Forbidden, result.StatusCode);
            Assert.Single(_files.Deleted);
            Assert.Empty(_files.Files);
        }

        [Fact]
        public async Task AttachDocumentAsync_RepositoryThrows_Answers500AndRemovesTheStoredFile()
        {
            _repository.Throw = true;

            var result = await Service().AttachDocumentAsync(new ApplicationDocumentDTO { ItemId = 4, File = Upload(_pdfBytes, "letter.pdf") });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Empty(_files.Files);
        }

        [Fact]
        public async Task GetDocumentAsync_Confidential_Answers403()
        {
            _repository.Document = new DocumentFileResult { Result = -9 };

            var result = await Service().GetDocumentAsync(7);

            Assert.Equal(ErrorCodes.Forbidden, result.StatusCode);
            Assert.Equal(SeminaryMessages.ConfidentialRightRequired, result.StatusMessage);
        }

        [Fact]
        public async Task GetDocumentAsync_FileMissing_Answers404()
        {
            _repository.Document = new DocumentFileResult { Result = 1, StoredFileName = "gone.pdf", OriginalFileName = "letter.pdf", ContentType = FileSignature.PdfContentType };

            var result = await Service().GetDocumentAsync(7);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
        }

        [Fact]
        public async Task GetDocumentAsync_Allowed_AnswersTheFile()
        {
            _files.Files[FakeSeminaryFileHandler.Key(AdmissionStatusMap.DocumentDirectory(3), "a1.png")] = [1, 2, 3];
            _repository.Document = new DocumentFileResult { Result = 1, StoredFileName = "a1.png", OriginalFileName = "baptism.png", ContentType = FileSignature.PngContentType };

            var result = await Service().GetDocumentAsync(7);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            var file = Assert.IsType<FileDownloadResult>(result.ResultData);
            Assert.Equal("baptism.png", file.FileName);
            Assert.Equal(FileSignature.PngContentType, file.ContentType);
        }

        [Fact]
        public async Task GetDocumentLinkAsync_Allowed_AnswersASignedLinkToTheRowsFile()
        {
            _repository.Document = new DocumentFileResult { Result = 1, StoredFileName = "a1.pdf", OriginalFileName = "medical.pdf", ContentType = FileSignature.PdfContentType };

            var result = await Service().GetDocumentLinkAsync(7);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            var link = Assert.IsType<DocumentLinkResult>(result.ResultData);
            Assert.Equal("Seminary/Application/Documents/3/a1.pdf", link.RelativePath);
            Assert.Equal(link.RelativePath, _links.ReadLink(link.Token));
            Assert.Equal("medical.pdf", link.FileName);
            Assert.Equal(FileSignature.PdfContentType, link.ContentType);
            Assert.Contains("GetDocumentAsync", _repository.Calls);
        }

        [Fact]
        public async Task GetDocumentLinkAsync_Confidential_Answers403WithoutALink()
        {
            _repository.Document = new DocumentFileResult { Result = -9 };

            var result = await Service().GetDocumentLinkAsync(7);

            Assert.Equal(ErrorCodes.Forbidden, result.StatusCode);
            Assert.Equal(SeminaryMessages.ConfidentialRightRequired, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        [Fact]
        public async Task GetDocumentLinkAsync_NotFound_Answers404WithoutALink()
        {
            _repository.Document = new DocumentFileResult { Result = -6 };

            var result = await Service().GetDocumentLinkAsync(7);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Null(result.ResultData);
        }

        [Fact]
        public async Task GetDocumentLinkAsync_NoEnteredSeminary_Answers401BeforeAnyRead()
        {
            var result = await Service(new UserContextData { UserId = 41 }).GetDocumentLinkAsync(7);

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Null(result.ResultData);
            Assert.Empty(_repository.Calls);
        }

        [Fact]
        public void DocumentDirectory_IsOneFolderPerSeminary()
        {
            Assert.Equal(Path.Combine("Seminary/Application/Documents", "3"), AdmissionStatusMap.DocumentDirectory(3));
        }
    }
}
