namespace CatholicConnect.Parish.API.Tests.Controllers.FamilyTransfer
{
    /// <summary>
    /// Tests for <see cref="FamilyTransferHistoryController"/>: the class is protected by the token and the Families feature, the action carries its verb, calls
    /// the service once with the family and maps the status of the ResultArgs to the HTTP answer.
    /// </summary>
    public class FamilyTransferHistoryControllerTests
    {
        private readonly FakeFamilyTransferRequestService _service = new();

        private FamilyTransferHistoryController CreateController()
        {
            return new(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        [Fact]
        public void Class_RequiresATokenAndTheFamiliesFeature()
        {
            Assert.NotNull(typeof(FamilyTransferHistoryController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.Equal(ParishFeature.Families, typeof(FamilyTransferHistoryController).GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(FamilyTransferHistoryController), nameof(FamilyTransferHistoryController.GetFamilyTransferHistory)));
        }

        [Fact]
        public async Task GetFamilyTransferHistory_ServiceSucceeds_ReturnsOkAndPassesTheFamily()
        {
            var result = await CreateController().GetFamilyTransferHistory(3);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IFamilyTransferRequestService.GetFamilyHistoryAsync)], _service.Calls);
            Assert.Equal(3, _service.LastArgument);
        }

        [Fact]
        public async Task GetFamilyTransferHistory_Forbidden_Returns403()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Forbidden, StatusMessage = ErrorMessages.Forbidden };

            var result = await CreateController().GetFamilyTransferHistory(3);

            Assert.Equal(StatusCodes.Status403Forbidden, ActionResults.StatusOf(result));
        }
    }
}
