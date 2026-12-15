namespace CatholicConnect.Parish.Application.Tests.Services.SacramentApplication
{
    /// <summary>
    /// Tests for <see cref="SacramentApplicationService"/>: the two lists and the options, the add (sent, every refusal of the procedure with its status code and
    /// message) and the approval and rejection (done, already decided, recorded, not found) with the decision passed on, every outcome of MapRefusal, the
    /// unauthenticated refusal and the exception path.
    /// </summary>
    public class SacramentApplicationServiceTests
    {
        private readonly FakeSacramentApplicationRepository _repository = new();

        private SacramentApplicationService Service(UserContextData? user = null)
        {
            return new SacramentApplicationService(_repository, user ?? TestUsers.SignedIn(), NullLogger<SacramentApplicationService>.Instance);
        }

        private static SacramentApplicationDTO Application()
        {
            return new SacramentApplicationDTO { MemberId = 3, Kind = 1 };
        }

        [Fact]
        public async Task GetApplicationsAsync_Page_ReturnsSuccessWithThePage()
        {
            _repository.Page = new PagedResult<SacramentApplicationResult> { Items = [new SacramentApplicationResult { Id = 2, IsReceived = true }], TotalCount = 1 };
            var query = new SacramentApplicationQueryDTO { Kind = 1 };

            var result = await Service().GetApplicationsAsync(query);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Page, result.ResultData);
            Assert.Equal([nameof(ISacramentApplicationRepository.GetListAsync)], _repository.Calls);
            Assert.Same(query, _repository.ReceivedArgument);
        }

        [Fact]
        public async Task GetMyApplicationsAsync_Page_ReturnsSuccessFromTheMyList()
        {
            var query = new SacramentApplicationQueryDTO { Status = 1 };

            var result = await Service().GetMyApplicationsAsync(query);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Equal([nameof(ISacramentApplicationRepository.GetMyListAsync)], _repository.Calls);
            Assert.Same(query, _repository.ReceivedArgument);
        }

        [Fact]
        public async Task GetMyOptionsAsync_Options_ReturnsSuccessWithTheOptions()
        {
            _repository.Options = new SacramentApplicationOptionsResult { IsHead = true, Members = [new SacramentApplicationMemberResult { Id = 3, HasBaptism = true }] };

            var result = await Service().GetMyOptionsAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Options, result.ResultData);
        }

        [Fact]
        public async Task Reads_NoUser_ReturnUnAuthorizedWithoutARepositoryCall()
        {
            var service = Service(TestUsers.Anonymous());

            var list = await service.GetApplicationsAsync(new SacramentApplicationQueryDTO());
            var mine = await service.GetMyApplicationsAsync(new SacramentApplicationQueryDTO());
            var options = await service.GetMyOptionsAsync();

            Assert.All([list, mine, options], result => Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode));
            Assert.All([list, mine, options], result => Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage));
            Assert.Empty(_repository.Calls);
        }

        [Fact]
        public async Task Reads_RepositoryThrows_ReturnInternalServerError()
        {
            _repository.Throws = true;

            var list = await Service().GetApplicationsAsync(new SacramentApplicationQueryDTO());
            var mine = await Service().GetMyApplicationsAsync(new SacramentApplicationQueryDTO());
            var options = await Service().GetMyOptionsAsync();

            Assert.All([list, mine, options], result => Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode));
            Assert.All([list, mine, options], result => Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage));
        }

        [Fact]
        public async Task Reads_NullQuery_Throw()
        {
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().GetApplicationsAsync(null!));
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().GetMyApplicationsAsync(null!));
        }

        [Fact]
        public async Task AddApplicationAsync_Saved_ReturnsCreatedWithTheNewId()
        {
            _repository.Outcome = new SacramentApplicationSaveResult { Result = 14 };
            var input = Application();

            var result = await Service().AddApplicationAsync(input);

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(ParishMessages.SacramentApplicationSent, result.StatusMessage);
            Assert.Equal(14, result.ResultData);
            Assert.Same(input, _repository.ReceivedArgument);
        }

        [Theory]
        [InlineData(SacramentApplicationSaveStatus.NotHead, ErrorCodes.Forbidden, ParishMessages.SacramentApplicationNotHead)]
        [InlineData(SacramentApplicationSaveStatus.NotFound, ErrorCodes.NotFound, ParishMessages.SacramentApplicationMemberNotFound)]
        [InlineData(SacramentApplicationSaveStatus.Received, ErrorCodes.Conflict, ParishMessages.SacramentApplicationReceived)]
        [InlineData(SacramentApplicationSaveStatus.OpenExists, ErrorCodes.Conflict, ParishMessages.SacramentApplicationOpen)]
        [InlineData(SacramentApplicationSaveStatus.BaptismNeeded, ErrorCodes.UnprocessableEntity, ParishMessages.SacramentApplicationBaptismNeeded)]
        [InlineData(SacramentApplicationSaveStatus.EucharistNeeded, ErrorCodes.UnprocessableEntity, ParishMessages.SacramentApplicationEucharistNeeded)]
        public async Task AddApplicationAsync_Refused_ReturnsTheStatusAndMessage(SacramentApplicationSaveStatus status, int code, string message)
        {
            _repository.Outcome = new SacramentApplicationSaveResult { Result = (int)status };

            var result = await Service().AddApplicationAsync(Application());

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        [Fact]
        public async Task AddApplicationAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).AddApplicationAsync(Application());

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Empty(_repository.Calls);
        }

        [Fact]
        public async Task AddApplicationAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().AddApplicationAsync(Application());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task ApproveAsync_Done_ReturnsSuccessAndPassesApproved()
        {
            var input = new SacramentApplicationDecisionDTO { Id = 4, Note = "Sunday." };

            var result = await Service().ApproveAsync(input);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ParishMessages.SacramentApplicationApproved, result.StatusMessage);
            Assert.Equal(SacramentApplicationState.Approved, _repository.ReceivedState);
            Assert.Same(input, _repository.ReceivedArgument);
        }

        [Fact]
        public async Task RejectAsync_Done_ReturnsSuccessAndPassesRejected()
        {
            var result = await Service().RejectAsync(new SacramentApplicationRejectDTO { Id = 4, Note = "No." });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ParishMessages.SacramentApplicationRejected, result.StatusMessage);
            Assert.Equal(SacramentApplicationState.Rejected, _repository.ReceivedState);
        }

        [Theory]
        [InlineData(SacramentApplicationSaveStatus.NotPending, ErrorCodes.Conflict, ParishMessages.SacramentApplicationDecided)]
        [InlineData(SacramentApplicationSaveStatus.Received, ErrorCodes.Conflict, ParishMessages.SacramentApplicationReceived)]
        [InlineData(SacramentApplicationSaveStatus.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        public async Task Decisions_Refused_ReturnTheStatusAndMessage(SacramentApplicationSaveStatus status, int code, string message)
        {
            _repository.Outcome = new SacramentApplicationSaveResult { Result = (int)status };

            var approved = await Service().ApproveAsync(new SacramentApplicationDecisionDTO { Id = 4 });
            var rejected = await Service().RejectAsync(new SacramentApplicationRejectDTO { Id = 4, Note = "No." });

            Assert.All([approved, rejected], result => Assert.Equal(code, result.StatusCode));
            Assert.All([approved, rejected], result => Assert.Equal(message, result.StatusMessage));
        }

        [Fact]
        public async Task Decisions_NoUserOrRepositoryThrows_ReturnTheirStatus()
        {
            var anonymous = await Service(TestUsers.Anonymous()).ApproveAsync(new SacramentApplicationDecisionDTO { Id = 4 });
            _repository.Throws = true;
            var failed = await Service().RejectAsync(new SacramentApplicationRejectDTO { Id = 4, Note = "No." });

            Assert.Equal(ErrorCodes.UnAuthorized, anonymous.StatusCode);
            Assert.Equal(ErrorCodes.InternalServerError, failed.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, failed.StatusMessage);
        }

        [Fact]
        public async Task Writes_NullInput_Throw()
        {
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().AddApplicationAsync(null!));
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().ApproveAsync(null!));
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().RejectAsync(null!));
        }

        [Fact]
        public void MapRefusal_UnexpectedOutcomes_UseTheFallback()
        {
            Assert.Equal((ErrorCodes.InternalServerError, ErrorMessages.SaveFailed), SacramentApplicationService.MapRefusal(SacramentApplicationSaveStatus.Done, ErrorMessages.SaveFailed));
            Assert.Equal((ErrorCodes.InternalServerError, ErrorMessages.SaveFailed), SacramentApplicationService.MapRefusal((SacramentApplicationSaveStatus)(-99), ErrorMessages.SaveFailed));
        }
    }
}
