namespace CatholicConnect.Donor.API.Tests.Controllers.Pledge
{
    /// <summary>
    /// Tests of PledgeController: Admin only, the verbs, no user / organisation in the inputs, the service call and the status mapping.
    /// </summary>
    public class PledgeControllerTests
    {
        private readonly FakePledgeService _service = new();

        private PledgeController Controller()
        {
            return new PledgeController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        /// <summary>The controller needs a token and the Admin role.</summary>
        [Fact]
        public void Class_NeedsATokenAndTheAdminRole()
        {
            Assert.NotNull(typeof(PledgeController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.Equal([DonorRole.Admin], typeof(PledgeController).GetCustomAttribute<DonorRoleAccessAttribute>()!.Roles);
        }

        /// <summary>No input names a user, an organisation or a creator (the legacy confirmation sent OrgId, defect 1).</summary>
        [Fact]
        public void Inputs_CarryNoUserOrOrganization()
        {
            Type[] inputs = [typeof(PledgeQueryDTO), typeof(PledgeStatusQueryDTO), typeof(PledgeConfirmationQueryDTO), typeof(PledgeConfirmDTO), typeof(ReceiptLineDTO)];

            Assert.DoesNotContain(inputs.SelectMany(type => type.GetProperties()), property => property.Name is "UserId" or "OrgId" or "OrganizationId" or "CreatedBy");
        }

        /// <summary>Each action has its verb.</summary>
        /// <param name="action">The action.</param>
        /// <param name="verb">The verb attribute.</param>
        [Theory]
        [InlineData(nameof(PledgeController.GetList), typeof(HttpGetAttribute))]
        [InlineData(nameof(PledgeController.GetStatus), typeof(HttpGetAttribute))]
        [InlineData(nameof(PledgeController.GetConfirmation), typeof(HttpGetAttribute))]
        [InlineData(nameof(PledgeController.Confirm), typeof(HttpPostAttribute))]
        public void Actions_HaveTheirVerb(string action, Type verb)
        {
            Assert.Contains(ActionResults.AttributesOf<HttpMethodAttribute>(typeof(PledgeController), action), attribute => attribute.GetType() == verb);
        }

        /// <summary>GetList and GetStatus call the service and answer 200.</summary>
        [Fact]
        public async Task Lists_ServiceSucceeds_ReturnOk()
        {
            var list = await Controller().GetList(new PledgeQueryDTO());
            var status = await Controller().GetStatus(new PledgeStatusQueryDTO());

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(list));
            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(status));
            Assert.Equal([nameof(IPledgeService.GetListAsync), nameof(IPledgeService.GetStatusAsync)], _service.Calls);
        }

        /// <summary>The status of GetConfirmation is the service status (404 for another organisation's pledge).</summary>
        /// <param name="status">The service status.</param>
        /// <param name="http">The HTTP status.</param>
        [Theory]
        [InlineData(ErrorCodes.Success, StatusCodes.Status200OK)]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        public async Task GetConfirmation_ServiceStatus_BecomesTheHttpStatus(int status, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = status, StatusMessage = ErrorMessages.Success };
            var query = new PledgeConfirmationQueryDTO { DonorId = 1273, EventId = 15 };

            var result = await Controller().GetConfirmation(query);

            Assert.Equal(http, ActionResults.StatusOf(result));
            Assert.Same(query, _service.LastArguments[0]);
        }

        /// <summary>The status of Confirm is the service status: 200, 404 (another organisation's pledge), 422 (receiver).</summary>
        /// <param name="status">The service status.</param>
        /// <param name="http">The HTTP status.</param>
        [Theory]
        [InlineData(ErrorCodes.Success, StatusCodes.Status200OK)]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        [InlineData(ErrorCodes.UnprocessableEntity, StatusCodes.Status422UnprocessableEntity)]
        public async Task Confirm_ServiceStatus_BecomesTheHttpStatus(int status, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = status, StatusMessage = ErrorMessages.Success };
            var input = new PledgeConfirmDTO { EventId = 15, Lines = [new ReceiptLineDTO { CommitmentId = 9, Quantity = 4, EstimatedAmount = 10m, ReceivedBy = 1274 }] };

            var result = await Controller().Confirm(input);

            Assert.Equal(http, ActionResults.StatusOf(result));
            Assert.Same(input, _service.LastArguments[0]);
        }
    }
}
