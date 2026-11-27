namespace CatholicConnect.DPCommon.Application.Tests.Services.CongregationParish
{
    /// <summary>
    /// Tests for <see cref="CongregationParishService"/>: every outcome of the list, the parish search, the add, the update, the end and the delete with its exact status
    /// code and message, the refusal of Entrusted on the Women menu without a database call (RC13), the refusal of a request without a user or a diocese, and the
    /// exception path.
    /// </summary>
    public class CongregationParishServiceTests
    {
        private readonly FakeCongregationParishRepository _repository = new();

        private CongregationParishService Service(UserContextData? user = null)
        {
            return new CongregationParishService(_repository, user ?? TestUsers.SignedIn(), NullLogger<CongregationParishService>.Instance);
        }

        /// <summary>Gets the users the service must refuse: no user, and a user without a diocese.</summary>
        public static TheoryData<int, int> RefusedUsers { get; } = new() { { 0, 1 }, { 7, 0 } };

        private static CongregationParishDTO NewLink(CongregationLinkKind kind = CongregationLinkKind.ServesIn)
        {
            return new CongregationParishDTO { PresenceId = 3, ParishId = 8, LinkKind = (byte)kind, StartedOn = new DateTime(2020, 1, 1, 0, 0, 0, DateTimeKind.Utc) };
        }

        private static async Task<ResultArgs[]> CallEveryMethodAsync(CongregationParishService service)
        {
            return
            [
                await service.GetListAsync(CongregationType.Men, new CongregationParishQueryDTO { PresenceId = 3 }),
                await service.GetParishOptionsAsync(CongregationType.Men, new CongregationParishOptionQueryDTO()),
                await service.AddAsync(CongregationType.Men, NewLink()),
                await service.UpdateAsync(CongregationType.Men, new CongregationParishUpdateDTO { Id = 5, LinkKind = 1 }),
                await service.EndAsync(CongregationType.Men, new CongregationParishEndDTO { Id = 5, EndedOn = DateTime.UtcNow.Date }),
                await service.DeleteAsync(CongregationType.Men, 5)
            ];
        }

        [Theory]
        [MemberData(nameof(RefusedUsers))]
        public async Task EveryMethod_NoUserOrNoDiocese_ReturnsUnAuthorizedWithoutReadingData(int userId, int dioceseId)
        {
            var results = await CallEveryMethodAsync(Service(new UserContextData { UserId = userId, DioceseId = dioceseId }));

            Assert.All(results, result => Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode));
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
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().GetParishOptionsAsync(CongregationType.Men, null!));
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().AddAsync(CongregationType.Men, null!));
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().UpdateAsync(CongregationType.Men, null!));
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().EndAsync(CongregationType.Men, null!));
        }

        [Fact]
        public async Task GetListAsync_Page_ReturnsSuccessAndPassesTheTypeAndQuery()
        {
            _repository.Page = new PagedResult<CongregationParishListResult> { Items = [new CongregationParishListResult { Id = 5 }], TotalCount = 1 };
            var query = new CongregationParishQueryDTO { PresenceId = 3, Status = 1 };

            var result = await Service().GetListAsync(CongregationType.Women, query);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Same(_repository.Page, result.ResultData);
            Assert.Same(query, _repository.ReceivedArgument);
            Assert.Equal(CongregationType.Women, _repository.ReceivedType);
        }

        [Fact]
        public async Task GetParishOptionsAsync_ReturnsTheParishes()
        {
            _repository.Parishes = [new CongregationParishOptionResult { Id = 8, Name = "St Mary" }];
            var query = new CongregationParishOptionQueryDTO { PresenceId = 3, Search = "St" };

            var result = await Service().GetParishOptionsAsync(CongregationType.Men, query);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Same(_repository.Parishes, result.ResultData);
            Assert.Same(query, _repository.ReceivedArgument);
        }

        [Theory]
        [InlineData(CongregationType.Men, CongregationLinkKind.ServesIn)]
        [InlineData(CongregationType.Men, CongregationLinkKind.Entrusted)]
        [InlineData(CongregationType.Women, CongregationLinkKind.ServesIn)]
        public async Task AddAsync_NewIdentifier_ReturnsCreated(CongregationType type, CongregationLinkKind kind)
        {
            _repository.Outcome = 61;

            var result = await Service().AddAsync(type, NewLink(kind));

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(ErrorMessages.SavedSuccessfully, result.StatusMessage);
            Assert.Equal(61, result.ResultData);
            Assert.Equal(type, _repository.ReceivedType);
        }

        [Fact]
        public async Task AddAsync_EntrustedOnWomen_IsRefusedWithoutADatabaseCall()
        {
            var result = await Service().AddAsync(CongregationType.Women, NewLink(CongregationLinkKind.Entrusted));

            Assert.Equal(ErrorCodes.UnprocessableEntity, result.StatusCode);
            Assert.Equal(DPCommonMessages.EntrustedMenOnly, result.StatusMessage);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task UpdateAsync_EntrustedOnWomen_IsRefusedWithoutADatabaseCall()
        {
            var result = await Service().UpdateAsync(CongregationType.Women, new CongregationParishUpdateDTO { Id = 5, LinkKind = (byte)CongregationLinkKind.Entrusted });

            Assert.Equal(ErrorCodes.UnprocessableEntity, result.StatusCode);
            Assert.Equal(DPCommonMessages.EntrustedMenOnly, result.StatusMessage);
            Assert.Equal(0, _repository.Calls);
        }

        [Theory]
        [InlineData(0, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(-5, ErrorCodes.UnprocessableEntity, DPCommonMessages.ParishNotInDiocese)]
        [InlineData(-7, ErrorCodes.BadRequest, DPCommonMessages.ParishLinkDatesInvalid)]
        [InlineData(-8, ErrorCodes.UnprocessableEntity, DPCommonMessages.EntrustedMenOnly)]
        [InlineData(-98, ErrorCodes.Conflict, DPCommonMessages.ParishAlreadyEntrusted)]
        [InlineData(-99, ErrorCodes.Conflict, DPCommonMessages.ParishAlreadyLinked)]
        [InlineData(-50, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)]
        public async Task AddAsync_Refusal_MapsToItsCodeAndMessage(int outcome, int code, string message)
        {
            _repository.Outcome = outcome;

            var result = await Service().AddAsync(CongregationType.Men, NewLink());

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        [Fact]
        public async Task UpdateAsync_Done_ReturnsUpdated()
        {
            var input = new CongregationParishUpdateDTO { Id = 5, LinkKind = (byte)CongregationLinkKind.Entrusted };

            var result = await Service().UpdateAsync(CongregationType.Men, input);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.UpdatedSuccessfully, result.StatusMessage);
            Assert.Same(input, _repository.ReceivedArgument);
        }

        [Fact]
        public async Task UpdateAsync_AlreadyEntrusted_ReturnsConflict()
        {
            _repository.Outcome = -98;

            var result = await Service().UpdateAsync(CongregationType.Men, new CongregationParishUpdateDTO { Id = 5, LinkKind = 2 });

            Assert.Equal(ErrorCodes.Conflict, result.StatusCode);
            Assert.Equal(DPCommonMessages.ParishAlreadyEntrusted, result.StatusMessage);
        }

        [Theory]
        [InlineData(1, ErrorCodes.Success, DPCommonMessages.ParishLinkEnded)]
        [InlineData(0, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(-7, ErrorCodes.BadRequest, DPCommonMessages.EndedOnBeforeStart)]
        [InlineData(-97, ErrorCodes.Conflict, DPCommonMessages.ParishLinkAlreadyEnded)]
        public async Task EndAsync_Outcome_MapsToItsCodeAndMessage(int outcome, int code, string message)
        {
            _repository.Outcome = outcome;
            var input = new CongregationParishEndDTO { Id = 5, EndedOn = DateTime.UtcNow.Date };

            var result = await Service().EndAsync(CongregationType.Women, input);

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Same(input, _repository.ReceivedArgument);
        }

        [Theory]
        [InlineData(1, ErrorCodes.Success, ErrorMessages.DeleteSuccess)]
        [InlineData(0, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        public async Task DeleteAsync_Outcome_MapsToItsCodeAndMessage(int outcome, int code, string message)
        {
            _repository.Outcome = outcome;

            var result = await Service().DeleteAsync(CongregationType.Men, 5);

            Assert.Equal(code, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Equal(5, _repository.ReceivedArgument);
        }

        [Fact]
        public void IsEntrustedOnWomen_OnlyForEntrustedOnTheWomenMenu()
        {
            Assert.True(CongregationParishService.IsEntrustedOnWomen(CongregationType.Women, (byte)CongregationLinkKind.Entrusted));
            Assert.False(CongregationParishService.IsEntrustedOnWomen(CongregationType.Men, (byte)CongregationLinkKind.Entrusted));
            Assert.False(CongregationParishService.IsEntrustedOnWomen(CongregationType.Women, (byte)CongregationLinkKind.ServesIn));
        }

        [Fact]
        public void MapRefusal_Done_IsAnUnexpectedOutcome()
        {
            Assert.Equal((ErrorCodes.InternalServerError, ErrorMessages.SaveFailed), CongregationParishService.MapRefusal(CongregationParishOutcome.Done));
        }
    }
}
