namespace CatholicConnect.Parish.API.Tests.Controllers.FamilyFormation
{
    /// <summary>
    /// Tests for <see cref="FamilyFormationHistoryController"/>: the class is protected by the token and the Families feature, the action carries its verb, calls
    /// the service once with the family and maps the status of the ResultArgs to the HTTP answer.
    /// </summary>
    public class FamilyFormationHistoryControllerTests
    {
        private readonly FakeFamilyFormationService _service = new();

        private FamilyFormationHistoryController CreateController()
        {
            return new(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        [Fact]
        public void Class_RequiresATokenAndTheFamiliesFeature()
        {
            Assert.NotNull(typeof(FamilyFormationHistoryController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.Equal(ParishFeature.Families, typeof(FamilyFormationHistoryController).GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(FamilyFormationHistoryController), nameof(FamilyFormationHistoryController.GetFamilyFormationHistory)));
        }

        [Fact]
        public async Task GetFamilyFormationHistory_ServiceSucceeds_ReturnsOkAndPassesTheFamily()
        {
            var result = await CreateController().GetFamilyFormationHistory(3);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IFamilyFormationService.GetFamilyFormationsAsync)], _service.Calls);
            Assert.Equal(3, _service.LastArgument);
        }

        [Fact]
        public async Task GetFamilyFormationHistory_Forbidden_Returns403()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Forbidden, StatusMessage = ErrorMessages.Forbidden };

            var result = await CreateController().GetFamilyFormationHistory(3);

            Assert.Equal(StatusCodes.Status403Forbidden, ActionResults.StatusOf(result));
        }
    }
}
