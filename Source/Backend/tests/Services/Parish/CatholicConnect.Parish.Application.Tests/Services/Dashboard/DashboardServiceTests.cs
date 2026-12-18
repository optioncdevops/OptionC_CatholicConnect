namespace CatholicConnect.Parish.Application.Tests.Services.Dashboard
{
    /// <summary>
    /// Tests for <see cref="DashboardService"/>: the dashboard with the latest announcements only when the role may read them, the parish logo attached (a
    /// missing file logged), the parish gone, the refusal of a request without a user, the logged failures; the banner image of the parish, of another parish
    /// and with its file missing.
    /// </summary>
    public class DashboardServiceTests
    {
        private readonly FakeDashboardRepository _repository = new();
        private readonly FakeAnnouncementRepository _announcements = new();
        private readonly FakeParishSettingRepository _settings = new();
        private readonly FakeFileHandlerService _files = new();
        private readonly RecordingLogger<DashboardService> _logger = new();

        /// <summary>Creates the service over the fakes.</summary>
        /// <param name="user">The user, or null for the signed-in test user.</param>
        /// <returns>The service.</returns>
        private DashboardService Service(UserContextData? user = null)
        {
            return new DashboardService(_repository, _announcements, _settings, _files, user ?? TestUsers.SignedIn(), _logger);
        }

        /// <summary>Without the announcement right the dashboard is answered as read and the announcements are not read.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetDashboardAsync_NoAnnouncementRight_ReturnsTheDashboardWithoutReadingAnnouncements()
        {
            var result = await Service().GetDashboardAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            var dashboard = Assert.IsType<DashboardResult>(result.ResultData);
            Assert.Same(_repository.Dashboard, dashboard);
            Assert.Empty(dashboard.Announcements);
            Assert.Empty(_announcements.Calls);
            Assert.Null(dashboard.Parish.Logo);
            Assert.Empty(_logger.Entries);
        }

        /// <summary>With the announcement right the latest announcements are read, first page, at most DashboardLimits.MaxAnnouncements.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetDashboardAsync_AnnouncementRight_AddsTheLatestAnnouncements()
        {
            _repository.Dashboard!.Access.CanReadAnnouncements = true;

            var result = await Service().GetDashboardAsync();

            var dashboard = Assert.IsType<DashboardResult>(result.ResultData);
            Assert.Same(_announcements.Page.Items, dashboard.Announcements);
            var query = Assert.IsType<AnnouncementQueryDTO>(_announcements.ReceivedArgument);
            Assert.Equal(1, query.PageNumber);
            Assert.Equal(DashboardLimits.MaxAnnouncements, query.PageSize);
            Assert.Null(query.FromDate);
            Assert.Null(query.ToDate);
        }

        /// <summary>The parish logo is attached with its media type.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetDashboardAsync_Logo_IsAttached()
        {
            _repository.Dashboard!.Parish.LogoFileName = "logo.png";
            _files.Files[$"{ParishFilePaths.LogoFolder}/logo.png"] = [1, 2, 3];

            var result = await Service().GetDashboardAsync();

            var dashboard = Assert.IsType<DashboardResult>(result.ResultData);
            Assert.Equal([1, 2, 3], dashboard.Parish.Logo);
            Assert.Equal(ParishFilePaths.PngContentType, dashboard.Parish.LogoContentType);
        }

        /// <summary>A logo whose file is missing is logged and the dashboard is answered without it.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetDashboardAsync_LogoFileMissing_LogsAndAnswersWithoutIt()
        {
            _repository.Dashboard!.Parish.LogoFileName = "gone.jpg";

            var result = await Service().GetDashboardAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Null(Assert.IsType<DashboardResult>(result.ResultData).Parish.Logo);
            Assert.Equal([ParishLogMessages.LogoFileMissing], _logger.Entries.Where(entry => entry.Level == LogLevel.Warning).Select(entry => entry.Template ?? string.Empty));
        }

        /// <summary>A parish that is gone answers NotFound.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetDashboardAsync_ParishGone_ReturnsNotFound()
        {
            _repository.Dashboard = null;

            var result = await Service().GetDashboardAsync();

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        /// <summary>A request without a user is refused without a database call.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetDashboardAsync_NoUser_ReturnsUnAuthorizedWithoutReading()
        {
            var result = await Service(TestUsers.Anonymous()).GetDashboardAsync();

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        /// <summary>A repository failure answers InternalServerError and is logged with its template.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetDashboardAsync_RepositoryThrows_ReturnsInternalServerErrorAndLogs()
        {
            _repository.Throws = true;

            var result = await Service().GetDashboardAsync();

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
            Assert.Equal([ParishLogMessages.GetDashboardFailed], _logger.Entries.Where(entry => entry.Level == LogLevel.Error).Select(entry => entry.Template ?? string.Empty));
        }

        /// <summary>A banner of the parish is answered as an image with its media type.</summary>
        /// <param name="storedName">The stored file name.</param>
        /// <param name="contentType">The expected media type.</param>
        /// <returns>A task.</returns>
        [Theory]
        [InlineData("b1.png", ParishFilePaths.PngContentType)]
        [InlineData("b1.jpg", ParishFilePaths.JpegContentType)]
        public async Task GetBannerAsync_BannerOfTheParish_ReturnsTheImage(string storedName, string contentType)
        {
            _settings.BannerFile = new BannerFileResult { StoredFileName = storedName, OriginalFileName = "front.png" };
            _files.Files[$"{ParishFilePaths.BannerFolder}/{storedName}"] = [9, 8];

            var result = await Service().GetBannerAsync(4);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            var file = Assert.IsType<FileDownloadResult>(result.ResultData);
            Assert.Equal([9, 8], file.Content);
            Assert.Equal(contentType, file.ContentType);
            Assert.Equal(4, _settings.ReceivedBannerId);
        }

        /// <summary>A banner identifier below 1 answers BadRequest without reading the banner.</summary>
        /// <param name="bannerId">The identifier.</param>
        /// <returns>A task.</returns>
        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        public async Task GetBannerAsync_IdentifierBelowOne_ReturnsBadRequest(int bannerId)
        {
            var result = await Service().GetBannerAsync(bannerId);

            Assert.Equal(ErrorCodes.BadRequest, result.StatusCode);
            Assert.Equal(ErrorMessages.BadRequest, result.StatusMessage);
            Assert.Equal(0, _settings.ReceivedBannerId);
            Assert.Empty(_logger.Entries);
        }

        /// <summary>A banner of another parish answers NotFound without a warning.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetBannerAsync_AnotherParish_ReturnsNotFound()
        {
            var result = await Service().GetBannerAsync(4);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Empty(_logger.Entries);
        }

        /// <summary>A banner whose file is missing answers NotFound and is logged.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetBannerAsync_FileMissing_ReturnsNotFoundAndLogs()
        {
            _settings.BannerFile = new BannerFileResult { StoredFileName = "gone.png", OriginalFileName = "front.png" };

            var result = await Service().GetBannerAsync(4);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal([ParishLogMessages.BannerFileMissing], _logger.Entries.Where(entry => entry.Level == LogLevel.Warning).Select(entry => entry.Template ?? string.Empty));
        }

        /// <summary>A request without a user is refused without a database call.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetBannerAsync_NoUser_ReturnsUnAuthorizedWithoutReading()
        {
            var result = await Service(TestUsers.Anonymous()).GetBannerAsync(4);

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _settings.Calls);
        }

        /// <summary>A repository failure answers InternalServerError and is logged with its template.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetBannerAsync_RepositoryThrows_ReturnsInternalServerErrorAndLogs()
        {
            _settings.Throws = true;

            var result = await Service().GetBannerAsync(4);

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal([ParishLogMessages.GetDashboardBannerFailed], _logger.Entries.Where(entry => entry.Level == LogLevel.Error).Select(entry => entry.Template ?? string.Empty));
        }

        /// <summary>
        /// A parishioner of role 10 gets the dashboard without the pastor's mobile (a private number); the pastor's e-mail and the parish's own contact stay. A staff
        /// role keeps the mobile.
        /// </summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetDashboardAsync_Member_BlanksThePastorMobileOnly()
        {
            _repository.Dashboard!.Parish.PastorMobile = "5550001111";
            _repository.Dashboard.Parish.PastorEmail = "pastor@example.org";
            _repository.Dashboard.Parish.Mobile = "5550002222";
            var staff = Assert.IsType<DashboardResult>((await Service().GetDashboardAsync()).ResultData);
            Assert.Equal("5550001111", staff.Parish.PastorMobile);

            var member = new UserContextData { UserId = 8, DioceseId = 1, ParishId = 12, RoleId = ParishRoleIds.Member };
            var result = await Service(member).GetDashboardAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            var dashboard = Assert.IsType<DashboardResult>(result.ResultData);
            Assert.Null(dashboard.Parish.PastorMobile);
            Assert.Equal("pastor@example.org", dashboard.Parish.PastorEmail);
            Assert.Equal("5550002222", dashboard.Parish.Mobile);
        }

        /// <summary>The clock carries the server time in UTC and the zone of the diocese, or null when it has none.</summary>
        /// <param name="timeZoneId">The zone of the diocese.</param>
        /// <returns>A task.</returns>
        [Theory]
        [InlineData("America/Chicago")]
        [InlineData(null)]
        public async Task GetParishClockAsync_ReturnsTheServerTimeAndTheZone(string? timeZoneId)
        {
            _repository.TimeZoneId = timeZoneId;
            var before = DateTime.UtcNow;

            var result = await Service().GetParishClockAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            var clock = Assert.IsType<ParishClockResult>(result.ResultData);
            Assert.Equal(timeZoneId, clock.TimeZoneId);
            Assert.Equal(DateTimeKind.Utc, clock.UtcNow.Kind);
            Assert.InRange(clock.UtcNow, before, DateTime.UtcNow);
        }

        /// <summary>A request without a user is refused without a read.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetParishClockAsync_NoUser_ReturnsUnAuthorizedWithoutReading()
        {
            var result = await Service(TestUsers.Anonymous()).GetParishClockAsync();

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        /// <summary>A failing repository answers the internal-server error and is logged.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetParishClockAsync_RepositoryThrows_ReturnsInternalServerErrorAndLogs()
        {
            _repository.Throws = true;

            var result = await Service().GetParishClockAsync();

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal([ParishLogMessages.GetParishClockFailed], _logger.Entries.Select(entry => entry.Template ?? string.Empty));
        }
    }
}
