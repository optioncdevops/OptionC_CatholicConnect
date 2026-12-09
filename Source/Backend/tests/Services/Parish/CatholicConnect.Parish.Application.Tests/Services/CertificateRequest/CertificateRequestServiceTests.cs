namespace CatholicConnect.Parish.Application.Tests.Services.CertificateRequest
{
    /// <summary>
    /// Tests for <see cref="CertificateRequestService"/>: every read and write outcome with its exact status code and message, the unauthenticated and Member
    /// refusals, and the exception path.
    /// </summary>
    public class CertificateRequestServiceTests
    {
        private readonly FakeCertificateRequestRepository _repository = new();
        private readonly RecordingLogger<CertificateRequestService> _logger = new();

        private CertificateRequestService Service(UserContextData? user = null)
        {
            return new CertificateRequestService(_repository, user ?? TestUsers.SignedIn(), _logger);
        }

        private static UserContextData Member()
        {
            return new UserContextData { UserId = 9, DioceseId = 1, ParishId = 12, RoleId = ParishRoleIds.Member };
        }

        private static CertificateRequestDTO Request()
        {
            return new CertificateRequestDTO { Purpose = "School admission.", Items = [new CertificateRequestItemDTO { Kind = CertificateKind.Baptism, EntryId = 3 }] };
        }

        [Fact]
        public async Task GetEntriesAsync_Data_ReturnsSuccessAndTheData()
        {
            var result = await Service(Member()).GetEntriesAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Entries, result.ResultData);
        }

        [Fact]
        public async Task GetEntriesAsync_NoUser_ReturnsUnAuthorizedWithoutReadingData()
        {
            var result = await Service(TestUsers.Anonymous()).GetEntriesAsync();

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task GetEntriesAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetEntriesAsync();

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Single(_logger.Entries, entry => entry.Level == LogLevel.Error && entry.Template == ParishLogMessages.GetCertificateEntriesFailed);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task GetMyItemsAsync_Data_ReturnsSuccessAndPassesTheQuery()
        {
            var query = new CertificateRequestQueryDTO { Status = CertificateItemState.Approved };

            var result = await Service(Member()).GetMyItemsAsync(query);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Same(_repository.Items, result.ResultData);
            Assert.Equal(nameof(ICertificateRequestRepository.GetMyItemsAsync), _repository.LastMethod);
            Assert.Same(query, _repository.ReceivedArgument);
        }

        [Fact]
        public async Task GetMyItemsAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).GetMyItemsAsync(new CertificateRequestQueryDTO());

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task GetMyItemsAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetMyItemsAsync(new CertificateRequestQueryDTO());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Single(_logger.Entries, entry => entry.Template == ParishLogMessages.GetMyCertificateRequestsFailed);
        }

        [Fact]
        public async Task GetParishItemsAsync_Data_ReturnsSuccessAndPassesTheQuery()
        {
            var query = new CertificateRequestQueryDTO { Status = CertificateItemState.Pending };

            var result = await Service().GetParishItemsAsync(query);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Same(_repository.Items, result.ResultData);
            Assert.Equal(nameof(ICertificateRequestRepository.GetParishItemsAsync), _repository.LastMethod);
            Assert.Same(query, _repository.ReceivedArgument);
        }

        [Fact]
        public async Task GetParishItemsAsync_Member_ReturnsForbiddenWithoutReading()
        {
            var result = await Service(Member()).GetParishItemsAsync(new CertificateRequestQueryDTO());

            Assert.Equal(ErrorCodes.Forbidden, result.StatusCode);
            Assert.Equal(ErrorMessages.Forbidden, result.StatusMessage);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task GetParishItemsAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetParishItemsAsync(new CertificateRequestQueryDTO());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Single(_logger.Entries, entry => entry.Template == ParishLogMessages.GetCertificateApprovalsFailed);
        }

        [Fact]
        public async Task GetHistoryAsync_Rows_ReturnsSuccessAndTheRows()
        {
            var result = await Service().GetHistoryAsync(7);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Same(_repository.History, result.ResultData);
            Assert.Equal(7, _repository.ReceivedArgument);
        }

        [Fact]
        public async Task GetHistoryAsync_NoRows_ReturnsNotFound()
        {
            _repository.History = [];

            var result = await Service().GetHistoryAsync(7);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        [Fact]
        public async Task GetHistoryAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetHistoryAsync(7);

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Single(_logger.Entries, entry => entry.Template == ParishLogMessages.GetCertificateHistoryFailed);
        }

        [Theory]
        [InlineData(CertificateRequestSaveStatus.Done, ErrorCodes.Created, ErrorMessages.SavedSuccessfully)]
        [InlineData(CertificateRequestSaveStatus.NotEligible, ErrorCodes.UnprocessableEntity, ParishMessages.CertificateNotEligible)]
        [InlineData(CertificateRequestSaveStatus.AlreadyOpen, ErrorCodes.Conflict, ParishMessages.CertificateAlreadyRequested)]
        [InlineData(CertificateRequestSaveStatus.NotFound, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        public async Task AddRequestAsync_Outcome_ReturnsTheStatusAndMessage(CertificateRequestSaveStatus status, int code, string message)
        {
            _repository.Outcome = new CertificateRequestSaveResult { Result = (int)status, Id = 5 };
            var input = Request();

            var result = await Service(Member()).AddRequestAsync(input);

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Same(input, _repository.ReceivedArgument);
            Assert.Equal(status == CertificateRequestSaveStatus.Done ? 5 : null, result.ResultData);
        }

        [Fact]
        public async Task AddRequestAsync_UnknownOutcome_ReturnsSaveFailed()
        {
            _repository.Outcome = new CertificateRequestSaveResult { Result = 42 };

            var result = await Service(Member()).AddRequestAsync(Request());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.SaveFailed, result.StatusMessage);
        }

        [Fact]
        public async Task AddRequestAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).AddRequestAsync(Request());

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task AddRequestAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service(Member()).AddRequestAsync(Request());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Single(_logger.Entries, entry => entry.Template == ParishLogMessages.SaveCertificateRequestFailed);
        }

        [Fact]
        public async Task IssueTicketAsync_Done_ReturnsSuccessAndTheTicket()
        {
            var result = await Service(Member()).IssueTicketAsync(new CertificateItemDTO { ItemId = 9 });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Ticket, result.ResultData);
            Assert.Equal(9, _repository.ReceivedArgument);
        }

        [Theory]
        [InlineData(CertificateRequestSaveStatus.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(CertificateRequestSaveStatus.NotApproved, ErrorCodes.UnprocessableEntity, ParishMessages.CertificateNotApproved)]
        [InlineData(CertificateRequestSaveStatus.NotPending, ErrorCodes.InternalServerError, ErrorMessages.InternalServerError)]
        public async Task IssueTicketAsync_Refused_ReturnsTheStatusAndNoTicket(CertificateRequestSaveStatus status, int code, string message)
        {
            _repository.Ticket = new CertificateTicketResult { Result = (int)status };

            var result = await Service(Member()).IssueTicketAsync(new CertificateItemDTO { ItemId = 9 });

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        [Fact]
        public async Task IssueTicketAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service(Member()).IssueTicketAsync(new CertificateItemDTO { ItemId = 9 });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Single(_logger.Entries, entry => entry.Template == ParishLogMessages.IssueCertificateTicketFailed);
        }

        [Theory]
        [InlineData(CertificateRequestSaveStatus.Done, ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully)]
        [InlineData(CertificateRequestSaveStatus.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(CertificateRequestSaveStatus.NotPending, ErrorCodes.Conflict, ParishMessages.CertificateNotPending)]
        [InlineData(CertificateRequestSaveStatus.NotViewed, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        public async Task CancelItemAsync_Outcome_ReturnsTheStatusAndMessage(CertificateRequestSaveStatus status, int code, string message)
        {
            _repository.Outcome = new CertificateRequestSaveResult { Result = (int)status, Id = 9 };

            var result = await Service(Member()).CancelItemAsync(new CertificateItemDTO { ItemId = 9 });

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Equal(9, _repository.ReceivedArgument);
        }

        [Fact]
        public async Task CancelItemAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service(Member()).CancelItemAsync(new CertificateItemDTO { ItemId = 9 });

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Single(_logger.Entries, entry => entry.Template == ParishLogMessages.CancelCertificateRequestFailed);
        }

        [Theory]
        [InlineData(CertificateRequestSaveStatus.Done, ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully)]
        [InlineData(CertificateRequestSaveStatus.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(CertificateRequestSaveStatus.NotPending, ErrorCodes.Conflict, ParishMessages.CertificateNotPending)]
        [InlineData(CertificateRequestSaveStatus.NotAllowed, ErrorCodes.Forbidden, ErrorMessages.Forbidden)]
        [InlineData(CertificateRequestSaveStatus.AlreadyOpen, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        public async Task ApproveItemAsync_Outcome_ReturnsTheStatusAndMessage(CertificateRequestSaveStatus status, int code, string message)
        {
            _repository.Outcome = new CertificateRequestSaveResult { Result = (int)status, Id = 9 };
            var input = new CertificateItemDecisionDTO { ItemId = 9 };

            var result = await Service().ApproveItemAsync(input);

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Same(input, _repository.ReceivedArgument);
        }

        [Theory]
        [InlineData(CertificateRequestSaveStatus.Done, ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully)]
        [InlineData(CertificateRequestSaveStatus.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(CertificateRequestSaveStatus.NotPending, ErrorCodes.Conflict, ParishMessages.CertificateNotPending)]
        [InlineData(CertificateRequestSaveStatus.NotAllowed, ErrorCodes.Forbidden, ErrorMessages.Forbidden)]
        [InlineData(CertificateRequestSaveStatus.NotEligible, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        public async Task RejectItemAsync_Outcome_ReturnsTheStatusAndMessage(CertificateRequestSaveStatus status, int code, string message)
        {
            _repository.Outcome = new CertificateRequestSaveResult { Result = (int)status, Id = 9 };
            var input = new CertificateItemReasonDTO { ItemId = 9, Note = "Under correction." };

            var result = await Service().RejectItemAsync(input);

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Same(input, _repository.ReceivedArgument);
        }

        [Theory]
        [InlineData(CertificateRequestSaveStatus.Done, ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully)]
        [InlineData(CertificateRequestSaveStatus.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(CertificateRequestSaveStatus.NotAllowed, ErrorCodes.Forbidden, ParishMessages.CertificateReissueNotAllowed)]
        [InlineData(CertificateRequestSaveStatus.NotViewed, ErrorCodes.Conflict, ParishMessages.CertificateNotViewed)]
        [InlineData(CertificateRequestSaveStatus.AlreadyOpen, ErrorCodes.Conflict, ParishMessages.CertificateAlreadyRequested)]
        [InlineData(CertificateRequestSaveStatus.NotPending, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        public async Task ReissueItemAsync_Outcome_ReturnsTheStatusAndMessage(CertificateRequestSaveStatus status, int code, string message)
        {
            _repository.Outcome = new CertificateRequestSaveResult { Result = (int)status, Id = 9 };
            var input = new CertificateItemReasonDTO { ItemId = 9, Note = "Lost." };

            var result = await Service().ReissueItemAsync(input);

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Same(input, _repository.ReceivedArgument);
        }

        [Theory]
        [InlineData(CertificateRequestSaveStatus.Done, ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully)]
        [InlineData(CertificateRequestSaveStatus.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(CertificateRequestSaveStatus.NotPending, ErrorCodes.Conflict, ParishMessages.CertificateNotPending)]
        [InlineData(CertificateRequestSaveStatus.NotAllowed, ErrorCodes.Forbidden, ErrorMessages.Forbidden)]
        [InlineData(CertificateRequestSaveStatus.NotReturned, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        public async Task ReturnItemAsync_Outcome_ReturnsTheStatusAndMessage(CertificateRequestSaveStatus status, int code, string message)
        {
            _repository.Outcome = new CertificateRequestSaveResult { Result = (int)status, Id = 9 };
            var input = new CertificateItemReasonDTO { ItemId = 9, Note = "Give the purpose." };

            var result = await Service().ReturnItemAsync(input);

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Same(input, _repository.ReceivedArgument);
        }

        [Theory]
        [InlineData(CertificateRequestSaveStatus.Done, ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully)]
        [InlineData(CertificateRequestSaveStatus.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(CertificateRequestSaveStatus.NotReturned, ErrorCodes.Conflict, ParishMessages.CertificateNotReturned)]
        [InlineData(CertificateRequestSaveStatus.NotPending, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        public async Task ResubmitItemAsync_Outcome_ReturnsTheStatusAndMessage(CertificateRequestSaveStatus status, int code, string message)
        {
            _repository.Outcome = new CertificateRequestSaveResult { Result = (int)status, Id = 9 };
            var input = new CertificateResubmitDTO { ItemId = 9, Purpose = "Visa for Canada." };

            var result = await Service(Member()).ResubmitItemAsync(input);

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Same(input, _repository.ReceivedArgument);
        }

        [Fact]
        public async Task ReturnAndResubmit_NoUserOrThrows_AreRefusedOrLogged()
        {
            var noUser = await Service(TestUsers.Anonymous()).ResubmitItemAsync(new CertificateResubmitDTO { ItemId = 9, Purpose = "Visa." });
            var member = await Service(Member()).ReturnItemAsync(new CertificateItemReasonDTO { ItemId = 9, Note = "x" });
            Assert.Equal(ErrorCodes.UnAuthorized, noUser.StatusCode);
            Assert.Equal(ErrorCodes.Forbidden, member.StatusCode);
            Assert.Equal(0, _repository.Calls);

            _repository.Throws = true;
            var resubmit = await Service(Member()).ResubmitItemAsync(new CertificateResubmitDTO { ItemId = 9, Purpose = "Visa." });
            var giveBack = await Service().ReturnItemAsync(new CertificateItemReasonDTO { ItemId = 9, Note = "x" });

            Assert.All([resubmit, giveBack], result => Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode));
            Assert.Single(_logger.Entries, entry => entry.Template == ParishLogMessages.ResubmitCertificateRequestFailed);
            Assert.Single(_logger.Entries, entry => entry.Template == ParishLogMessages.DecideCertificateRequestFailed);
        }

        [Fact]
        public async Task Decisions_Member_ReturnForbiddenWithoutWriting()
        {
            var approve = await Service(Member()).ApproveItemAsync(new CertificateItemDecisionDTO { ItemId = 9 });
            var reject = await Service(Member()).RejectItemAsync(new CertificateItemReasonDTO { ItemId = 9, Note = "No." });
            var reissue = await Service(Member()).ReissueItemAsync(new CertificateItemReasonDTO { ItemId = 9, Note = "Lost." });

            Assert.All([approve, reject, reissue], result => Assert.Equal(ErrorCodes.Forbidden, result.StatusCode));
            Assert.All([approve, reject, reissue], result => Assert.Equal(ErrorMessages.Forbidden, result.StatusMessage));
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task Decisions_NoUser_ReturnUnAuthorizedWithoutWriting()
        {
            var approve = await Service(TestUsers.Anonymous()).ApproveItemAsync(new CertificateItemDecisionDTO { ItemId = 9 });
            var reject = await Service(TestUsers.Anonymous()).RejectItemAsync(new CertificateItemReasonDTO { ItemId = 9, Note = "No." });
            var reissue = await Service(TestUsers.Anonymous()).ReissueItemAsync(new CertificateItemReasonDTO { ItemId = 9, Note = "Lost." });
            var cancel = await Service(TestUsers.Anonymous()).CancelItemAsync(new CertificateItemDTO { ItemId = 9 });
            var ticket = await Service(TestUsers.Anonymous()).IssueTicketAsync(new CertificateItemDTO { ItemId = 9 });

            Assert.All([approve, reject, reissue, cancel, ticket], result => Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode));
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task Decisions_RepositoryThrows_ReturnInternalServerErrorAndLog()
        {
            _repository.Throws = true;

            var approve = await Service().ApproveItemAsync(new CertificateItemDecisionDTO { ItemId = 9 });
            var reject = await Service().RejectItemAsync(new CertificateItemReasonDTO { ItemId = 9, Note = "No." });
            var reissue = await Service().ReissueItemAsync(new CertificateItemReasonDTO { ItemId = 9, Note = "Lost." });

            Assert.All([approve, reject, reissue], result => Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode));
            Assert.Equal(3, _logger.Entries.Count(entry => entry.Template == ParishLogMessages.DecideCertificateRequestFailed));
        }
    }
}
