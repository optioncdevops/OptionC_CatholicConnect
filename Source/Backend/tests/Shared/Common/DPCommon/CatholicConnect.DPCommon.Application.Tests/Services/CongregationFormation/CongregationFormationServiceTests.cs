namespace CatholicConnect.DPCommon.Application.Tests.Services.CongregationFormation
{
    /// <summary>
    /// Tests for <see cref="CongregationFormationService"/>: the list, the member history and the stage options with their exact status code and message, the type passed
    /// through, NotFound for a member of another diocese or type, the refusal of a request without a user or a diocese, and the exception path.
    /// </summary>
    public class CongregationFormationServiceTests
    {
        private readonly FakeCongregationFormationRepository _repository = new();

        private CongregationFormationService Service(UserContextData? user = null)
        {
            return new CongregationFormationService(_repository, user ?? TestUsers.SignedIn(), NullLogger<CongregationFormationService>.Instance);
        }

        /// <summary>Gets the users the service must refuse: no user, and a user without a diocese.</summary>
        public static TheoryData<int, int> RefusedUsers { get; } = new() { { 0, 1 }, { 7, 0 } };

        private static async Task<ResultArgs[]> CallEveryMethodAsync(CongregationFormationService service)
        {
            return
            [
                await service.GetListAsync(CongregationType.Men, new CongregationFormationQueryDTO { PresenceId = 3 }),
                await service.GetMemberHistoryAsync(CongregationType.Men, 4),
                await service.GetStageOptionsAsync(CongregationType.Men)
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
        public async Task GetListAsync_NullQuery_Throws()
        {
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().GetListAsync(CongregationType.Men, null!));
        }

        [Fact]
        public async Task GetListAsync_Page_ReturnsSuccessAndPassesTheTypeAndQuery()
        {
            _repository.Page = new PagedResult<CongregationFormationListResult> { Items = [new CongregationFormationListResult { Id = 2, MemberKind = (byte)CongregationMemberKind.Seminarian, FormationStageId = 17, FormationStageName = "Diaconate" }], TotalCount = 1 };
            var query = new CongregationFormationQueryDTO { PresenceId = 3, FormationStageId = 17 };

            var result = await Service().GetListAsync(CongregationType.Men, query);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Page, result.ResultData);
            Assert.Same(query, _repository.ReceivedArgument);
            Assert.Equal(CongregationType.Men, _repository.ReceivedType);
        }

        [Fact]
        public async Task GetMemberHistoryAsync_Found_ReturnsTheMemberAndRows()
        {
            _repository.History = new CongregationMemberFormationResult { Id = 4, ReligiousPersonId = 9, MemberKind = (byte)CongregationMemberKind.Sister, Stages = [new CongregationFormationStageResult { FormationStageId = 12 }] };

            var result = await Service().GetMemberHistoryAsync(CongregationType.Women, 4);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.History, result.ResultData);
            Assert.Equal(4, _repository.ReceivedArgument);
            Assert.Equal(CongregationType.Women, _repository.ReceivedType);
        }

        [Fact]
        public async Task GetMemberHistoryAsync_OtherDioceseOrType_ReturnsNotFound()
        {
            var result = await Service().GetMemberHistoryAsync(CongregationType.Men, 4);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        [Theory]
        [InlineData(CongregationType.Men)]
        [InlineData(CongregationType.Women)]
        public async Task GetStageOptionsAsync_ReturnsTheStagesOfTheType(CongregationType type)
        {
            _repository.Stages = [new CongregationLookupOptionResult { Id = 15, Name = "Temporary Professed" }];

            var result = await Service().GetStageOptionsAsync(type);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.Stages, result.ResultData);
            Assert.Equal(type, _repository.ReceivedType);
        }
    }
}
