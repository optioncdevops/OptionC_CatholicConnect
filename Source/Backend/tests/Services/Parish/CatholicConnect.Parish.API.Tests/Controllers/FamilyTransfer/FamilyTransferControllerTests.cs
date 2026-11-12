namespace CatholicConnect.Parish.API.Tests.Controllers.FamilyTransfer
{
    /// <summary>
    /// Tests for <see cref="FamilyTransferController"/>: the class is protected by the token and the Families feature, each action carries its verb, calls
    /// its service method once with the request values and maps the status of the ResultArgs to the HTTP answer.
    /// </summary>
    public class FamilyTransferControllerTests
    {
        private readonly FakeFamilyTransferService _service = new();

        private FamilyTransferController Controller()
        {
            return new FamilyTransferController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        [Fact]
        public void Class_RequiresATokenAndTheFamiliesFeature()
        {
            Assert.NotNull(typeof(FamilyTransferController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.Equal(ParishFeature.Families, typeof(FamilyTransferController).GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
        }

        [Fact]
        public void Actions_CarryTheirVerbs()
        {
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(FamilyTransferController), nameof(FamilyTransferController.GetTransferOptions)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(FamilyTransferController), nameof(FamilyTransferController.GetFamilyHistory)));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(typeof(FamilyTransferController), nameof(FamilyTransferController.TransferFamily)));
        }

        [Fact]
        public async Task GetTransferOptions_ServiceSucceeds_ReturnsOk()
        {
            var result = await Controller().GetTransferOptions();

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IFamilyTransferService.GetTargetsAsync)], _service.Calls);
        }

        [Fact]
        public async Task GetFamilyHistory_ServiceSucceeds_ReturnsOkAndPassesTheFamily()
        {
            var result = await Controller().GetFamilyHistory(6);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IFamilyTransferService.GetHistoryAsync)], _service.Calls);
            Assert.Equal(6, _service.LastArgument);
        }

        [Fact]
        public async Task TransferFamily_ServiceSucceeds_ReturnsOkAndPassesTheBody()
        {
            var input = new FamilyTransferDTO { FamilyId = 6, ToParishId = 13, PastorFeedback = "Moved." };

            var result = await Controller().TransferFamily(input);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IFamilyTransferService.TransferAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
        }

        [Fact]
        public async Task TransferFamily_ServiceAnswersConflict_Returns409WithTheBody()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Conflict, StatusMessage = ParishMessages.TransferCodeExists };

            var result = await Controller().TransferFamily(new FamilyTransferDTO());

            Assert.Equal(StatusCodes.Status409Conflict, ActionResults.StatusOf(result));
            Assert.Same(_service.Answer, Assert.IsType<ConflictObjectResult>(result).Value);
        }
    }
}
