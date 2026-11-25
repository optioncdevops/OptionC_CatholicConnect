namespace CatholicConnect.DPCommon.Application.Tests.Services.CongregationPresence
{
    /// <summary>
    /// Tests for <see cref="CongregationPresenceService"/>: every outcome of the list, the master search, the province options, the add and the delete with its
    /// exact status code and message, the type passed through, the refusal of a request without a user or without a diocese, and the exception path.
    /// </summary>
    public class CongregationPresenceServiceTests
    {
        private readonly FakeCongregationPresenceRepository _repository = new();

        private CongregationPresenceService Service(UserContextData? user = null)
        {
            return new CongregationPresenceService(_repository, user ?? TestUsers.SignedIn(), NullLogger<CongregationPresenceService>.Instance);
        }

        /// <summary>Gets the users the service must refuse: no user, and a user without a diocese.</summary>
        public static TheoryData<int, int> RefusedUsers { get; } = new() { { 0, 1 }, { 7, 0 } };

        [Fact]
        public async Task GetListAsync_Page_ReturnsSuccessWithThePageAndPassesTheType()
        {
            _repository.Page = new PagedResult<CongregationPresenceListResult> { Items = [new CongregationPresenceListResult { Id = 3 }], TotalCount = 1 };
            var query = new CongregationPresenceQueryDTO { Status = 1 };

            var result = await Service().GetListAsync(CongregationType.Women, query);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Page, result.ResultData);
            Assert.Same(query, _repository.ReceivedArgument);
            Assert.Equal(CongregationType.Women, _repository.ReceivedType);
        }

        [Theory]
        [MemberData(nameof(RefusedUsers))]
        public async Task EveryMethod_NoUserOrNoDiocese_ReturnsUnAuthorizedWithoutReadingData(int userId, int dioceseId)
        {
            var service = Service(new UserContextData { UserId = userId, DioceseId = dioceseId });

            ResultArgs[] results =
            [
                await service.GetListAsync(CongregationType.Men, new CongregationPresenceQueryDTO()),
                await service.GetMasterOptionsAsync(CongregationType.Men, new CongregationMasterQueryDTO()),
                await service.GetProvinceOptionsAsync(CongregationType.Men, 4),
                await service.AddAsync(CongregationType.Men, new CongregationPresenceDTO { CongregationId = 4 }),
                await service.DeleteAsync(CongregationType.Men, 4),
                await service.GetByIdAsync(CongregationType.Men, 4),
                await service.GetOptionsAsync(CongregationType.Men),
                await service.UpdateAsync(CongregationType.Men, new CongregationPresenceUpdateDTO { Id = 4 })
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
                await service.GetListAsync(CongregationType.Men, new CongregationPresenceQueryDTO()),
                await service.GetMasterOptionsAsync(CongregationType.Men, new CongregationMasterQueryDTO()),
                await service.GetProvinceOptionsAsync(CongregationType.Men, 4),
                await service.AddAsync(CongregationType.Men, new CongregationPresenceDTO { CongregationId = 4 }),
                await service.DeleteAsync(CongregationType.Men, 4),
                await service.GetByIdAsync(CongregationType.Men, 4),
                await service.GetOptionsAsync(CongregationType.Men),
                await service.UpdateAsync(CongregationType.Men, new CongregationPresenceUpdateDTO { Id = 4 })
            ];

            Assert.All(results, result => Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode));
            Assert.All(results, result => Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage));
        }

        [Fact]
        public async Task NullArguments_Throw()
        {
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().GetListAsync(CongregationType.Men, null!));
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().GetMasterOptionsAsync(CongregationType.Men, null!));
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().AddAsync(CongregationType.Men, null!));
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().UpdateAsync(CongregationType.Men, null!));
        }

        [Fact]
        public async Task GetMasterOptionsAsync_Masters_ReturnsSuccessWithTheListAndPassesTheTypeAndSearch()
        {
            _repository.Masters = [new CongregationMasterOptionResult { Id = 5, Name = "Society of Jesus", Abbreviation = "SJ" }];
            var query = new CongregationMasterQueryDTO { Search = "Soc" };

            var result = await Service().GetMasterOptionsAsync(CongregationType.Men, query);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Masters, result.ResultData);
            Assert.Same(query, _repository.ReceivedArgument);
            Assert.Equal(CongregationType.Men, _repository.ReceivedType);
        }

        [Fact]
        public async Task GetProvinceOptionsAsync_Provinces_ReturnsSuccessAndPassesTheCongregation()
        {
            _repository.Provinces = [new CongregationProvinceOptionResult { Id = 2, Name = "East" }];

            var result = await Service().GetProvinceOptionsAsync(CongregationType.Women, 9);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Same(_repository.Provinces, result.ResultData);
            Assert.Equal(9, _repository.ReceivedArgument);
            Assert.Equal(CongregationType.Women, _repository.ReceivedType);
        }

        [Fact]
        public async Task AddAsync_NewIdentifier_ReturnsCreatedWithTheIdentifier()
        {
            _repository.Outcome = 41;
            var input = new CongregationPresenceDTO { CongregationId = 4, ProvinceId = 2 };

            var result = await Service().AddAsync(CongregationType.Men, input);

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(ErrorMessages.SavedSuccessfully, result.StatusMessage);
            Assert.Equal(41, result.ResultData);
            Assert.Same(input, _repository.ReceivedArgument);
            Assert.Equal(CongregationType.Men, _repository.ReceivedType);
        }

        [Theory]
        [InlineData(-99, ErrorCodes.Conflict, DPCommonMessages.CongregationAlreadyAdded)]
        [InlineData(-5, ErrorCodes.UnprocessableEntity, DPCommonMessages.CongregationNotAvailable)]
        [InlineData(-6, ErrorCodes.UnprocessableEntity, DPCommonMessages.CongregationProvinceInvalid)]
        [InlineData(0, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(-7, ErrorCodes.BadRequest, DPCommonMessages.WithdrawnOnRequired)]
        [InlineData(-4, ErrorCodes.Conflict, DPCommonMessages.CongregationInUse)]
        [InlineData(-50, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        public async Task AddAsync_Refusal_MapsToItsCodeAndMessage(int outcome, int code, string message)
        {
            _repository.Outcome = outcome;

            var result = await Service().AddAsync(CongregationType.Women, new CongregationPresenceDTO { CongregationId = 4 });

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        [Fact]
        public async Task DeleteAsync_Done_ReturnsDeletedAndPassesTheTypeAndIdentifier()
        {
            var result = await Service().DeleteAsync(CongregationType.Women, 12);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DeleteSuccess, result.StatusMessage);
            Assert.Equal(12, _repository.ReceivedArgument);
            Assert.Equal(CongregationType.Women, _repository.ReceivedType);
        }

        [Fact]
        public async Task DeleteAsync_OtherDioceseOrType_ReturnsNotFound()
        {
            _repository.Outcome = 0;

            var result = await Service().DeleteAsync(CongregationType.Men, 12);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
        }

        [Fact]
        public async Task GetByIdAsync_Found_ReturnsThePresenceAndPassesTheType()
        {
            _repository.Detail = new CongregationPresenceDetailResult { Id = 12, CongregationName = "Society of Jesus", HouseCount = 2 };

            var result = await Service().GetByIdAsync(CongregationType.Men, 12);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Detail, result.ResultData);
            Assert.Equal(12, _repository.ReceivedArgument);
            Assert.Equal(CongregationType.Men, _repository.ReceivedType);
        }

        [Fact]
        public async Task GetByIdAsync_OtherDioceseOrType_ReturnsNotFound()
        {
            var result = await Service().GetByIdAsync(CongregationType.Women, 12);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
        }

        [Fact]
        public async Task GetOptionsAsync_ReturnsThePresences()
        {
            _repository.Options = [new CongregationPresenceOptionResult { Id = 12, CongregationName = "Society of Jesus" }];

            var result = await Service().GetOptionsAsync(CongregationType.Women);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Same(_repository.Options, result.ResultData);
            Assert.Equal(CongregationType.Women, _repository.ReceivedType);
        }

        [Theory]
        [InlineData(1, ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully)]
        [InlineData(0, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(-6, ErrorCodes.UnprocessableEntity, DPCommonMessages.CongregationProvinceInvalid)]
        [InlineData(-7, ErrorCodes.BadRequest, DPCommonMessages.WithdrawnOnRequired)]
        public async Task UpdateAsync_Outcome_MapsToItsCodeAndMessage(int outcome, int code, string message)
        {
            _repository.Outcome = outcome;
            var input = new CongregationPresenceUpdateDTO { Id = 12, Status = 1 };

            var result = await Service().UpdateAsync(CongregationType.Men, input);

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Same(input, _repository.ReceivedArgument);
        }

        [Fact]
        public async Task DeleteAsync_InUse_ReturnsConflict()
        {
            _repository.Outcome = -4;

            var result = await Service().DeleteAsync(CongregationType.Men, 12);

            Assert.Equal(ErrorCodes.Conflict, result.StatusCode);
            Assert.Equal(DPCommonMessages.CongregationInUse, result.StatusMessage);
        }

        [Fact]
        public void MapRefusal_Done_IsAnUnexpectedOutcome()
        {
            Assert.Equal((ErrorCodes.InternalServerError, ErrorMessages.SaveFailed), CongregationPresenceService.MapRefusal(CongregationPresenceOutcome.Done));
        }
    }
}
