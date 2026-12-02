namespace CatholicConnect.Parish.Application.Tests.Services.CertificateTemplate
{
    /// <summary>
    /// Tests for <see cref="CertificateTemplateService"/>: the list and the selected codes for a signed-in user, the unauthenticated refusal, every save,
    /// add and delete outcome with its exact status code and message, the template image read, the images stored under server-chosen names and removed
    /// when a row is refused or deleted, the input passed to the repository and the exception path.
    /// </summary>
    public class CertificateTemplateServiceTests
    {
        private static readonly byte[] _png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 1, 2, 3];

        private readonly FakeCertificateTemplateRepository _repository = new();
        private readonly FakeFileHandlerService _files = new();

        private CertificateTemplateService Service(UserContextData? user = null)
        {
            return new CertificateTemplateService(_repository, _files, user ?? TestUsers.SignedIn(), NullLogger<CertificateTemplateService>.Instance);
        }

        private static CustomCertificateTemplateDTO Custom(string fileName = "Classic Layout.PNG")
        {
            return new CustomCertificateTemplateDTO { SacramentType = 1, Name = "Classic", Image = new FormFile(new MemoryStream(_png), 0, _png.Length, "image", fileName) };
        }

        [Fact]
        public async Task GetTemplatesAsync_SignedIn_ReturnsSuccessWithTheTemplates()
        {
            _repository.Templates = [new CertificateTemplateResult { Id = 1, SacramentType = 1, Code = "Standard", Name = "Standard", IsDefault = true, IsSelected = true }];

            var result = await Service().GetTemplatesAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Templates, result.ResultData);
        }

        [Fact]
        public async Task GetTemplatesAsync_Anonymous_ReturnsUnauthorizedWithoutReading()
        {
            var result = await Service(TestUsers.Anonymous()).GetTemplatesAsync();

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task GetTemplatesAsync_RepositoryFails_ReturnsInternalServerError()
        {
            _repository.Fail = true;

            var result = await Service().GetTemplatesAsync();

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task GetSelectedTemplatesAsync_SignedIn_ReturnsSuccessWithTheCodes()
        {
            _repository.Selected = [new SelectedCertificateTemplateResult { SacramentType = 1, Code = "Standard" }];

            var result = await Service().GetSelectedTemplatesAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Selected, result.ResultData);
        }

        [Fact]
        public async Task GetSelectedTemplatesAsync_Anonymous_ReturnsUnauthorizedWithoutReading()
        {
            var result = await Service(TestUsers.Anonymous()).GetSelectedTemplatesAsync();

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task GetSelectedTemplatesAsync_RepositoryFails_ReturnsInternalServerError()
        {
            _repository.Fail = true;

            var result = await Service().GetSelectedTemplatesAsync();

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Theory]
        [InlineData(1, ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully)]
        [InlineData(0, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(-1, ErrorCodes.UnprocessableEntity, ParishMessages.CertificateTemplateInvalid)]
        [InlineData(9, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        public async Task SaveTemplateAsync_Outcome_AnswersItsStatusAndMessage(int outcome, int statusCode, string message)
        {
            _repository.SaveOutcome = outcome;

            var result = await Service().SaveTemplateAsync(new CertificateTemplateDTO { SacramentType = 1, TemplateId = 1 });

            Assert.Equal(statusCode, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
        }

        [Fact]
        public async Task SaveTemplateAsync_SignedIn_PassesTheInputUnchanged()
        {
            var input = new CertificateTemplateDTO { SacramentType = 1, TemplateId = 1 };

            await Service().SaveTemplateAsync(input);

            Assert.Same(input, _repository.ReceivedInput);
        }

        [Fact]
        public async Task SaveTemplateAsync_Anonymous_ReturnsUnauthorizedWithoutSaving()
        {
            var result = await Service(TestUsers.Anonymous()).SaveTemplateAsync(new CertificateTemplateDTO { SacramentType = 1, TemplateId = 1 });

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
            Assert.Null(_repository.ReceivedInput);
        }

        [Fact]
        public async Task SaveTemplateAsync_RepositoryFails_ReturnsInternalServerError()
        {
            _repository.Fail = true;

            var result = await Service().SaveTemplateAsync(new CertificateTemplateDTO { SacramentType = 1, TemplateId = 1 });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task SaveTemplateAsync_NullInput_Throws()
        {
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().SaveTemplateAsync(null!));
        }

        [Theory]
        [InlineData("a.png", "image/png")]
        [InlineData("a.jpg", "image/jpeg")]
        public async Task GetTemplateImageAsync_FileStored_ReturnsTheFileWithItsMediaType(string storedName, string contentType)
        {
            _repository.File = new CertificateTemplateFileResult { StoredFileName = storedName, OriginalFileName = "classic.png" };
            _files.Files[$"{ParishFilePaths.CertificateTemplateFolder}/{storedName}"] = _png;

            var result = await Service().GetTemplateImageAsync(1001);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            var file = Assert.IsType<FileDownloadResult>(result.ResultData);
            Assert.Equal(contentType, file.ContentType);
            Assert.Equal(_png, file.Content);
            Assert.Equal(1001, _repository.ReceivedTemplateId);
        }

        [Fact]
        public async Task GetTemplateImageAsync_NoImage_ReturnsNotFound()
        {
            var result = await Service().GetTemplateImageAsync(1);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
        }

        [Fact]
        public async Task GetTemplateImageAsync_RowWithoutAFile_ReturnsNotFound()
        {
            _repository.File = new CertificateTemplateFileResult { StoredFileName = "missing.png", OriginalFileName = "classic.png" };

            var result = await Service().GetTemplateImageAsync(1001);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
        }

        [Fact]
        public async Task GetTemplateImageAsync_Anonymous_ReturnsUnauthorizedWithoutReading()
        {
            var result = await Service(TestUsers.Anonymous()).GetTemplateImageAsync(1001);

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task GetTemplateImageAsync_RepositoryFails_ReturnsInternalServerError()
        {
            _repository.Fail = true;

            var result = await Service().GetTemplateImageAsync(1001);

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task AddCustomTemplateAsync_NewTemplate_StoresTheImageUnderAServerNameAndReturnsCreated()
        {
            _repository.AddOutcome = 1001;
            var input = Custom();

            var result = await Service().AddCustomTemplateAsync(input);

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(ErrorMessages.SavedSuccessfully, result.StatusMessage);
            Assert.Equal(1001, result.ResultData);
            Assert.Same(input, _repository.ReceivedCustom);
            Assert.Equal("Classic Layout.PNG", _repository.ReceivedOriginalFileName);
            Assert.NotNull(_repository.ReceivedStoredFileName);
            Assert.EndsWith(".png", _repository.ReceivedStoredFileName, StringComparison.Ordinal);
            Assert.DoesNotContain("Classic", _repository.ReceivedStoredFileName, StringComparison.Ordinal);
            Assert.Single(_files.Files, pair => pair.Key == $"{ParishFilePaths.CertificateTemplateFolder}/{_repository.ReceivedStoredFileName}");
            Assert.Empty(_files.Deleted);
        }

        [Theory]
        [InlineData(-2, ErrorCodes.Conflict, ParishMessages.CertificateTemplateNameExists)]
        [InlineData(0, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(-9, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        public async Task AddCustomTemplateAsync_Refused_AnswersItsStatusAndRemovesTheImage(int outcome, int statusCode, string message)
        {
            _repository.AddOutcome = outcome;

            var result = await Service().AddCustomTemplateAsync(Custom());

            Assert.Equal(statusCode, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Null(result.ResultData);
            Assert.Empty(_files.Files);
            Assert.Equal([$"{ParishFilePaths.CertificateTemplateFolder}/{_repository.ReceivedStoredFileName}"], _files.Deleted);
        }

        [Fact]
        public async Task AddCustomTemplateAsync_NoImage_ReturnsBadRequestWithoutWriting()
        {
            var input = Custom();
            input.Image = null;

            var result = await Service().AddCustomTemplateAsync(input);

            Assert.Equal(ErrorCodes.BadRequest, result.StatusCode);
            Assert.Equal(ParishMessages.CertificateTemplateImageRequired, result.StatusMessage);
            Assert.Equal(0, _repository.Calls);
            Assert.Empty(_files.Files);
        }

        [Fact]
        public async Task AddCustomTemplateAsync_Anonymous_ReturnsUnauthorizedWithoutWriting()
        {
            var result = await Service(TestUsers.Anonymous()).AddCustomTemplateAsync(Custom());

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
            Assert.Equal(0, _repository.Calls);
            Assert.Empty(_files.Files);
        }

        [Fact]
        public async Task AddCustomTemplateAsync_RepositoryFails_ReturnsInternalServerErrorAndRemovesTheImage()
        {
            _repository.Fail = true;

            var result = await Service().AddCustomTemplateAsync(Custom());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
            Assert.Empty(_files.Files);
            Assert.Single(_files.Deleted);
        }

        [Fact]
        public async Task AddCustomTemplateAsync_SaveFails_ReturnsInternalServerErrorWithoutRecording()
        {
            _files.SaveThrows = true;

            var result = await Service().AddCustomTemplateAsync(Custom());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
            Assert.Equal(0, _repository.Calls);
            Assert.Empty(_files.Deleted);
        }

        [Fact]
        public async Task AddCustomTemplateAsync_NullInput_Throws()
        {
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().AddCustomTemplateAsync(null!));
        }

        [Fact]
        public async Task DeleteCustomTemplateAsync_Deleted_ReturnsSuccessAndRemovesTheImage()
        {
            _files.Files[$"{ParishFilePaths.CertificateTemplateFolder}/a.png"] = _png;
            _repository.DeleteOutcome = new CertificateTemplateDeleteResult { Result = (int)CertificateTemplateSaveStatus.Done, StoredFileName = "a.png" };

            var result = await Service().DeleteCustomTemplateAsync(1001);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DeleteSuccess, result.StatusMessage);
            Assert.Equal(1001, _repository.ReceivedTemplateId);
            Assert.Empty(_files.Files);
        }

        [Fact]
        public async Task DeleteCustomTemplateAsync_NotACustomTemplateOfTheParish_ReturnsNotFoundWithoutRemovingAFile()
        {
            _repository.DeleteOutcome = new CertificateTemplateDeleteResult { Result = (int)CertificateTemplateSaveStatus.NotFound };

            var result = await Service().DeleteCustomTemplateAsync(1);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
            Assert.Empty(_files.Deleted);
        }

        [Fact]
        public async Task DeleteCustomTemplateAsync_UnexpectedOutcome_ReturnsDeleteFailed()
        {
            _repository.DeleteOutcome = new CertificateTemplateDeleteResult { Result = -9 };

            var result = await Service().DeleteCustomTemplateAsync(1001);

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.DeleteFailed, result.StatusMessage);
        }

        [Fact]
        public async Task DeleteCustomTemplateAsync_ImageCannotBeRemoved_StillReturnsSuccess()
        {
            _files.DeleteThrows = true;
            _repository.DeleteOutcome = new CertificateTemplateDeleteResult { Result = (int)CertificateTemplateSaveStatus.Done, StoredFileName = "a.png" };

            var result = await Service().DeleteCustomTemplateAsync(1001);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DeleteSuccess, result.StatusMessage);
        }

        [Fact]
        public async Task DeleteCustomTemplateAsync_Anonymous_ReturnsUnauthorizedWithoutDeleting()
        {
            var result = await Service(TestUsers.Anonymous()).DeleteCustomTemplateAsync(1001);

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task DeleteCustomTemplateAsync_RepositoryFails_ReturnsInternalServerError()
        {
            _repository.Fail = true;

            var result = await Service().DeleteCustomTemplateAsync(1001);

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }
    }

    /// <summary>
    /// A certificate template repository that answers set values, counts the calls and records the saved input; Fail makes every call throw.
    /// </summary>
    internal sealed class FakeCertificateTemplateRepository: ICertificateTemplateRepository
    {
        /// <summary>Gets or sets the list GetTemplatesAsync answers.</summary>
        public List<CertificateTemplateResult> Templates { get; set; } = [];

        /// <summary>Gets or sets the list GetSelectedTemplatesAsync answers.</summary>
        public List<SelectedCertificateTemplateResult> Selected { get; set; } = [];

        /// <summary>Gets or sets the Result SaveTemplateAsync answers.</summary>
        public int SaveOutcome { get; set; } = (int)CertificateTemplateSaveStatus.Done;

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Fail { get; set; }

        /// <summary>Gets the number of calls made.</summary>
        public int Calls { get; private set; }

        /// <summary>Gets the input of the last save.</summary>
        public CertificateTemplateDTO? ReceivedInput { get; private set; }

        /// <summary>Gets or sets the file names GetTemplateFileAsync answers.</summary>
        public CertificateTemplateFileResult? File { get; set; }

        /// <summary>Gets or sets the Result AddCustomTemplateAsync answers.</summary>
        public int AddOutcome { get; set; } = 1001;

        /// <summary>Gets or sets the outcome DeleteCustomTemplateAsync answers.</summary>
        public CertificateTemplateDeleteResult DeleteOutcome { get; set; } = new() { Result = (int)CertificateTemplateSaveStatus.Done };

        /// <summary>Gets the template id of the last image read or delete.</summary>
        public int ReceivedTemplateId { get; private set; }

        /// <summary>Gets the input of the last add.</summary>
        public CustomCertificateTemplateDTO? ReceivedCustom { get; private set; }

        /// <summary>Gets the original file name of the last add.</summary>
        public string? ReceivedOriginalFileName { get; private set; }

        /// <summary>Gets the stored file name of the last add.</summary>
        public string? ReceivedStoredFileName { get; private set; }

        /// <summary>Answers Templates, or throws when Fail is set.</summary>
        /// <returns>The templates.</returns>
        public Task<List<CertificateTemplateResult>> GetTemplatesAsync()
        {
            Calls++;
            return Fail ? throw new InvalidOperationException("Test failure.") : Task.FromResult(Templates);
        }

        /// <summary>Answers Selected, or throws when Fail is set.</summary>
        /// <returns>The selected codes.</returns>
        public Task<List<SelectedCertificateTemplateResult>> GetSelectedTemplatesAsync()
        {
            Calls++;
            return Fail ? throw new InvalidOperationException("Test failure.") : Task.FromResult(Selected);
        }

        /// <summary>Records the input and answers SaveOutcome, or throws when Fail is set.</summary>
        /// <param name="input">The input.</param>
        /// <returns>The outcome.</returns>
        public Task<CertificateTemplateSaveResult> SaveTemplateAsync(CertificateTemplateDTO input)
        {
            Calls++;
            ReceivedInput = input;
            return Fail ? throw new InvalidOperationException("Test failure.") : Task.FromResult(new CertificateTemplateSaveResult { Result = SaveOutcome });
        }

        /// <summary>Records the id and answers File, or throws when Fail is set.</summary>
        /// <param name="templateId">The template identifier.</param>
        /// <returns>The file names.</returns>
        public Task<CertificateTemplateFileResult?> GetTemplateFileAsync(int templateId)
        {
            Calls++;
            ReceivedTemplateId = templateId;
            return Fail ? throw new InvalidOperationException("Test failure.") : Task.FromResult(File);
        }

        /// <summary>Records the input and file names and answers AddOutcome, or throws when Fail is set.</summary>
        /// <param name="input">The input.</param>
        /// <param name="originalFileName">The uploaded name.</param>
        /// <param name="storedFileName">The stored name.</param>
        /// <returns>The outcome.</returns>
        public Task<CertificateTemplateSaveResult> AddCustomTemplateAsync(CustomCertificateTemplateDTO input, string originalFileName, string storedFileName)
        {
            Calls++;
            ReceivedCustom = input;
            ReceivedOriginalFileName = originalFileName;
            ReceivedStoredFileName = storedFileName;
            return Fail ? throw new InvalidOperationException("Test failure.") : Task.FromResult(new CertificateTemplateSaveResult { Result = AddOutcome });
        }

        /// <summary>Records the id and answers DeleteOutcome, or throws when Fail is set.</summary>
        /// <param name="templateId">The template identifier.</param>
        /// <returns>The outcome.</returns>
        public Task<CertificateTemplateDeleteResult> DeleteCustomTemplateAsync(int templateId)
        {
            Calls++;
            ReceivedTemplateId = templateId;
            return Fail ? throw new InvalidOperationException("Test failure.") : Task.FromResult(DeleteOutcome);
        }
    }
}
