namespace CatholicConnect.Donor.API.Tests.Controllers.Payment
{
    /// <summary>
    /// Tests of PaymentSettingsController: signed in and Admin only, the verbs, the service calls and the status mapping.
    /// </summary>
    public class PaymentSettingsControllerTests
    {
        private readonly FakePaymentSettingsService _service = new();

        /// <summary>Builds the controller with an empty HTTP context.</summary>
        /// <returns>The controller.</returns>
        private PaymentSettingsController Controller()
        {
            return new PaymentSettingsController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        /// <summary>The controller is signed in and re-checked as Admin.</summary>
        [Fact]
        public void Class_IsAdminOnly()
        {
            Assert.NotNull(typeof(PaymentSettingsController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.Equal([DonorRole.Admin], typeof(PaymentSettingsController).GetCustomAttribute<DonorRoleAccessAttribute>()!.Roles);
        }

        /// <summary>Get is a GET and answers the service status.</summary>
        [Fact]
        public async Task Get_IsAGetThatCallsTheService()
        {
            var result = await Controller().Get();

            Assert.Contains(ActionResults.AttributesOf<HttpMethodAttribute>(typeof(PaymentSettingsController), nameof(PaymentSettingsController.Get)), attribute => attribute is HttpGetAttribute);
            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IPaymentSettingsService.GetSettingsAsync)], _service.Calls);
        }

        /// <summary>Save is a POST that forwards the body and maps the status: 201, 409, 422.</summary>
        /// <param name="status">The service status.</param>
        /// <param name="http">The HTTP status.</param>
        [Theory]
        [InlineData(ErrorCodes.Created, StatusCodes.Status201Created)]
        [InlineData(ErrorCodes.Conflict, StatusCodes.Status409Conflict)]
        [InlineData(ErrorCodes.UnprocessableEntity, StatusCodes.Status422UnprocessableEntity)]
        public async Task Save_ForwardsAndMapsTheStatus(int status, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = status, StatusMessage = ErrorMessages.SavedSuccessfully };
            var input = new PaymentSettingsDTO { ProviderOrganizationId = 10283, OrgKey = "KEY", IsCardEnabled = true };

            var result = await Controller().Save(input);

            Assert.Contains(ActionResults.AttributesOf<HttpMethodAttribute>(typeof(PaymentSettingsController), nameof(PaymentSettingsController.Save)), attribute => attribute is HttpPostAttribute);
            Assert.Equal(http, ActionResults.StatusOf(result));
            Assert.Same(input, _service.LastArguments[0]);
        }
    }
}
