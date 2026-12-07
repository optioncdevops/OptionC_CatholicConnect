namespace CatholicConnect.Parish.Application.Tests.Services.Funeral
{
    /// <summary>
    /// Tests for <see cref="FuneralService"/>: every outcome of the list, the read, the defaults, the certificate (with and without the logo), the add, the update
    /// and the delete with its exact status code and message, the unauthenticated refusal and the exception path.
    /// </summary>
    public class FuneralServiceTests
    {
        private readonly FakeFuneralRepository _repository = new();

        private readonly FakeFileHandlerService _files = new();

        private FuneralService Service(UserContextData? user = null)
        {
            return new FuneralService(_repository, _files, user ?? TestUsers.SignedIn(), NullLogger<FuneralService>.Instance);
        }

        private static SacramentSaveResult Outcome(SacramentSaveStatus status)
        {
            return new SacramentSaveResult { Result = (int)status };
        }

        private static SacramentCertificateResult<FuneralResult> Certificate(string? logoFileName)
        {
            return new SacramentCertificateResult<FuneralResult> { Entry = new FuneralResult { Id = 5 }, Parish = new CertificateParishResult { ParishName = "Saint Test", LogoFileName = logoFileName } };
        }

        [Fact]
        public async Task GetFuneralListAsync_Page_ReturnsSuccessWithThePage()
        {
            _repository.Page = new PagedResult<FuneralListResult> { Items = [new FuneralListResult { Id = 3 }], TotalCount = 1 };
            var query = new SacramentQueryDTO();

            var result = await Service().GetFuneralListAsync(query);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Page, result.ResultData);
            Assert.Same(query, _repository.ReceivedArgument);
        }

        [Fact]
        public async Task GetFuneralListAsync_NoUser_ReturnsUnAuthorizedWithoutReadingData()
        {
            var result = await Service(TestUsers.Anonymous()).GetFuneralListAsync(new SacramentQueryDTO());

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task GetFuneralListAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetFuneralListAsync(new SacramentQueryDTO());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task GetFuneralListAsync_NullQuery_Throws()
        {
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().GetFuneralListAsync(null!));
        }

        [Fact]
        public async Task GetFuneralByIdAsync_Found_ReturnsSuccess()
        {
            _repository.Funeral = new FuneralResult { Id = 4 };

            var result = await Service().GetFuneralByIdAsync(4);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Same(_repository.Funeral, result.ResultData);
            Assert.Equal(4, _repository.ReceivedArgument);
        }

        [Fact]
        public async Task GetFuneralByIdAsync_Missing_ReturnsNotFound()
        {
            var result = await Service().GetFuneralByIdAsync(4);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
        }

        [Fact]
        public async Task GetFuneralByIdAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).GetFuneralByIdAsync(4);

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task GetFuneralByIdAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetFuneralByIdAsync(4);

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
            var certificate = Assert.IsType<SacramentCertificateResult<FuneralResult>>(result.ResultData);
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

            var certificate = Assert.IsType<SacramentCertificateResult<FuneralResult>>(result.ResultData);
            Assert.Equal(ParishFilePaths.JpegContentType, certificate.Parish.LogoContentType);
        }

        [Fact]
        public async Task GetCertificateAsync_LogoFileMissing_ReturnsTheCertificateWithoutALogo()
        {
            _repository.Certificate = Certificate("gone.png");

            var result = await Service().GetCertificateAsync(5);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            var certificate = Assert.IsType<SacramentCertificateResult<FuneralResult>>(result.ResultData);
            Assert.Null(certificate.Parish.Logo);
            Assert.Null(certificate.Parish.LogoContentType);
        }

        [Fact]
        public async Task GetCertificateAsync_NoLogo_ReturnsTheCertificateWithoutALogo()
        {
            _repository.Certificate = Certificate(null);

            var result = await Service().GetCertificateAsync(5);

            var certificate = Assert.IsType<SacramentCertificateResult<FuneralResult>>(result.ResultData);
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
        public async Task AddFuneralAsync_NewId_ReturnsCreatedWithTheId()
        {
            _repository.Outcome = new SacramentSaveResult { Result = 41 };
            var input = new FuneralDTO();

            var result = await Service().AddFuneralAsync(input);

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(ErrorMessages.SavedSuccessfully, result.StatusMessage);
            Assert.Equal(41, result.ResultData);
            Assert.Same(input, _repository.ReceivedArgument);
        }

        [Theory]
        [InlineData(SacramentSaveStatus.CodeExists, ErrorCodes.Conflict, ParishMessages.FuneralCodeExists)]
        [InlineData(SacramentSaveStatus.MemberTaken, ErrorCodes.Conflict, ParishMessages.FuneralMemberTaken)]
        [InlineData(SacramentSaveStatus.CodeRequired, ErrorCodes.UnprocessableEntity, ParishMessages.FuneralCodeRequired)]
        [InlineData(SacramentSaveStatus.MemberInvalid, ErrorCodes.UnprocessableEntity, ParishMessages.MemberInvalid)]
        [InlineData(SacramentSaveStatus.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        public async Task AddFuneralAsync_Refused_ReturnsTheMappedStatus(SacramentSaveStatus status, int code, string message)
        {
            _repository.Outcome = Outcome(status);

            var result = await Service().AddFuneralAsync(new FuneralDTO());

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
        }

        [Fact]
        public async Task AddFuneralAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).AddFuneralAsync(new FuneralDTO());

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task AddFuneralAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().AddFuneralAsync(new FuneralDTO());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Fact]
        public async Task AddFuneralAsync_NullInput_Throws()
        {
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().AddFuneralAsync(null!));
        }

        [Fact]
        public async Task UpdateFuneralAsync_Done_ReturnsUpdated()
        {
            var input = new FuneralUpdateDTO { Id = 4 };

            var result = await Service().UpdateFuneralAsync(input);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.UpdatedSuccessfully, result.StatusMessage);
            Assert.Same(input, _repository.ReceivedArgument);
        }

        [Theory]
        [InlineData(SacramentSaveStatus.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(SacramentSaveStatus.MemberTaken, ErrorCodes.Conflict, ParishMessages.FuneralMemberTaken)]
        [InlineData(SacramentSaveStatus.MemberInvalid, ErrorCodes.UnprocessableEntity, ParishMessages.MemberInvalid)]
        public async Task UpdateFuneralAsync_Refused_ReturnsTheMappedStatus(SacramentSaveStatus status, int code, string message)
        {
            _repository.Outcome = Outcome(status);

            var result = await Service().UpdateFuneralAsync(new FuneralUpdateDTO { Id = 4 });

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
        }

        [Fact]
        public async Task UpdateFuneralAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).UpdateFuneralAsync(new FuneralUpdateDTO { Id = 4 });

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task UpdateFuneralAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().UpdateFuneralAsync(new FuneralUpdateDTO { Id = 4 });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Fact]
        public async Task UpdateFuneralAsync_NullInput_Throws()
        {
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().UpdateFuneralAsync(null!));
        }

        [Fact]
        public async Task DeleteFuneralAsync_Done_ReturnsDeleted()
        {
            var result = await Service().DeleteFuneralAsync(4);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DeleteSuccess, result.StatusMessage);
            Assert.Equal(4, _repository.ReceivedArgument);
        }

        [Fact]
        public async Task DeleteFuneralAsync_NotFound_ReturnsNotFound()
        {
            _repository.Outcome = Outcome(SacramentSaveStatus.NotFound);

            var result = await Service().DeleteFuneralAsync(4);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
        }

        [Fact]
        public async Task DeleteFuneralAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).DeleteFuneralAsync(4);

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task DeleteFuneralAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().DeleteFuneralAsync(4);

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Fact]
        public void MapRefusal_UnexpectedOutcome_ReturnsTheFallback()
        {
            Assert.Equal((ErrorCodes.InternalServerError, ErrorMessages.SaveFailed), FuneralService.MapRefusal(SacramentSaveStatus.Done, ErrorMessages.SaveFailed));
            Assert.Equal((ErrorCodes.InternalServerError, ErrorMessages.DeleteFailed), FuneralService.MapRefusal(SacramentSaveStatus.BaptismInUse, ErrorMessages.DeleteFailed));
            Assert.Equal((ErrorCodes.InternalServerError, ErrorMessages.SaveFailed), FuneralService.MapRefusal((SacramentSaveStatus)(-50), ErrorMessages.SaveFailed));
        }

        [Fact]
        public async Task GetCertificateAsync_WithAPastorSignature_ReturnsTheSignatureFromTheUserSignatureFolder()
        {
            _repository.Certificate = Certificate(null);
            _repository.Certificate.Parish.PastorSignatureFileName = "sign.png";
            _files.Files[$"{DPCommonFilePaths.UserSignatureFolder}/sign.png"] = [4, 5, 6];

            var result = await Service().GetCertificateAsync(5);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            var certificate = Assert.IsType<SacramentCertificateResult<FuneralResult>>(result.ResultData);
            Assert.Equal([4, 5, 6], certificate.Parish.PastorSignature);
            Assert.Equal(ParishFilePaths.PngContentType, certificate.Parish.PastorSignatureContentType);
        }

        [Fact]
        public async Task GetCertificateAsync_PastorSignatureFileMissing_ReturnsTheCertificateWithoutASignatureAndLogsAWarning()
        {
            var logger = new RecordingLogger<FuneralService>();
            _repository.Certificate = Certificate(null);
            _repository.Certificate.Parish.PastorSignatureFileName = "gone.png";

            var result = await new FuneralService(_repository, _files, TestUsers.SignedIn(), logger).GetCertificateAsync(5);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            var certificate = Assert.IsType<SacramentCertificateResult<FuneralResult>>(result.ResultData);
            Assert.Null(certificate.Parish.PastorSignature);
            Assert.Null(certificate.Parish.PastorSignatureContentType);
            var entry = Assert.Single(logger.Entries);
            Assert.Equal(LogLevel.Warning, entry.Level);
            Assert.Equal(ParishLogMessages.PastorSignatureFileMissing, entry.Template);
        }
    }
}
