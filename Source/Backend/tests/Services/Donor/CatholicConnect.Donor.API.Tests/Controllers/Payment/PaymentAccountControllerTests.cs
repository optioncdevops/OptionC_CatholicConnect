namespace CatholicConnect.Donor.API.Tests.Controllers.Payment
{
    /// <summary>
    /// Tests of PaymentAccountController: signed in (Donor on the class, SuperAdmin on RegisterOrganization), every action a POST that forwards
    /// its body to IPaymentAccountService and answers the service status.
    /// </summary>
    public class PaymentAccountControllerTests
    {
        private readonly FakePaymentAccountService _service = new();

        /// <summary>Builds the controller with an empty HTTP context.</summary>
        /// <returns>The controller.</returns>
        private PaymentAccountController Controller()
        {
            return new PaymentAccountController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        /// <summary>The class needs a token and the Donor role; RegisterOrganization is for the SuperAdmin; nothing is signed by the provider.</summary>
        [Fact]
        public void Class_IsSignedInWithRoles()
        {
            Assert.NotNull(typeof(PaymentAccountController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.Null(typeof(PaymentAccountController).GetCustomAttribute<AllowAnonymousAttribute>());
            Assert.Null(typeof(PaymentAccountController).GetCustomAttribute<PaymentSignatureAttribute>());
            Assert.Equal([DonorRole.Donor], typeof(PaymentAccountController).GetCustomAttribute<DonorRoleAccessAttribute>()!.Roles);
            Assert.Equal([DonorRole.SuperAdmin], typeof(PaymentAccountController).GetMethod(nameof(PaymentAccountController.RegisterOrganization))!.GetCustomAttribute<DonorRoleAccessAttribute>()!.Roles);
        }

        /// <summary>StartSetup is a POST that forwards the body; the status is the service status.</summary>
        /// <param name="status">The service status.</param>
        /// <param name="http">The HTTP status.</param>
        [Theory]
        [InlineData(ErrorCodes.Success, StatusCodes.Status200OK)]
        [InlineData(ErrorCodes.UnprocessableEntity, StatusCodes.Status422UnprocessableEntity)]
        [InlineData(ErrorCodes.InternalServerError, StatusCodes.Status500InternalServerError)]
        public async Task StartSetup_Forwards(int status, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = status, StatusMessage = ErrorMessages.Success };
            var input = new PaymentAccountSetupDTO { OrganizationId = 1040 };

            var result = await Controller().StartSetup(input);

            Assert.Contains(ActionResults.AttributesOf<HttpMethodAttribute>(typeof(PaymentAccountController), nameof(PaymentAccountController.StartSetup)), attribute => attribute is HttpPostAttribute);
            Assert.Equal(http, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IPaymentAccountService.StartSetupAsync)], _service.Calls);
            Assert.Same(input, _service.LastArguments[0]);
        }

        /// <summary>Return is a POST that forwards the signed query; the status is the service status.</summary>
        /// <param name="status">The service status.</param>
        /// <param name="http">The HTTP status.</param>
        [Theory]
        [InlineData(ErrorCodes.Success, StatusCodes.Status200OK)]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        [InlineData(ErrorCodes.UnprocessableEntity, StatusCodes.Status422UnprocessableEntity)]
        public async Task Return_Forwards(int status, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = status, StatusMessage = ErrorMessages.Success };
            var input = new PaymentReturnDTO { PaymentId = 501, MMUserId = 9, T = 1, Sig = new string('a', PaymentLimits.SignatureLength) };

            var result = await Controller().Return(input);

            Assert.Contains(ActionResults.AttributesOf<HttpMethodAttribute>(typeof(PaymentAccountController), nameof(PaymentAccountController.Return)), attribute => attribute is HttpPostAttribute);
            Assert.Equal(http, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IPaymentAccountService.ReturnAsync)], _service.Calls);
            Assert.Same(input, _service.LastArguments[0]);
        }

        /// <summary>RegisterOrganization is a POST that forwards the body; the status is the service status.</summary>
        /// <param name="status">The service status.</param>
        /// <param name="http">The HTTP status.</param>
        [Theory]
        [InlineData(ErrorCodes.Created, StatusCodes.Status201Created)]
        [InlineData(ErrorCodes.Conflict, StatusCodes.Status409Conflict)]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        public async Task RegisterOrganization_Forwards(int status, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = status, StatusMessage = ErrorMessages.Success };
            var input = new PaymentOrganizationRegisterDTO { OrganizationId = 1040 };

            var result = await Controller().RegisterOrganization(input);

            Assert.Contains(ActionResults.AttributesOf<HttpMethodAttribute>(typeof(PaymentAccountController), nameof(PaymentAccountController.RegisterOrganization)), attribute => attribute is HttpPostAttribute);
            Assert.Equal(http, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IPaymentAccountService.RegisterOrganizationAsync)], _service.Calls);
            Assert.Same(input, _service.LastArguments[0]);
        }
    }
}
