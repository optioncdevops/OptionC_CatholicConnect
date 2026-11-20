namespace CatholicConnect.Parish.Application.Tests.Services.Parish360
{
    /// <summary>
    /// Tests for <see cref="Parish360Service"/>: the 360 View with every section for a staff role; the privacy rule (plan section 4.3): a section with names is
    /// answered only with its right, the counts always; the parish logo attached (a missing file logged); the parish gone; the refusal of a request without a
    /// user; the logged failure.
    /// </summary>
    public class Parish360ServiceTests
    {
        private readonly FakeParish360Repository _repository = new();
        private readonly FakeFileHandlerService _files = new();
        private readonly RecordingLogger<Parish360Service> _logger = new();

        /// <summary>Creates the service over the fakes.</summary>
        /// <param name="user">The user, or null for the signed-in test user.</param>
        /// <returns>The service.</returns>
        private Parish360Service Service(UserContextData? user = null)
        {
            return new Parish360Service(_repository, _files, user ?? TestUsers.SignedIn(), _logger);
        }

        /// <summary>A role that may read every section gets every section as read, with the counts.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetParish360Async_EveryRight_ReturnsEverySection()
        {
            var result = await Service().GetParish360Async();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            var view = Assert.IsType<Parish360Result>(result.ResultData);
            Assert.Same(_repository.View, view);
            Assert.Single(view.Clergy);
            Assert.Single(view.Clusters);
            Assert.Single(view.UpcomingActivities);
            Assert.Equal([9, 10, 11, 12, 14, 15], view.RecentSacraments.Select(entry => entry.FeatureId));
            Assert.Equal(12, view.Counts.Families);
            Assert.Empty(_logger.Entries);
        }

        /// <summary>
        /// A role without any right on the named sections (a role 10 Member with the default rights of script 148, had the procedure sent rows) gets no name:
        /// no clergy, no cluster, no register entry, no activity; the parish header and the counts stay.
        /// </summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetParish360Async_NoRightOnTheNamedSections_OmitsEveryNameAndKeepsTheCounts()
        {
            _repository.View!.Access = new Parish360AccessResult();

            var result = await Service().GetParish360Async();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            var view = Assert.IsType<Parish360Result>(result.ResultData);
            Assert.Empty(view.Clergy);
            Assert.Empty(view.Clusters);
            Assert.Empty(view.RecentSacraments);
            Assert.Empty(view.UpcomingActivities);
            Assert.Equal("Saint Mary", view.Parish.ParishName);
            Assert.Equal(1, view.Counts.MissionParishes);
            Assert.Equal(12, view.Counts.Families);
            Assert.Equal(40, view.Counts.Members);
            Assert.Equal(2, view.Counts.Councils);
            Assert.Equal(4, view.Counts.BaseCommunities);
        }

        /// <summary>Each register's entries are answered only with the right on that register.</summary>
        /// <param name="feature">The one register the role may read.</param>
        /// <returns>A task.</returns>
        [Theory]
        [InlineData(ParishFeature.Baptism)]
        [InlineData(ParishFeature.Eucharist)]
        [InlineData(ParishFeature.Confirmation)]
        [InlineData(ParishFeature.Matrimony)]
        [InlineData(ParishFeature.AnointingOfTheSick)]
        [InlineData(ParishFeature.Funerals)]
        public async Task GetParish360Async_RightOnOneRegister_ReturnsOnlyThatRegister(ParishFeature feature)
        {
            _repository.View!.Access = new Parish360AccessResult
            {
                CanReadBaptisms = feature == ParishFeature.Baptism,
                CanReadEucharists = feature == ParishFeature.Eucharist,
                CanReadConfirmations = feature == ParishFeature.Confirmation,
                CanReadMatrimonies = feature == ParishFeature.Matrimony,
                CanReadAnointings = feature == ParishFeature.AnointingOfTheSick,
                CanReadFunerals = feature == ParishFeature.Funerals
            };

            var result = await Service().GetParish360Async();

            var view = Assert.IsType<Parish360Result>(result.ResultData);
            Assert.Equal([(int)feature], view.RecentSacraments.Select(entry => entry.FeatureId));
        }

        /// <summary>Role 10 Member's default rights (Our Pastors, Cluster, Activities Read Only, no register) keep the clergy, the clusters and the activities only.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetParish360Async_MemberDefaults_KeepsClergyClustersActivitiesWithoutSacraments()
        {
            _repository.View!.Access = new Parish360AccessResult { CanReadClergy = true, CanReadClusters = true, CanReadActivities = true };

            var result = await Service(new UserContextData { UserId = 9, DioceseId = 1, ParishId = 12, RoleId = 10 }).GetParish360Async();

            var view = Assert.IsType<Parish360Result>(result.ResultData);
            Assert.Single(view.Clergy);
            Assert.Single(view.Clusters);
            Assert.Single(view.UpcomingActivities);
            Assert.Empty(view.RecentSacraments);
        }

        /// <summary>The parish logo is attached with its media type.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetParish360Async_Logo_IsAttached()
        {
            _repository.View!.Parish.LogoFileName = "logo.png";
            _files.Files[$"{ParishFilePaths.LogoFolder}/logo.png"] = [1, 2, 3];

            var result = await Service().GetParish360Async();

            var view = Assert.IsType<Parish360Result>(result.ResultData);
            Assert.Equal([1, 2, 3], view.Parish.Logo);
            Assert.Equal(ParishFilePaths.PngContentType, view.Parish.LogoContentType);
        }

        /// <summary>A logo whose file is missing is logged and the page is answered without it.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetParish360Async_LogoFileMissing_LogsAndAnswersWithoutIt()
        {
            _repository.View!.Parish.LogoFileName = "gone.jpg";

            var result = await Service().GetParish360Async();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Null(Assert.IsType<Parish360Result>(result.ResultData).Parish.Logo);
            Assert.Equal([ParishLogMessages.LogoFileMissing], _logger.Entries.Where(entry => entry.Level == LogLevel.Warning).Select(entry => entry.Template ?? string.Empty));
        }

        /// <summary>A parish that is gone answers NotFound.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetParish360Async_ParishGone_ReturnsNotFound()
        {
            _repository.View = null;

            var result = await Service().GetParish360Async();

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        /// <summary>A request without a user is refused without a database call.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetParish360Async_NoUser_ReturnsUnAuthorizedWithoutReading()
        {
            var result = await Service(TestUsers.Anonymous()).GetParish360Async();

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
            Assert.Equal(0, _repository.Calls);
        }

        /// <summary>A repository failure answers InternalServerError and is logged with its template.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetParish360Async_RepositoryThrows_ReturnsInternalServerErrorAndLogs()
        {
            _repository.Throws = true;

            var result = await Service().GetParish360Async();

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
            Assert.Equal([ParishLogMessages.GetParish360Failed], _logger.Entries.Where(entry => entry.Level == LogLevel.Error).Select(entry => entry.Template ?? string.Empty));
        }

        /// <summary>
        /// A parishioner of role 10 gets the 360 View without the pastor's mobile (a private number); the pastor's e-mail, the parish's own contact and the clergy
        /// rows (which carry no mobile) stay. A staff role keeps the mobile.
        /// </summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetParish360Async_Member_BlanksThePastorMobileOnly()
        {
            _repository.View!.Parish.PastorMobile = "5550001111";
            _repository.View.Parish.PastorEmail = "pastor@example.org";
            _repository.View.Parish.Mobile = "5550002222";
            var staff = Assert.IsType<Parish360Result>((await Service().GetParish360Async()).ResultData);
            Assert.Equal("5550001111", staff.Parish.PastorMobile);

            var member = new UserContextData { UserId = 8, DioceseId = 1, ParishId = 12, RoleId = ParishRoleIds.Member };
            var result = await Service(member).GetParish360Async();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            var view = Assert.IsType<Parish360Result>(result.ResultData);
            Assert.Null(view.Parish.PastorMobile);
            Assert.Equal("pastor@example.org", view.Parish.PastorEmail);
            Assert.Equal("5550002222", view.Parish.Mobile);
            Assert.Single(view.Clergy);
        }
    }
}
