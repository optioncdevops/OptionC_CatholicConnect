namespace CatholicConnect.Parish.Application.Tests.Services.FamilyTransfer
{
    /// <summary>
    /// Tests for <see cref="FamilyTransferRequestService"/>: every read and write outcome with its exact status code and message, the unauthenticated and Member
    /// refusals, and the exception path.
    /// </summary>
    public class FamilyTransferRequestServiceTests
    {
        private readonly FakeFamilyTransferRequestRepository _repository = new();
        private readonly RecordingLogger<FamilyTransferRequestService> _logger = new();

        private FamilyTransferRequestService Service(UserContextData? user = null)
        {
            return new FamilyTransferRequestService(_repository, user ?? TestUsers.SignedIn(), _logger);
        }

        private static UserContextData Member()
        {
            return new UserContextData { UserId = 9, DioceseId = 1, ParishId = 12, RoleId = ParishRoleIds.Member };
        }

        [Fact]
        public async Task GetRequestsAsync_Staff_ReturnsSuccessAndPassesTheQuery()
        {
            var query = new FamilyTransferQueryDTO { Box = FamilyTransferBox.Incoming };

            var result = await Service().GetRequestsAsync(query);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Requests, result.ResultData);
            Assert.Same(query, _repository.ReceivedArgument);
        }

        [Fact]
        public async Task ParishReads_Member_ReturnForbiddenWithoutReading()
        {
            var list = await Service(Member()).GetRequestsAsync(new FamilyTransferQueryDTO());
            var history = await Service(Member()).GetFamilyHistoryAsync(3);

            Assert.All([list, history], result => Assert.Equal(ErrorCodes.Forbidden, result.StatusCode));
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task Reads_NoUser_ReturnUnAuthorized()
        {
            var a = await Service(TestUsers.Anonymous()).GetRequestsAsync(new FamilyTransferQueryDTO());
            var b = await Service(TestUsers.Anonymous()).GetRequestAsync(1);
            var c = await Service(TestUsers.Anonymous()).GetMyRequestsAsync();
            var d = await Service(TestUsers.Anonymous()).GetDestinationsAsync(new FamilyTransferDestinationQueryDTO());
            var e = await Service(TestUsers.Anonymous()).GetFamilyHistoryAsync(3);

            Assert.All([a, b, c, d, e], result => Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode));
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task GetRequestAsync_Found_ReturnsTheDetails()
        {
            _repository.Detail = new FamilyTransferDetailResult();

            var result = await Service(Member()).GetRequestAsync(7);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Same(_repository.Detail, result.ResultData);
            Assert.Equal(7, _repository.ReceivedArgument);
        }

        [Fact]
        public async Task GetRequestAsync_Missing_ReturnsNotFound()
        {
            var result = await Service().GetRequestAsync(7);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
        }

        [Fact]
        public async Task MemberReads_ReturnTheData()
        {
            var mine = await Service(Member()).GetMyRequestsAsync();
            var destinations = await Service(Member()).GetDestinationsAsync(new FamilyTransferDestinationQueryDTO());

            Assert.Same(_repository.MyRequests, mine.ResultData);
            Assert.Same(_repository.Destinations, destinations.ResultData);
        }

        [Fact]
        public async Task GetFamilyHistoryAsync_Staff_ReturnsTheMovements()
        {
            var result = await Service().GetFamilyHistoryAsync(3);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Same(_repository.History, result.ResultData);
            Assert.Equal(3, _repository.ReceivedArgument);
        }

        [Fact]
        public async Task Reads_RepositoryThrows_ReturnInternalServerErrorAndLog()
        {
            _repository.Throws = true;

            var a = await Service().GetRequestsAsync(new FamilyTransferQueryDTO());
            var b = await Service().GetRequestAsync(1);
            var c = await Service(Member()).GetMyRequestsAsync();
            var d = await Service().GetDestinationsAsync(new FamilyTransferDestinationQueryDTO());
            var e = await Service().GetFamilyHistoryAsync(3);

            Assert.All([a, b, c, d, e], result => Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode));
            Assert.Equal(5, _logger.Entries.Count(entry => entry.Level == LogLevel.Error));
        }

        [Theory]
        [InlineData(FamilyTransferSaveStatus.Done, ErrorCodes.Created, ErrorMessages.SavedSuccessfully)]
        [InlineData(FamilyTransferSaveStatus.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(FamilyTransferSaveStatus.DestinationInvalid, ErrorCodes.UnprocessableEntity, ParishMessages.FamilyTransferDestinationInvalid)]
        [InlineData(FamilyTransferSaveStatus.SameParish, ErrorCodes.UnprocessableEntity, ParishMessages.FamilyTransferSameParish)]
        [InlineData(FamilyTransferSaveStatus.AlreadyActive, ErrorCodes.Conflict, ParishMessages.FamilyTransferAlreadyActive)]
        [InlineData(FamilyTransferSaveStatus.NotAllowed, ErrorCodes.Forbidden, ErrorMessages.Forbidden)]
        [InlineData(FamilyTransferSaveStatus.NotInState, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        public async Task AddRequestAsync_Outcome_ReturnsTheStatusAndMessage(FamilyTransferSaveStatus status, int code, string message)
        {
            _repository.Outcome = new FamilyTransferSaveResult { Result = (int)status, Id = 5 };
            var input = new FamilyTransferRequestDTO { FamilyId = 3, ToParishId = 9, Reason = "Work." };

            var result = await Service().AddRequestAsync(input);

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Same(input, _repository.ReceivedArgument);
            Assert.Equal(status == FamilyTransferSaveStatus.Done ? 5 : null, result.ResultData);
        }

        [Fact]
        public async Task AddRequestAsync_Member_ReturnsForbiddenWithoutWriting()
        {
            var result = await Service(Member()).AddRequestAsync(new FamilyTransferRequestDTO());

            Assert.Equal(ErrorCodes.Forbidden, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        [Theory]
        [InlineData(FamilyTransferSaveStatus.Done, ErrorCodes.Created, ErrorMessages.SavedSuccessfully)]
        [InlineData(FamilyTransferSaveStatus.NotAllowed, ErrorCodes.Forbidden, ParishMessages.FamilyTransferNotHead)]
        [InlineData(FamilyTransferSaveStatus.AlreadyActive, ErrorCodes.Conflict, ParishMessages.FamilyTransferAlreadyActive)]
        [InlineData(FamilyTransferSaveStatus.SameParish, ErrorCodes.UnprocessableEntity, ParishMessages.FamilyTransferSameParish)]
        public async Task AddMyRequestAsync_Outcome_ReturnsTheStatusAndMessage(FamilyTransferSaveStatus status, int code, string message)
        {
            _repository.Outcome = new FamilyTransferSaveResult { Result = (int)status, Id = 5 };
            var input = new MyFamilyTransferRequestDTO { ToParishId = 9, Reason = "Work." };

            var result = await Service(Member()).AddMyRequestAsync(input);

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Same(input, _repository.ReceivedArgument);
        }

        [Theory]
        [InlineData(FamilyTransferSaveStatus.Done, ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully)]
        [InlineData(FamilyTransferSaveStatus.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(FamilyTransferSaveStatus.NotInState, ErrorCodes.Conflict, ParishMessages.FamilyTransferNotInState)]
        [InlineData(FamilyTransferSaveStatus.DestinationInvalid, ErrorCodes.UnprocessableEntity, ParishMessages.FamilyTransferDestinationInvalid)]
        [InlineData(FamilyTransferSaveStatus.AlreadyActive, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        public async Task UpdateRequestAsync_Outcome_ReturnsTheStatusAndMessage(FamilyTransferSaveStatus status, int code, string message)
        {
            _repository.Outcome = new FamilyTransferSaveResult { Result = (int)status, Id = 5 };

            var result = await Service(Member()).UpdateRequestAsync(new FamilyTransferUpdateDTO { Id = 5, ToParishId = 9, Reason = "Work." });

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
        }

        [Theory]
        [InlineData(FamilyTransferSaveStatus.Done, ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully)]
        [InlineData(FamilyTransferSaveStatus.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(FamilyTransferSaveStatus.NotInState, ErrorCodes.Conflict, ParishMessages.FamilyTransferNotInState)]
        public async Task CancelRequestAsync_Outcome_ReturnsTheStatusAndMessage(FamilyTransferSaveStatus status, int code, string message)
        {
            _repository.Outcome = new FamilyTransferSaveResult { Result = (int)status, Id = 5 };

            var result = await Service(Member()).CancelRequestAsync(new FamilyTransferItemDTO { Id = 5 });

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Equal(5, _repository.ReceivedArgument);
        }

        [Theory]
        [InlineData(FamilyTransferSaveStatus.Done, ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully)]
        [InlineData(FamilyTransferSaveStatus.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(FamilyTransferSaveStatus.NotAllowed, ErrorCodes.Forbidden, ErrorMessages.Forbidden)]
        [InlineData(FamilyTransferSaveStatus.NotInState, ErrorCodes.Conflict, ParishMessages.FamilyTransferNotInState)]
        [InlineData(FamilyTransferSaveStatus.FamilyCodeExists, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        public async Task ApproveReturnReject_Outcome_ReturnTheStatusAndMessage(FamilyTransferSaveStatus status, int code, string message)
        {
            _repository.Outcome = new FamilyTransferSaveResult { Result = (int)status, Id = 5 };

            var approve = await Service().ApproveRequestAsync(new FamilyTransferDecisionDTO { Id = 5 });
            var giveBack = await Service().ReturnRequestAsync(new FamilyTransferReasonDTO { Id = 5, Note = "Fix it." });
            var reject = await Service().RejectRequestAsync(new FamilyTransferReasonDTO { Id = 5, Note = "No." });

            Assert.All([approve, giveBack, reject], result => Assert.Equal(code, result.StatusCode));
            Assert.All([approve, giveBack, reject], result => Assert.Equal(message, result.StatusMessage));
        }

        [Theory]
        [InlineData(FamilyTransferSaveStatus.Done, ErrorCodes.Success, ParishMessages.TransferredSuccessfully)]
        [InlineData(FamilyTransferSaveStatus.FamilyCodeExists, ErrorCodes.Conflict, ParishMessages.TransferCodeExists)]
        [InlineData(FamilyTransferSaveStatus.MemberCodeExists, ErrorCodes.Conflict, ParishMessages.TransferMemberCodeExists)]
        [InlineData(FamilyTransferSaveStatus.StaffAccountLinked, ErrorCodes.Conflict, ParishMessages.FamilyTransferStaffAccount)]
        [InlineData(FamilyTransferSaveStatus.NotInState, ErrorCodes.Conflict, ParishMessages.FamilyTransferNotInState)]
        [InlineData(FamilyTransferSaveStatus.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(FamilyTransferSaveStatus.SameParish, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        public async Task AcceptRequestAsync_Outcome_ReturnsTheStatusAndMessage(FamilyTransferSaveStatus status, int code, string message)
        {
            _repository.Outcome = new FamilyTransferSaveResult { Result = (int)status, Id = 5 };
            var input = new FamilyTransferDecisionDTO { Id = 5, Note = "Welcome." };

            var result = await Service().AcceptRequestAsync(input);

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Same(input, _repository.ReceivedArgument);
        }

        [Fact]
        public async Task Decisions_Member_ReturnForbiddenWithoutWriting()
        {
            var a = await Service(Member()).ApproveRequestAsync(new FamilyTransferDecisionDTO { Id = 5 });
            var b = await Service(Member()).ReturnRequestAsync(new FamilyTransferReasonDTO { Id = 5, Note = "x" });
            var c = await Service(Member()).RejectRequestAsync(new FamilyTransferReasonDTO { Id = 5, Note = "x" });
            var d = await Service(Member()).AcceptRequestAsync(new FamilyTransferDecisionDTO { Id = 5 });

            Assert.All([a, b, c, d], result => Assert.Equal(ErrorCodes.Forbidden, result.StatusCode));
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task Writes_NoUser_ReturnUnAuthorized()
        {
            var a = await Service(TestUsers.Anonymous()).AddMyRequestAsync(new MyFamilyTransferRequestDTO());
            var b = await Service(TestUsers.Anonymous()).UpdateRequestAsync(new FamilyTransferUpdateDTO());
            var c = await Service(TestUsers.Anonymous()).CancelRequestAsync(new FamilyTransferItemDTO());
            var d = await Service(TestUsers.Anonymous()).AcceptRequestAsync(new FamilyTransferDecisionDTO());

            Assert.All([a, b, c, d], result => Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode));
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task Writes_RepositoryThrows_ReturnInternalServerErrorAndLog()
        {
            _repository.Throws = true;

            var a = await Service().AddRequestAsync(new FamilyTransferRequestDTO());
            var b = await Service(Member()).AddMyRequestAsync(new MyFamilyTransferRequestDTO());
            var c = await Service().UpdateRequestAsync(new FamilyTransferUpdateDTO());
            var d = await Service().CancelRequestAsync(new FamilyTransferItemDTO());
            var e = await Service().AcceptRequestAsync(new FamilyTransferDecisionDTO());

            Assert.All([a, b, c, d, e], result => Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode));
            Assert.Equal(2, _logger.Entries.Count(entry => entry.Template == ParishLogMessages.SaveFamilyTransferFailed));
            Assert.Single(_logger.Entries, entry => entry.Template == ParishLogMessages.DecideFamilyTransferFailed);
        }
    }
}
