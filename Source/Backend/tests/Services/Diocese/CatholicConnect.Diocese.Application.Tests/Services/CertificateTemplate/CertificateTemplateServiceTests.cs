namespace CatholicConnect.Diocese.Application.Tests.Services.CertificateTemplate
{
    /// <summary>
    /// Tests for <see cref="CertificateTemplateService"/> of the Diocese service (Report Settings, script 925): every outcome of the list, banner, create, edit,
    /// set and clear for all parishes and delete with its exact status code and message, the banner stored, copied from the source or removed, the files
    /// cleaned up when a row is refused, the unauthenticated refusal and the exception paths.
    /// </summary>
    public class CertificateTemplateServiceTests
    {
        private const string Folder = "CertificateTemplates/Banners";
        private static readonly byte[] _png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 1, 2, 3];

        private readonly FakeCertificateTemplateRepository _repository = new();
        private readonly FakeFileHandlerService _files = new();

        private CertificateTemplateService Service(UserContextData? user = null)
        {
            return new CertificateTemplateService(_repository, _files, user ?? TestUsers.SignedIn(), NullLogger<CertificateTemplateService>.Instance);
        }

        private static FormFile Image(string name)
        {
            return new FormFile(new MemoryStream(_png), 0, _png.Length, "banner", name);
        }

        [Fact]
        public void BannerFolder_IsTheFolderTheParishPortalReads()
        {
            Assert.Equal(Folder, DioceseFilePaths.CertificateBannerFolder);
        }

        [Fact]
        public async Task GetTemplatesAsync_ReturnsTheListWithTheRetrievedMessage()
        {
            _repository.Templates = [new CertificateTemplateResult { Id = 1, Code = "Standard", SacramentType = 1, IsSetForAllParishes = true }];

            var result = await Service().GetTemplatesAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Templates, result.ResultData);
        }

        [Fact]
        public async Task GetTemplatesAsync_NoUser_ReturnsUnAuthorizedWithoutReadingData()
        {
            var result = await Service(TestUsers.Anonymous()).GetTemplatesAsync();

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
            Assert.Empty(_repository.Calls);
        }

        [Fact]
        public async Task GetTemplatesAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetTemplatesAsync();

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task GetBannerAsync_FileExists_ReturnsThePngFile()
        {
            _repository.BannerFileName = "abc.png";
            _files.Files[$"{Folder}/abc.png"] = _png;

            var result = await Service().GetBannerAsync(7);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            var file = Assert.IsType<FileDownloadResult>(result.ResultData);
            Assert.Equal(DioceseFilePaths.PngContentType, file.ContentType);
            Assert.Equal(_png, file.Content);
            Assert.Equal(7, _repository.ReceivedId);
        }

        [Fact]
        public async Task GetBannerAsync_JpegFile_ReturnsTheJpegType()
        {
            _repository.BannerFileName = "abc.jpg";
            _files.Files[$"{Folder}/abc.jpg"] = _png;

            var result = await Service().GetBannerAsync(7);

            Assert.Equal(DioceseFilePaths.JpegContentType, Assert.IsType<FileDownloadResult>(result.ResultData).ContentType);
        }

        [Fact]
        public async Task GetBannerAsync_NoBanner_ReturnsNotFound()
        {
            var result = await Service().GetBannerAsync(7);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
        }

        [Fact]
        public async Task GetBannerAsync_FileMissing_ReturnsNotFound()
        {
            _repository.BannerFileName = "gone.png";

            var result = await Service().GetBannerAsync(7);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
        }

        [Fact]
        public async Task GetBannerAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetBannerAsync(7);

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Fact]
        public async Task CreateTemplateAsync_Blank_ReturnsCreatedWithIdAndCodeAndNoBanner()
        {
            var result = await Service().CreateTemplateAsync(new CertificateTemplateCreateDTO { SacramentType = 1, Name = "Ours" });

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(ErrorMessages.SavedSuccessfully, result.StatusMessage);
            var created = Assert.IsType<CertificateTemplateIdentityResult>(result.ResultData);
            Assert.Equal(100005, created.Id);
            Assert.Equal("Custom100005", created.Code);
            Assert.Equal([nameof(ICertificateTemplateRepository.GetTemplatesAsync), nameof(ICertificateTemplateRepository.CreateTemplateAsync)], _repository.Calls);
            Assert.Empty(_files.Files);
        }

        [Fact]
        public async Task CreateTemplateAsync_WithBanner_StoresItUnderAServerNameAndRecordsIt()
        {
            var result = await Service().CreateTemplateAsync(new CertificateTemplateCreateDTO { SacramentType = 1, Name = "Ours", Banner = Image("My Banner.PNG") });

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(100005, _repository.ReceivedId);
            Assert.EndsWith(".png", _repository.ReceivedBannerFileName, StringComparison.Ordinal);
            Assert.DoesNotContain("My Banner", _repository.ReceivedBannerFileName, StringComparison.Ordinal);
            Assert.True(_files.Files.ContainsKey($"{Folder}/{_repository.ReceivedBannerFileName}"));
        }

        [Fact]
        public async Task CreateTemplateAsync_UploadedBannerWinsOverTheSourceBanner()
        {
            _repository.CreateOutcome = new CertificateTemplateCreateResult { Result = 1, Id = 100006, Code = "Custom100006", SourceBannerFileName = "source.png" };
            _files.Files[$"{Folder}/source.png"] = [1, 2];

            await Service().CreateTemplateAsync(new CertificateTemplateCreateDTO { SacramentType = 1, Name = "Copy", SourceTemplateId = 100001, Banner = Image("new.png") });

            Assert.Equal(_png, _files.Files[$"{Folder}/{_repository.ReceivedBannerFileName}"]);
        }

        [Fact]
        public async Task CreateTemplateAsync_CopyOfATemplateWithABanner_CopiesTheFileToANewName()
        {
            byte[] source = [9, 8, 7];
            _repository.CreateOutcome = new CertificateTemplateCreateResult { Result = 1, Id = 100006, Code = "Custom100006", SourceBannerFileName = "source.jpg" };
            _files.Files[$"{Folder}/source.jpg"] = source;

            var result = await Service().CreateTemplateAsync(new CertificateTemplateCreateDTO { SacramentType = 2, Name = "Copy", SourceTemplateId = 100001 });

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.NotEqual("source.jpg", _repository.ReceivedBannerFileName);
            Assert.EndsWith(".jpg", _repository.ReceivedBannerFileName, StringComparison.Ordinal);
            Assert.DoesNotContain("/", _repository.ReceivedBannerFileName, StringComparison.Ordinal);
            Assert.Equal(source, _files.Files[$"{Folder}/{_repository.ReceivedBannerFileName}"]);
            Assert.Equal(source, _files.Files[$"{Folder}/source.jpg"]);
            Assert.Equal(100006, _repository.ReceivedId);
        }

        [Fact]
        public async Task CreateTemplateAsync_SourceBannerFileMissing_CreatesTheCopyWithoutABanner()
        {
            _repository.CreateOutcome = new CertificateTemplateCreateResult { Result = 1, Id = 100006, Code = "Custom100006", SourceBannerFileName = "gone.png" };

            var result = await Service().CreateTemplateAsync(new CertificateTemplateCreateDTO { SacramentType = 2, Name = "Copy", SourceTemplateId = 100001 });

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.DoesNotContain(nameof(ICertificateTemplateRepository.SetBannerAsync), _repository.Calls);
        }

        [Fact]
        public async Task CreateTemplateAsync_BannerNotRecorded_RemovesTheStoredFile()
        {
            _repository.SetBannerOutcome = new CertificateTemplateBannerResult { Result = 0 };

            var result = await Service().CreateTemplateAsync(new CertificateTemplateCreateDTO { SacramentType = 1, Name = "Ours", Banner = Image("b.png") });

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Empty(_files.Files);
            Assert.Single(_files.Deleted);
        }

        [Fact]
        public async Task CreateTemplateAsync_SetBannerThrows_ReturnsInternalServerErrorRemovesTheStoredFileAndDeletesTheTemplate()
        {
            _repository.SetBannerThrows = true;

            var result = await Service().CreateTemplateAsync(new CertificateTemplateCreateDTO { SacramentType = 1, Name = "Ours", Banner = Image("b.png") });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
            Assert.Null(result.ResultData);
            Assert.Empty(_files.Files);
            Assert.Equal([nameof(ICertificateTemplateRepository.GetTemplatesAsync), nameof(ICertificateTemplateRepository.CreateTemplateAsync), nameof(ICertificateTemplateRepository.SetBannerAsync), nameof(ICertificateTemplateRepository.DeleteTemplateAsync)], _repository.Calls);
            Assert.Equal(100005, _repository.ReceivedId);
        }

        [Fact]
        public async Task CreateTemplateAsync_BannerFileWriteFails_ReturnsInternalServerErrorAndDeletesTheTemplate()
        {
            _files.SaveThrows = true;

            var result = await Service().CreateTemplateAsync(new CertificateTemplateCreateDTO { SacramentType = 1, Name = "Ours", Banner = Image("b.png") });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
            Assert.Null(result.ResultData);
            Assert.Empty(_files.Files);
            Assert.Equal([nameof(ICertificateTemplateRepository.GetTemplatesAsync), nameof(ICertificateTemplateRepository.CreateTemplateAsync), nameof(ICertificateTemplateRepository.DeleteTemplateAsync)], _repository.Calls);
            Assert.Equal(100005, _repository.ReceivedId);
        }

        [Fact]
        public async Task CreateTemplateAsync_SourceBannerCopyFails_ReturnsInternalServerErrorAndDeletesTheTemplate()
        {
            _repository.CreateOutcome = new CertificateTemplateCreateResult { Result = 1, Id = 100006, Code = "Custom100006", SourceBannerFileName = "source.png" };
            _files.Files[$"{Folder}/source.png"] = [1, 2];
            _files.SaveThrows = true;

            var result = await Service().CreateTemplateAsync(new CertificateTemplateCreateDTO { SacramentType = 1, Name = "Copy", SourceTemplateId = 100001 });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Contains(nameof(ICertificateTemplateRepository.DeleteTemplateAsync), _repository.Calls);
            Assert.Equal(100006, _repository.ReceivedId);
            Assert.Single(_files.Files);
        }

        [Fact]
        public async Task CreateTemplateAsync_BannerFailsAndTheRollbackFails_StillReturnsInternalServerError()
        {
            _files.SaveThrows = true;
            _repository.DeleteThrows = true;

            var result = await Service().CreateTemplateAsync(new CertificateTemplateCreateDTO { SacramentType = 1, Name = "Ours", Banner = Image("b.png") });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        [Fact]
        public async Task CreateTemplateAsync_CreateThrows_DeletesNothing()
        {
            _repository.Throws = true;

            var result = await Service().CreateTemplateAsync(new CertificateTemplateCreateDTO { SacramentType = 1, Name = "Ours" });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.DoesNotContain(nameof(ICertificateTemplateRepository.DeleteTemplateAsync), _repository.Calls);
        }

        [Theory]
        [InlineData("Standard")]
        [InlineData(" standard ")]
        public async Task CreateTemplateAsync_NameOfABuiltInTemplateOfTheSacrament_ReturnsConflictWithoutCreating(string name)
        {
            _repository.Templates = [new CertificateTemplateResult { Id = 1, Code = "Standard", Name = "Standard", SacramentType = 1 }];

            var result = await Service().CreateTemplateAsync(new CertificateTemplateCreateDTO { SacramentType = 1, Name = name, Banner = Image("b.png") });

            Assert.Equal(ErrorCodes.Conflict, result.StatusCode);
            Assert.Equal(DioceseMessages.CertificateTemplateNameExists, result.StatusMessage);
            Assert.Equal([nameof(ICertificateTemplateRepository.GetTemplatesAsync)], _repository.Calls);
            Assert.Empty(_files.Files);
        }

        [Fact]
        public async Task CreateTemplateAsync_NameOfABuiltInTemplateOfAnotherSacrament_Creates()
        {
            _repository.Templates = [new CertificateTemplateResult { Id = 1, Code = "Standard", Name = "Standard", SacramentType = 2 }];

            var result = await Service().CreateTemplateAsync(new CertificateTemplateCreateDTO { SacramentType = 1, Name = "Standard" });

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
        }

        [Theory]
        [InlineData(0, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(-1, ErrorCodes.UnprocessableEntity, DioceseMessages.CertificateTemplateSourceInvalid)]
        [InlineData(-2, ErrorCodes.Conflict, DioceseMessages.CertificateTemplateNameExists)]
        [InlineData(9, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        public async Task CreateTemplateAsync_Refused_AnswersTheMatchingStatusAndStoresNoFile(int outcome, int statusCode, string message)
        {
            _repository.CreateOutcome = new CertificateTemplateCreateResult { Result = outcome };

            var result = await Service().CreateTemplateAsync(new CertificateTemplateCreateDTO { SacramentType = 1, Name = "Ours", Banner = Image("b.png") });

            Assert.Equal(statusCode, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Null(result.ResultData);
            Assert.Empty(_files.Files);
        }

        [Fact]
        public async Task CreateTemplateAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).CreateTemplateAsync(new CertificateTemplateCreateDTO { SacramentType = 1, Name = "Ours" });

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Empty(_repository.Calls);
        }

        [Fact]
        public async Task UpdateTemplateAsync_DetailsOnly_UpdatesWithoutTouchingTheBanner()
        {
            var result = await Service().UpdateTemplateAsync(new CertificateTemplateUpdateDTO { Id = 100005, Name = "New" });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.UpdatedSuccessfully, result.StatusMessage);
            Assert.Equal([nameof(ICertificateTemplateRepository.GetTemplatesAsync), nameof(ICertificateTemplateRepository.UpdateTemplateAsync)], _repository.Calls);
        }

        [Fact]
        public async Task UpdateTemplateAsync_NewBanner_StoresItAndRemovesThePreviousFile()
        {
            _files.Files[$"{Folder}/old.png"] = [1];
            _repository.SetBannerOutcome = new CertificateTemplateBannerResult { Result = 1, PreviousBannerFileName = "old.png" };

            var result = await Service().UpdateTemplateAsync(new CertificateTemplateUpdateDTO { Id = 100005, Name = "New", Banner = Image("b.jpg"), RemoveBanner = true });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal([nameof(ICertificateTemplateRepository.GetTemplatesAsync), nameof(ICertificateTemplateRepository.UpdateTemplateAsync), nameof(ICertificateTemplateRepository.SetBannerAsync)], _repository.Calls);
            Assert.False(_files.Files.ContainsKey($"{Folder}/old.png"));
            Assert.True(_files.Files.ContainsKey($"{Folder}/{_repository.ReceivedBannerFileName}"));
        }

        [Fact]
        public async Task UpdateTemplateAsync_RemoveBanner_ClearsItAndRemovesTheFile()
        {
            _files.Files[$"{Folder}/old.png"] = [1];
            _repository.RemoveBannerOutcome = new CertificateTemplateBannerResult { Result = 1, PreviousBannerFileName = "old.png" };

            var result = await Service().UpdateTemplateAsync(new CertificateTemplateUpdateDTO { Id = 100005, Name = "New", RemoveBanner = true });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal([nameof(ICertificateTemplateRepository.GetTemplatesAsync), nameof(ICertificateTemplateRepository.UpdateTemplateAsync), nameof(ICertificateTemplateRepository.RemoveBannerAsync)], _repository.Calls);
            Assert.Empty(_files.Files);
        }

        [Fact]
        public async Task UpdateTemplateAsync_RemoveBannerWithoutBanner_StillSucceeds()
        {
            _repository.RemoveBannerOutcome = new CertificateTemplateBannerResult { Result = 0 };

            var result = await Service().UpdateTemplateAsync(new CertificateTemplateUpdateDTO { Id = 100005, Name = "New", RemoveBanner = true });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Empty(_files.Deleted);
        }

        [Theory]
        [InlineData(0, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(-2, ErrorCodes.Conflict, DioceseMessages.CertificateTemplateNameExists)]
        [InlineData(-1, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        public async Task UpdateTemplateAsync_Refused_AnswersTheMatchingStatusAndKeepsTheBanner(int outcome, int statusCode, string message)
        {
            _repository.Outcome = new CertificateTemplateSaveResult { Result = outcome };

            var result = await Service().UpdateTemplateAsync(new CertificateTemplateUpdateDTO { Id = 100005, Name = "New", Banner = Image("b.png") });

            Assert.Equal(statusCode, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Equal([nameof(ICertificateTemplateRepository.GetTemplatesAsync), nameof(ICertificateTemplateRepository.UpdateTemplateAsync)], _repository.Calls);
            Assert.Empty(_files.Files);
        }

        [Fact]
        public async Task UpdateTemplateAsync_NameOfABuiltInTemplateOfTheSacrament_ReturnsConflictWithoutSaving()
        {
            _repository.Templates =
            [
                new CertificateTemplateResult { Id = 5, Code = "Classic", Name = "Classic", SacramentType = 2 },
                new CertificateTemplateResult { Id = 100005, Code = "Custom100005", Name = "Ours", SacramentType = 2, IsCustom = true }
            ];

            var result = await Service().UpdateTemplateAsync(new CertificateTemplateUpdateDTO { Id = 100005, Name = "CLASSIC" });

            Assert.Equal(ErrorCodes.Conflict, result.StatusCode);
            Assert.Equal(DioceseMessages.CertificateTemplateNameExists, result.StatusMessage);
            Assert.Equal([nameof(ICertificateTemplateRepository.GetTemplatesAsync)], _repository.Calls);
        }

        [Fact]
        public async Task UpdateTemplateAsync_NameOfABuiltInTemplateOfAnotherSacrament_Updates()
        {
            _repository.Templates =
            [
                new CertificateTemplateResult { Id = 5, Code = "Classic", Name = "Classic", SacramentType = 1 },
                new CertificateTemplateResult { Id = 100005, Code = "Custom100005", Name = "Ours", SacramentType = 2, IsCustom = true }
            ];

            var result = await Service().UpdateTemplateAsync(new CertificateTemplateUpdateDTO { Id = 100005, Name = "Classic" });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
        }

        [Fact]
        public async Task UpdateTemplateAsync_SetBannerThrows_RemovesTheStoredFile()
        {
            _repository.SetBannerThrows = true;

            var result = await Service().UpdateTemplateAsync(new CertificateTemplateUpdateDTO { Id = 100005, Name = "New", Banner = Image("b.png") });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Empty(_files.Files);
        }

        [Fact]
        public async Task UpdateTemplateAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).UpdateTemplateAsync(new CertificateTemplateUpdateDTO { Id = 1, Name = "New" });

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Empty(_repository.Calls);
        }

        [Theory]
        [InlineData(1, ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully)]
        [InlineData(0, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(-1, ErrorCodes.UnprocessableEntity, DioceseMessages.CertificateTemplateInvalid)]
        [InlineData(-2, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        public async Task SetForAllParishesAsync_AnswersEachOutcome(int outcome, int statusCode, string message)
        {
            _repository.Outcome = new CertificateTemplateSaveResult { Result = outcome };

            var result = await Service().SetForAllParishesAsync(new CertificateTemplateForAllParishesDTO { TemplateId = 3 });

            Assert.Equal(statusCode, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Equal(3, _repository.ReceivedId);
        }

        [Fact]
        public async Task SetForAllParishesAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().SetForAllParishesAsync(new CertificateTemplateForAllParishesDTO { TemplateId = 3 });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Fact]
        public async Task SetForAllParishesAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).SetForAllParishesAsync(new CertificateTemplateForAllParishesDTO { TemplateId = 3 });

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Empty(_repository.Calls);
        }

        [Fact]
        public async Task DeleteTemplateAsync_Done_RemovesTheBannerFile()
        {
            _files.Files[$"{Folder}/old.png"] = [1];
            _repository.DeleteOutcome = new CertificateTemplateBannerResult { Result = 1, PreviousBannerFileName = "old.png" };

            var result = await Service().DeleteTemplateAsync(100005);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DeleteSuccess, result.StatusMessage);
            Assert.Empty(_files.Files);
        }

        [Fact]
        public async Task DeleteTemplateAsync_FileCannotBeRemoved_StillSucceeds()
        {
            _files.DeleteThrows = true;
            _repository.DeleteOutcome = new CertificateTemplateBannerResult { Result = 1, PreviousBannerFileName = "old.png" };

            var result = await Service().DeleteTemplateAsync(100005);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
        }

        [Fact]
        public async Task DeleteTemplateAsync_NotFound_ReturnsNotFound()
        {
            _repository.DeleteOutcome = new CertificateTemplateBannerResult { Result = 0 };

            var result = await Service().DeleteTemplateAsync(100005);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
            Assert.Empty(_files.Deleted);
        }

        [Fact]
        public async Task DeleteTemplateAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().DeleteTemplateAsync(100005);

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Theory]
        [InlineData(1, ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully)]
        [InlineData(0, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(-1, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        public async Task ClearForAllParishesAsync_AnswersEachOutcome(int outcome, int statusCode, string message)
        {
            _repository.Outcome = new CertificateTemplateSaveResult { Result = outcome };

            var result = await Service().ClearForAllParishesAsync(3);

            Assert.Equal(statusCode, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Equal(3, _repository.ReceivedId);
        }

        [Fact]
        public async Task ClearForAllParishesAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().ClearForAllParishesAsync(3);

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Fact]
        public async Task ClearForAllParishesAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).ClearForAllParishesAsync(3);

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Empty(_repository.Calls);
        }
    }
}
