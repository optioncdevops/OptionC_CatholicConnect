namespace CatholicConnect.Parish.Application.Tests.Services.SacramentMember
{
    /// <summary>
    /// Tests for <see cref="SacramentMemberService"/>: the member picker answers the page and the member, refuses an unauthenticated caller and a parishioner
    /// (role 10) without reading data, answers NotFound for a member of another parish and maps an exception to 500.
    /// </summary>
    public class SacramentMemberServiceTests
    {
        private readonly FakeSacramentMemberRepository _repository = new();

        private SacramentMemberService Service(UserContextData? user = null)
        {
            return new SacramentMemberService(_repository, user ?? TestUsers.SignedIn(), NullLogger<SacramentMemberService>.Instance);
        }

        private static UserContextData Parishioner()
        {
            return new UserContextData { UserId = 9, DioceseId = 1, ParishId = 12, RoleId = SacramentLimits.MemberRoleId };
        }

        [Fact]
        public async Task SearchMembersAsync_Page_ReturnsSuccessWithThePage()
        {
            _repository.People = new PagedResult<PersonSearchResult> { Items = [new PersonSearchResult { Id = 3, Name = "Plan, Anna" }], TotalCount = 1 };
            var query = new SacramentMemberQueryDTO { Search = "Pl" };

            var result = await Service().SearchMembersAsync(query);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.People, result.ResultData);
            Assert.Same(query, _repository.ReceivedArgument);
        }

        [Fact]
        public async Task SearchMembersAsync_NoUser_ReturnsUnAuthorizedWithoutReadingData()
        {
            var result = await Service(TestUsers.Anonymous()).SearchMembersAsync(new SacramentMemberQueryDTO());

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task SearchMembersAsync_Parishioner_ReturnsForbiddenWithoutReadingData()
        {
            var result = await Service(Parishioner()).SearchMembersAsync(new SacramentMemberQueryDTO());

            Assert.Equal(ErrorCodes.Forbidden, result.StatusCode);
            Assert.Equal(ErrorMessages.Forbidden, result.StatusMessage);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task SearchMembersAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().SearchMembersAsync(new SacramentMemberQueryDTO());

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Fact]
        public async Task SearchMembersAsync_NullQuery_Throws()
        {
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().SearchMembersAsync(null!));
        }

        [Fact]
        public async Task GetMemberAsync_Found_ReturnsSuccess()
        {
            _repository.Member = new SacramentMemberResult { Id = 6, FirstName = "Anna" };

            var result = await Service().GetMemberAsync(6);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Same(_repository.Member, result.ResultData);
            Assert.Equal(6, _repository.ReceivedArgument);
        }

        [Fact]
        public async Task GetMemberAsync_Missing_ReturnsNotFound()
        {
            var result = await Service().GetMemberAsync(6);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
        }

        [Fact]
        public async Task GetMemberAsync_NoUser_ReturnsUnAuthorized()
        {
            var result = await Service(TestUsers.Anonymous()).GetMemberAsync(6);

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task GetMemberAsync_Parishioner_ReturnsForbiddenWithoutReadingData()
        {
            var result = await Service(Parishioner()).GetMemberAsync(6);

            Assert.Equal(ErrorCodes.Forbidden, result.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        [Fact]
        public async Task GetMemberAsync_RepositoryThrows_ReturnsInternalServerError()
        {
            _repository.Throws = true;

            var result = await Service().GetMemberAsync(6);

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }
    }
}
