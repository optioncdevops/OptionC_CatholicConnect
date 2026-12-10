namespace CatholicConnect.Parish.Application.Tests.Services.FamilyHead
{
    /// <summary>
    /// Tests for <see cref="FamilyHeadService"/>: every outcome of the candidates, the history, the report and the change with its exact status code and
    /// message, the unauthenticated refusal and the exception path.
    /// </summary>
    public class FamilyHeadServiceTests
    {
        private readonly FakeFamilyHeadRepository _repository = new();
        private readonly RecordingLogger<FamilyHeadService> _logger = new();

        private FamilyHeadService Service(UserContextData? user = null)
        {
            return new FamilyHeadService(_repository, user ?? TestUsers.SignedIn(), _logger);
        }

        [Fact]
        public async Task GetCandidatesAsync_Members_ReturnsSuccessAndPassesTheFamily()
        {
            _repository.Candidates = [new FamilyHeadCandidateResult { Id = 4, FullName = "Smith, Ann", RelationshipName = "Mother" }];

            var result = await Service().GetCandidatesAsync(6);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Candidates, result.ResultData);
            Assert.Equal(6, _repository.ReceivedArgument);
        }

        [Fact]
        public async Task GetCandidatesAsync_NoUser_ReturnsUnAuthorizedWithoutReadingData()
        {
            var result = await Service(TestUsers.Anonymous()).GetCandidatesAsync(6);

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task GetCandidatesAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetCandidatesAsync(6);

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Single(_logger.Entries, entry => entry.Level == LogLevel.Error && entry.Template == ParishLogMessages.GetFamilyHeadCandidatesFailed);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task GetHistoryAsync_Changes_ReturnsSuccessAndPassesTheFamily()
        {
            _repository.History = [new FamilyHeadHistoryResult { Id = 1, NewMemberId = 4, Source = 1 }];

            var result = await Service().GetHistoryAsync(6);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.History, result.ResultData);
            Assert.Equal(6, _repository.ReceivedArgument);
        }

        [Fact]
        public async Task GetHistoryAsync_NoUser_ReturnsUnAuthorizedWithoutReadingData()
        {
            var result = await Service(TestUsers.Anonymous()).GetHistoryAsync(6);

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task GetHistoryAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetHistoryAsync(6);

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Single(_logger.Entries, entry => entry.Level == LogLevel.Error && entry.Template == ParishLogMessages.GetFamilyHeadHistoryFailed);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task GetIssuesAsync_Page_ReturnsSuccessAndPassesTheQuery()
        {
            _repository.Issues = new PagedResult<FamilyHeadIssueResult> { Items = [new FamilyHeadIssueResult { Id = 6, IssueType = (byte)FamilyHeadIssueType.NoHead }], TotalCount = 1 };
            var query = new FamilyHeadIssueQueryDTO { IssueType = (byte)FamilyHeadIssueType.NoHead };

            var result = await Service().GetIssuesAsync(query);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Issues, result.ResultData);
            Assert.Same(query, _repository.ReceivedArgument);
        }

        [Fact]
        public async Task GetIssuesAsync_NoUser_ReturnsUnAuthorizedWithoutReadingData()
        {
            var result = await Service(TestUsers.Anonymous()).GetIssuesAsync(new FamilyHeadIssueQueryDTO());

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task GetIssuesAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetIssuesAsync(new FamilyHeadIssueQueryDTO());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Single(_logger.Entries, entry => entry.Level == LogLevel.Error && entry.Template == ParishLogMessages.GetFamilyHeadIssuesFailed);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Theory]
        [InlineData(FamilyHeadChangeStatus.Done, ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully)]
        [InlineData(FamilyHeadChangeStatus.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(FamilyHeadChangeStatus.NotEligible, ErrorCodes.UnprocessableEntity, ParishMessages.HeadNotEligible)]
        [InlineData(FamilyHeadChangeStatus.AlreadyHead, ErrorCodes.UnprocessableEntity, ParishMessages.HeadAlreadySet)]
        public async Task ChangeHeadAsync_Outcome_ReturnsTheStatusAndMessage(FamilyHeadChangeStatus status, int code, string message)
        {
            _repository.Outcome = new FamilyHeadSaveResult { Result = (int)status };
            var input = new FamilyHeadChangeDTO { FamilyId = 6, MemberId = 4, EffectiveOn = new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc), Reason = "The father moved away." };

            var result = await Service().ChangeHeadAsync(input);

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Same(input, _repository.ReceivedArgument);
        }

        [Fact]
        public async Task ChangeHeadAsync_UnknownOutcome_ReturnsSaveFailed()
        {
            _repository.Outcome = new FamilyHeadSaveResult { Result = 99 };

            var result = await Service().ChangeHeadAsync(new FamilyHeadChangeDTO());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.SaveFailed, result.StatusMessage);
        }

        [Fact]
        public async Task ChangeHeadAsync_NoUser_ReturnsUnAuthorizedWithoutSaving()
        {
            var result = await Service(TestUsers.Anonymous()).ChangeHeadAsync(new FamilyHeadChangeDTO());

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task ChangeHeadAsync_Member_ReturnsForbiddenWithoutSaving()
        {
            var member = new UserContextData { UserId = 9, DioceseId = 1, ParishId = 12, RoleId = ParishRoleIds.Member };

            var result = await Service(member).ChangeHeadAsync(new FamilyHeadChangeDTO { FamilyId = 6, MemberId = 4 });

            Assert.Equal(ErrorCodes.Forbidden, result.StatusCode);
            Assert.Equal(ErrorMessages.Forbidden, result.StatusMessage);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task ChangeHeadAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().ChangeHeadAsync(new FamilyHeadChangeDTO());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Single(_logger.Entries, entry => entry.Level == LogLevel.Error && entry.Template == ParishLogMessages.ChangeFamilyHeadFailed);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }
    }
}
