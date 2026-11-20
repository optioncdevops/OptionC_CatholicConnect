namespace CatholicConnect.DPCommon.Application.Tests.Services.CongregationRequest
{
    /// <summary>
    /// Tests for <see cref="CongregationRequestService"/>: every outcome of the list, the send and the withdrawal with its exact status code and message, the type
    /// passed through, the refusal of a request without a user or without a diocese, and the exception path.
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
                await service.AddAsync(CongregationType.Men, new CongregationRequestDTO { Name = "Name" }),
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
                await service.AddAsync(CongregationType.Men, new CongregationRequestDTO { Name = "Name" }),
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
            var input = new CongregationRequestDTO { Name = "Sisters of Mercy" };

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
        [InlineData(-50, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        public async Task AddAsync_Refusal_MapsToItsCodeAndMessage(int outcome, int code, string message)
        {
            _repository.Outcome = outcome;

            var result = await Service().AddAsync(CongregationType.Men, new CongregationRequestDTO { Name = "Name" });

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
        public void MapRefusal_Done_IsAnUnexpectedOutcome()
        {
            Assert.Equal((ErrorCodes.InternalServerError, ErrorMessages.SaveFailed), CongregationRequestService.MapRefusal(CongregationRequestOutcome.Done));
        }
    }
}
