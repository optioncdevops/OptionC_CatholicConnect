namespace CatholicConnect.Parish.Application.Tests.Services.Confirmation
{
    /// <summary>
    /// Tests for <see cref="ConfirmationService"/>: every outcome of the list, the read, the defaults, the certificate (with and without the logo), the add, the update
    /// and the delete with its exact status code and message, the unauthenticated refusal and the exception path.
    /// </summary>
    public class ConfirmationServiceTests
    {
        private readonly FakeConfirmationRepository _repository = new();

        private readonly FakeFileHandlerService _files = new();

        private ConfirmationService Service(UserContextData? user = null)
        {
            return new ConfirmationService(_repository, _files, user ?? TestUsers.SignedIn(), NullLogger<ConfirmationService>.Instance);
        }

        private static SacramentSaveResult Outcome(SacramentSaveStatus status)
        {
            return new SacramentSaveResult { Result = (int)status };
        }

        private static SacramentCertificateResult<ConfirmationResult> Certificate(string? logoFileName)
        {
            return new SacramentCertificateResult<ConfirmationResult> { Entry = new ConfirmationResult { Id = 5 }, Parish = new CertificateParishResult { ParishName = "Saint Test", LogoFileName = logoFileName } };
        }

        [Fact]
        public async Task GetConfirmationListAsync_Page_ReturnsSuccessWithThePage()
        {
            _repository.Page = new PagedResult<ConfirmationListResult> { Items = [new ConfirmationListResult { Id = 3 }], TotalCount = 1 };
            var query = new SacramentQueryDTO();

            var result = await Service().GetConfirmationListAsync(query);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Page, result.ResultData);
            Assert.Same(query, _repository.ReceivedArgument);
        }

        [Fact]
        public async Task GetConfirmationListAsync_NoUser_ReturnsUnAuthorizedWithoutReadingData()
        {
            var result = await Service(TestUsers.Anonymous()).GetConfirmationListAsync(new SacramentQueryDTO());

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task GetConfirmationListAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetConfirmationListAsync(new SacramentQueryDTO());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task GetConfirmationListAsync_NullQuery_Throws()
        {
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().GetConfirmationListAsync(null!));
        }

        [Fact]
        public async Task GetConfirmationByIdAsync_Found_ReturnsSuccess()
        {
            _repository.Confirmation = new ConfirmationResult { Id = 4 };

            var result = await Service().GetConfirmationByIdAsync(4);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Same(_repository.Confirmation, result.ResultData);
            Assert.Equal(4, _repository.ReceivedArgument);
        }

        [Fact]
        public async Task GetConfirmationByIdAsync_Missing_ReturnsNotFound()
        {
            var result = await Service().GetConfirmationByIdAsync(4);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
        }

        [Fact]
        public async Task GetConfirmationByIdAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).GetConfirmationByIdAsync(4);

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task GetConfirmationByIdAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetConfirmationByIdAsync(4);

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Fact]
        public async Task GetOptionsAsync_ReturnsSuccessWithTheDefaults()
        {
            var result = await Service().GetOptionsAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Same(_repository.Options, result.ResultData);
        }

        [Fact]
        public async Task GetOptionsAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).GetOptionsAsync();

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task GetOptionsAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetOptionsAsync();

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Fact]
        public async Task GetCertificateAsync_WithAPngLogo_ReturnsTheLogoAndTheIssueDate()
        {
            _repository.Certificate = Certificate("logo.png");
            _files.Files[$"{ParishFilePaths.LogoFolder}/logo.png"] = [1, 2, 3];

            var result = await Service().GetCertificateAsync(5);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            var certificate = Assert.IsType<SacramentCertificateResult<ConfirmationResult>>(result.ResultData);
            Assert.Equal([1, 2, 3], certificate.Parish.Logo);
            Assert.Equal(ParishFilePaths.PngContentType, certificate.Parish.LogoContentType);
            Assert.Equal(DateTime.UtcNow.Date, certificate.IssuedOn);
            Assert.Equal(5, _repository.ReceivedArgument);
        }

        [Fact]
        public async Task GetCertificateAsync_WithAJpegLogo_ReturnsTheJpegType()
        {
            _repository.Certificate = Certificate("logo.jpg");
            _files.Files[$"{ParishFilePaths.LogoFolder}/logo.jpg"] = [9];

            var result = await Service().GetCertificateAsync(5);

            var certificate = Assert.IsType<SacramentCertificateResult<ConfirmationResult>>(result.ResultData);
            Assert.Equal(ParishFilePaths.JpegContentType, certificate.Parish.LogoContentType);
        }

        [Fact]
        public async Task GetCertificateAsync_LogoFileMissing_ReturnsTheCertificateWithoutALogo()
        {
            _repository.Certificate = Certificate("gone.png");

            var result = await Service().GetCertificateAsync(5);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            var certificate = Assert.IsType<SacramentCertificateResult<ConfirmationResult>>(result.ResultData);
            Assert.Null(certificate.Parish.Logo);
            Assert.Null(certificate.Parish.LogoContentType);
        }

        [Fact]
        public async Task GetCertificateAsync_NoLogo_ReturnsTheCertificateWithoutALogo()
        {
            _repository.Certificate = Certificate(null);

            var result = await Service().GetCertificateAsync(5);

            var certificate = Assert.IsType<SacramentCertificateResult<ConfirmationResult>>(result.ResultData);
            Assert.Null(certificate.Parish.Logo);
        }

        [Fact]
        public async Task GetCertificateAsync_EntryNotReadable_ReturnsNotFound()
        {
            var result = await Service().GetCertificateAsync(5);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
        }

        [Fact]
        public async Task GetCertificateAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).GetCertificateAsync(5);

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task GetCertificateAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetCertificateAsync(5);

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Fact]
        public async Task AddConfirmationAsync_NewId_ReturnsCreatedWithTheId()
        {
            _repository.Outcome = new SacramentSaveResult { Result = 41 };
            var input = new ConfirmationDTO();

            var result = await Service().AddConfirmationAsync(input);

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(ErrorMessages.SavedSuccessfully, result.StatusMessage);
            Assert.Equal(41, result.ResultData);
            Assert.Same(input, _repository.ReceivedArgument);
        }

        [Theory]
        [InlineData(SacramentSaveStatus.CodeExists, ErrorCodes.Conflict, ParishMessages.ConfirmationCodeExists)]
        [InlineData(SacramentSaveStatus.MemberTaken, ErrorCodes.Conflict, ParishMessages.ConfirmationMemberTaken)]
        [InlineData(SacramentSaveStatus.BaptismRequired, ErrorCodes.UnprocessableEntity, ParishMessages.BaptismRequired)]
        [InlineData(SacramentSaveStatus.CodeRequired, ErrorCodes.UnprocessableEntity, ParishMessages.ConfirmationCodeRequired)]
        [InlineData(SacramentSaveStatus.MemberInvalid, ErrorCodes.UnprocessableEntity, ParishMessages.MemberInvalid)]
        [InlineData(SacramentSaveStatus.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        public async Task AddConfirmationAsync_Refused_ReturnsTheMappedStatus(SacramentSaveStatus status, int code, string message)
        {
            _repository.Outcome = Outcome(status);

            var result = await Service().AddConfirmationAsync(new ConfirmationDTO());

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
        }

        [Fact]
        public async Task AddConfirmationAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).AddConfirmationAsync(new ConfirmationDTO());

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task AddConfirmationAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().AddConfirmationAsync(new ConfirmationDTO());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Fact]
        public async Task AddConfirmationAsync_NullInput_Throws()
        {
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().AddConfirmationAsync(null!));
        }

        [Fact]
        public async Task UpdateConfirmationAsync_Done_ReturnsUpdated()
        {
            var input = new ConfirmationUpdateDTO { Id = 4 };

            var result = await Service().UpdateConfirmationAsync(input);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.UpdatedSuccessfully, result.StatusMessage);
            Assert.Same(input, _repository.ReceivedArgument);
        }

        [Theory]
        [InlineData(SacramentSaveStatus.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(SacramentSaveStatus.MemberTaken, ErrorCodes.Conflict, ParishMessages.ConfirmationMemberTaken)]
        [InlineData(SacramentSaveStatus.MemberInvalid, ErrorCodes.UnprocessableEntity, ParishMessages.MemberInvalid)]
        [InlineData(SacramentSaveStatus.BaptismRequired, ErrorCodes.UnprocessableEntity, ParishMessages.BaptismRequired)]
        public async Task UpdateConfirmationAsync_Refused_ReturnsTheMappedStatus(SacramentSaveStatus status, int code, string message)
        {
            _repository.Outcome = Outcome(status);

            var result = await Service().UpdateConfirmationAsync(new ConfirmationUpdateDTO { Id = 4 });

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
        }

        [Fact]
        public async Task UpdateConfirmationAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).UpdateConfirmationAsync(new ConfirmationUpdateDTO { Id = 4 });

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task UpdateConfirmationAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().UpdateConfirmationAsync(new ConfirmationUpdateDTO { Id = 4 });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Fact]
        public async Task UpdateConfirmationAsync_NullInput_Throws()
        {
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().UpdateConfirmationAsync(null!));
        }

        [Fact]
        public async Task DeleteConfirmationAsync_Done_ReturnsDeleted()
        {
            var result = await Service().DeleteConfirmationAsync(4);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DeleteSuccess, result.StatusMessage);
            Assert.Equal(4, _repository.ReceivedArgument);
        }

        [Fact]
        public async Task DeleteConfirmationAsync_NotFound_ReturnsNotFound()
        {
            _repository.Outcome = Outcome(SacramentSaveStatus.NotFound);

            var result = await Service().DeleteConfirmationAsync(4);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
        }

        [Fact]
        public async Task DeleteConfirmationAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).DeleteConfirmationAsync(4);

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task DeleteConfirmationAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().DeleteConfirmationAsync(4);

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Fact]
        public void MapRefusal_UnexpectedOutcome_ReturnsTheFallback()
        {
            Assert.Equal((ErrorCodes.InternalServerError, ErrorMessages.SaveFailed), ConfirmationService.MapRefusal(SacramentSaveStatus.Done, ErrorMessages.SaveFailed));
            Assert.Equal((ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed), ConfirmationService.MapRefusal(SacramentSaveStatus.BaptismInUse, ErrorMessages.DeleteFailed));
            Assert.Equal((ErrorCodes.InternalServerError, ErrorMessages.SaveFailed), ConfirmationService.MapRefusal((SacramentSaveStatus)(-50), ErrorMessages.SaveFailed));
        }

        [Fact]
        public async Task GetCertificateAsync_WithAPastorSignature_ReturnsTheSignatureFromTheUserSignatureFolder()
        {
            _repository.Certificate = Certificate(null);
            _repository.Certificate.Parish.PastorSignatureFileName = "sign.png";
            _files.Files[$"{DPCommonFilePaths.UserSignatureFolder}/sign.png"] = [4, 5, 6];

            var result = await Service().GetCertificateAsync(5);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            var certificate = Assert.IsType<SacramentCertificateResult<ConfirmationResult>>(result.ResultData);
            Assert.Equal([4, 5, 6], certificate.Parish.PastorSignature);
            Assert.Equal(ParishFilePaths.PngContentType, certificate.Parish.PastorSignatureContentType);
        }

        [Fact]
        public async Task GetCertificateAsync_PastorSignatureFileMissing_ReturnsTheCertificateWithoutASignatureAndLogsAWarning()
        {
            var logger = new RecordingLogger<ConfirmationService>();
            _repository.Certificate = Certificate(null);
            _repository.Certificate.Parish.PastorSignatureFileName = "gone.png";

            var result = await new ConfirmationService(_repository, _files, TestUsers.SignedIn(), logger).GetCertificateAsync(5);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            var certificate = Assert.IsType<SacramentCertificateResult<ConfirmationResult>>(result.ResultData);
            Assert.Null(certificate.Parish.PastorSignature);
            Assert.Null(certificate.Parish.PastorSignatureContentType);
            var entry = Assert.Single(logger.Entries);
            Assert.Equal(LogLevel.Warning, entry.Level);
            Assert.Equal(ParishLogMessages.PastorSignatureFileMissing, entry.Template);
        }
    }
}
