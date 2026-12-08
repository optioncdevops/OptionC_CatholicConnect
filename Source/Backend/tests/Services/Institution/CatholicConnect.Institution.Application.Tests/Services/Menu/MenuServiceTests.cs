namespace CatholicConnect.Institution.Application.Tests.Services.Menu
{
    /// <summary>
    /// Tests for <see cref="MenuService"/> (IN9): the menu of the account's row in the institution of its token, and the refusals (anonymous, choice token, another institution,
    /// switched-off access, changed role) and the exception path.
    /// </summary>
    public class MenuServiceTests
    {
        private readonly FakeAuthenticationRepository _authentication = new();
        private readonly FakeMenuRepository _menu = new();

        private MenuService Service(UserContextData user)
        {
            return new MenuService(_authentication, _menu, user, NullLogger<MenuService>.Instance);
        }

        [Fact]
        public async Task GetMenu_InstitutionToken_AnswersTheMenuOfTheRow()
        {
            _authentication.Members[14] = TestData.Member(14, 2);

            var result = await Service(TestData.Token(14, 2)).GetMenuAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_menu.Menu, result.ResultData);
            var query = Assert.Single(_menu.Queries);
            Assert.Equal(314, query.InstitutionUserId);
            Assert.Equal(2, query.PortalRole);
        }

        [Fact]
        public async Task GetMenu_Refusals_AnswerUnAuthorized()
        {
            _authentication.Members[14] = TestData.Member(14, 2);
            var anonymous = await Service(new UserContextData()).GetMenuAsync();
            var choice = await Service(TestData.Token(0, 0)).GetMenuAsync();
            var other = await Service(TestData.Token(99, 2)).GetMenuAsync();
            var changed = await Service(TestData.Token(14, 1)).GetMenuAsync();
            _authentication.Members[14].IsActive = false;
            var switchedOff = await Service(TestData.Token(14, 2)).GetMenuAsync();

            Assert.All([anonymous, choice, other, changed, switchedOff], result => Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode));
            Assert.Equal(InstitutionMessages.InstitutionNotChosen, choice.StatusMessage);
            Assert.Equal(InstitutionMessages.SessionOutdated, changed.StatusMessage);
            Assert.Equal(ErrorMessages.UnAuthorized, other.StatusMessage);
            Assert.Empty(_menu.Queries);
        }

        [Fact]
        public async Task GetMenu_RepositoryThrows_AnswersInternalServerError()
        {
            _authentication.Throws = true;

            var result = await Service(TestData.Token(14, 2)).GetMenuAsync();

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }
    }
}
