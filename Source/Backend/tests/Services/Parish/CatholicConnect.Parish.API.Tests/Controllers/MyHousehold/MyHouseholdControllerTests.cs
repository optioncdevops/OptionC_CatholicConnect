namespace CatholicConnect.Parish.API.Tests.Controllers.MyHousehold
{
    /// <summary>
    /// Tests for <see cref="MyHouseholdController"/>: the class is protected by the token and the My Household feature (313), the summary action carries the
    /// Family Profile feature (301) so every member who sees the Family Profile sees the household, both actions are GETs without parameters, each calls its
    /// service method once and maps the status of the ResultArgs to the HTTP answer.
    /// </summary>
    public class MyHouseholdControllerTests
    {
        private readonly FakeMyHouseholdService _service = new();

        private MyHouseholdController Controller()
        {
            return new MyHouseholdController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        [Fact]
        public void Class_RequiresATokenAndTheMyHouseholdFeature()
        {
            Assert.NotNull(typeof(MyHouseholdController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.Null(typeof(MyHouseholdController).GetCustomAttribute<AllowAnonymousAttribute>());
            var access = typeof(MyHouseholdController).GetCustomAttribute<FeatureAccessAttribute>()!;
            Assert.Equal(ParishFeature.MyHousehold, access.Feature);
            Assert.Equal(313, (int)access.Feature);
        }

        [Fact]
        public void GetMyHousehold_UsesTheFamilyProfileFeature()
        {
            var access = Assert.Single(ActionResults.AttributesOf<FeatureAccessAttribute>(typeof(MyHouseholdController), nameof(MyHouseholdController.GetMyHousehold)));
            Assert.Equal(ParishFeature.FamilyProfile, access.Feature);
        }

        [Fact]
        public void GetMyHouseholdFamilies_UsesTheClassFeature()
        {
            Assert.Empty(ActionResults.AttributesOf<FeatureAccessAttribute>(typeof(MyHouseholdController), nameof(MyHouseholdController.GetMyHouseholdFamilies)));
        }

        [Theory]
        [InlineData(nameof(MyHouseholdController.GetMyHousehold))]
        [InlineData(nameof(MyHouseholdController.GetMyHouseholdFamilies))]
        public void Actions_AreGetsWithoutParameters(string action)
        {
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(MyHouseholdController), action));
            Assert.Empty(typeof(MyHouseholdController).GetMethod(action)!.GetParameters());
        }

        [Fact]
        public async Task GetMyHousehold_ServiceSucceeds_ReturnsOk()
        {
            var result = await Controller().GetMyHousehold();

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IMyHouseholdService.GetMyHouseholdAsync)], _service.Calls);
        }

        [Fact]
        public async Task GetMyHouseholdFamilies_ServiceSucceeds_ReturnsOk()
        {
            var result = await Controller().GetMyHouseholdFamilies();

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IMyHouseholdService.GetMyHouseholdFamiliesAsync)], _service.Calls);
        }

        [Fact]
        public async Task GetMyHouseholdFamilies_ServiceForbids_Returns403()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Forbidden, StatusMessage = ParishMessages.MyHouseholdNotHead };

            var result = await Controller().GetMyHouseholdFamilies();

            Assert.Equal(StatusCodes.Status403Forbidden, ActionResults.StatusOf(result));
        }
    }

    /// <summary>
    /// Fake <see cref="IMyHouseholdService"/> for the controller tests: records the calls and returns one configured answer.
    /// </summary>
    public sealed class FakeMyHouseholdService: IMyHouseholdService
    {
        /// <summary>Gets or sets the answer of every method.</summary>
        public ResultArgs Answer { get; set; } = new() { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.Success };

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Records GetMyHouseholdAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetMyHouseholdAsync()
        {
            Calls.Add(nameof(GetMyHouseholdAsync));
            return Task.FromResult(Answer);
        }

        /// <summary>Records GetMyHouseholdFamiliesAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetMyHouseholdFamiliesAsync()
        {
            Calls.Add(nameof(GetMyHouseholdFamiliesAsync));
            return Task.FromResult(Answer);
        }
    }
}
