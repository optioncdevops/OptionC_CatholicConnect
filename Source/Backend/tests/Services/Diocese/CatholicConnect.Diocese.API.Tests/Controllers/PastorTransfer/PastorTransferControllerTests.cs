namespace CatholicConnect.Diocese.API.Tests.Controllers.PastorTransfer
{
    /// <summary>
    /// Tests for <see cref="PastorTransferController"/>: token and feature right required, each action has its verb, calls its service method
    /// once with the bound value and maps the status of the ResultArgs to the HTTP answer.
    /// </summary>
    public class PastorTransferControllerTests
    {
        private readonly FakePastorTransferService _service = new();

        [Fact]
        public void Class_RequiresATokenAndTheTransferFeature()
        {
            Assert.NotNull(typeof(PastorTransferController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.Equal(DioceseFeature.Transfer, typeof(PastorTransferController).GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
        }

        [Fact]
        public void TransferFeature_IsTheMenuFeature33()
        {
            Assert.Equal(33, (int)DioceseFeature.Transfer);
        }

        [Theory]
        [InlineData(nameof(PastorTransferController.GetTransferPastors), typeof(HttpGetAttribute))]
        [InlineData(nameof(PastorTransferController.GetTransferParishes), typeof(HttpGetAttribute))]
        [InlineData(nameof(PastorTransferController.GetTransferClusters), typeof(HttpGetAttribute))]
        [InlineData(nameof(PastorTransferController.TransferPastors), typeof(HttpPostAttribute))]
        public void Action_HasItsVerb(string action, Type verb)
        {
            Assert.Contains(typeof(PastorTransferController).GetMethod(action)!.GetCustomAttributes(), attribute => attribute.GetType() == verb);
        }

        [Fact]
        public void Controller_PublicActionsAreExactlyTheFourTransferActions()
        {
            string[] actions = [.. typeof(PastorTransferController).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Select(method => method.Name)];

            Assert.Equal([nameof(PastorTransferController.GetTransferClusters), nameof(PastorTransferController.GetTransferParishes), nameof(PastorTransferController.GetTransferPastors), nameof(PastorTransferController.TransferPastors)], actions.Order());
        }

        [Fact]
        public async Task GetTransferPastors_ServiceSucceeds_ReturnsOkAndPassesTheQuery()
        {
            var query = new PastorTransferQueryDTO { PageNumber = 2, TransferType = PastorTransferType.Cluster };

            var result = await new PastorTransferController(_service).GetTransferPastors(query);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IPastorTransferService.GetPastorListAsync)], _service.Calls);
            Assert.Same(query, _service.LastArgument);
        }

        [Fact]
        public async Task GetTransferPastors_ServiceAnswersForbidden_Returns403()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Forbidden, StatusMessage = ErrorMessages.Forbidden };

            var result = await new PastorTransferController(_service).GetTransferPastors(new PastorTransferQueryDTO());

            Assert.Equal(StatusCodes.Status403Forbidden, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task GetTransferParishes_ServiceSucceeds_ReturnsOk()
        {
            var result = await new PastorTransferController(_service).GetTransferParishes();

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IPastorTransferService.GetParishListAsync)], _service.Calls);
        }

        [Fact]
        public async Task GetTransferClusters_ServiceSucceeds_ReturnsOk()
        {
            var result = await new PastorTransferController(_service).GetTransferClusters();

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IPastorTransferService.GetClusterListAsync)], _service.Calls);
        }

        [Fact]
        public async Task TransferPastors_ServiceSucceeds_ReturnsOkAndPassesTheBody()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Success, StatusMessage = DioceseMessages.TransferSucceeded, ResultData = 2 };
            var input = new PastorTransferDTO { Moves = [new PastorTransferMoveDTO { UserId = 1, TargetParishId = 2, TargetRoleId = 6 }] };

            var result = await new PastorTransferController(_service).TransferPastors(input);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IPastorTransferService.TransferPastorsAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
        }

        [Fact]
        public async Task TransferPastors_ServiceAnswersUnprocessableEntity_Returns422()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.UnprocessableEntity, StatusMessage = DioceseMessages.TransferParishInvalid };

            var result = await new PastorTransferController(_service).TransferPastors(new PastorTransferDTO());

            Assert.Equal(StatusCodes.Status422UnprocessableEntity, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task TransferPastors_ServiceAnswersConflict_Returns409()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Conflict, StatusMessage = DioceseMessages.TransferCollided };

            var result = await new PastorTransferController(_service).TransferPastors(new PastorTransferDTO());

            Assert.Equal(StatusCodes.Status409Conflict, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task TransferPastors_ServiceAnswersForbidden_Returns403()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Forbidden, StatusMessage = ErrorMessages.Forbidden };

            var result = await new PastorTransferController(_service).TransferPastors(new PastorTransferDTO());

            Assert.Equal(StatusCodes.Status403Forbidden, ActionResults.StatusOf(result));
        }
    }
}
