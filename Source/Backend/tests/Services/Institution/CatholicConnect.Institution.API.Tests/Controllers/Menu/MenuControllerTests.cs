namespace CatholicConnect.Institution.API.Tests.Controllers.Menu
{
    /// <summary>
    /// Tests for <see cref="MenuController"/>: authorized (no anonymous action, no feature right: every account reads its own menu), GET, and the status of the service is mapped.
    /// </summary>
    public class MenuControllerTests
    {
        private readonly FakeMenuService _service = new();

        [Fact]
        public void Class_IsAuthorizedWithoutAFeatureRight()
        {
            var type = typeof(MenuController);

            Assert.NotNull(type.GetCustomAttribute<AuthorizeAttribute>());
            Assert.Null(type.GetCustomAttribute<FeatureAccessAttribute>());
            Assert.Null(type.GetMethod(nameof(MenuController.GetMenu))!.GetCustomAttribute<AllowAnonymousAttribute>());
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(type, nameof(MenuController.GetMenu)));
        }

        [Theory]
        [InlineData(200)]
        [InlineData(401)]
        public async Task GetMenu_MapsTheStatusOfTheService(int status)
        {
            _service.Answer = new ResultArgs { StatusCode = status, StatusMessage = ErrorMessages.Success };

            var result = await ActionResults.WithContext(new MenuController(_service)).GetMenu();

            Assert.Equal(status, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IMenuService.GetMenuAsync)], _service.Calls);
        }
    }
}
