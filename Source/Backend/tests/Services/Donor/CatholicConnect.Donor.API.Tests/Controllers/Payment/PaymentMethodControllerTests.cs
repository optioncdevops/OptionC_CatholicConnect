namespace CatholicConnect.Donor.API.Tests.Controllers.Payment
{
    /// <summary>
    /// Tests of PaymentMethodController: signed in and Donor only, the verbs (GET list, POST add and Make Primary, DELETE), the service calls and
    /// the status mapping.
    /// </summary>
    public class PaymentMethodControllerTests
    {
        private readonly FakePaymentMethodService _service = new();

        /// <summary>Builds the controller with an empty HTTP context.</summary>
        /// <returns>The controller.</returns>
        private PaymentMethodController Controller()
        {
            return new PaymentMethodController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        /// <summary>The controller is signed in and re-checked as Donor.</summary>
        [Fact]
        public void Class_IsDonorOnly()
        {
            Assert.NotNull(typeof(PaymentMethodController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.Equal([DonorRole.Donor], typeof(PaymentMethodController).GetCustomAttribute<DonorRoleAccessAttribute>()!.Roles);
        }

        /// <summary>The verbs of the four actions.</summary>
        [Fact]
        public void Actions_HaveTheirVerbs()
        {
            Assert.Contains(ActionResults.AttributesOf<HttpMethodAttribute>(typeof(PaymentMethodController), nameof(PaymentMethodController.List)), attribute => attribute is HttpGetAttribute);
            Assert.Contains(ActionResults.AttributesOf<HttpMethodAttribute>(typeof(PaymentMethodController), nameof(PaymentMethodController.Add)), attribute => attribute is HttpPostAttribute);
            Assert.Contains(ActionResults.AttributesOf<HttpMethodAttribute>(typeof(PaymentMethodController), nameof(PaymentMethodController.SetPrimary)), attribute => attribute is HttpPostAttribute);
            Assert.Contains(ActionResults.AttributesOf<HttpMethodAttribute>(typeof(PaymentMethodController), nameof(PaymentMethodController.Delete)), attribute => attribute is HttpDeleteAttribute);
        }

        /// <summary>Each action forwards its argument to its service method.</summary>
        [Fact]
        public async Task Actions_CallTheirServiceMethods()
        {
            await Controller().List(new PaymentMethodQueryDTO { OrganizationId = 1040 });
            await Controller().Add(new PaymentMethodAddDTO { OrganizationId = 1040, MethodType = 1 });
            await Controller().SetPrimary(new PaymentMethodKeyDTO { PaymentMethodId = 31 });
            var key = new PaymentMethodKeyDTO { PaymentMethodId = 32 };
            await Controller().Delete(key);

            Assert.Equal([nameof(IPaymentMethodService.GetListAsync), nameof(IPaymentMethodService.AddAsync), nameof(IPaymentMethodService.SetPrimaryAsync), nameof(IPaymentMethodService.DeleteAsync)], _service.Calls);
            Assert.Same(key, _service.LastArguments[0]);
        }

        /// <summary>The status of Add: 201, 404, 422.</summary>
        /// <param name="status">The service status.</param>
        /// <param name="http">The HTTP status.</param>
        [Theory]
        [InlineData(ErrorCodes.Created, StatusCodes.Status201Created)]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        [InlineData(ErrorCodes.UnprocessableEntity, StatusCodes.Status422UnprocessableEntity)]
        public async Task Add_ServiceStatus_BecomesTheHttpStatus(int status, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = status, StatusMessage = ErrorMessages.Success };

            var result = await Controller().Add(new PaymentMethodAddDTO());

            Assert.Equal(http, ActionResults.StatusOf(result));
        }
    }
}
