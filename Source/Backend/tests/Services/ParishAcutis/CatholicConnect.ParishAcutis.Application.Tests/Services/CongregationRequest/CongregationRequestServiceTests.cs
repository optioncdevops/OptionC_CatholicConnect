namespace CatholicConnect.ParishAcutis.Application.Tests.Services.CongregationRequest
{
    /// <summary>
    /// Tests for <see cref="CongregationRequestService"/>: every outcome of the list, read, approve and reject operations with its exact status code and message, and
    /// the exception path (phase RC0 cases T10 to T12).
    /// </summary>
    public class CongregationRequestServiceTests
    {
        private readonly FakeCongregationRequestRepository _repository = new();

        private CongregationRequestService Service(UserContextData? user = null)
        {
            return new CongregationRequestService(_repository, user ?? TestUsers.SignedIn(), NullLogger<CongregationRequestService>.Instance);
        }

        [Fact]
        public async Task GetRequestListAsync_Page_ReturnsSuccessWithThePage()
        {
            var query = new CongregationRequestQueryDTO { Status = 1 };

            var result = await Service().GetRequestListAsync(query);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Page, result.ResultData);
            Assert.Same(query, _repository.Received);
        }

        [Fact]
        public async Task GetRequestListAsync_NoUserOrThrows_ReturnsUnAuthorizedOrInternalServerError()
        {
            Assert.Equal(ErrorCodes.UnAuthorized, (await Service(TestUsers.Anonymous()).GetRequestListAsync(new CongregationRequestQueryDTO())).StatusCode);
            Assert.Equal(0, _repository.Calls);
            _repository.Throws = true;
            Assert.Equal(ErrorCodes.InternalServerError, (await Service().GetRequestListAsync(new CongregationRequestQueryDTO())).StatusCode);
        }

        [Fact]
        public async Task GetRequestByIdAsync_FoundOrNot_ReturnsSuccessOrNotFound()
        {
            var missing = await Service().GetRequestByIdAsync(9);
            _repository.Detail = new CongregationRequestDetailResult { Request = new CongregationRequestResult { Id = 9 }, SimilarCongregations = [new CongregationSimilarResult { Id = 3 }] };
            var found = await Service().GetRequestByIdAsync(9);

            Assert.Equal(ErrorCodes.NotFound, missing.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, missing.StatusMessage);
            Assert.Equal(ErrorCodes.Success, found.StatusCode);
            Assert.Same(_repository.Detail, found.ResultData);
        }

        [Fact]
        public async Task GetRequestByIdAsync_StatedRightFormAndClerical_AreReturnedAsTheProcedureGaveThem()
        {
            _repository.Detail = new CongregationRequestDetailResult { Request = new CongregationRequestResult { Id = 9, CongregationType = 1, CanonicalRight = 2, InstituteForm = 2, IsClerical = false } };

            var result = await Service().GetRequestByIdAsync(9);

            var detail = Assert.IsType<CongregationRequestDetailResult>(result.ResultData);
            Assert.Equal((byte)CongregationCanonicalRight.Diocesan, detail.Request.CanonicalRight);
            Assert.Equal((byte)CongregationInstituteForm.SocietyOfApostolicLife, detail.Request.InstituteForm);
            Assert.False(detail.Request.IsClerical);
        }

        [Fact]
        public async Task GetRequestListAsync_RequestWithoutStatedValues_KeepsThemNull()
        {
            _repository.Page = new PagedResult<CongregationRequestListResult> { Items = [new CongregationRequestListResult { Id = 4 }], TotalCount = 1 };

            var result = await Service().GetRequestListAsync(new CongregationRequestQueryDTO());

            var row = Assert.Single(Assert.IsType<PagedResult<CongregationRequestListResult>>(result.ResultData).Items);
            Assert.Null(row.CanonicalRight);
            Assert.Null(row.InstituteForm);
            Assert.Null(row.IsClerical);
        }

        [Fact]
        public async Task GetRequestByIdAsync_NoUserOrThrows_ReturnsUnAuthorizedOrInternalServerError()
        {
            Assert.Equal(ErrorCodes.UnAuthorized, (await Service(TestUsers.Anonymous()).GetRequestByIdAsync(9)).StatusCode);
            _repository.Throws = true;
            Assert.Equal(ErrorCodes.InternalServerError, (await Service().GetRequestByIdAsync(9)).StatusCode);
        }

        [Fact]
        public async Task ApproveRequestAsync_Approved_ReturnsSuccessWithTheCongregationAndPresence()
        {
            var input = new CongregationRequestApproveDTO { Id = 9 };

            var result = await Service().ApproveRequestAsync(input);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ParishAcutisMessages.RequestApproved, result.StatusMessage);
            var approval = Assert.IsType<CongregationRequestApproveResult>(result.ResultData);
            Assert.Equal(3, approval.CongregationId);
            Assert.Equal(4, approval.PresenceId);
            Assert.Same(input, _repository.Received);
        }

        [Theory]
        [InlineData((int)CongregationRequestSaveStatus.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData((int)CongregationRequestSaveStatus.NotPending, ErrorCodes.Conflict, ParishAcutisMessages.RequestNotPending)]
        [InlineData((int)CongregationRequestSaveStatus.NameExists, ErrorCodes.Conflict, ParishAcutisMessages.RequestNameExists)]
        [InlineData((int)CongregationRequestSaveStatus.TypeMismatch, ErrorCodes.UnprocessableEntity, ParishAcutisMessages.RequestTypeMismatch)]
        [InlineData((int)CongregationRequestSaveStatus.CongregationNotValid, ErrorCodes.UnprocessableEntity, ParishAcutisMessages.RequestCongregationNotValid)]
        [InlineData((int)CongregationRequestSaveStatus.NoteRequired, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        public async Task ApproveRequestAsync_Refused_ReturnsTheMatchingCodeAndMessageWithoutData(int outcome, int code, string message)
        {
            _repository.Approval = new CongregationRequestApproveResult { Result = outcome };

            var result = await Service().ApproveRequestAsync(new CongregationRequestApproveDTO { Id = 9, CongregationId = 3 });

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        [Fact]
        public async Task ApproveRequestAsync_NoUserOrThrows_ReturnsUnAuthorizedOrInternalServerError()
        {
            Assert.Equal(ErrorCodes.UnAuthorized, (await Service(TestUsers.Anonymous()).ApproveRequestAsync(new CongregationRequestApproveDTO())).StatusCode);
            Assert.Equal(0, _repository.Calls);
            _repository.Throws = true;
            var result = await Service().ApproveRequestAsync(new CongregationRequestApproveDTO());
            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Theory]
        [InlineData((int)CongregationRequestSaveStatus.Done, ErrorCodes.Success, ParishAcutisMessages.RequestRejected)]
        [InlineData((int)CongregationRequestSaveStatus.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData((int)CongregationRequestSaveStatus.NotPending, ErrorCodes.Conflict, ParishAcutisMessages.RequestNotPending)]
        [InlineData((int)CongregationRequestSaveStatus.NoteRequired, ErrorCodes.UnprocessableEntity, ParishAcutisMessages.ReviewNoteRequired)]
        [InlineData((int)CongregationRequestSaveStatus.TypeMismatch, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        public async Task RejectRequestAsync_Outcome_ReturnsTheMatchingCodeAndMessage(int outcome, int code, string message)
        {
            _repository.Rejection = outcome;

            var result = await Service().RejectRequestAsync(new CongregationRequestRejectDTO { Id = 9, ReviewNote = "No." });

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
        }

        [Fact]
        public async Task RejectRequestAsync_NoUserOrThrows_ReturnsUnAuthorizedOrInternalServerError()
        {
            Assert.Equal(ErrorCodes.UnAuthorized, (await Service(TestUsers.Anonymous()).RejectRequestAsync(new CongregationRequestRejectDTO())).StatusCode);
            _repository.Throws = true;
            Assert.Equal(ErrorCodes.InternalServerError, (await Service().RejectRequestAsync(new CongregationRequestRejectDTO())).StatusCode);
        }

        [Fact]
        public async Task Methods_NullInput_ThrowArgumentNullException()
        {
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().GetRequestListAsync(null!));
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().ApproveRequestAsync(null!));
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().RejectRequestAsync(null!));
        }
    }
}
