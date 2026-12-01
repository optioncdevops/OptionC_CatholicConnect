namespace CatholicConnect.Donor.API.Tests.Controllers.Payment
{
    /// <summary>
    /// Tests of PaymentController (contract v3): signed in, Void and Refund re-checked as Admin, Webhook anonymous with the secret key in the query string
    /// and a body size limit; the verbs, the service calls (the kind of each reversal) and the status mapping, 503 included.
    /// </summary>
    public class PaymentControllerTests
    {
        private readonly FakePaymentService _service = new();

        /// <summary>Builds the controller with an empty HTTP context.</summary>
        /// <returns>The controller.</returns>
        private PaymentController Controller()
        {
            return new PaymentController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        /// <summary>The class is signed in; Void and Refund are Admin only; Webhook is anonymous with no role, the key from the query string and a size limit.</summary>
        [Fact]
        public void Attributes_AdminActionsAndAnAnonymousWebhook()
        {
            Assert.NotNull(typeof(PaymentController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.Null(typeof(PaymentController).GetCustomAttribute<DonorRoleAccessAttribute>());
            Assert.Equal([DonorRole.Admin], typeof(PaymentController).GetMethod(nameof(PaymentController.Void))!.GetCustomAttribute<DonorRoleAccessAttribute>()!.Roles);
            Assert.Equal([DonorRole.Admin], typeof(PaymentController).GetMethod(nameof(PaymentController.Refund))!.GetCustomAttribute<DonorRoleAccessAttribute>()!.Roles);
            var webhook = typeof(PaymentController).GetMethod(nameof(PaymentController.Webhook))!;
            Assert.NotNull(webhook.GetCustomAttribute<AllowAnonymousAttribute>());
            Assert.Null(webhook.GetCustomAttribute<DonorRoleAccessAttribute>());
            Assert.NotNull(webhook.GetCustomAttribute<RequestSizeLimitAttribute>());
            Assert.Null(Assert.IsType<HttpPostAttribute>(webhook.GetCustomAttribute<HttpPostAttribute>()).Template);
            Assert.NotNull(webhook.GetParameters()[0].GetCustomAttribute<FromQueryAttribute>());
        }

        /// <summary>GetReversal is an Admin GET that forwards the donation.</summary>
        [Fact]
        public async Task GetReversal_IsAnAdminGet()
        {
            var key = new PaymentReversalKeyDTO { DonationId = 501 };

            var result = await Controller().GetReversal(key);

            Assert.Contains(ActionResults.AttributesOf<HttpMethodAttribute>(typeof(PaymentController), nameof(PaymentController.GetReversal)), attribute => attribute is HttpGetAttribute);
            Assert.Equal([DonorRole.Admin], typeof(PaymentController).GetMethod(nameof(PaymentController.GetReversal))!.GetCustomAttribute<DonorRoleAccessAttribute>()!.Roles);
            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Same(key, _service.LastArguments[0]);
        }

        /// <summary>Void and Refund pass the donation and their kind to the service.</summary>
        [Fact]
        public async Task VoidAndRefund_PassTheKind()
        {
            var key = new PaymentReversalKeyDTO { DonationId = 501 };

            await Controller().Void(key);
            Assert.Equal((key, PaymentLimits.ReversalVoid), ((PaymentReversalKeyDTO)_service.LastArguments[0]!, (int)_service.LastArguments[1]!));
            await Controller().Refund(key);
            Assert.Equal(PaymentLimits.ReversalRefund, (int)_service.LastArguments[1]!);
            Assert.Equal([nameof(IPaymentService.ReverseAsync), nameof(IPaymentService.ReverseAsync)], _service.Calls);
        }

        /// <summary>The service status becomes the HTTP status of Void: 200, 404, 409, 422, 500.</summary>
        /// <param name="status">The service status.</param>
        /// <param name="http">The HTTP status.</param>
        [Theory]
        [InlineData(ErrorCodes.Success, StatusCodes.Status200OK)]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        [InlineData(ErrorCodes.Conflict, StatusCodes.Status409Conflict)]
        [InlineData(ErrorCodes.UnprocessableEntity, StatusCodes.Status422UnprocessableEntity)]
        [InlineData(ErrorCodes.InternalServerError, StatusCodes.Status500InternalServerError)]
        public async Task Void_ServiceStatus_BecomesTheHttpStatus(int status, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = status, StatusMessage = ErrorMessages.Success };

            var result = await Controller().Void(new PaymentReversalKeyDTO { DonationId = 501 });

            Assert.Equal(http, ActionResults.StatusOf(result));
        }

        /// <summary>The webhook passes the path key and the body; 503 asks MattMoney to send it again, 403 and 404 do not.</summary>
        /// <param name="status">The service status.</param>
        /// <param name="http">The HTTP status.</param>
        [Theory]
        [InlineData(ErrorCodes.Success, StatusCodes.Status200OK)]
        [InlineData(ErrorCodes.Forbidden, StatusCodes.Status403Forbidden)]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        [InlineData(DonorErrorCodes.ServiceUnavailable, StatusCodes.Status503ServiceUnavailable)]
        public async Task Webhook_ForwardsAndMapsTheStatus(int status, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = status, StatusMessage = ErrorMessages.Success };
            var body = JsonDocument.Parse("{\"TransRefID\":1}").RootElement;

            var result = await Controller().Webhook("path-key", body);

            Assert.Equal(http, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IPaymentService.ApplyWebhookAsync)], _service.Calls);
            Assert.Equal("path-key", _service.LastArguments[0]);
        }
    }
}
