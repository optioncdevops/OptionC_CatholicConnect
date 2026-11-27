namespace CatholicConnect.DPCommon.Application.Tests.Services.CongregationParishView
{
    /// <summary>
    /// Tests for <see cref="CongregationParishViewService"/> (the read-only Religious Congregations page of the Parish portal, RC12): the two lists, the view (found and
    /// not found), the refusal of a request without a user, a parish or a diocese, and the exception path.
    /// </summary>
    public class CongregationParishViewServiceTests
    {
        private readonly FakeCongregationParishViewRepository _repository = new();

        private CongregationParishViewService Service(UserContextData? user = null)
        {
            return new CongregationParishViewService(_repository, user ?? TestUsers.SignedIn(), NullLogger<CongregationParishViewService>.Instance);
        }

        /// <summary>Gets the users the service must refuse: no user, no parish, no diocese.</summary>
        public static TheoryData<int, int, int> RefusedUsers { get; } = new() { { 0, 12, 1 }, { 0, 0, 0 } };

        /// <summary>Gets the signed-in users of another portal the service must refuse with 403: no parish or no diocese.</summary>
        public static TheoryData<int, int, int> WrongPortalUsers { get; } = new() { { 7, 0, 1 }, { 7, 12, 0 }, { 7, 0, 0 } };

        private static async Task<ResultArgs[]> CallEveryMethodAsync(CongregationParishViewService service)
        {
            return
            [
                await service.GetCongregationsAsync(new CongregationParishViewQueryDTO()),
                await service.GetReligiousServingAsync(new CongregationParishViewQueryDTO()),
                await service.GetCongregationAsync(4)
            ];
        }

        [Theory]
        [MemberData(nameof(RefusedUsers))]
        public async Task EveryMethod_NoUser_ReturnsUnAuthorizedWithoutReadingData(int userId, int parishId, int dioceseId)
        {
            var results = await CallEveryMethodAsync(Service(new UserContextData { UserId = userId, ParishId = parishId, DioceseId = dioceseId }));

            Assert.All(results, result => Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode));
            Assert.All(results, result => Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage));
            Assert.Equal(0, _repository.Calls);
        }

        [Theory]
        [MemberData(nameof(WrongPortalUsers))]
        public async Task EveryMethod_UserOfAnotherPortal_ReturnsForbiddenWithoutReadingData(int userId, int parishId, int dioceseId)
        {
            var results = await CallEveryMethodAsync(Service(new UserContextData { UserId = userId, ParishId = parishId, DioceseId = dioceseId }));

            Assert.All(results, result => Assert.Equal(ErrorCodes.Forbidden, result.StatusCode));
            Assert.All(results, result => Assert.Equal(ErrorMessages.Forbidden, result.StatusMessage));
            Assert.Equal(0, _repository.Calls);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-3)]
        public async Task GetCongregationAsync_IdBelowOne_ReturnsBadRequestWithoutReadingData(int id)
        {
            var result = await Service().GetCongregationAsync(id);

            Assert.Equal(ErrorCodes.BadRequest, result.StatusCode);
            Assert.Equal(ErrorMessages.BadRequest, result.StatusMessage);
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
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().GetCongregationsAsync(null!));
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().GetReligiousServingAsync(null!));
        }

        [Fact]
        public async Task GetCongregationsAsync_Page_ReturnsSuccessAndPassesTheQuery()
        {
            _repository.Congregations = new PagedResult<CongregationParishViewListResult> { Items = [new CongregationParishViewListResult { Id = 2, LinkKind = 2 }], TotalCount = 1 };
            var query = new CongregationParishViewQueryDTO { CongregationType = 1, Search = "So" };

            var result = await Service().GetCongregationsAsync(query);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Congregations, result.ResultData);
            Assert.Same(query, _repository.ReceivedArgument);
        }

        [Fact]
        public async Task GetReligiousServingAsync_Page_ReturnsSuccessAndPassesTheQuery()
        {
            _repository.Serving = new PagedResult<CongregationReligiousServingResult> { Items = [new CongregationReligiousServingResult { Id = 9, AssignmentKind = 4 }], TotalCount = 1 };
            var query = new CongregationParishViewQueryDTO { SortBy = "role" };

            var result = await Service().GetReligiousServingAsync(query);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Same(_repository.Serving, result.ResultData);
            Assert.Same(query, _repository.ReceivedArgument);
        }

        [Fact]
        public async Task GetCongregationAsync_Related_ReturnsTheView()
        {
            _repository.Detail = new CongregationParishViewDetailResult { Profile = new CongregationParishViewProfileResult { Id = 4, CongregationName = "Society Of Jesus" } };

            var result = await Service().GetCongregationAsync(4);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Same(_repository.Detail, result.ResultData);
            Assert.Equal(4, _repository.ReceivedArgument);
        }

        [Fact]
        public async Task GetCongregationAsync_NotRelated_ReturnsNotFound()
        {
            var result = await Service().GetCongregationAsync(4);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
            Assert.Null(result.ResultData);
        }
    }
}
