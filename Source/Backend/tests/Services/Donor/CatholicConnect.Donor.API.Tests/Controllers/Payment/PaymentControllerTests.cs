namespace CatholicConnect.Donor.API.Tests.Controllers.Payment
{
    /// <summary>
    /// Tests of PaymentController: anonymous but signed (PaymentSignatureAttribute on the class, no role), the verb, the service call and the
    /// status mapping.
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

        /// <summary>The controller is anonymous (the provider has no account) but every action needs the signature, and no role applies.</summary>
        [Fact]
        public void Class_IsAnonymousButSigned()
        {
            Assert.NotNull(typeof(PaymentController).GetCustomAttribute<AllowAnonymousAttribute>());
            Assert.NotNull(typeof(PaymentController).GetCustomAttribute<PaymentSignatureAttribute>());
            Assert.Null(typeof(PaymentController).GetCustomAttribute<DonorRoleAccessAttribute>());
        }

        /// <summary>Callback is a POST.</summary>
        [Fact]
        public void Callback_IsAPost()
        {
            Assert.Contains(ActionResults.AttributesOf<HttpMethodAttribute>(typeof(PaymentController), nameof(PaymentController.Callback)), attribute => attribute is HttpPostAttribute);
        }

        /// <summary>The status of Callback is the service status: 200 applied or already received, 404 unknown reference, 422 not forward, 500.</summary>
        /// <param name="status">The service status.</param>
        /// <param name="http">The HTTP status.</param>
        [Theory]
        [InlineData(ErrorCodes.Success, StatusCodes.Status200OK)]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        [InlineData(ErrorCodes.UnprocessableEntity, StatusCodes.Status422UnprocessableEntity)]
        [InlineData(ErrorCodes.InternalServerError, StatusCodes.Status500InternalServerError)]
        public async Task Callback_ServiceStatus_BecomesTheHttpStatus(int status, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = status, StatusMessage = ErrorMessages.Success };
            var input = new PaymentCallbackDTO { ProviderReference = "STUB-1", PaymentStatusId = 3 };

            var result = await Controller().Callback(input);

            Assert.Equal(http, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IPaymentService.RecordCallbackAsync)], _service.Calls);
            Assert.Same(input, _service.LastArguments[0]);
        }

        /// <summary>OrganizationSettings is a signed POST that forwards the body and maps the status.</summary>
        /// <param name="status">The service status.</param>
        /// <param name="http">The HTTP status.</param>
        [Theory]
        [InlineData(ErrorCodes.Success, StatusCodes.Status200OK)]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        [InlineData(ErrorCodes.InternalServerError, StatusCodes.Status500InternalServerError)]
        public async Task OrganizationSettings_ForwardsAndMapsTheStatus(int status, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = status, StatusMessage = ErrorMessages.Success };
            var input = new PaymentOrganizationSettingsDTO { PartnerOrganizationId = 1040, MMOrganizationId = 77, IsActive = true, IsCardEnabled = true };

            var result = await Controller().OrganizationSettings(input);

            Assert.Contains(ActionResults.AttributesOf<HttpMethodAttribute>(typeof(PaymentController), nameof(PaymentController.OrganizationSettings)), attribute => attribute is HttpPostAttribute);
            Assert.Equal(http, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IPaymentService.ApplyOrganizationSettingsAsync)], _service.Calls);
            Assert.Same(input, _service.LastArguments[0]);
        }
    }
}
