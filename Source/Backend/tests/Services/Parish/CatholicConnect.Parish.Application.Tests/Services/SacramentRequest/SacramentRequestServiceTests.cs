namespace CatholicConnect.Parish.Application.Tests.Services.SacramentRequest
{
    /// <summary>
    /// Tests for <see cref="SacramentRequestService"/>: the list, the request (sent, open already, entry not found) and the approval and rejection (done, already
    /// decided, not found) with their exact status codes and messages, the register and decision passed on, every outcome of MapRefusal, the unauthenticated refusal
    /// and the exception path.
    /// </summary>
    public class SacramentRequestServiceTests
    {
        private readonly FakeSacramentRequestRepository _repository = new();

        private SacramentRequestService Service(UserContextData? user = null)
        {
            return new SacramentRequestService(_repository, user ?? TestUsers.SignedIn(), NullLogger<SacramentRequestService>.Instance);
        }

        private static SacramentRequestSaveResult Outcome(SacramentRequestSaveStatus status)
        {
            return new SacramentRequestSaveResult { Result = (int)status };
        }

        private static SacramentRequestDTO Request()
        {
            return new SacramentRequestDTO { EntryId = 3, RequestFor = 1, Reason = "Visa." };
        }

        [Fact]
        public async Task GetRequestsAsync_Page_ReturnsSuccessWithThePage()
        {
            _repository.Page = new PagedResult<SacramentRequestResult> { Items = [new SacramentRequestResult { Id = 2 }], TotalCount = 1 };
            var query = new SacramentRequestQueryDTO { Kind = 1 };

            var result = await Service().GetRequestsAsync(query);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Page, result.ResultData);
            Assert.Same(query, _repository.ReceivedArgument);
        }

        [Fact]
        public async Task GetRequestsAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).GetRequestsAsync(new SacramentRequestQueryDTO());

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task GetRequestsAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetRequestsAsync(new SacramentRequestQueryDTO());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task GetRequestsAsync_NullQuery_Throws()
        {
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().GetRequestsAsync(null!));
        }

        [Fact]
        public async Task GetMyRequestsAsync_Page_ReturnsSuccessWithThePageAndTheCorrectedEntry()
        {
            _repository.MyPage = new PagedResult<MySacramentRequestResult>
            {
                Items = [new MySacramentRequestResult { Id = 4, Status = 2, EntryPlace = "St. Mary", EntryChanged = true }],
                TotalCount = 1
            };
            var query = new SacramentRequestQueryDTO { Status = 2 };

            var result = await Service().GetMyRequestsAsync(query);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            var page = Assert.IsType<PagedResult<MySacramentRequestResult>>(result.ResultData);
            Assert.Same(_repository.MyPage, page);
            Assert.True(Assert.Single(page.Items).EntryChanged);
            Assert.Same(query, _repository.ReceivedArgument);
            Assert.Equal(1, _repository.Calls);
        }

        [Fact]
        public async Task GetMyRequestsAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).GetMyRequestsAsync(new SacramentRequestQueryDTO());

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task GetMyRequestsAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetMyRequestsAsync(new SacramentRequestQueryDTO());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task GetMyRequestsAsync_NullQuery_Throws()
        {
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().GetMyRequestsAsync(null!));
        }

        [Fact]
        public void GetMySacramentRequestsFailed_NamesTheUser()
        {
            Assert.Equal("Error while reading the register requests of user {UserId}", ParishLogMessages.GetMySacramentRequestsFailed);
        }

        [Theory]
        [InlineData(SacramentRequestKind.Baptism)]
        [InlineData(SacramentRequestKind.Funeral)]
        public async Task AddRequestAsync_Sent_ReturnsCreatedWithTheIdAndPassesTheRegister(SacramentRequestKind kind)
        {
            _repository.Outcome = new SacramentRequestSaveResult { Result = 14 };
            var input = Request();

            var result = await Service().AddRequestAsync(kind, input);

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(ParishMessages.SacramentRequestSent, result.StatusMessage);
            Assert.Equal(14, result.ResultData);
            Assert.Equal(kind, _repository.ReceivedKind);
            Assert.Same(input, _repository.ReceivedArgument);
        }

        [Fact]
        public async Task AddRequestAsync_OpenExists_ReturnsConflict()
        {
            _repository.Outcome = Outcome(SacramentRequestSaveStatus.OpenExists);

            var result = await Service().AddRequestAsync(SacramentRequestKind.Matrimony, Request());

            Assert.Equal(ErrorCodes.Conflict, result.StatusCode);
            Assert.Equal(ParishMessages.SacramentRequestOpen, result.StatusMessage);
        }

        [Fact]
        public async Task AddRequestAsync_EntryNotFound_ReturnsNotFound()
        {
            _repository.Outcome = Outcome(SacramentRequestSaveStatus.NotFound);

            var result = await Service().AddRequestAsync(SacramentRequestKind.Eucharist, Request());

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
        }

        [Fact]
        public async Task AddRequestAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).AddRequestAsync(SacramentRequestKind.Baptism, Request());

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task AddRequestAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().AddRequestAsync(SacramentRequestKind.Baptism, Request());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Fact]
        public async Task AddRequestAsync_NullInput_Throws()
        {
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().AddRequestAsync(SacramentRequestKind.Baptism, null!));
        }

        [Fact]
        public async Task ApproveAsync_Done_ReturnsApprovedAndPassesTheDecision()
        {
            var input = new SacramentRequestDecisionDTO { Id = 6, Note = "Collect it on Sunday." };

            var result = await Service().ApproveAsync(input);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ParishMessages.SacramentRequestApproved, result.StatusMessage);
            Assert.Equal(SacramentRequestState.Approved, _repository.ReceivedState);
            Assert.Same(input, _repository.ReceivedArgument);
        }

        [Fact]
        public async Task ApproveAsync_AlreadyDecided_ReturnsConflict()
        {
            _repository.Outcome = Outcome(SacramentRequestSaveStatus.AlreadyDecided);

            var result = await Service().ApproveAsync(new SacramentRequestDecisionDTO { Id = 6 });

            Assert.Equal(ErrorCodes.Conflict, result.StatusCode);
            Assert.Equal(ParishMessages.SacramentRequestDecided, result.StatusMessage);
        }

        [Fact]
        public async Task ApproveAsync_OtherParish_ReturnsNotFound()
        {
            _repository.Outcome = Outcome(SacramentRequestSaveStatus.NotFound);

            var result = await Service().ApproveAsync(new SacramentRequestDecisionDTO { Id = 6 });

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
        }

        [Fact]
        public async Task ApproveAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).ApproveAsync(new SacramentRequestDecisionDTO { Id = 6 });

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task ApproveAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().ApproveAsync(new SacramentRequestDecisionDTO { Id = 6 });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Fact]
        public async Task RejectAsync_Done_ReturnsRejectedAndPassesTheDecision()
        {
            var input = new SacramentRequestRejectDTO { Id = 6, Note = "Not of this parish." };

            var result = await Service().RejectAsync(input);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ParishMessages.SacramentRequestRejected, result.StatusMessage);
            Assert.Equal(SacramentRequestState.Rejected, _repository.ReceivedState);
            Assert.Same(input, _repository.ReceivedArgument);
        }

        [Fact]
        public async Task RejectAsync_AlreadyDecided_ReturnsConflict()
        {
            _repository.Outcome = Outcome(SacramentRequestSaveStatus.AlreadyDecided);

            var result = await Service().RejectAsync(new SacramentRequestRejectDTO { Id = 6, Note = "No." });

            Assert.Equal(ErrorCodes.Conflict, result.StatusCode);
        }

        [Fact]
        public async Task RejectAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).RejectAsync(new SacramentRequestRejectDTO { Id = 6, Note = "No." });

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
        }

        [Fact]
        public async Task RejectAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().RejectAsync(new SacramentRequestRejectDTO { Id = 6, Note = "No." });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }

        [Fact]
        public async Task RejectAsync_NullInput_Throws()
        {
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().RejectAsync(null!));
        }

        [Theory]
        [InlineData(SacramentRequestSaveStatus.AlreadyDecided, ErrorCodes.Conflict, ParishMessages.SacramentRequestDecided)]
        [InlineData(SacramentRequestSaveStatus.OpenExists, ErrorCodes.Conflict, ParishMessages.SacramentRequestOpen)]
        [InlineData(SacramentRequestSaveStatus.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(SacramentRequestSaveStatus.Done, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        [InlineData((SacramentRequestSaveStatus)(-50), ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        public void MapRefusal_EveryOutcome_MapsToItsStatusAndMessage(SacramentRequestSaveStatus status, int code, string message)
        {
            var (statusCode, statusMessage) = SacramentRequestService.MapRefusal(status, ErrorMessages.SaveFailed);

            Assert.Equal(code, statusCode);
            Assert.Equal(message, statusMessage);
        }
    }
}
