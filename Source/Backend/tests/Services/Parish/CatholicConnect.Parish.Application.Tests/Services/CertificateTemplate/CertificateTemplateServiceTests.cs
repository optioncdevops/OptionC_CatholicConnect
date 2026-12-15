namespace CatholicConnect.Parish.Application.Tests.Services.CertificateTemplate
{
    /// <summary>
    /// Tests for <see cref="CertificateTemplateService"/>: the list and the template choices for a signed-in user, the unauthenticated refusal, every save,
    /// create, edit and delete outcome with its exact status code and message, the input passed to the repository, the exception path, and the banner of the
    /// create (a new image, or a copy of the source's file) and of the edit (replaced or removed, the stale file removed).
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

        private static FormFile Banner(string name)
        {
            return new FormFile(new MemoryStream(_png), 0, _png.Length, "banner", name);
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
        public async Task GetTemplateOptionsAsync_SignedIn_ReturnsSuccessWithTheTemplates()
        {
            _repository.Templates = [new CertificateTemplateResult { Id = 100001, SacramentType = 1, Code = "Custom100001", Name = "Parish Baptism", IsCustom = true, IsSelected = true }];

            var result = await Service().GetTemplateOptionsAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Templates, result.ResultData);
        }

        [Fact]
        public async Task GetTemplateOptionsAsync_Anonymous_ReturnsUnauthorizedWithoutReading()
        {
            var result = await Service(TestUsers.Anonymous()).GetTemplateOptionsAsync();

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task GetTemplateOptionsAsync_RepositoryFails_ReturnsInternalServerError()
        {
            _repository.Fail = true;

            var result = await Service().GetTemplateOptionsAsync();

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Theory]
        [InlineData(1, ErrorCodes.Created, ErrorMessages.SavedSuccessfully)]
        [InlineData(0, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(-1, ErrorCodes.UnprocessableEntity, ParishMessages.CertificateTemplateSourceInvalid)]
        [InlineData(-2, ErrorCodes.Conflict, ParishMessages.CertificateTemplateNameExists)]
        [InlineData(9, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        public async Task CreateTemplateAsync_Outcome_AnswersItsStatusAndMessage(int outcome, int statusCode, string message)
        {
            _repository.SaveOutcome = outcome;

            var result = await Service().CreateTemplateAsync(new CertificateTemplateCreateDTO { SacramentType = 1, Name = "Parish Baptism" });

            Assert.Equal(statusCode, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
        }

        [Fact]
        public async Task CreateTemplateAsync_Created_ReturnsTheNewTemplate()
        {
            var result = await Service().CreateTemplateAsync(new CertificateTemplateCreateDTO { SacramentType = 1, Name = "Parish Baptism", SourceTemplateId = 5 });

            var created = Assert.IsType<CertificateTemplateCreateResult>(result.ResultData);
            Assert.Equal(100001, created.Id);
            Assert.Equal("Custom100001", created.Code);
        }

        [Fact]
        public async Task CreateTemplateAsync_Refused_ReturnsNoData()
        {
            _repository.SaveOutcome = (int)CertificateTemplateSaveStatus.NameExists;

            var result = await Service().CreateTemplateAsync(new CertificateTemplateCreateDTO { SacramentType = 1, Name = "Parish Baptism" });

            Assert.Null(result.ResultData);
        }

        [Fact]
        public async Task CreateTemplateAsync_SignedIn_PassesTheInputUnchanged()
        {
            var input = new CertificateTemplateCreateDTO { SacramentType = 2, Name = "Parish Communion", SourceTemplateId = 7 };

            await Service().CreateTemplateAsync(input);

            Assert.Same(input, _repository.ReceivedCreate);
        }

        [Fact]
        public async Task CreateTemplateAsync_Anonymous_ReturnsUnauthorizedWithoutSaving()
        {
            var result = await Service(TestUsers.Anonymous()).CreateTemplateAsync(new CertificateTemplateCreateDTO { SacramentType = 1, Name = "Parish Baptism" });

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
            Assert.Null(_repository.ReceivedCreate);
        }

        [Fact]
        public async Task CreateTemplateAsync_RepositoryFails_ReturnsInternalServerError()
        {
            _repository.Fail = true;

            var result = await Service().CreateTemplateAsync(new CertificateTemplateCreateDTO { SacramentType = 1, Name = "Parish Baptism" });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task CreateTemplateAsync_NullInput_Throws()
        {
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().CreateTemplateAsync(null!));
        }

        [Theory]
        [InlineData(1, ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully)]
        [InlineData(0, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(-1, ErrorCodes.UnprocessableEntity, ParishMessages.CertificateTemplateInvalid)]
        [InlineData(-2, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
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
        [InlineData(1, ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully)]
        [InlineData(0, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(-2, ErrorCodes.Conflict, ParishMessages.CertificateTemplateNameExists)]
        [InlineData(-1, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        [InlineData(9, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        public async Task UpdateTemplateAsync_Outcome_AnswersItsStatusAndMessage(int outcome, int statusCode, string message)
        {
            _repository.SaveOutcome = outcome;

            var result = await Service().UpdateTemplateAsync(new CertificateTemplateUpdateDTO { Id = 100001, Name = "Parish Baptism" });

            Assert.Equal(statusCode, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
        }

        [Fact]
        public async Task UpdateTemplateAsync_SignedIn_PassesTheInputUnchanged()
        {
            var input = new CertificateTemplateUpdateDTO { Id = 100001, Name = "Parish Baptism", Description = "Renamed." };

            await Service().UpdateTemplateAsync(input);

            Assert.Same(input, _repository.ReceivedUpdate);
        }

        [Fact]
        public async Task UpdateTemplateAsync_Anonymous_ReturnsUnauthorizedWithoutSaving()
        {
            var result = await Service(TestUsers.Anonymous()).UpdateTemplateAsync(new CertificateTemplateUpdateDTO { Id = 100001, Name = "Parish Baptism" });

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
            Assert.Null(_repository.ReceivedUpdate);
        }

        [Fact]
        public async Task UpdateTemplateAsync_RepositoryFails_ReturnsInternalServerError()
        {
            _repository.Fail = true;

            var result = await Service().UpdateTemplateAsync(new CertificateTemplateUpdateDTO { Id = 100001, Name = "Parish Baptism" });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task UpdateTemplateAsync_NullInput_Throws()
        {
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().UpdateTemplateAsync(null!));
        }

        [Theory]
        [InlineData(1, ErrorCodes.Success, ErrorMessages.DeleteSuccess)]
        [InlineData(0, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(-1, ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed)]
        [InlineData(-2, ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed)]
        [InlineData(9, ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed)]
        public async Task DeleteTemplateAsync_Outcome_AnswersItsStatusAndMessage(int outcome, int statusCode, string message)
        {
            _repository.SaveOutcome = outcome;

            var result = await Service().DeleteTemplateAsync(100001);

            Assert.Equal(statusCode, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Equal(100001, _repository.ReceivedDeleteId);
        }

        [Fact]
        public async Task DeleteTemplateAsync_Anonymous_ReturnsUnauthorizedWithoutDeleting()
        {
            var result = await Service(TestUsers.Anonymous()).DeleteTemplateAsync(100001);

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
            Assert.Null(_repository.ReceivedDeleteId);
        }

        [Fact]
        public async Task DeleteTemplateAsync_RepositoryFails_ReturnsInternalServerError()
        {
            _repository.Fail = true;

            var result = await Service().DeleteTemplateAsync(100001);

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task DeleteTemplateAsync_TemplateWithABanner_RemovesTheBannerFile()
        {
            _repository.PreviousBannerFileName = "old.png";
            _files.Files[$"{ParishFilePaths.CertificateBannerFolder}/old.png"] = _png;

            var result = await Service().DeleteTemplateAsync(100001);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal([$"{ParishFilePaths.CertificateBannerFolder}/old.png"], _files.Deleted);
            Assert.Empty(_files.Files);
        }

        [Fact]
        public async Task DeleteTemplateAsync_NotFound_RemovesNoFile()
        {
            _repository.SaveOutcome = (int)CertificateTemplateSaveStatus.NotFound;
            _repository.PreviousBannerFileName = "old.png";

            await Service().DeleteTemplateAsync(100001);

            Assert.Empty(_files.Deleted);
        }

        [Fact]
        public async Task DeleteTemplateAsync_CleanupFails_StillAnswersSuccess()
        {
            _repository.PreviousBannerFileName = "old.png";
            _files.DeleteThrows = true;

            var result = await Service().DeleteTemplateAsync(100001);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DeleteSuccess, result.StatusMessage);
        }

        [Theory]
        [InlineData("stored.png", "image/png")]
        [InlineData("stored.jpg", "image/jpeg")]
        public async Task GetBannerAsync_FileStored_ReturnsTheFileWithItsMediaType(string storedName, string contentType)
        {
            _repository.BannerFileName = storedName;
            _files.Files[$"{ParishFilePaths.CertificateBannerFolder}/{storedName}"] = _png;

            var result = await Service().GetBannerAsync(100001);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            var file = Assert.IsType<FileDownloadResult>(result.ResultData);
            Assert.Equal(contentType, file.ContentType);
            Assert.Equal(_png, file.Content);
            Assert.Equal(100001, _repository.ReceivedBannerId);
        }

        [Fact]
        public async Task GetBannerAsync_NoBanner_ReturnsNotFound()
        {
            var result = await Service().GetBannerAsync(100001);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
        }

        [Fact]
        public async Task GetBannerAsync_RowWithoutAFile_ReturnsNotFound()
        {
            _repository.BannerFileName = "missing.png";

            var result = await Service().GetBannerAsync(100001);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
        }

        [Fact]
        public async Task GetBannerAsync_Anonymous_ReturnsUnauthorizedWithoutReading()
        {
            var result = await Service(TestUsers.Anonymous()).GetBannerAsync(100001);

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task GetBannerAsync_RepositoryFails_ReturnsInternalServerError()
        {
            _repository.Fail = true;

            var result = await Service().GetBannerAsync(100001);

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task CreateTemplateAsync_WithABanner_StoresItUnderAServerNameOnTheNewTemplate()
        {
            _repository.SourceBannerFileName = "source.png";
            _files.Files[$"{ParishFilePaths.CertificateBannerFolder}/source.png"] = _png;

            var result = await Service().CreateTemplateAsync(new CertificateTemplateCreateDTO { SacramentType = 1, Name = "Parish Baptism", SourceTemplateId = 100002, Banner = Banner("Church Front.PNG") });

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(100001, _repository.ReceivedBannerId);
            Assert.NotNull(_repository.ReceivedBannerFileName);
            Assert.EndsWith(".png", _repository.ReceivedBannerFileName, StringComparison.Ordinal);
            Assert.DoesNotContain("Church Front", _repository.ReceivedBannerFileName, StringComparison.Ordinal);
            Assert.Equal(2, _files.Files.Count);
            Assert.Empty(_files.Deleted);
        }

        [Fact]
        public async Task CreateTemplateAsync_CopyOfATemplateWithABanner_CopiesTheFileToANewFile()
        {
            _repository.SourceBannerFileName = "source.jpg";
            _files.Files[$"{ParishFilePaths.CertificateBannerFolder}/source.jpg"] = _png;

            var result = await Service().CreateTemplateAsync(new CertificateTemplateCreateDTO { SacramentType = 1, Name = "Parish Baptism", SourceTemplateId = 100002 });

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(100001, _repository.ReceivedBannerId);
            Assert.NotNull(_repository.ReceivedBannerFileName);
            Assert.NotEqual("source.jpg", _repository.ReceivedBannerFileName);
            Assert.EndsWith(".jpg", _repository.ReceivedBannerFileName, StringComparison.Ordinal);
            Assert.Equal(_png, _files.Files[$"{ParishFilePaths.CertificateBannerFolder}/{_repository.ReceivedBannerFileName}"]);
            Assert.True(_files.Files.ContainsKey($"{ParishFilePaths.CertificateBannerFolder}/source.jpg"));
            Assert.Empty(_files.Deleted);
        }

        [Fact]
        public async Task CreateTemplateAsync_CopyWhoseBannerFileIsMissing_CreatesTheTemplateWithoutABanner()
        {
            _repository.SourceBannerFileName = "missing.png";

            var result = await Service().CreateTemplateAsync(new CertificateTemplateCreateDTO { SacramentType = 1, Name = "Parish Baptism", SourceTemplateId = 100002 });

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Null(_repository.ReceivedBannerFileName);
            Assert.Empty(_files.Files);
        }

        [Fact]
        public async Task CreateTemplateAsync_Created_NeverReturnsAFileName()
        {
            _repository.SourceBannerFileName = "source.png";
            _files.Files[$"{ParishFilePaths.CertificateBannerFolder}/source.png"] = _png;

            var result = await Service().CreateTemplateAsync(new CertificateTemplateCreateDTO { SacramentType = 1, Name = "Parish Baptism", SourceTemplateId = 100002 });

            var created = Assert.IsType<CertificateTemplateCreateResult>(result.ResultData);
            Assert.Null(created.SourceBannerFileName);
        }

        [Fact]
        public async Task CreateTemplateAsync_Refused_StoresNoBanner()
        {
            _repository.SaveOutcome = (int)CertificateTemplateSaveStatus.NameExists;

            await Service().CreateTemplateAsync(new CertificateTemplateCreateDTO { SacramentType = 1, Name = "Parish Baptism", Banner = Banner("banner.png") });

            Assert.Empty(_files.Files);
            Assert.Null(_repository.ReceivedBannerFileName);
        }

        [Fact]
        public async Task CreateTemplateAsync_BannerSaveFails_ReturnsInternalServerErrorWithoutData()
        {
            _files.SaveThrows = true;

            var result = await Service().CreateTemplateAsync(new CertificateTemplateCreateDTO { SacramentType = 1, Name = "Parish Baptism", Banner = Banner("banner.png") });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Null(result.ResultData);
            Assert.Empty(_files.Files);
        }

        [Fact]
        public async Task UpdateTemplateAsync_WithABanner_StoresItAndRemovesThePreviousFile()
        {
            _repository.PreviousBannerFileName = "old.jpg";
            _files.Files[$"{ParishFilePaths.CertificateBannerFolder}/old.jpg"] = _png;

            var result = await Service().UpdateTemplateAsync(new CertificateTemplateUpdateDTO { Id = 100001, Name = "Parish Baptism", Banner = Banner("Church Front.png") });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.UpdatedSuccessfully, result.StatusMessage);
            Assert.Equal(100001, _repository.ReceivedBannerId);
            Assert.DoesNotContain("Church Front", _repository.ReceivedBannerFileName, StringComparison.Ordinal);
            Assert.Equal([$"{ParishFilePaths.CertificateBannerFolder}/old.jpg"], _files.Deleted);
            Assert.Single(_files.Files);
        }

        [Fact]
        public async Task UpdateTemplateAsync_RemoveBanner_ClearsItAndRemovesTheFile()
        {
            _repository.PreviousBannerFileName = "old.png";
            _files.Files[$"{ParishFilePaths.CertificateBannerFolder}/old.png"] = _png;

            var result = await Service().UpdateTemplateAsync(new CertificateTemplateUpdateDTO { Id = 100001, Name = "Parish Baptism", RemoveBanner = true });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(100001, _repository.ReceivedBannerId);
            Assert.Equal([$"{ParishFilePaths.CertificateBannerFolder}/old.png"], _files.Deleted);
            Assert.Empty(_files.Files);
        }

        [Fact]
        public async Task UpdateTemplateAsync_NoBannerChange_TouchesNoBanner()
        {
            _repository.PreviousBannerFileName = "old.png";

            await Service().UpdateTemplateAsync(new CertificateTemplateUpdateDTO { Id = 100001, Name = "Parish Baptism" });

            Assert.Equal(1, _repository.Calls);
            Assert.Null(_repository.ReceivedBannerId);
            Assert.Empty(_files.Deleted);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-2)]
        public async Task UpdateTemplateAsync_Refused_StoresNoBanner(int outcome)
        {
            _repository.SaveOutcome = outcome;

            await Service().UpdateTemplateAsync(new CertificateTemplateUpdateDTO { Id = 100001, Name = "Parish Baptism", Banner = Banner("banner.png"), RemoveBanner = true });

            Assert.Empty(_files.Files);
            Assert.Null(_repository.ReceivedBannerId);
        }

        [Fact]
        public async Task UpdateTemplateAsync_BannerSaveFails_ReturnsInternalServerError()
        {
            _files.SaveThrows = true;

            var result = await Service().UpdateTemplateAsync(new CertificateTemplateUpdateDTO { Id = 100001, Name = "Parish Baptism", Banner = Banner("banner.png") });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Empty(_files.Files);
        }

        [Fact]
        public async Task UpdateTemplateAsync_CleanupFails_StillAnswersSuccess()
        {
            _repository.PreviousBannerFileName = "old.jpg";
            _files.DeleteThrows = true;

            var result = await Service().UpdateTemplateAsync(new CertificateTemplateUpdateDTO { Id = 100001, Name = "Parish Baptism", Banner = Banner("banner.png") });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
        }
    }

    /// <summary>
    /// A certificate template repository that answers set values, counts the calls and records the inputs; Fail makes every call throw.
    /// </summary>
    internal sealed class FakeCertificateTemplateRepository: ICertificateTemplateRepository
    {
        /// <summary>Gets or sets the list GetTemplatesAsync answers.</summary>
        public List<CertificateTemplateResult> Templates { get; set; } = [];

        /// <summary>Gets or sets the Result every change answers (save, create, rename, delete).</summary>
        public int SaveOutcome { get; set; } = (int)CertificateTemplateSaveStatus.Done;

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Fail { get; set; }

        /// <summary>Gets the number of calls made.</summary>
        public int Calls { get; private set; }

        /// <summary>Gets the input of the last save.</summary>
        public CertificateTemplateDTO? ReceivedInput { get; private set; }

        /// <summary>Gets the input of the last create.</summary>
        public CertificateTemplateCreateDTO? ReceivedCreate { get; private set; }

        /// <summary>Gets the input of the last rename.</summary>
        public CertificateTemplateUpdateDTO? ReceivedUpdate { get; private set; }

        /// <summary>Gets the identifier of the last delete.</summary>
        public int? ReceivedDeleteId { get; private set; }

        /// <summary>Gets or sets the banner file name GetBannerFileNameAsync answers (null: none).</summary>
        public string? BannerFileName { get; set; }

        /// <summary>Gets or sets the SourceBannerFileName a successful create answers (the banner of the copied template).</summary>
        public string? SourceBannerFileName { get; set; }

        /// <summary>Gets or sets the PreviousBannerFileName a delete or banner change answers.</summary>
        public string? PreviousBannerFileName { get; set; }

        /// <summary>Gets the template of the last banner read or change.</summary>
        public int? ReceivedBannerId { get; private set; }

        /// <summary>Gets the stored file name of the last banner upload.</summary>
        public string? ReceivedBannerFileName { get; private set; }

        /// <summary>Records the identifier and answers BannerFileName, or throws when Fail is set.</summary>
        /// <param name="id">The template.</param>
        /// <returns>The stored file name.</returns>
        public Task<string?> GetBannerFileNameAsync(int id)
        {
            Calls++;
            ReceivedBannerId = id;
            return Fail ? throw new InvalidOperationException("Test failure.") : Task.FromResult(BannerFileName);
        }

        /// <summary>Records the identifier and file name and answers SaveOutcome with PreviousBannerFileName, or throws when Fail is set.</summary>
        /// <param name="id">The template.</param>
        /// <param name="bannerFileName">The stored file name.</param>
        /// <returns>The outcome.</returns>
        public Task<CertificateTemplateBannerResult> SetBannerAsync(int id, string bannerFileName)
        {
            Calls++;
            ReceivedBannerId = id;
            ReceivedBannerFileName = bannerFileName;
            return Fail ? throw new InvalidOperationException("Test failure.") : Task.FromResult(new CertificateTemplateBannerResult { Result = SaveOutcome, PreviousBannerFileName = PreviousBannerFileName });
        }

        /// <summary>Records the identifier and answers SaveOutcome with PreviousBannerFileName, or throws when Fail is set.</summary>
        /// <param name="id">The template.</param>
        /// <returns>The outcome.</returns>
        public Task<CertificateTemplateBannerResult> RemoveBannerAsync(int id)
        {
            Calls++;
            ReceivedBannerId = id;
            return Fail ? throw new InvalidOperationException("Test failure.") : Task.FromResult(new CertificateTemplateBannerResult { Result = SaveOutcome, PreviousBannerFileName = PreviousBannerFileName });
        }

        /// <summary>Answers Templates, or throws when Fail is set.</summary>
        /// <returns>The templates.</returns>
        public Task<List<CertificateTemplateResult>> GetTemplatesAsync()
        {
            Calls++;
            return Fail ? throw new InvalidOperationException("Test failure.") : Task.FromResult(Templates);
        }

        /// <summary>Records the input and answers SaveOutcome with the identifier 100001, the code "Custom100001" and SourceBannerFileName when it is Done, or throws when Fail is set.</summary>
        /// <param name="input">The input.</param>
        /// <returns>The outcome.</returns>
        public Task<CertificateTemplateCreateResult> CreateTemplateAsync(CertificateTemplateCreateDTO input)
        {
            Calls++;
            ReceivedCreate = input;
            bool done = SaveOutcome == (int)CertificateTemplateSaveStatus.Done;
            return Fail ? throw new InvalidOperationException("Test failure.") : Task.FromResult(new CertificateTemplateCreateResult { Result = SaveOutcome, Id = done ? 100001 : null, Code = done ? "Custom100001" : null, SourceBannerFileName = done ? SourceBannerFileName : null });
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

        /// <summary>Records the input and answers SaveOutcome, or throws when Fail is set.</summary>
        /// <param name="input">The input.</param>
        /// <returns>The outcome.</returns>
        public Task<CertificateTemplateSaveResult> UpdateTemplateAsync(CertificateTemplateUpdateDTO input)
        {
            Calls++;
            ReceivedUpdate = input;
            return Fail ? throw new InvalidOperationException("Test failure.") : Task.FromResult(new CertificateTemplateSaveResult { Result = SaveOutcome });
        }

        /// <summary>Records the identifier and answers SaveOutcome with PreviousBannerFileName, or throws when Fail is set.</summary>
        /// <param name="id">The template.</param>
        /// <returns>The outcome.</returns>
        public Task<CertificateTemplateBannerResult> DeleteTemplateAsync(int id)
        {
            Calls++;
            ReceivedDeleteId = id;
            return Fail ? throw new InvalidOperationException("Test failure.") : Task.FromResult(new CertificateTemplateBannerResult { Result = SaveOutcome, PreviousBannerFileName = PreviousBannerFileName });
        }
    }
}
