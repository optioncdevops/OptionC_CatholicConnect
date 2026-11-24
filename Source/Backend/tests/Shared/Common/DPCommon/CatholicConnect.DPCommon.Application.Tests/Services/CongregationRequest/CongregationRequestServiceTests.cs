namespace CatholicConnect.DPCommon.Application.Tests.Services.CongregationRequest
{
    /// <summary>
    /// Tests for <see cref="CongregationRequestService"/>: every outcome of the list, the send and the withdrawal with its exact status code and message, the type
    /// passed through, the refusal of a request without a user or without a diocese, the Clerical Or Lay check of the type, the exception path, and the parameters
    /// the repository sends for a request (script 484).
    /// </summary>
    public class CongregationRequestServiceTests
    {
        private readonly FakeCongregationRequestRepository _repository = new();

        private CongregationRequestService Service(UserContextData? user = null)
        {
            return new CongregationRequestService(_repository, user ?? TestUsers.SignedIn(), NullLogger<CongregationRequestService>.Instance);
        }

        /// <summary>Gets the users the service must refuse: no user, and a user without a diocese.</summary>
        public static TheoryData<int, int> RefusedUsers { get; } = new() { { 0, 1 }, { 7, 0 } };

        [Fact]
        public async Task GetListAsync_Page_ReturnsSuccessWithThePageAndPassesTheType()
        {
            _repository.Page = new PagedResult<CongregationRequestListResult> { Items = [new CongregationRequestListResult { Id = 3 }], TotalCount = 1 };
            var query = new CongregationRequestQueryDTO { Status = 1 };

            var result = await Service().GetListAsync(CongregationType.Men, query);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Page, result.ResultData);
            Assert.Same(query, _repository.ReceivedArgument);
            Assert.Equal(CongregationType.Men, _repository.ReceivedType);
        }

        [Theory]
        [MemberData(nameof(RefusedUsers))]
        public async Task EveryMethod_NoUserOrNoDiocese_ReturnsUnAuthorizedWithoutReadingData(int userId, int dioceseId)
        {
            var service = Service(new UserContextData { UserId = userId, DioceseId = dioceseId });

            ResultArgs[] results =
            [
                await service.GetListAsync(CongregationType.Men, new CongregationRequestQueryDTO()),
                await service.AddAsync(CongregationType.Men, new CongregationRequestDTO { Name = "Name", CanonicalRight = 1, InstituteForm = 1, IsClerical = true }),
                await service.WithdrawAsync(CongregationType.Men, new CongregationRequestIdDTO { Id = 4 })
            ];

            Assert.All(results, result => Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode));
            Assert.All(results, result => Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage));
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task EveryMethod_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;
            var service = Service();

            ResultArgs[] results =
            [
                await service.GetListAsync(CongregationType.Men, new CongregationRequestQueryDTO()),
                await service.AddAsync(CongregationType.Men, new CongregationRequestDTO { Name = "Name", CanonicalRight = 1, InstituteForm = 1, IsClerical = true }),
                await service.WithdrawAsync(CongregationType.Men, new CongregationRequestIdDTO { Id = 4 })
            ];

            Assert.All(results, result => Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode));
            Assert.All(results, result => Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage));
        }

        [Fact]
        public async Task NullArguments_Throw()
        {
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().GetListAsync(CongregationType.Men, null!));
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().AddAsync(CongregationType.Men, null!));
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().WithdrawAsync(CongregationType.Men, null!));
        }

        [Fact]
        public async Task AddAsync_NewIdentifier_ReturnsCreatedWithRequestSent()
        {
            _repository.Outcome = 17;
            var input = new CongregationRequestDTO { Name = "Sisters of Mercy", CanonicalRight = 2, InstituteForm = 1 };

            var result = await Service().AddAsync(CongregationType.Women, input);

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(DPCommonMessages.RequestSent, result.StatusMessage);
            Assert.Equal("Request Sent Successfully.", result.StatusMessage);
            Assert.Equal(17, result.ResultData);
            Assert.Same(input, _repository.ReceivedArgument);
            Assert.Equal(CongregationType.Women, _repository.ReceivedType);
        }

        [Theory]
        [InlineData(-99, ErrorCodes.Conflict, DPCommonMessages.RequestAlreadyPending)]
        [InlineData(-98, ErrorCodes.Conflict, DPCommonMessages.CongregationAlreadyAdded)]
        [InlineData(-93, ErrorCodes.BadRequest, DPCommonMessages.IsClericalNotForWomen)]
        [InlineData(-50, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        public async Task AddAsync_Refusal_MapsToItsCodeAndMessage(int outcome, int code, string message)
        {
            _repository.Outcome = outcome;

            var result = await Service().AddAsync(CongregationType.Men, new CongregationRequestDTO { Name = "Name", CanonicalRight = 1, InstituteForm = 1, IsClerical = true });

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        [Fact]
        public async Task WithdrawAsync_Done_ReturnsSuccessWithRequestWithdrawn()
        {
            var input = new CongregationRequestIdDTO { Id = 8 };

            var result = await Service().WithdrawAsync(CongregationType.Men, input);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(DPCommonMessages.RequestWithdrawn, result.StatusMessage);
            Assert.Same(input, _repository.ReceivedArgument);
            Assert.Equal(CongregationType.Men, _repository.ReceivedType);
        }

        [Theory]
        [InlineData(0, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(-97, ErrorCodes.Conflict, DPCommonMessages.RequestNotPending)]
        [InlineData(-50, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        public async Task WithdrawAsync_Refusal_MapsToItsCodeAndMessage(int outcome, int code, string message)
        {
            _repository.Outcome = outcome;

            var result = await Service().WithdrawAsync(CongregationType.Women, new CongregationRequestIdDTO { Id = 8 });

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
        }

        [Fact]
        public async Task AddAsync_MenWithoutClericalOrLay_ReturnsBadRequestWithoutCallingTheRepository()
        {
            var result = await Service().AddAsync(CongregationType.Men, new CongregationRequestDTO { Name = "Name", CanonicalRight = 1, InstituteForm = 1 });

            Assert.Equal(ErrorCodes.BadRequest, result.StatusCode);
            Assert.Equal(DPCommonMessages.IsClericalRequired, result.StatusMessage);
            Assert.Equal("Clerical Or Lay Is Required For A Men's Congregation.", result.StatusMessage);
            Assert.Equal(0, _repository.Calls);
        }

        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public async Task AddAsync_WomenWithClericalOrLay_ReturnsBadRequestWithoutCallingTheRepository(bool isClerical)
        {
            var result = await Service().AddAsync(CongregationType.Women, new CongregationRequestDTO { Name = "Name", CanonicalRight = 1, InstituteForm = 1, IsClerical = isClerical });

            Assert.Equal(ErrorCodes.BadRequest, result.StatusCode);
            Assert.Equal(DPCommonMessages.IsClericalNotForWomen, result.StatusMessage);
            Assert.Equal("Clerical Or Lay Applies Only To A Men's Congregation.", result.StatusMessage);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task AddAsync_DiocesanMenRequest_PassesTheStatedValuesToTheRepository()
        {
            _repository.Outcome = 21;
            var input = new CongregationRequestDTO { Name = "Brothers of the Diocese", CanonicalRight = (byte)CongregationCanonicalRight.Diocesan, InstituteForm = (byte)CongregationInstituteForm.SocietyOfApostolicLife, IsClerical = false };

            var result = await Service().AddAsync(CongregationType.Men, input);

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            var received = Assert.IsType<CongregationRequestDTO>(_repository.ReceivedArgument);
            Assert.Equal((byte)CongregationCanonicalRight.Diocesan, received.CanonicalRight);
            Assert.Equal((byte)CongregationInstituteForm.SocietyOfApostolicLife, received.InstituteForm);
            Assert.False(received.IsClerical);
        }

        [Fact]
        public async Task Repository_Add_SendsTheStatedRightFormAndClericalOrLay()
        {
            var handler = new RecordingDapperHandler();
            var input = new CongregationRequestDTO { Name = "Brothers of the Diocese", CanonicalRight = (byte)CongregationCanonicalRight.Diocesan, InstituteForm = (byte)CongregationInstituteForm.ReligiousInstitute, IsClerical = true };

            await new CongregationRequestRepository(handler, TestUsers.SignedIn()).AddAsync(CongregationType.Men, input);

            var call = Assert.Single(handler.Calls);
            Assert.Equal(StoredProcedure.CongregationRequestManage, call.Sql);
            Assert.Equal(CommandType.StoredProcedure, call.CommandType);
            Assert.Equal((int)DefaultNumber.One, call.Parameters.Get<int>(Params.Common.ActionId));
            Assert.Equal(1, call.Parameters.Get<int>(Params.Common.DioceseId));
            Assert.Equal((byte)CongregationType.Men, call.Parameters.Get<byte>(Params.Common.CongregationType));
            Assert.Equal((byte)CongregationCanonicalRight.Diocesan, call.Parameters.Get<byte>(Params.CongregationRequest.CanonicalRight));
            Assert.Equal((byte)CongregationInstituteForm.ReligiousInstitute, call.Parameters.Get<byte>(Params.CongregationRequest.InstituteForm));
            Assert.True(call.Parameters.Get<bool?>(Params.CongregationRequest.IsClerical));
            Assert.Equal(7, call.Parameters.Get<int>(Params.Common.CreatedBy));
        }

        [Fact]
        public async Task Repository_AddWomen_SendsNullClericalOrLay()
        {
            var handler = new RecordingDapperHandler();
            var input = new CongregationRequestDTO { Name = "Sisters of the Diocese", CanonicalRight = (byte)CongregationCanonicalRight.Pontifical, InstituteForm = (byte)CongregationInstituteForm.ReligiousInstitute };

            await new CongregationRequestRepository(handler, TestUsers.SignedIn()).AddAsync(CongregationType.Women, input);

            var call = Assert.Single(handler.Calls);
            Assert.Equal((byte)CongregationType.Women, call.Parameters.Get<byte>(Params.Common.CongregationType));
            Assert.Null(call.Parameters.Get<bool?>(Params.CongregationRequest.IsClerical));
        }

        [Fact]
        public void MapRefusal_Done_IsAnUnexpectedOutcome()
        {
            Assert.Equal((ErrorCodes.InternalServerError, ErrorMessages.SaveFailed), CongregationRequestService.MapRefusal(CongregationRequestOutcome.Done));
        }
    }
}
