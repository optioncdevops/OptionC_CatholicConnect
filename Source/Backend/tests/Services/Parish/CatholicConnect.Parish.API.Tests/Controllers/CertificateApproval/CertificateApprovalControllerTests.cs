namespace CatholicConnect.Parish.API.Tests.Controllers.CertificateApproval
{
    /// <summary>
    /// Tests for <see cref="CertificateApprovalController"/>: the class is protected by the token and the Certificate Approvals feature, each action carries its
    /// verb, calls its service method once with the request values and maps the status of the ResultArgs to the HTTP answer.
    /// </summary>
    public class CertificateApprovalControllerTests
    {
        private readonly FakeCertificateRequestService _service = new();

        private CertificateApprovalController Controller()
        {
            return new CertificateApprovalController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        [Fact]
        public void Class_RequiresATokenAndTheCertificateApprovalsFeature()
        {
            Assert.NotNull(typeof(CertificateApprovalController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.Equal(ParishFeature.CertificateApprovals, typeof(CertificateApprovalController).GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
        }

        [Fact]
        public void Actions_CarryTheirVerbs()
        {
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(CertificateApprovalController), nameof(CertificateApprovalController.GetCertificateApprovals)));
            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(typeof(CertificateApprovalController), nameof(CertificateApprovalController.GetCertificateApprovalHistory)));
            Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(typeof(CertificateApprovalController), nameof(CertificateApprovalController.ApproveCertificateRequestItem)));
            Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(typeof(CertificateApprovalController), nameof(CertificateApprovalController.RejectCertificateRequestItem)));
            Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(typeof(CertificateApprovalController), nameof(CertificateApprovalController.ReturnCertificateRequestItem)));
            Assert.Single(ActionResults.AttributesOf<HttpPutAttribute>(typeof(CertificateApprovalController), nameof(CertificateApprovalController.ReissueCertificateRequestItem)));
        }

        [Fact]
        public async Task GetCertificateApprovals_ServiceSucceeds_ReturnsOkAndPassesTheQuery()
        {
            var query = new CertificateRequestQueryDTO { Status = CertificateItemState.Pending };

            var result = await Controller().GetCertificateApprovals(query);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ICertificateRequestService.GetParishItemsAsync)], _service.Calls);
            Assert.Same(query, _service.LastArgument);
        }

        [Fact]
        public async Task GetCertificateApprovalHistory_ServiceSucceeds_ReturnsOkAndPassesTheItem()
        {
            var result = await Controller().GetCertificateApprovalHistory(7);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ICertificateRequestService.GetHistoryAsync)], _service.Calls);
            Assert.Equal(7, _service.LastArgument);
        }

        [Fact]
        public async Task ApproveCertificateRequestItem_ServiceSucceeds_ReturnsOkAndPassesTheInput()
        {
            var input = new CertificateItemDecisionDTO { ItemId = 9, Note = "Collect it after Mass." };

            var result = await Controller().ApproveCertificateRequestItem(input);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ICertificateRequestService.ApproveItemAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
        }

        [Fact]
        public async Task ApproveCertificateRequestItem_ServiceAnswersConflict_Returns409()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Conflict, StatusMessage = ParishMessages.CertificateNotPending };

            var result = await Controller().ApproveCertificateRequestItem(new CertificateItemDecisionDTO { ItemId = 9 });

            Assert.Equal(StatusCodes.Status409Conflict, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task RejectCertificateRequestItem_ServiceSucceeds_ReturnsOkAndPassesTheInput()
        {
            var input = new CertificateItemReasonDTO { ItemId = 9, Note = "The entry is under correction." };

            var result = await Controller().RejectCertificateRequestItem(input);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ICertificateRequestService.RejectItemAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
        }

        [Fact]
        public async Task ReturnCertificateRequestItem_ServiceSucceeds_ReturnsOkAndPassesTheInput()
        {
            var input = new CertificateItemReasonDTO { ItemId = 9, Note = "Give the purpose of the visa." };

            var result = await Controller().ReturnCertificateRequestItem(input);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ICertificateRequestService.ReturnItemAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
        }

        [Fact]
        public async Task ReissueCertificateRequestItem_ServiceSucceeds_ReturnsOkAndPassesTheInput()
        {
            var input = new CertificateItemReasonDTO { ItemId = 9, Note = "The member lost the printed copy." };

            var result = await Controller().ReissueCertificateRequestItem(input);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(ICertificateRequestService.ReissueItemAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
        }

        [Fact]
        public async Task ReissueCertificateRequestItem_ServiceAnswersForbidden_Returns403()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Forbidden, StatusMessage = ParishMessages.CertificateReissueNotAllowed };

            var result = await Controller().ReissueCertificateRequestItem(new CertificateItemReasonDTO { ItemId = 9, Note = "Lost." });

            Assert.Equal(StatusCodes.Status403Forbidden, ActionResults.StatusOf(result));
        }
    }
}
