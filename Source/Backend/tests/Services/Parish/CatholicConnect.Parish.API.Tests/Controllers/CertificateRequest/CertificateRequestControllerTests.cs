namespace CatholicConnect.Parish.API.Tests.Controllers.CertificateRequest
{
    /// <summary>
    /// Tests for <see cref="CertificateRequestController"/>: the class is protected by the token and the Certificate Requests feature, each action carries its
    /// verb, calls its service method once with the request values and maps the status of the ResultArgs to the HTTP answer.
    /// </summary>
    public class CertificateRequestControllerTests
    {
        private readonly FakeCertificateRequestService _service = new();

        private CertificateRequestController Controller()
        {
            return new CertificateRequestController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        [Fact]
        public void Class_RequiresATokenAndTheCertificateRequestsFeature()
        {
            Assert.NotNull(typeof(CertificateRequestController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.Equal(ParishFeature.CertificateRequests, typeof(CertificateRequestController).GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
        }

        [Fact]
        public void Actions_CarryTheirVerbs()
        {
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(CertificateRequestController), nameof(CertificateRequestController.GetCertificateEntries)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(CertificateRequestController), nameof(CertificateRequestController.GetMyCertificateRequests)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(CertificateRequestController), nameof(CertificateRequestController.GetMyCertificateRequestHistory)));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(typeof(CertificateRequestController), nameof(CertificateRequestController.SaveCertificateRequest)));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(typeof(CertificateRequestController), nameof(CertificateRequestController.IssueCertificateTicket)));
            Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(typeof(CertificateRequestController), nameof(CertificateRequestController.CancelCertificateRequestItem)));
            Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(typeof(CertificateRequestController), nameof(CertificateRequestController.ResubmitCertificateRequestItem)));
        }

        [Fact]
        public async Task GetCertificateEntries_ServiceSucceeds_ReturnsOk()
        {
            var result = await Controller().GetCertificateEntries();

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ICertificateRequestService.GetEntriesAsync)], _service.Calls);
        }

        [Fact]
        public async Task GetMyCertificateRequests_ServiceSucceeds_ReturnsOkAndPassesTheQuery()
        {
            var query = new CertificateRequestQueryDTO { Status = CertificateItemState.Approved };

            var result = await Controller().GetMyCertificateRequests(query);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ICertificateRequestService.GetMyItemsAsync)], _service.Calls);
            Assert.Same(query, _service.LastArgument);
        }

        [Fact]
        public async Task GetMyCertificateRequestHistory_ServiceAnswersNotFound_Returns404AndPassesTheItem()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await Controller().GetMyCertificateRequestHistory(7);

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ICertificateRequestService.GetHistoryAsync)], _service.Calls);
            Assert.Equal(7, _service.LastArgument);
        }

        [Fact]
        public async Task SaveCertificateRequest_ServiceCreates_Returns201AndPassesTheForm()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Created, StatusMessage = ErrorMessages.SavedSuccessfully, ResultData = 4 };
            var input = new CertificateRequestDTO { Purpose = "School admission.", Items = [new CertificateRequestItemDTO { Kind = CertificateKind.Baptism, EntryId = 3 }] };

            var result = await Controller().SaveCertificateRequest(input);

            Assert.Equal(StatusCodes.Status201Created, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ICertificateRequestService.AddRequestAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
        }

        [Fact]
        public async Task SaveCertificateRequest_ServiceAnswersConflict_Returns409()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Conflict, StatusMessage = ParishMessages.CertificateAlreadyRequested };

            var result = await Controller().SaveCertificateRequest(new CertificateRequestDTO());

            Assert.Equal(StatusCodes.Status409Conflict, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task IssueCertificateTicket_ServiceSucceeds_ReturnsOkAndPassesTheItem()
        {
            var input = new CertificateItemDTO { ItemId = 9 };

            var result = await Controller().IssueCertificateTicket(input);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ICertificateRequestService.IssueTicketAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
        }

        [Fact]
        public async Task IssueCertificateTicket_ServiceAnswersUnprocessable_Returns422()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.UnprocessableEntity, StatusMessage = ParishMessages.CertificateNotApproved };

            var result = await Controller().IssueCertificateTicket(new CertificateItemDTO { ItemId = 9 });

            Assert.Equal(StatusCodes.Status422UnprocessableEntity, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task CancelCertificateRequestItem_ServiceSucceeds_ReturnsOkAndPassesTheItem()
        {
            var input = new CertificateItemDTO { ItemId = 9 };

            var result = await Controller().CancelCertificateRequestItem(input);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ICertificateRequestService.CancelItemAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
        }

        [Fact]
        public async Task ResubmitCertificateRequestItem_NotReturned_Returns409AndPassesTheInput()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Conflict, StatusMessage = ParishMessages.CertificateNotReturned };
            var input = new CertificateResubmitDTO { ItemId = 9, Purpose = "Visa for Canada." };

            var result = await Controller().ResubmitCertificateRequestItem(input);

            Assert.Equal(StatusCodes.Status409Conflict, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ICertificateRequestService.ResubmitItemAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
        }
    }
}
