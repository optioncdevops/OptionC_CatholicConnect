namespace CatholicConnect.Parish.Application.Tests.Services.SacramentalRecord
{
    /// <summary>
    /// Tests for <see cref="SacramentalRecordService"/>: the viewable members, an account without a member, the records with the filter passed on, the
    /// unauthenticated refusal and the exception path, each with its exact status code and message.
    /// </summary>
    public class SacramentalRecordServiceTests
    {
        private readonly FakeSacramentalRecordRepository _repository = new();
        private readonly RecordingLogger<SacramentalRecordService> _logger = new();

        private SacramentalRecordService Service(UserContextData? user = null)
        {
            return new SacramentalRecordService(_repository, user ?? TestUsers.SignedIn(), _logger);
        }

        [Fact]
        public async Task GetViewableMembersAsync_Members_ReturnsSuccessWithTheMembers()
        {
            var result = await Service().GetViewableMembersAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Members, result.ResultData);
        }

        [Fact]
        public async Task GetViewableMembersAsync_NoMember_ReturnsNotFoundWithTheMessage()
        {
            _repository.Members = [];

            var result = await Service().GetViewableMembersAsync();

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ParishMessages.MemberPortalNotAMember, result.StatusMessage);
        }

        [Fact]
        public async Task GetViewableMembersAsync_NoUser_ReturnsUnAuthorizedWithoutReadingData()
        {
            var result = await Service(TestUsers.Anonymous()).GetViewableMembersAsync();

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task GetViewableMembersAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetViewableMembersAsync();

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Single(_logger.Entries, entry => entry.Level == LogLevel.Error && entry.Template == ParishLogMessages.GetSacramentalRecordMembersFailed);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task GetRecordsAsync_Records_ReturnsSuccessAndPassesTheFilter()
        {
            _repository.Records = [new SacramentalRecordResult { Kind = (byte)SacramentalRecordKind.Baptism, EntryId = 3, MemberId = 4, ParishName = "St. Joseph" }];
            var query = new SacramentalRecordQueryDTO { MemberId = 4 };

            var result = await Service().GetRecordsAsync(query);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Records, result.ResultData);
            Assert.Same(query, _repository.ReceivedQuery);
        }

        [Fact]
        public async Task GetRecordsAsync_NoRecords_ReturnsSuccessWithAnEmptyList()
        {
            var result = await Service().GetRecordsAsync(new SacramentalRecordQueryDTO());

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Empty(Assert.IsType<List<SacramentalRecordResult>>(result.ResultData));
        }

        [Fact]
        public async Task GetRecordsAsync_NoUser_ReturnsUnAuthorizedWithoutReadingData()
        {
            var result = await Service(TestUsers.Anonymous()).GetRecordsAsync(new SacramentalRecordQueryDTO());

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task GetRecordsAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetRecordsAsync(new SacramentalRecordQueryDTO());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Single(_logger.Entries, entry => entry.Level == LogLevel.Error && entry.Template == ParishLogMessages.GetSacramentalRecordsFailed);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        /// <summary>A linked account gets the sacrament status of every viewable member.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetSacramentStatusAsync_Rows_ReturnsSuccessWithTheRows()
        {
            var result = await Service().GetSacramentStatusAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Status, result.ResultData);
        }

        /// <summary>No row means the account is not linked to a member: NotFound with the Member Portal message.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetSacramentStatusAsync_NoMember_ReturnsNotFoundWithTheMessage()
        {
            _repository.Status = [];

            var result = await Service().GetSacramentStatusAsync();

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ParishMessages.MemberPortalNotAMember, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        /// <summary>A request without a user is refused before any data is read.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetSacramentStatusAsync_NoUser_ReturnsUnAuthorizedWithoutReadingData()
        {
            var result = await Service(TestUsers.Anonymous()).GetSacramentStatusAsync();

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
            Assert.Equal(0, _repository.Calls);
        }

        /// <summary>A failing read answers InternalServerError and is logged.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetSacramentStatusAsync_RepositoryThrows_ReturnsInternalServerErrorAndLogs()
        {
            _repository.Throws = true;

            var result = await Service().GetSacramentStatusAsync();

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
            Assert.Single(_logger.Entries, entry => entry.Level == LogLevel.Error && entry.Template == ParishLogMessages.GetSacramentStatusFailed);
        }
    }
}
