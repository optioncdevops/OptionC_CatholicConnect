namespace CatholicConnect.Institution.Application.Tests.Services.InstitutionDocument
{
    /// <summary>
    /// Tests for <see cref="InstitutionDocumentService"/> (Documents, IN3): every outcome with its exact status code and message, the file handling (server name, checked content
    /// type, removed after a refusal, a failure or a delete, served only through the row) and the token guard.
    /// </summary>
    public class InstitutionDocumentServiceTests
    {
        private readonly FakeInstitutionDocumentRepository _repository = new();
        private readonly FakeFileHandlerService _files = new();

        private InstitutionDocumentService Service(UserContextData? user = null)
        {
            return new InstitutionDocumentService(_repository, _files, user ?? TestData.Token(14, 1), NullLogger<InstitutionDocumentService>.Instance);
        }

        private static InstitutionDocumentDTO Upload(IFormFile? file)
        {
            return new InstitutionDocumentDTO { DocumentTypeId = 1, Title = "Charter", File = file };
        }

        [Fact]
        public async Task Reads_AnswerTheData()
        {
            var list = await Service().GetListAsync(new InstitutionDocumentQueryDTO());
            var types = await Service().GetTypesAsync();
            var one = await Service().GetByIdAsync(7);

            ResultArgs[] all = [list, types, one];
            Assert.All(all, result => Assert.Equal(ErrorCodes.Success, result.StatusCode));
            Assert.All(all, result => Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage));
            Assert.Same(_repository.Document, one.ResultData);
        }

        [Fact]
        public async Task GetById_OtherInstitution_AnswersNotFound()
        {
            _repository.Document = null;

            var result = await Service().GetByIdAsync(99);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
        }

        [Fact]
        public async Task GetFile_Stored_AnswersTheFileWithTheStoredTypeAndTheClientName()
        {
            _files.Files[Path.Combine(InstitutionFilePaths.DocumentFolder, "stored.pdf")] = [7];

            var result = await Service().GetFileAsync(7);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            var file = Assert.IsType<FileDownloadResult>(result.ResultData);
            Assert.Equal("application/pdf", file.ContentType);
            Assert.Equal("charter.pdf", file.FileName);
        }

        [Fact]
        public async Task GetFile_OtherInstitutionOrMissingFile_AnswersNotFound()
        {
            var missing = await Service().GetFileAsync(7);
            _repository.File = null;
            var other = await Service().GetFileAsync(99);

            Assert.Equal(ErrorCodes.NotFound, missing.StatusCode);
            Assert.Equal(ErrorCodes.NotFound, other.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, other.StatusMessage);
        }

        [Theory]
        [InlineData(0, 14)]
        [InlineData(52, 0)]
        public async Task EveryMethod_NoAccountOrChoiceToken_AnswersUnAuthorized(int userId, int institutionId)
        {
            var service = Service(new UserContextData { UserId = userId, InstitutionId = institutionId, PortalRole = 1 });

            var results = new[]
            {
                await service.GetListAsync(new InstitutionDocumentQueryDTO()), await service.GetByIdAsync(7), await service.GetTypesAsync(), await service.GetFileAsync(7),
                await service.AddAsync(Upload(UploadFiles.File("c.pdf", UploadFiles.Pdf))), await service.UpdateAsync(new InstitutionDocumentUpdateDTO()), await service.DeleteAsync(7)
            };

            Assert.All(results, result => Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode));
            Assert.Equal(0, _repository.Calls);
            Assert.Empty(_files.Saved);
        }

        [Fact]
        public async Task Add_Valid_StoresTheFileUnderAServerNameWithTheCheckedType()
        {
            var result = await Service().AddAsync(Upload(UploadFiles.File("C:\\scans\\Charter.PDF", UploadFiles.Pdf)));

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(ErrorMessages.SavedSuccessfully, result.StatusMessage);
            Assert.Equal(9, result.ResultData);
            var record = Assert.Single(_repository.Records);
            Assert.Matches("^[0-9a-f]{32}\\.pdf$", record.FileName);
            Assert.Equal("application/pdf", record.ContentType);
            Assert.Equal(UploadFiles.Pdf.Length, record.SizeBytes);
            Assert.Empty(_files.Deleted);
        }

        [Theory]
        [InlineData("virus.exe")]
        [InlineData("fake.png")]
        public async Task Add_NotAnAllowedFile_IsBadRequestAndNothingIsStored(string name)
        {
            var result = await Service().AddAsync(Upload(UploadFiles.File(name, UploadFiles.Pdf)));

            Assert.Equal(ErrorCodes.BadRequest, result.StatusCode);
            Assert.Equal(InstitutionDocumentMessages.FileInvalidType, result.StatusMessage);
            Assert.Empty(_files.Saved);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task Add_NoFile_IsBadRequest()
        {
            var result = await Service().AddAsync(Upload(null));

            Assert.Equal(ErrorCodes.BadRequest, result.StatusCode);
            Assert.Equal(InstitutionDocumentMessages.FileRequired, result.StatusMessage);
        }

        [Theory]
        [InlineData(0, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(-6, ErrorCodes.UnprocessableEntity, InstitutionDocumentMessages.DocumentTypeInvalid)]
        [InlineData(-7, ErrorCodes.UnprocessableEntity, InstitutionDocumentMessages.ValidToBeforeDate)]
        [InlineData(-99, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        public async Task Add_Refused_AnswersTheOutcomeAndRemovesTheStoredFile(int outcome, int status, string message)
        {
            _repository.Outcome = outcome;

            var result = await Service().AddAsync(Upload(UploadFiles.File("charter.pdf", UploadFiles.Pdf)));

            Assert.Equal(status, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Equal(_files.Saved, _files.Deleted);
        }

        [Fact]
        public async Task Add_RepositoryThrows_AnswersInternalServerErrorAndRemovesTheStoredFile()
        {
            _repository.Throws = true;

            var result = await Service().AddAsync(Upload(UploadFiles.File("charter.pdf", UploadFiles.Pdf)));

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
            Assert.Single(_files.Deleted);
        }

        [Theory]
        [InlineData(1, ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully)]
        [InlineData(0, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(-6, ErrorCodes.UnprocessableEntity, InstitutionDocumentMessages.DocumentTypeInvalid)]
        [InlineData(-7, ErrorCodes.UnprocessableEntity, InstitutionDocumentMessages.ValidToBeforeDate)]
        public async Task Update_AnswersTheOutcome(int outcome, int status, string message)
        {
            _repository.Outcome = outcome;

            var result = await Service().UpdateAsync(new InstitutionDocumentUpdateDTO { Id = 7, DocumentTypeId = 1, Title = "Charter" });

            Assert.Equal(status, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
        }

        [Fact]
        public async Task Delete_Done_RemovesTheStoredFile()
        {
            var result = await Service().DeleteAsync(7);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DeleteSuccess, result.StatusMessage);
            Assert.Equal([Path.Combine(InstitutionFilePaths.DocumentFolder, "stored.pdf")], _files.Deleted);
        }

        [Fact]
        public async Task Delete_OtherInstitution_AnswersNotFoundAndRemovesNothing()
        {
            _repository.Deleted = new InstitutionDocumentDeleteResult { Result = 0 };

            var result = await Service().DeleteAsync(99);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
            Assert.Empty(_files.Deleted);
        }

        [Fact]
        public async Task ReadsUpdateAndDelete_RepositoryThrows_AnswerInternalServerError()
        {
            _repository.Throws = true;

            var results = new[]
            {
                await Service().GetListAsync(new InstitutionDocumentQueryDTO()), await Service().GetByIdAsync(7), await Service().GetTypesAsync(), await Service().GetFileAsync(7),
                await Service().UpdateAsync(new InstitutionDocumentUpdateDTO()), await Service().DeleteAsync(7)
            };

            Assert.All(results, result => Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode));
            Assert.Empty(_files.Deleted);
        }
    }
}
