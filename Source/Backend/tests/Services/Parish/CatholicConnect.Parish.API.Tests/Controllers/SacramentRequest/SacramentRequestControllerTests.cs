namespace CatholicConnect.Parish.API.Tests.Controllers.SacramentRequest
{
    /// <summary>
    /// Tests for <see cref="SacramentRequestController"/>: the class is protected by the token and the Certificate Approvals feature (305, New Registrations until script 876), each request action carries the
    /// feature of its register with Read Only enough, the bodies are JSON, each action calls its service method once with the request value (and the register of the
    /// action) and maps the status of the ResultArgs to the HTTP answer.
    /// </summary>
    public class SacramentRequestControllerTests
    {
        private readonly FakeSacramentRequestService _service = new();

        private SacramentRequestController Controller()
        {
            return new SacramentRequestController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        [Fact]
        public void Class_RequiresATokenAndTheCertificateApprovalsFeature()
        {
            Assert.NotNull(typeof(SacramentRequestController).GetCustomAttribute<AuthorizeAttribute>());
            var access = typeof(SacramentRequestController).GetCustomAttribute<FeatureAccessAttribute>()!;
            Assert.Equal(ParishFeature.CertificateApprovals, access.Feature);
            Assert.False(access.ReadIsEnough);
        }

        [Theory]
        [InlineData(nameof(SacramentRequestController.RequestBaptismEntry), ParishFeature.Baptism)]
        [InlineData(nameof(SacramentRequestController.RequestEucharistEntry), ParishFeature.Eucharist)]
        [InlineData(nameof(SacramentRequestController.RequestConfirmationEntry), ParishFeature.Confirmation)]
        [InlineData(nameof(SacramentRequestController.RequestMatrimonyEntry), ParishFeature.Matrimony)]
        [InlineData(nameof(SacramentRequestController.RequestFuneralEntry), ParishFeature.Funerals)]
        public void RequestActions_CarryTheirRegisterFeatureWithReadOnlyEnough(string action, ParishFeature feature)
        {
            var access = Assert.Single(ActionResults.AttributesOf<FeatureAccessAttribute>(typeof(SacramentRequestController), action));

            Assert.Equal(feature, access.Feature);
            Assert.True(access.ReadIsEnough);
        }

        [Theory]
        [InlineData(nameof(SacramentRequestController.GetSacramentRequests))]
        [InlineData(nameof(SacramentRequestController.ApproveSacramentRequest))]
        [InlineData(nameof(SacramentRequestController.RejectSacramentRequest))]
        public void DecisionActions_UseTheClassFeature(string action)
        {
            Assert.Empty(ActionResults.AttributesOf<FeatureAccessAttribute>(typeof(SacramentRequestController), action));
        }

        [Fact]
        public void Actions_CarryTheirVerbs()
        {
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(SacramentRequestController), nameof(SacramentRequestController.GetSacramentRequests)));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(typeof(SacramentRequestController), nameof(SacramentRequestController.RequestBaptismEntry)));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(typeof(SacramentRequestController), nameof(SacramentRequestController.RequestEucharistEntry)));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(typeof(SacramentRequestController), nameof(SacramentRequestController.RequestConfirmationEntry)));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(typeof(SacramentRequestController), nameof(SacramentRequestController.RequestMatrimonyEntry)));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(typeof(SacramentRequestController), nameof(SacramentRequestController.RequestFuneralEntry)));
            Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(typeof(SacramentRequestController), nameof(SacramentRequestController.ApproveSacramentRequest)));
            Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(typeof(SacramentRequestController), nameof(SacramentRequestController.RejectSacramentRequest)));
        }

        [Theory]
        [InlineData(nameof(SacramentRequestController.RequestBaptismEntry))]
        [InlineData(nameof(SacramentRequestController.RequestEucharistEntry))]
        [InlineData(nameof(SacramentRequestController.RequestConfirmationEntry))]
        [InlineData(nameof(SacramentRequestController.RequestMatrimonyEntry))]
        [InlineData(nameof(SacramentRequestController.RequestFuneralEntry))]
        [InlineData(nameof(SacramentRequestController.ApproveSacramentRequest))]
        [InlineData(nameof(SacramentRequestController.RejectSacramentRequest))]
        public void Writes_ReadTheirBodiesAsJson(string action)
        {
            var parameter = typeof(SacramentRequestController).GetMethod(action)!.GetParameters().Single();

            Assert.NotNull(parameter.GetCustomAttribute<FromBodyAttribute>());
        }

        [Fact]
        public async Task GetSacramentRequests_ServiceSucceeds_ReturnsOkAndPassesTheQuery()
        {
            var query = new SacramentRequestQueryDTO { Status = 1 };

            var result = await Controller().GetSacramentRequests(query);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ISacramentRequestService.GetRequestsAsync)], _service.Calls);
            Assert.Same(query, _service.LastArgument);
        }

        [Fact]
        public async Task RequestBaptismEntry_PassesTheBaptismRegisterAndTheBody()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Created, StatusMessage = ParishMessages.SacramentRequestSent, ResultData = 5 };
            var input = new SacramentRequestDTO { EntryId = 3, RequestFor = 1, Reason = "Visa" };

            var result = await Controller().RequestBaptismEntry(input);

            Assert.Equal(StatusCodes.Status201Created, ActionResults.StatusOf(result));
            Assert.Equal(SacramentRequestKind.Baptism, _service.LastKind);
            Assert.Same(input, _service.LastArgument);
        }

        [Fact]
        public async Task RequestEucharistEntry_PassesTheEucharistRegister()
        {
            await Controller().RequestEucharistEntry(new SacramentRequestDTO());

            Assert.Equal(SacramentRequestKind.Eucharist, _service.LastKind);
        }

        [Fact]
        public async Task RequestConfirmationEntry_PassesTheConfirmationRegister()
        {
            await Controller().RequestConfirmationEntry(new SacramentRequestDTO());

            Assert.Equal(SacramentRequestKind.Confirmation, _service.LastKind);
        }

        [Fact]
        public async Task RequestMatrimonyEntry_PassesTheMatrimonyRegister()
        {
            await Controller().RequestMatrimonyEntry(new SacramentRequestDTO());

            Assert.Equal(SacramentRequestKind.Matrimony, _service.LastKind);
        }

        [Fact]
        public async Task RequestFuneralEntry_ServiceAnswersConflict_Returns409WithTheFuneralRegister()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Conflict, StatusMessage = ParishMessages.SacramentRequestOpen };

            var result = await Controller().RequestFuneralEntry(new SacramentRequestDTO());

            Assert.Equal(StatusCodes.Status409Conflict, ActionResults.StatusOf(result));
            Assert.Equal(SacramentRequestKind.Funeral, _service.LastKind);
        }

        [Fact]
        public async Task ApproveSacramentRequest_ServiceSucceeds_ReturnsOkAndPassesTheBody()
        {
            var input = new SacramentRequestDecisionDTO { Id = 6 };

            var result = await Controller().ApproveSacramentRequest(input);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ISacramentRequestService.ApproveAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
        }

        [Fact]
        public async Task RejectSacramentRequest_ServiceAnswersNotFound_Returns404()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };
            var input = new SacramentRequestRejectDTO { Id = 6, Note = "Wrong entry" };

            var result = await Controller().RejectSacramentRequest(input);

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ISacramentRequestService.RejectAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
        }
    }
}
