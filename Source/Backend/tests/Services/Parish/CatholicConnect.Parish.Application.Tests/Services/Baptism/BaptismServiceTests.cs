namespace CatholicConnect.Parish.Application.Tests.Services.Baptism
{
    /// <summary>
    /// Tests for <see cref="BaptismService"/>: every outcome of the list, the read, the defaults, the certificate (with and without the logo), the add, the update
    /// and the delete with its exact status code and message, the unauthenticated refusal and the exception path.
    /// </summary>
    public class BaptismServiceTests
    {
        private readonly FakeBaptismRepository _repository = new();

        private readonly FakeFileHandlerService _files = new();

        private BaptismService Service(UserContextData? user = null)
        {
            return new BaptismService(_repository, _files, user ?? TestUsers.SignedIn(), NullLogger<BaptismService>.Instance);
        }

        private static SacramentSaveResult Outcome(SacramentSaveStatus status)
        {
            return new SacramentSaveResult { Result = (int)status };
        }

        private static SacramentCertificateResult<BaptismResult> Certificate(string? logoFileName)
        {
            return new SacramentCertificateResult<BaptismResult> { Entry = new BaptismResult { Id = 5 }, Parish = new CertificateParishResult { ParishName = "Saint Test", LogoFileName = logoFileName } };
        }

        [Fact]
        public async Task GetBaptismListAsync_Page_ReturnsSuccessWithThePage()
        {
            _repository.Page = new PagedResult<BaptismListResult> { Items = [new BaptismListResult { Id = 3 }], TotalCount = 1 };
            var query = new SacramentQueryDTO();

            var result = await Service().GetBaptismListAsync(query);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Page, result.ResultData);
            Assert.Same(query, _repository.ReceivedArgument);
        }

        [Fact]
        public async Task GetBaptismListAsync_NoUser_ReturnsUnAuthorizedWithoutReadingData()
        {
            var result = await Service(TestUsers.Anonymous()).GetBaptismListAsync(new SacramentQueryDTO());

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task GetBaptismListAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetBaptismListAsync(new SacramentQueryDTO());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task GetBaptismListAsync_NullQuery_Throws()
        {
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().GetBaptismListAsync(null!));
        }

        [Fact]
        public async Task GetBaptismByIdAsync_Found_ReturnsSuccess()
        {
            _repository.Baptism = new BaptismResult { Id = 4 };

            var result = await Service().GetBaptismByIdAsync(4);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Same(_repository.Baptism, result.ResultData);
            Assert.Equal(4, _repository.ReceivedArgument);
        }

        [Fact]
        public async Task GetBaptismByIdAsync_Missing_ReturnsNotFound()
        {
            var result = await Service().GetBaptismByIdAsync(4);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
        }

        [Fact]
        public async Task GetBaptismByIdAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).GetBaptismByIdAsync(4);

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task GetBaptismByIdAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetBaptismByIdAsync(4);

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
            var certificate = Assert.IsType<SacramentCertificateResult<BaptismResult>>(result.ResultData);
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

            var certificate = Assert.IsType<SacramentCertificateResult<BaptismResult>>(result.ResultData);
            Assert.Equal(ParishFilePaths.JpegContentType, certificate.Parish.LogoContentType);
        }

        [Fact]
        public async Task GetCertificateAsync_LogoFileMissing_ReturnsTheCertificateWithoutALogo()
        {
            _repository.Certificate = Certificate("gone.png");

            var result = await Service().GetCertificateAsync(5);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            var certificate = Assert.IsType<SacramentCertificateResult<BaptismResult>>(result.ResultData);
            Assert.Null(certificate.Parish.Logo);
            Assert.Null(certificate.Parish.LogoContentType);
        }

        [Fact]
        public async Task GetCertificateAsync_NoLogo_ReturnsTheCertificateWithoutALogo()
        {
            _repository.Certificate = Certificate(null);

            var result = await Service().GetCertificateAsync(5);

            var certificate = Assert.IsType<SacramentCertificateResult<BaptismResult>>(result.ResultData);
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
        public async Task AddBaptismAsync_NewId_ReturnsCreatedWithTheId()
        {
            _repository.Outcome = new SacramentSaveResult { Result = 41 };
            var input = new BaptismDTO();

            var result = await Service().AddBaptismAsync(input);

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(ErrorMessages.SavedSuccessfully, result.StatusMessage);
            Assert.Equal(41, result.ResultData);
            Assert.Same(input, _repository.ReceivedArgument);
        }

        [Theory]
        [InlineData(SacramentSaveStatus.CodeExists, ErrorCodes.Conflict, ParishMessages.BaptismCodeExists)]
        [InlineData(SacramentSaveStatus.MemberTaken, ErrorCodes.Conflict, ParishMessages.BaptismMemberTaken)]
        [InlineData(SacramentSaveStatus.CodeRequired, ErrorCodes.UnprocessableEntity, ParishMessages.BaptismCodeRequired)]
        [InlineData(SacramentSaveStatus.MemberInvalid, ErrorCodes.UnprocessableEntity, ParishMessages.MemberInvalid)]
        [InlineData(SacramentSaveStatus.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        public async Task AddBaptismAsync_Refused_ReturnsTheMappedStatus(SacramentSaveStatus status, int code, string message)
        {
            _repository.Outcome = Outcome(status);

            var result = await Service().AddBaptismAsync(new BaptismDTO());

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
        }

        [Fact]
        public async Task AddBaptismAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).AddBaptismAsync(new BaptismDTO());

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task AddBaptismAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().AddBaptismAsync(new BaptismDTO());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Fact]
        public async Task AddBaptismAsync_NullInput_Throws()
        {
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().AddBaptismAsync(null!));
        }

        [Fact]
        public async Task UpdateBaptismAsync_Done_ReturnsUpdated()
        {
            var input = new BaptismUpdateDTO { Id = 4 };

            var result = await Service().UpdateBaptismAsync(input);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.UpdatedSuccessfully, result.StatusMessage);
            Assert.Same(input, _repository.ReceivedArgument);
        }

        [Theory]
        [InlineData(SacramentSaveStatus.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(SacramentSaveStatus.MemberTaken, ErrorCodes.Conflict, ParishMessages.BaptismMemberTaken)]
        [InlineData(SacramentSaveStatus.MemberInvalid, ErrorCodes.UnprocessableEntity, ParishMessages.MemberInvalid)]
        [InlineData(SacramentSaveStatus.BaptismInUse, ErrorCodes.Conflict, ParishMessages.BaptismInUse)]
        public async Task UpdateBaptismAsync_Refused_ReturnsTheMappedStatus(SacramentSaveStatus status, int code, string message)
        {
            _repository.Outcome = Outcome(status);

            var result = await Service().UpdateBaptismAsync(new BaptismUpdateDTO { Id = 4 });

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
        }

        [Fact]
        public async Task UpdateBaptismAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).UpdateBaptismAsync(new BaptismUpdateDTO { Id = 4 });

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task UpdateBaptismAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().UpdateBaptismAsync(new BaptismUpdateDTO { Id = 4 });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Fact]
        public async Task UpdateBaptismAsync_NullInput_Throws()
        {
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().UpdateBaptismAsync(null!));
        }

        [Fact]
        public async Task DeleteBaptismAsync_Done_ReturnsDeleted()
        {
            var result = await Service().DeleteBaptismAsync(4);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DeleteSuccess, result.StatusMessage);
            Assert.Equal(4, _repository.ReceivedArgument);
        }

        [Fact]
        public async Task DeleteBaptismAsync_NotFound_ReturnsNotFound()
        {
            _repository.Outcome = Outcome(SacramentSaveStatus.NotFound);

            var result = await Service().DeleteBaptismAsync(4);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
        }

        [Fact]
        public async Task DeleteBaptismAsync_MemberHasALaterSacrament_ReturnsConflict()
        {
            _repository.Outcome = Outcome(SacramentSaveStatus.BaptismInUse);

            var result = await Service().DeleteBaptismAsync(4);

            Assert.Equal(ErrorCodes.Conflict, result.StatusCode);
            Assert.Equal(ParishMessages.BaptismInUse, result.StatusMessage);
        }

        [Fact]
        public async Task DeleteBaptismAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).DeleteBaptismAsync(4);

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task DeleteBaptismAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().DeleteBaptismAsync(4);

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Fact]
        public void MapRefusal_UnexpectedOutcome_ReturnsTheFallback()
        {
            Assert.Equal((ErrorCodes.InternalServerError, ErrorMessages.SaveFailed), BaptismService.MapRefusal(SacramentSaveStatus.Done, ErrorMessages.SaveFailed));
            Assert.Equal((ErrorCodes.InternalServerError, ErrorMessages.SaveFailed), BaptismService.MapRefusal(SacramentSaveStatus.BaptismRequired, ErrorMessages.SaveFailed));
            Assert.Equal((ErrorCodes.InternalServerError, ErrorMessages.SaveFailed), BaptismService.MapRefusal((SacramentSaveStatus)(-50), ErrorMessages.SaveFailed));
        }

        [Fact]
        public async Task GetCertificateAsync_WithAPastorSignature_ReturnsTheSignatureFromTheUserSignatureFolder()
        {
            _repository.Certificate = Certificate(null);
            _repository.Certificate.Parish.PastorSignatureFileName = "sign.png";
            _files.Files[$"{DPCommonFilePaths.UserSignatureFolder}/sign.png"] = [4, 5, 6];

            var result = await Service().GetCertificateAsync(5);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            var certificate = Assert.IsType<SacramentCertificateResult<BaptismResult>>(result.ResultData);
            Assert.Equal([4, 5, 6], certificate.Parish.PastorSignature);
            Assert.Equal(ParishFilePaths.PngContentType, certificate.Parish.PastorSignatureContentType);
        }

        [Fact]
        public async Task GetCertificateAsync_PastorSignatureFileMissing_ReturnsTheCertificateWithoutASignatureAndLogsAWarning()
        {
            var logger = new RecordingLogger<BaptismService>();
            _repository.Certificate = Certificate(null);
            _repository.Certificate.Parish.PastorSignatureFileName = "gone.png";

            var result = await new BaptismService(_repository, _files, TestUsers.SignedIn(), logger).GetCertificateAsync(5);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            var certificate = Assert.IsType<SacramentCertificateResult<BaptismResult>>(result.ResultData);
            Assert.Null(certificate.Parish.PastorSignature);
            Assert.Null(certificate.Parish.PastorSignatureContentType);
            var entry = Assert.Single(logger.Entries);
            Assert.Equal(LogLevel.Warning, entry.Level);
            Assert.Equal(ParishLogMessages.PastorSignatureFileMissing, entry.Template);
        }
    }
}
