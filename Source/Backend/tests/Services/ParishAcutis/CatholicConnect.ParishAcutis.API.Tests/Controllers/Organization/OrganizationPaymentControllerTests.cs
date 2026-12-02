namespace CatholicConnect.ParishAcutis.API.Tests.Controllers.Organization
{
    /// <summary>
    /// Tests for <see cref="OrganizationPaymentController"/>: the class is protected by the token and the Organizations right, no action is anonymous, each action has its
    /// verb and catalog name, calls its service method once with the bound argument and maps the status of the ResultArgs to the HTTP answer.
    /// </summary>
    public class OrganizationPaymentControllerTests
    {
        private readonly FakeOrganizationPaymentService _service = new();

        private OrganizationPaymentController Controller()
        {
            return new OrganizationPaymentController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        [Fact]
        public void Class_RequiresATokenAndTheOrganizationsRight_AndNoActionIsAnonymous()
        {
            var type = typeof(OrganizationPaymentController);

            Assert.NotNull(type.GetCustomAttribute<AuthorizeAttribute>());
            Assert.Equal(ParishAcutisFeature.Organizations, type.GetCustomAttribute<FeatureAccessAttribute>()!.Feature);
            Assert.DoesNotContain(type.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly), method => method.GetCustomAttribute<AllowAnonymousAttribute>() is not null);
        }

        [Fact]
        public void Actions_HaveTheExpectedVerbsAndCatalogNames()
        {
            var type = typeof(OrganizationPaymentController);

            Assert.Single(ActionResults.AttributesOf<HttpGetAttribute>(type, nameof(OrganizationPaymentController.GetOrganizationPayment)));
            Assert.Single(ActionResults.AttributesOf<HttpPostAttribute>(type, nameof(OrganizationPaymentController.SaveOrganizationPayment)));
            foreach (string action in new[] { nameof(OrganizationPaymentController.GetOrganizationPayment), nameof(OrganizationPaymentController.SaveOrganizationPayment) })
            {
                Assert.Equal(action, Assert.Single(ActionResults.AttributesOf<ActionNameAttribute>(type, action)).Name);
            }
        }

        [Fact]
        public async Task GetOrganizationPayment_ServiceSucceeds_Returns200AndPassesTheId()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.DataRetrievedSuccessfully, ResultData = new OrganizationPaymentResult { OrganizationId = 1040 } };

            var result = await Controller().GetOrganizationPayment(1040);

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IOrganizationPaymentService.GetOrganizationPaymentAsync)], _service.Calls);
            Assert.Equal(1040, _service.LastArgument);
        }

        [Fact]
        public async Task GetOrganizationPayment_UnknownOrganization_Returns404()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.NotFound, StatusMessage = ErrorMessages.NoRecordFound };

            var result = await Controller().GetOrganizationPayment(9);

            Assert.Equal(StatusCodes.Status404NotFound, ActionResults.StatusOf(result));
        }

        [Fact]
        public async Task SaveOrganizationPayment_ServiceCreates_Returns201AndPassesTheInput()
        {
            var input = new OrganizationPaymentDTO { OrganizationId = 1040, ProviderOrganizationId = 10284, OrgKey = "KEY", IsCardEnabled = true };
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Created, StatusMessage = ErrorMessages.SavedSuccessfully };

            var result = await Controller().SaveOrganizationPayment(input);

            Assert.Equal(StatusCodes.Status201Created, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IOrganizationPaymentService.SaveOrganizationPaymentAsync)], _service.Calls);
            Assert.Same(input, _service.LastArgument);
        }

        [Theory]
        [InlineData(ErrorCodes.Conflict, StatusCodes.Status409Conflict)]
        [InlineData(ErrorCodes.UnprocessableEntity, StatusCodes.Status422UnprocessableEntity)]
        [InlineData(ParishAcutisErrorCodes.ServiceUnavailable, StatusCodes.Status503ServiceUnavailable)]
        public async Task SaveOrganizationPayment_Refusal_MapsTheStatus(int code, int status)
        {
            _service.Answer = new ResultArgs { StatusCode = code, StatusMessage = OrganizationMessages.PaymentIdTaken };

            var result = await Controller().SaveOrganizationPayment(new OrganizationPaymentDTO { OrganizationId = 1040, ProviderOrganizationId = 1 });

            Assert.Equal(status, ActionResults.StatusOf(result));
        }
    }
}
