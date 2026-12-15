namespace CatholicConnect.Report.Application.Tests.Services.Report
{
    /// <summary>
    /// Tests for <see cref="ReportService"/>: every outcome of the four sacrament certificates (Baptism, Confirmation, First Holy Communion, Holy Matrimony) with its exact status code and
    /// message (success, no user, a token without a parish, no right, no such entry, the exception path), the values passed to the repository and the pictures attached to the row (the parish logo and the parish priest's signature).
    /// </summary>
    public class ReportServiceTests
    {
        private readonly FakeReportRepository _repository = new();

        private readonly FakeCertificateImageService _images = new();

        private ReportService Service(UserContextData? user = null)
        {
            return new ReportService(_repository, _images, user ?? new UserContextData { UserId = 7, RoleId = 1 }, NullLogger<ReportService>.Instance);
        }

        [Fact]
        public async Task GetBaptismCertificateReportAsync_ParishUserWithRight_ReturnsSuccessWithTheOneRow()
        {
            var result = await Service(ParishUser()).GetBaptismCertificateReportAsync(new BaptismCertificateReportQueryDTO { Id = 7 });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            var rows = Assert.IsType<List<BaptismCertificateReportResult>>(result.ResultData);
            var row = Assert.Single(rows);
            Assert.Same(_repository.Certificate, row);
            Assert.Same(row, _images.Received);
            Assert.Same(FakeCertificateImageService.Logo, row.ParishLogo);
            Assert.Same(FakeCertificateImageService.Signature, row.PastorSignature);
            Assert.Equal(7, _repository.ReceivedCertificateId);
            Assert.Equal(ParishFeature.BaptismReport, _repository.ReceivedFeatureId);
        }

        [Fact]
        public async Task GetBaptismCertificateReportAsync_NoUser_ReturnsUnAuthorizedWithoutReadingData()
        {
            var result = await Service(new UserContextData()).GetBaptismCertificateReportAsync(new BaptismCertificateReportQueryDTO { Id = 7 });

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task GetBaptismCertificateReportAsync_TokenWithoutParish_ReturnsForbiddenWithoutReadingData()
        {
            var result = await Service().GetBaptismCertificateReportAsync(new BaptismCertificateReportQueryDTO { Id = 7 });

            Assert.Equal(ErrorCodes.Forbidden, result.StatusCode);
            Assert.Equal(ErrorMessages.Forbidden, result.StatusMessage);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task GetBaptismCertificateReportAsync_NoRightOnTheFeature_ReturnsForbiddenWithoutReadingTheEntry()
        {
            _repository.AccessRight = 0;

            var result = await Service(ParishUser()).GetBaptismCertificateReportAsync(new BaptismCertificateReportQueryDTO { Id = 7 });

            Assert.Equal(ErrorCodes.Forbidden, result.StatusCode);
            Assert.Equal(ErrorMessages.Forbidden, result.StatusMessage);
            Assert.Null(result.ResultData);
            Assert.Null(_repository.ReceivedCertificateId);
        }

        [Fact]
        public async Task GetBaptismCertificateReportAsync_EntryNotInTheParish_ReturnsNotFound()
        {
            _repository.Certificate = null;

            var result = await Service(ParishUser()).GetBaptismCertificateReportAsync(new BaptismCertificateReportQueryDTO { Id = 99 });

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
            Assert.Null(_images.Received);
            Assert.Null(result.ResultData);
        }

        [Fact]
        public async Task GetBaptismCertificateReportAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service(ParishUser()).GetBaptismCertificateReportAsync(new BaptismCertificateReportQueryDTO { Id = 7 });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task GetConfirmationCertificateReportAsync_ParishUserWithRight_ReturnsSuccessWithTheOneRow()
        {
            var result = await Service(ParishUser()).GetConfirmationCertificateReportAsync(new CertificateReportQueryDTO { Id = 7 });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            var rows = Assert.IsType<List<ConfirmationCertificateReportResult>>(result.ResultData);
            var row = Assert.Single(rows);
            Assert.Same(_repository.ConfirmationCertificate, row);
            Assert.Same(row, _images.Received);
            Assert.Same(FakeCertificateImageService.Logo, row.ParishLogo);
            Assert.Same(FakeCertificateImageService.Signature, row.PastorSignature);
            Assert.Equal(7, _repository.ReceivedCertificateId);
            Assert.Equal(ParishFeature.ConfirmationReport, _repository.ReceivedFeatureId);
        }

        [Fact]
        public async Task GetConfirmationCertificateReportAsync_NoUser_ReturnsUnAuthorizedWithoutReadingData()
        {
            var result = await Service(new UserContextData()).GetConfirmationCertificateReportAsync(new CertificateReportQueryDTO { Id = 7 });

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task GetConfirmationCertificateReportAsync_TokenWithoutParish_ReturnsForbiddenWithoutReadingData()
        {
            var result = await Service().GetConfirmationCertificateReportAsync(new CertificateReportQueryDTO { Id = 7 });

            Assert.Equal(ErrorCodes.Forbidden, result.StatusCode);
            Assert.Equal(ErrorMessages.Forbidden, result.StatusMessage);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task GetConfirmationCertificateReportAsync_NoRightOnTheFeature_ReturnsForbiddenWithoutReadingTheEntry()
        {
            _repository.AccessRight = 0;

            var result = await Service(ParishUser()).GetConfirmationCertificateReportAsync(new CertificateReportQueryDTO { Id = 7 });

            Assert.Equal(ErrorCodes.Forbidden, result.StatusCode);
            Assert.Equal(ErrorMessages.Forbidden, result.StatusMessage);
            Assert.Null(result.ResultData);
            Assert.Null(_repository.ReceivedCertificateId);
            Assert.Equal(ParishFeature.ConfirmationReport, _repository.ReceivedFeatureId);
        }

        [Fact]
        public async Task GetConfirmationCertificateReportAsync_EntryNotInTheParish_ReturnsNotFound()
        {
            _repository.ConfirmationCertificate = null;

            var result = await Service(ParishUser()).GetConfirmationCertificateReportAsync(new CertificateReportQueryDTO { Id = 99 });

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
            Assert.Null(_images.Received);
            Assert.Null(result.ResultData);
        }

        [Fact]
        public async Task GetConfirmationCertificateReportAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service(ParishUser()).GetConfirmationCertificateReportAsync(new CertificateReportQueryDTO { Id = 7 });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task GetHolyCommunionCertificateReportAsync_ParishUserWithRight_ReturnsSuccessWithTheOneRow()
        {
            var result = await Service(ParishUser()).GetHolyCommunionCertificateReportAsync(new CertificateReportQueryDTO { Id = 7 });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            var rows = Assert.IsType<List<HolyCommunionCertificateReportResult>>(result.ResultData);
            var row = Assert.Single(rows);
            Assert.Same(_repository.HolyCommunionCertificate, row);
            Assert.Same(row, _images.Received);
            Assert.Same(FakeCertificateImageService.Logo, row.ParishLogo);
            Assert.Same(FakeCertificateImageService.Signature, row.PastorSignature);
            Assert.Equal(7, _repository.ReceivedCertificateId);
            Assert.Equal(ParishFeature.EucharistReport, _repository.ReceivedFeatureId);
        }

        [Fact]
        public async Task GetHolyCommunionCertificateReportAsync_NoUser_ReturnsUnAuthorizedWithoutReadingData()
        {
            var result = await Service(new UserContextData()).GetHolyCommunionCertificateReportAsync(new CertificateReportQueryDTO { Id = 7 });

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task GetHolyCommunionCertificateReportAsync_TokenWithoutParish_ReturnsForbiddenWithoutReadingData()
        {
            var result = await Service().GetHolyCommunionCertificateReportAsync(new CertificateReportQueryDTO { Id = 7 });

            Assert.Equal(ErrorCodes.Forbidden, result.StatusCode);
            Assert.Equal(ErrorMessages.Forbidden, result.StatusMessage);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task GetHolyCommunionCertificateReportAsync_NoRightOnTheFeature_ReturnsForbiddenWithoutReadingTheEntry()
        {
            _repository.AccessRight = 0;

            var result = await Service(ParishUser()).GetHolyCommunionCertificateReportAsync(new CertificateReportQueryDTO { Id = 7 });

            Assert.Equal(ErrorCodes.Forbidden, result.StatusCode);
            Assert.Equal(ErrorMessages.Forbidden, result.StatusMessage);
            Assert.Null(result.ResultData);
            Assert.Null(_repository.ReceivedCertificateId);
            Assert.Equal(ParishFeature.EucharistReport, _repository.ReceivedFeatureId);
        }

        [Fact]
        public async Task GetHolyCommunionCertificateReportAsync_EntryNotInTheParish_ReturnsNotFound()
        {
            _repository.HolyCommunionCertificate = null;

            var result = await Service(ParishUser()).GetHolyCommunionCertificateReportAsync(new CertificateReportQueryDTO { Id = 99 });

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
            Assert.Null(_images.Received);
            Assert.Null(result.ResultData);
        }

        [Fact]
        public async Task GetHolyCommunionCertificateReportAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service(ParishUser()).GetHolyCommunionCertificateReportAsync(new CertificateReportQueryDTO { Id = 7 });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task GetMatrimonyCertificateReportAsync_ParishUserWithRight_ReturnsSuccessWithTheOneRow()
        {
            var result = await Service(ParishUser()).GetMatrimonyCertificateReportAsync(new CertificateReportQueryDTO { Id = 7 });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            var rows = Assert.IsType<List<MatrimonyCertificateReportResult>>(result.ResultData);
            var row = Assert.Single(rows);
            Assert.Same(_repository.MatrimonyCertificate, row);
            Assert.Same(row, _images.Received);
            Assert.Same(FakeCertificateImageService.Logo, row.ParishLogo);
            Assert.Same(FakeCertificateImageService.Signature, row.PastorSignature);
            Assert.Equal(7, _repository.ReceivedCertificateId);
            Assert.Equal(ParishFeature.MatrimonyReport, _repository.ReceivedFeatureId);
        }

        [Fact]
        public async Task GetMatrimonyCertificateReportAsync_NoUser_ReturnsUnAuthorizedWithoutReadingData()
        {
            var result = await Service(new UserContextData()).GetMatrimonyCertificateReportAsync(new CertificateReportQueryDTO { Id = 7 });

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task GetMatrimonyCertificateReportAsync_TokenWithoutParish_ReturnsForbiddenWithoutReadingData()
        {
            var result = await Service().GetMatrimonyCertificateReportAsync(new CertificateReportQueryDTO { Id = 7 });

            Assert.Equal(ErrorCodes.Forbidden, result.StatusCode);
            Assert.Equal(ErrorMessages.Forbidden, result.StatusMessage);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task GetMatrimonyCertificateReportAsync_NoRightOnTheFeature_ReturnsForbiddenWithoutReadingTheEntry()
        {
            _repository.AccessRight = 0;

            var result = await Service(ParishUser()).GetMatrimonyCertificateReportAsync(new CertificateReportQueryDTO { Id = 7 });

            Assert.Equal(ErrorCodes.Forbidden, result.StatusCode);
            Assert.Equal(ErrorMessages.Forbidden, result.StatusMessage);
            Assert.Null(result.ResultData);
            Assert.Null(_repository.ReceivedCertificateId);
            Assert.Equal(ParishFeature.MatrimonyReport, _repository.ReceivedFeatureId);
        }

        [Fact]
        public async Task GetMatrimonyCertificateReportAsync_EntryNotInTheParish_ReturnsNotFound()
        {
            _repository.MatrimonyCertificate = null;

            var result = await Service(ParishUser()).GetMatrimonyCertificateReportAsync(new CertificateReportQueryDTO { Id = 99 });

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
            Assert.Null(_images.Received);
            Assert.Null(result.ResultData);
        }

        [Fact]
        public async Task GetMatrimonyCertificateReportAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service(ParishUser()).GetMatrimonyCertificateReportAsync(new CertificateReportQueryDTO { Id = 7 });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task GetCertificateTemplateLayoutAsync_ParishUser_ReturnsSuccessWithTheTemplate()
        {
            var query = new CertificateLayoutQueryDTO { SacramentType = 1, Code = "Custom100001" };

            var result = await Service(ParishUser()).GetCertificateTemplateLayoutAsync(query);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Template, result.ResultData);
            Assert.Same(query, _repository.ReceivedLayoutQuery);
        }

        [Fact]
        public async Task GetCertificateTemplateLayoutAsync_NoUser_ReturnsUnAuthorizedWithoutReadingData()
        {
            var result = await Service(new UserContextData()).GetCertificateTemplateLayoutAsync(new CertificateLayoutQueryDTO { SacramentType = 1, Code = "Custom100001" });

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task GetCertificateTemplateLayoutAsync_TokenWithoutParish_ReturnsForbiddenWithoutReadingData()
        {
            var result = await Service().GetCertificateTemplateLayoutAsync(new CertificateLayoutQueryDTO { SacramentType = 1, Code = "Custom100001" });

            Assert.Equal(ErrorCodes.Forbidden, result.StatusCode);
            Assert.Equal(ErrorMessages.Forbidden, result.StatusMessage);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task GetCertificateTemplateLayoutAsync_NoSuchTemplate_ReturnsCertificateTemplateNotFound()
        {
            _repository.Template = null;

            var result = await Service(ParishUser()).GetCertificateTemplateLayoutAsync(new CertificateLayoutQueryDTO { SacramentType = 1, Code = "Custom999" });

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ReportMessages.CertificateTemplateNotFound, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        [Fact]
        public async Task GetCertificateTemplateLayoutAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service(ParishUser()).GetCertificateTemplateLayoutAsync(new CertificateLayoutQueryDTO { SacramentType = 1, Code = "Custom100001" });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task GetCertificateDesignerAccessAsync_ReadWriteOnReportSettings_ReturnsSuccess()
        {
            var result = await Service(ParishUser()).GetCertificateDesignerAccessAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.Success, result.StatusMessage);
            Assert.Equal(ParishFeature.ReportSettings, _repository.ReceivedFeatureId);
        }

        [Theory]
        [InlineData(ParishAccessRight.None)]
        [InlineData(ParishAccessRight.ReadOnly)]
        public async Task GetCertificateDesignerAccessAsync_NotReadWrite_ReturnsForbidden(int accessRight)
        {
            _repository.AccessRight = accessRight;

            var result = await Service(ParishUser()).GetCertificateDesignerAccessAsync();

            Assert.Equal(ErrorCodes.Forbidden, result.StatusCode);
            Assert.Equal(ErrorMessages.Forbidden, result.StatusMessage);
        }

        [Fact]
        public async Task GetCertificateDesignerAccessAsync_TokenWithoutParish_ReturnsForbiddenWithoutReadingTheRight()
        {
            var result = await Service().GetCertificateDesignerAccessAsync();

            Assert.Equal(ErrorCodes.Forbidden, result.StatusCode);
            Assert.Equal(ErrorMessages.Forbidden, result.StatusMessage);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task GetCertificateDesignerAccessAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(new UserContextData()).GetCertificateDesignerAccessAsync();

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
        }

        [Fact]
        public async Task GetCertificateDesignerAccessAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service(ParishUser()).GetCertificateDesignerAccessAsync();

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task SaveCertificateTemplateLayoutAsync_ReadWrite_SavesAndReturnsUpdatedSuccessfully()
        {
            var input = new CertificateLayoutDTO { SacramentType = 1, Code = "Custom100001", Layout = [1, 2, 3] };

            var result = await Service(ParishUser()).SaveCertificateTemplateLayoutAsync(input);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.UpdatedSuccessfully, result.StatusMessage);
            Assert.Same(input, _repository.ReceivedLayout);
            Assert.Equal(ParishFeature.ReportSettings, _repository.ReceivedFeatureId);
        }

        [Theory]
        [InlineData(ParishAccessRight.None)]
        [InlineData(ParishAccessRight.ReadOnly)]
        public async Task SaveCertificateTemplateLayoutAsync_NotReadWrite_ReturnsForbiddenWithoutSaving(int accessRight)
        {
            _repository.AccessRight = accessRight;

            var result = await Service(ParishUser()).SaveCertificateTemplateLayoutAsync(new CertificateLayoutDTO { SacramentType = 1, Code = "Custom100001", Layout = [1] });

            Assert.Equal(ErrorCodes.Forbidden, result.StatusCode);
            Assert.Equal(ErrorMessages.Forbidden, result.StatusMessage);
            Assert.Null(_repository.ReceivedLayout);
        }

        [Fact]
        public async Task SaveCertificateTemplateLayoutAsync_NoUser_ReturnsUnAuthorizedWithoutSaving()
        {
            var result = await Service(new UserContextData()).SaveCertificateTemplateLayoutAsync(new CertificateLayoutDTO { SacramentType = 1, Code = "Custom100001", Layout = [1] });

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
            Assert.Null(_repository.ReceivedLayout);
        }

        [Fact]
        public async Task SaveCertificateTemplateLayoutAsync_NoSuchTemplate_ReturnsCertificateTemplateNotFound()
        {
            _repository.LayoutSaved = 0;

            var result = await Service(ParishUser()).SaveCertificateTemplateLayoutAsync(new CertificateLayoutDTO { SacramentType = 1, Code = "Custom999", Layout = [1] });

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ReportMessages.CertificateTemplateNotFound, result.StatusMessage);
        }

        [Fact]
        public async Task SaveCertificateTemplateLayoutAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service(ParishUser()).SaveCertificateTemplateLayoutAsync(new CertificateLayoutDTO { SacramentType = 1, Code = "Custom100001", Layout = [1] });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task GetCertificateTemplateLayoutAsync_DioceseUser_ReadsTheDioceseTemplate()
        {
            var query = new CertificateLayoutQueryDTO { SacramentType = 1, Code = "Custom100001" };

            var result = await Service(DioceseUser()).GetCertificateTemplateLayoutAsync(query);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Same(_repository.Template, result.ResultData);
            Assert.Same(query, _repository.ReceivedDioceseLayoutQuery);
            Assert.Null(_repository.ReceivedLayoutQuery);
        }

        [Fact]
        public async Task GetCertificateTemplateLayoutAsync_ParishUserWithDiocese_ReadsTheParishTemplate()
        {
            var query = new CertificateLayoutQueryDTO { SacramentType = 1, Code = "Custom100001" };

            await Service(new UserContextData { UserId = 7, RoleId = 3, ParishId = 12, DioceseId = 4 }).GetCertificateTemplateLayoutAsync(query);

            Assert.Same(query, _repository.ReceivedLayoutQuery);
            Assert.Null(_repository.ReceivedDioceseLayoutQuery);
        }

        [Fact]
        public async Task GetCertificateDesignerAccessAsync_DioceseUserWithReadWrite_ReturnsSuccess()
        {
            var result = await Service(DioceseUser()).GetCertificateDesignerAccessAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(DioceseFeature.ReportSettings, _repository.ReceivedDioceseFeatureId);
            Assert.Equal(0, _repository.ReceivedFeatureId);
        }

        [Theory]
        [InlineData(DioceseAccessRight.None)]
        [InlineData(DioceseAccessRight.ReadOnly)]
        public async Task GetCertificateDesignerAccessAsync_DioceseUserNotReadWrite_ReturnsForbidden(int accessRight)
        {
            _repository.DioceseAccessRight = accessRight;

            var result = await Service(DioceseUser()).GetCertificateDesignerAccessAsync();

            Assert.Equal(ErrorCodes.Forbidden, result.StatusCode);
            Assert.Equal(ErrorMessages.Forbidden, result.StatusMessage);
        }

        [Fact]
        public async Task SaveCertificateTemplateLayoutAsync_DioceseUserReadWrite_SavesTheDioceseTemplate()
        {
            var input = new CertificateLayoutDTO { SacramentType = 1, Code = "Custom100001", Layout = [1, 2, 3] };

            var result = await Service(DioceseUser()).SaveCertificateTemplateLayoutAsync(input);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.UpdatedSuccessfully, result.StatusMessage);
            Assert.Same(input, _repository.ReceivedDioceseLayout);
            Assert.Null(_repository.ReceivedLayout);
        }

        [Theory]
        [InlineData(DioceseAccessRight.None)]
        [InlineData(DioceseAccessRight.ReadOnly)]
        public async Task SaveCertificateTemplateLayoutAsync_DioceseUserNotReadWrite_ReturnsForbiddenWithoutSaving(int accessRight)
        {
            _repository.DioceseAccessRight = accessRight;

            var result = await Service(DioceseUser()).SaveCertificateTemplateLayoutAsync(new CertificateLayoutDTO { SacramentType = 1, Code = "Custom100001", Layout = [1] });

            Assert.Equal(ErrorCodes.Forbidden, result.StatusCode);
            Assert.Null(_repository.ReceivedDioceseLayout);
        }

        [Fact]
        public async Task SaveCertificateTemplateLayoutAsync_DioceseTemplateMissing_ReturnsCertificateTemplateNotFound()
        {
            _repository.DioceseLayoutSaved = 0;

            var result = await Service(DioceseUser()).SaveCertificateTemplateLayoutAsync(new CertificateLayoutDTO { SacramentType = 1, Code = "Custom999", Layout = [1] });

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ReportMessages.CertificateTemplateNotFound, result.StatusMessage);
        }

        [Fact]
        public async Task SaveCertificateTemplateLayoutAsync_NullInput_Throws()
        {
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service(ParishUser()).SaveCertificateTemplateLayoutAsync(null!));
        }

        /// <summary>
        /// A signed-in user of a parish (the token the Parish app sends).
        /// </summary>
        /// <returns>The user context.</returns>
        [Fact]
        public async Task GetBaptismCertificateReportAsync_ParishUser_ReadsTheEntryForTheTokenParishAndRole()
        {
            await Service(ParishUser()).GetBaptismCertificateReportAsync(new BaptismCertificateReportQueryDTO { Id = 7 });

            Assert.Equal(12, _repository.ReceivedSelection!.ParishId);
            Assert.Equal(3, _repository.ReceivedSelection.RoleId);
        }

        [Fact]
        public async Task GetTicketCertificateReportAsync_ClaimedBaptismTicket_ReturnsTheRowReadForTheIssuingParishWithoutARole()
        {
            var ticket = Guid.NewGuid();

            var result = await Service(ParishUser()).GetTicketCertificateReportAsync(new CertificateTicketQueryDTO { TicketId = ticket, Kind = CertificateKind.Baptism });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            var row = Assert.Single(Assert.IsType<List<BaptismCertificateReportResult>>(result.ResultData));
            Assert.Same(_repository.Certificate, row);
            Assert.Same(row, _images.Received);
            Assert.Equal(ticket, _repository.ReceivedTicket);
            Assert.Equal(CertificateKind.Baptism, _repository.ReceivedClaimKind);
            Assert.Equal(7, _repository.ReceivedSelection!.Id);
            Assert.Equal(20, _repository.ReceivedSelection.ParishId);
            Assert.Null(_repository.ReceivedSelection.RoleId);
            Assert.Equal(0, _repository.ReceivedFeatureId);
            Assert.Equal(0, _repository.Releases);
        }

        [Theory]
        [InlineData(CertificateKind.HolyCommunion, typeof(List<HolyCommunionCertificateReportResult>))]
        [InlineData(CertificateKind.Confirmation, typeof(List<ConfirmationCertificateReportResult>))]
        [InlineData(CertificateKind.Matrimony, typeof(List<MatrimonyCertificateReportResult>))]
        public async Task GetTicketCertificateReportAsync_OtherKinds_ReturnTheRowOfTheKind(byte kind, Type expected)
        {
            _repository.ClaimAnswer = new CertificateTicketClaimResult { Result = 1, IsFirstClaim = true, Kind = kind, EntryId = 7, IssuingParishId = 20 };

            var result = await Service(ParishUser()).GetTicketCertificateReportAsync(new CertificateTicketQueryDTO { TicketId = Guid.NewGuid(), Kind = kind });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.IsType(expected, result.ResultData);
        }

        [Fact]
        public async Task GetTicketCertificateReportAsync_RefusedTicket_ReturnsForbiddenWithTheTicketMessage()
        {
            _repository.ClaimAnswer = new CertificateTicketClaimResult { Result = 0 };

            var result = await Service(ParishUser()).GetTicketCertificateReportAsync(new CertificateTicketQueryDTO { TicketId = Guid.NewGuid(), Kind = CertificateKind.Baptism });

            Assert.Equal(ErrorCodes.Forbidden, result.StatusCode);
            Assert.Equal(ReportMessages.CertificateTicketInvalid, result.StatusMessage);
            Assert.Null(_repository.ReceivedSelection);
            Assert.Equal(0, _repository.Releases);
        }

        [Fact]
        public async Task GetTicketCertificateReportAsync_TicketOfAnotherKind_ReleasesAndReturnsNotFound()
        {
            var result = await Service(ParishUser()).GetTicketCertificateReportAsync(new CertificateTicketQueryDTO { TicketId = Guid.NewGuid(), Kind = CertificateKind.Matrimony });

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
            Assert.Null(_repository.ReceivedSelection);
            Assert.Equal(1, _repository.Releases);
        }

        [Fact]
        public async Task GetTicketCertificateReportAsync_EntryGone_ReleasesAndReturnsNotFound()
        {
            _repository.Certificate = null;

            var result = await Service(ParishUser()).GetTicketCertificateReportAsync(new CertificateTicketQueryDTO { TicketId = Guid.NewGuid(), Kind = CertificateKind.Baptism });

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(1, _repository.Releases);
        }

        [Fact]
        public async Task GetTicketCertificateReportAsync_ReadFailsAfterTheClaim_ReleasesAndReturnsInternalServerError()
        {
            _repository.ReadThrows = true;

            var result = await Service(ParishUser()).GetTicketCertificateReportAsync(new CertificateTicketQueryDTO { TicketId = Guid.NewGuid(), Kind = CertificateKind.Baptism });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
            Assert.Equal(1, _repository.Releases);
        }

        [Fact]
        public async Task GetTicketCertificateReportAsync_ReleaseAlsoFails_StillReturnsInternalServerError()
        {
            _repository.ReadThrows = true;
            _repository.ReleaseThrows = true;

            var result = await Service(ParishUser()).GetTicketCertificateReportAsync(new CertificateTicketQueryDTO { TicketId = Guid.NewGuid(), Kind = CertificateKind.Baptism });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(1, _repository.Releases);
        }

        [Fact]
        public async Task GetTicketCertificateReportAsync_RefillReadFails_NeverReleases()
        {
            _repository.ClaimAnswer = new CertificateTicketClaimResult { Result = 1, IsFirstClaim = false, Kind = 1, EntryId = 7, IssuingParishId = 20 };
            _repository.ReadThrows = true;

            var result = await Service(ParishUser()).GetTicketCertificateReportAsync(new CertificateTicketQueryDTO { TicketId = Guid.NewGuid(), Kind = CertificateKind.Baptism });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(0, _repository.Releases);
        }

        [Fact]
        public async Task GetTicketCertificateReportAsync_RefillOfAGoneEntry_ReturnsNotFoundWithoutARelease()
        {
            _repository.ClaimAnswer = new CertificateTicketClaimResult { Result = 1, IsFirstClaim = false, Kind = 1, EntryId = 7, IssuingParishId = 20 };
            _repository.Certificate = null;

            var result = await Service(ParishUser()).GetTicketCertificateReportAsync(new CertificateTicketQueryDTO { TicketId = Guid.NewGuid(), Kind = CertificateKind.Baptism });

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(0, _repository.Releases);
        }

        [Fact]
        public async Task GetTicketCertificateReportAsync_ClaimFails_ReturnsInternalServerErrorWithoutARelease()
        {
            _repository.Throws = true;

            var result = await Service(ParishUser()).GetTicketCertificateReportAsync(new CertificateTicketQueryDTO { TicketId = Guid.NewGuid(), Kind = CertificateKind.Baptism });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(0, _repository.Releases);
        }

        [Fact]
        public async Task GetTicketCertificateReportAsync_NoUser_ReturnsUnAuthorizedWithoutClaiming()
        {
            var result = await Service(new UserContextData()).GetTicketCertificateReportAsync(new CertificateTicketQueryDTO { TicketId = Guid.NewGuid(), Kind = CertificateKind.Baptism });

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        private static UserContextData ParishUser()
        {
            return new UserContextData { UserId = 7, RoleId = 3, ParishId = 12 };
        }

        /// <summary>
        /// A signed-in user of a diocese (the token the Diocese app sends: a diocese and no parish).
        /// </summary>
        /// <returns>The user context.</returns>
        private static UserContextData DioceseUser()
        {
            return new UserContextData { UserId = 7, RoleId = 2, DioceseId = 4 };
        }

        /// <summary>
        /// Hand-written fake of <see cref="IReportRepository"/>: answers <see cref="AccessRight"/> and the certificate rows, or throws, and records the calls.
        /// </summary>
        private sealed class FakeReportRepository: IReportRepository
        {
            /// <summary>Gets or sets the right the access check answers (Read/Write by default).</summary>
            public int AccessRight { get; set; } = 1;

            /// <summary>Gets the feature of the last access check.</summary>
            public int ReceivedFeatureId { get; private set; }

            /// <summary>Gets or sets a value indicating whether the call throws.</summary>
            public bool Throws { get; set; }

            /// <summary>Gets the number of calls.</summary>
            public int Calls { get; private set; }

            /// <summary>Gets or sets the answer of the certificate read (null: no such entry in the parish).</summary>
            public BaptismCertificateReportResult? Certificate { get; set; } = new() { Id = 7, FirstName = "Nelson", LastName = "A", ParishName = "St. John the Baptist Church" };

            /// <summary>Gets the entry id of the last certificate read, or null when it was not read.</summary>
            public int? ReceivedCertificateId { get; private set; }

            /// <summary>Gets the entry, parish and role of the last certificate read, or null when it was not read.</summary>
            public CertificateEntryDTO? ReceivedSelection { get; private set; }

            /// <summary>Gets or sets a value indicating whether only the certificate reads throw (the ticket claim still answers).</summary>
            public bool ReadThrows { get; set; }

            /// <summary>Gets or sets the answer of the ticket claim (claimed by default: a Baptism entry 7 of parish 20).</summary>
            public CertificateTicketClaimResult ClaimAnswer { get; set; } = new() { Result = 1, IsFirstClaim = true, Kind = 1, EntryId = 7, IssuingParishId = 20 };

            /// <summary>Gets the ticket of the last claim, or null when it was not called.</summary>
            public Guid? ReceivedTicket { get; private set; }

            /// <summary>Gets the kind of the last claim, or null when it was not called.</summary>
            public byte? ReceivedClaimKind { get; private set; }

            /// <summary>Gets the number of ticket releases.</summary>
            public int Releases { get; private set; }

            /// <summary>Gets or sets a value indicating whether the ticket release throws.</summary>
            public bool ReleaseThrows { get; set; }

            /// <summary>
            /// Records the call and answers <see cref="AccessRight"/>, or throws when <see cref="Throws"/> is set.
            /// </summary>
            /// <param name="featureId">The feature checked.</param>
            /// <returns>The configured right.</returns>
            /// <exception cref="InvalidOperationException">Thrown when <see cref="Throws"/> is set.</exception>
            public Task<int> GetParishAccessRightAsync(int featureId)
            {
                Calls++;
                ReceivedFeatureId = featureId;
                return Throws ? throw new InvalidOperationException("Database unavailable.") : Task.FromResult(AccessRight);
            }

            /// <summary>Gets or sets the right the diocese access check answers (Read/Write by default).</summary>
            public int DioceseAccessRight { get; set; } = 1;

            /// <summary>Gets the feature of the last diocese access check.</summary>
            public int ReceivedDioceseFeatureId { get; private set; }

            /// <summary>
            /// Records the call and answers <see cref="DioceseAccessRight"/>, or throws when <see cref="Throws"/> is set.
            /// </summary>
            /// <param name="featureId">The Diocese feature checked.</param>
            /// <returns>The configured right.</returns>
            /// <exception cref="InvalidOperationException">Thrown when <see cref="Throws"/> is set.</exception>
            public Task<int> GetDioceseAccessRightAsync(int featureId)
            {
                Calls++;
                ReceivedDioceseFeatureId = featureId;
                return Throws ? throw new InvalidOperationException("Database unavailable.") : Task.FromResult(DioceseAccessRight);
            }

            /// <summary>
            /// Records the call and answers <see cref="Certificate"/>, or throws when <see cref="Throws"/> is set.
            /// </summary>
            /// <param name="selection">The entry, and the parish and role it is read for.</param>
            /// <returns>The configured certificate row.</returns>
            /// <exception cref="InvalidOperationException">Thrown when <see cref="Throws"/> is set.</exception>
            public Task<BaptismCertificateReportResult?> GetBaptismCertificateAsync(CertificateEntryDTO selection)
            {
                Calls++;
                ReceivedCertificateId = selection.Id;
                ReceivedSelection = selection;
                return Throws || ReadThrows ? throw new InvalidOperationException("Database unavailable.") : Task.FromResult(Certificate);
            }

            /// <summary>Gets or sets the answer of the Confirmation Certificate read (null: no such entry in the parish).</summary>
            public ConfirmationCertificateReportResult? ConfirmationCertificate { get; set; } = new() { Id = 7, FirstName = "Maria", ConfirmationName = "Teresa", ParishName = "St. Mary's Cathedral" };

            /// <summary>
            /// Records the call and answers <see cref="ConfirmationCertificate"/>, or throws when <see cref="Throws"/> is set.
            /// </summary>
            /// <param name="selection">The entry, and the parish and role it is read for.</param>
            /// <returns>The configured certificate row.</returns>
            /// <exception cref="InvalidOperationException">Thrown when <see cref="Throws"/> is set.</exception>
            public Task<ConfirmationCertificateReportResult?> GetConfirmationCertificateAsync(CertificateEntryDTO selection)
            {
                Calls++;
                ReceivedCertificateId = selection.Id;
                ReceivedSelection = selection;
                return Throws || ReadThrows ? throw new InvalidOperationException("Database unavailable.") : Task.FromResult(ConfirmationCertificate);
            }

            /// <summary>Gets or sets the answer of the First Holy Communion Certificate read (null: no such entry in the parish).</summary>
            public HolyCommunionCertificateReportResult? HolyCommunionCertificate { get; set; } = new() { Id = 7, FirstName = "Daniel", ParishName = "St. Mary's Cathedral" };

            /// <summary>
            /// Records the call and answers <see cref="HolyCommunionCertificate"/>, or throws when <see cref="Throws"/> is set.
            /// </summary>
            /// <param name="selection">The entry, and the parish and role it is read for.</param>
            /// <returns>The configured certificate row.</returns>
            /// <exception cref="InvalidOperationException">Thrown when <see cref="Throws"/> is set.</exception>
            public Task<HolyCommunionCertificateReportResult?> GetHolyCommunionCertificateAsync(CertificateEntryDTO selection)
            {
                Calls++;
                ReceivedCertificateId = selection.Id;
                ReceivedSelection = selection;
                return Throws || ReadThrows ? throw new InvalidOperationException("Database unavailable.") : Task.FromResult(HolyCommunionCertificate);
            }

            /// <summary>Gets or sets the answer of the Holy Matrimony Certificate read (null: no such entry in the parish).</summary>
            public MatrimonyCertificateReportResult? MatrimonyCertificate { get; set; } = new() { Id = 7, GroomFirstName = "John", BrideFirstName = "Maria", ParishName = "St. Mary's Cathedral" };

            /// <summary>
            /// Records the call and answers <see cref="MatrimonyCertificate"/>, or throws when <see cref="Throws"/> is set.
            /// </summary>
            /// <param name="selection">The entry, and the parish and role it is read for.</param>
            /// <returns>The configured certificate row.</returns>
            /// <exception cref="InvalidOperationException">Thrown when <see cref="Throws"/> is set.</exception>
            public Task<MatrimonyCertificateReportResult?> GetMatrimonyCertificateAsync(CertificateEntryDTO selection)
            {
                Calls++;
                ReceivedCertificateId = selection.Id;
                ReceivedSelection = selection;
                return Throws || ReadThrows ? throw new InvalidOperationException("Database unavailable.") : Task.FromResult(MatrimonyCertificate);
            }

            /// <summary>Gets or sets the answer of the certificate template read (null: no such template of the parish).</summary>
            public CertificateTemplateLayoutResult? Template { get; set; } = new() { Id = 100001, Code = "Custom100001", BaseCode = "Classic" };

            /// <summary>Gets the query of the last template read, or null when it was not called.</summary>
            public CertificateLayoutQueryDTO? ReceivedLayoutQuery { get; private set; }

            /// <summary>Gets or sets the answer of the layout save (1 saved, 0 no such template).</summary>
            public int LayoutSaved { get; set; } = 1;

            /// <summary>Gets the input of the last layout save, or null when it was not called.</summary>
            public CertificateLayoutDTO? ReceivedLayout { get; private set; }

            /// <summary>
            /// Records the call and answers <see cref="Template"/>, or throws when <see cref="Throws"/> is set.
            /// </summary>
            /// <param name="query">The sacrament and the template code.</param>
            /// <returns>The configured template.</returns>
            /// <exception cref="InvalidOperationException">Thrown when <see cref="Throws"/> is set.</exception>
            public Task<CertificateTemplateLayoutResult?> GetCertificateTemplateLayoutAsync(CertificateLayoutQueryDTO query)
            {
                Calls++;
                ReceivedLayoutQuery = query;
                return Throws ? throw new InvalidOperationException("Database unavailable.") : Task.FromResult(Template);
            }

            /// <summary>
            /// Records the call and answers <see cref="LayoutSaved"/>, or throws when <see cref="Throws"/> is set.
            /// </summary>
            /// <param name="input">The sacrament, the template code and the layout.</param>
            /// <returns>The configured outcome.</returns>
            /// <exception cref="InvalidOperationException">Thrown when <see cref="Throws"/> is set.</exception>
            public Task<int> SaveCertificateTemplateLayoutAsync(CertificateLayoutDTO input)
            {
                Calls++;
                ReceivedLayout = input;
                return Throws ? throw new InvalidOperationException("Database unavailable.") : Task.FromResult(LayoutSaved);
            }

            /// <summary>Gets the query of the last diocese template read, or null when it was not called.</summary>
            public CertificateLayoutQueryDTO? ReceivedDioceseLayoutQuery { get; private set; }

            /// <summary>Gets or sets the answer of the diocese layout save (1 saved, 0 no such template).</summary>
            public int DioceseLayoutSaved { get; set; } = 1;

            /// <summary>Gets the input of the last diocese layout save, or null when it was not called.</summary>
            public CertificateLayoutDTO? ReceivedDioceseLayout { get; private set; }

            /// <summary>
            /// Records the call and answers <see cref="Template"/>, or throws when <see cref="Throws"/> is set.
            /// </summary>
            /// <param name="query">The sacrament and the template code.</param>
            /// <returns>The configured template.</returns>
            /// <exception cref="InvalidOperationException">Thrown when <see cref="Throws"/> is set.</exception>
            public Task<CertificateTemplateLayoutResult?> GetDioceseCertificateTemplateLayoutAsync(CertificateLayoutQueryDTO query)
            {
                Calls++;
                ReceivedDioceseLayoutQuery = query;
                return Throws ? throw new InvalidOperationException("Database unavailable.") : Task.FromResult(Template);
            }

            /// <summary>
            /// Records the call and answers <see cref="DioceseLayoutSaved"/>, or throws when <see cref="Throws"/> is set.
            /// </summary>
            /// <param name="input">The sacrament, the template code and the layout.</param>
            /// <returns>The configured outcome.</returns>
            /// <exception cref="InvalidOperationException">Thrown when <see cref="Throws"/> is set.</exception>
            public Task<int> SaveDioceseCertificateTemplateLayoutAsync(CertificateLayoutDTO input)
            {
                Calls++;
                ReceivedDioceseLayout = input;
                return Throws ? throw new InvalidOperationException("Database unavailable.") : Task.FromResult(DioceseLayoutSaved);
            }

            /// <summary>
            /// Records the ticket and answers <see cref="ClaimAnswer"/>, or throws when <see cref="Throws"/> is set.
            /// </summary>
            /// <param name="query">The ticket and the kind.</param>
            /// <returns>The configured claim.</returns>
            /// <exception cref="InvalidOperationException">Thrown when <see cref="Throws"/> is set.</exception>
            public Task<CertificateTicketClaimResult> ClaimCertificateTicketAsync(CertificateTicketQueryDTO query)
            {
                Calls++;
                ReceivedTicket = query.TicketId;
                ReceivedClaimKind = query.Kind;
                return Throws ? throw new InvalidOperationException("Database unavailable.") : Task.FromResult(ClaimAnswer);
            }

            /// <summary>
            /// Counts the release, or throws when <see cref="ReleaseThrows"/> is set.
            /// </summary>
            /// <param name="ticketId">The ticket.</param>
            /// <returns>1 released.</returns>
            /// <exception cref="InvalidOperationException">Thrown when <see cref="ReleaseThrows"/> is set.</exception>
            public Task<int> ReleaseCertificateTicketAsync(Guid ticketId)
            {
                Releases++;
                return ReleaseThrows ? throw new InvalidOperationException("Database unavailable.") : Task.FromResult(1);
            }
        }

        /// <summary>
        /// Hand-written fake of <see cref="ICertificateImageService"/>: records the row and attaches <see cref="Logo"/> and <see cref="Signature"/> to it.
        /// </summary>
        private sealed class FakeCertificateImageService: ICertificateImageService
        {
            /// <summary>The logo bytes the fake attaches.</summary>
            public static readonly byte[] Logo = [1, 2, 3];

            /// <summary>The signature bytes the fake attaches.</summary>
            public static readonly byte[] Signature = [4, 5, 6];

            /// <summary>Gets the row of the last call, or null when it was not called.</summary>
            public CertificateBaseResult? Received { get; private set; }

            /// <summary>
            /// Records the row and attaches the two pictures.
            /// </summary>
            /// <param name="certificate">The certificate row.</param>
            /// <returns>A completed task.</returns>
            public Task AttachImagesAsync(CertificateBaseResult certificate)
            {
                Received = certificate;
                certificate.ParishLogo = Logo;
                certificate.PastorSignature = Signature;
                return Task.CompletedTask;
            }
        }
    }
}
