namespace CatholicConnect.DPCommon.Application.Tests.Services.CongregationHouse
{
    /// <summary>
    /// Tests for <see cref="CongregationHouseService"/>: every outcome of the list, the get, the options, the add, the update and the delete with its exact status code
    /// and message, the type passed through, the refusal of a request without a user or a diocese, and the exception path.
    /// </summary>
    public class CongregationHouseServiceTests
    {
        private readonly FakeCongregationHouseRepository _repository = new();

        private readonly FakeCongregationPortalGuard _guard = new();

        private CongregationHouseService Service(UserContextData? user = null)
        {
            return new CongregationHouseService(_repository, user ?? TestUsers.SignedIn(), NullLogger<CongregationHouseService>.Instance, _guard);
        }

        /// <summary>Gets the users the service must refuse: no user, and a user without a diocese.</summary>
        public static TheoryData<int, int> RefusedUsers { get; } = new() { { 0, 1 }, { 7, 0 } };

        private static async Task<ResultArgs[]> CallEveryMethodAsync(CongregationHouseService service)
        {
            return
            [
                await service.GetListAsync(CongregationType.Men, new CongregationHouseQueryDTO { PresenceId = 3 }),
                await service.GetByIdAsync(CongregationType.Men, 4),
                await service.GetOptionsAsync(CongregationType.Men, 3),
                await service.AddAsync(CongregationType.Men, new CongregationHouseDTO { PresenceId = 3, Name = "St Joseph", HouseTypeId = 1 }),
                await service.UpdateAsync(CongregationType.Men, new CongregationHouseUpdateDTO { Id = 4, Name = "St Joseph", HouseTypeId = 1 }),
                await service.DeleteAsync(CongregationType.Men, 4)
            ];
        }

        [Theory]
        [MemberData(nameof(RefusedUsers))]
        public async Task EveryMethod_NoUserOrNoDiocese_ReturnsUnAuthorizedWithoutReadingData(int userId, int dioceseId)
        {
            var results = await CallEveryMethodAsync(Service(new UserContextData { UserId = userId, DioceseId = dioceseId }));

            Assert.All(results, result => Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode));
            Assert.All(results, result => Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage));
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task EveryMethod_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var results = await CallEveryMethodAsync(Service());

            Assert.All(results, result => Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode));
            Assert.All(results, result => Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage));
        }

        [Fact]
        public async Task NullArguments_Throw()
        {
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().GetListAsync(CongregationType.Men, null!));
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().AddAsync(CongregationType.Men, null!));
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().UpdateAsync(CongregationType.Men, null!));
        }

        [Fact]
        public async Task GetListAsync_Page_ReturnsSuccessAndPassesTheTypeAndQuery()
        {
            _repository.Page = new PagedResult<CongregationHouseListResult> { Items = [new CongregationHouseListResult { Id = 2 }], TotalCount = 1 };
            var query = new CongregationHouseQueryDTO { PresenceId = 3, IsActive = true };

            var result = await Service().GetListAsync(CongregationType.Women, query);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Page, result.ResultData);
            Assert.Same(query, _repository.ReceivedArgument);
            Assert.Equal(CongregationType.Women, _repository.ReceivedType);
        }

        [Fact]
        public async Task GetByIdAsync_Found_ReturnsTheHouse()
        {
            _repository.Detail = new CongregationHouseDetailResult { Id = 4, Name = "St Joseph" };

            var result = await Service().GetByIdAsync(CongregationType.Men, 4);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Same(_repository.Detail, result.ResultData);
            Assert.Equal(4, _repository.ReceivedArgument);
        }

        [Fact]
        public async Task GetByIdAsync_OtherDioceseOrType_ReturnsNotFound()
        {
            var result = await Service().GetByIdAsync(CongregationType.Men, 4);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        [Fact]
        public async Task GetOptionsAsync_ReturnsTheTwoListsAndPassesThePresence()
        {
            _repository.Options = new CongregationHouseOptionsResult { HouseTypes = [new CongregationLookupOptionResult { Id = 1, Name = "Convent" }] };

            var result = await Service().GetOptionsAsync(CongregationType.Women, 3);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Same(_repository.Options, result.ResultData);
            Assert.Equal(3, _repository.ReceivedArgument);
            Assert.Equal(CongregationType.Women, _repository.ReceivedType);
        }

        [Fact]
        public async Task AddAsync_NewIdentifier_ReturnsCreated()
        {
            _repository.Outcome = 51;
            var input = new CongregationHouseDTO { PresenceId = 3, Name = "St Joseph", HouseTypeId = 1 };

            var result = await Service().AddAsync(CongregationType.Men, input);

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(ErrorMessages.SavedSuccessfully, result.StatusMessage);
            Assert.Equal(51, result.ResultData);
            Assert.Same(input, _repository.ReceivedArgument);
        }

        [Theory]
        [InlineData(0, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(-5, ErrorCodes.UnprocessableEntity, DPCommonMessages.ParishNotInDiocese)]
        [InlineData(-6, ErrorCodes.UnprocessableEntity, DPCommonMessages.HouseTypeInvalid)]
        [InlineData(-7, ErrorCodes.BadRequest, DPCommonMessages.HouseClosedBeforeEstablished)]
        [InlineData(-99, ErrorCodes.Conflict, DPCommonMessages.HouseNameExists)]
        [InlineData(-50, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        public async Task AddAsync_Refusal_MapsToItsCodeAndMessage(int outcome, int code, string message)
        {
            _repository.Outcome = outcome;

            var result = await Service().AddAsync(CongregationType.Men, new CongregationHouseDTO { PresenceId = 3, Name = "St Joseph", HouseTypeId = 1 });

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        [Fact]
        public async Task UpdateAsync_Done_ReturnsUpdated()
        {
            var input = new CongregationHouseUpdateDTO { Id = 4, Name = "St Joseph", HouseTypeId = 1 };

            var result = await Service().UpdateAsync(CongregationType.Women, input);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.UpdatedSuccessfully, result.StatusMessage);
            Assert.Same(input, _repository.ReceivedArgument);
            Assert.Equal(CongregationType.Women, _repository.ReceivedType);
        }

        [Theory]
        [InlineData(0, ErrorCodes.NotFound)]
        [InlineData(-99, ErrorCodes.Conflict)]
        [InlineData(-6, ErrorCodes.UnprocessableEntity)]
        public async Task UpdateAsync_Refusal_MapsToItsCode(int outcome, int code)
        {
            _repository.Outcome = outcome;

            var result = await Service().UpdateAsync(CongregationType.Men, new CongregationHouseUpdateDTO { Id = 4, Name = "St Joseph", HouseTypeId = 1 });

            Assert.Equal(code, result.StatusCode);
        }

        [Fact]
        public async Task DeleteAsync_Done_ReturnsDeleted()
        {
            var result = await Service().DeleteAsync(CongregationType.Men, 4);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DeleteSuccess, result.StatusMessage);
            Assert.Equal(4, _repository.ReceivedArgument);
        }

        [Fact]
        public async Task DeleteAsync_NotFound_ReturnsNotFound()
        {
            _repository.Outcome = 0;

            var result = await Service().DeleteAsync(CongregationType.Men, 4);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
        }

        [Fact]
        public async Task DeleteAsync_CurrentResidents_ReturnsConflict()
        {
            _repository.Outcome = (int)CongregationHouseOutcome.InUse;

            var result = await Service().DeleteAsync(CongregationType.Women, 4);

            Assert.Equal(ErrorCodes.Conflict, result.StatusCode);
            Assert.Equal(DPCommonMessages.HouseHasResidents, result.StatusMessage);
        }

        [Fact]
        public void MapRefusal_Done_IsAnUnexpectedOutcome()
        {
            Assert.Equal((ErrorCodes.InternalServerError, ErrorMessages.SaveFailed), CongregationHouseService.MapRefusal(CongregationHouseOutcome.Done));
        }

        /// <summary>The read-only switch (RC8, RC20): every write of a presence managed in the portal answers 409 with the catalog message and never reaches the repository.</summary>
        /// <param name="method">The write method.</param>
        /// <returns>A task.</returns>
        [Theory]
        [InlineData("AddAsync")]
        [InlineData("UpdateAsync")]
        [InlineData("DeleteAsync")]
        public async Task Write_PortalManaged_ReturnsConflictWithoutRepositoryCall(string method)
        {
            _guard.Managed = true;
            var service = Service();
            var (result, kind, id) = method switch
            {
                "AddAsync" => (await service.AddAsync(CongregationType.Men, new CongregationHouseDTO { PresenceId = 3 }), CongregationPortalItemKind.Presence, 3),
                "UpdateAsync" => (await service.UpdateAsync(CongregationType.Men, new CongregationHouseUpdateDTO { Id = 4 }), CongregationPortalItemKind.House, 4),
                "DeleteAsync" => (await service.DeleteAsync(CongregationType.Men, 4), CongregationPortalItemKind.House, 4),
                _ => throw new ArgumentOutOfRangeException(nameof(method))
            };
            Assert.Equal(ErrorCodes.Conflict, result.StatusCode);
            Assert.Equal(DPCommonMessages.PortalManagesRecords, result.StatusMessage);
            Assert.Equal(0, _repository.Calls);
            Assert.Equal(kind, _guard.ReceivedKind);
            Assert.Equal(id, _guard.ReceivedId);
        }
    }
}
