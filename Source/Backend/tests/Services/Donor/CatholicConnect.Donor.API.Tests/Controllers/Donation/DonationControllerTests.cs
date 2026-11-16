namespace CatholicConnect.Donor.API.Tests.Controllers.Donation
{
    /// <summary>
    /// Tests of DonationController: Admin only, the verbs, no user / organisation in the inputs, the service call and the status mapping.
    /// </summary>
    public class DonationControllerTests
    {
        private readonly FakeDonationService _service = new();

        private DonationController Controller()
        {
            return new DonationController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        /// <summary>The controller needs a token and the Admin role.</summary>
        [Fact]
        public void Class_NeedsATokenAndTheAdminRole()
        {
            Assert.NotNull(typeof(DonationController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.Equal([DonorRole.Admin], typeof(DonationController).GetCustomAttribute<DonorRoleAccessAttribute>()!.Roles);
        }

        /// <summary>No input names a user or an organisation.</summary>
        [Fact]
        public void Inputs_CarryNoUserOrOrganization()
        {
            Type[] inputs = [typeof(DonationQueryDTO), typeof(DonationHistoryQueryDTO), typeof(ChequeStatusDTO), typeof(DonorDonationQueryDTO), typeof(GroupDonationQueryDTO)];

            Assert.DoesNotContain(inputs.SelectMany(type => type.GetProperties()), property => property.Name is "UserId" or "OrgId" or "OrganizationId" or "StatusId");
        }

        /// <summary>Each action has its verb; no state change through GET.</summary>
        /// <param name="action">The action.</param>
        /// <param name="verb">The verb attribute.</param>
        [Theory]
        [InlineData(nameof(DonationController.GetOnline), typeof(HttpGetAttribute))]
        [InlineData(nameof(DonationController.GetOnlineHistory), typeof(HttpGetAttribute))]
        [InlineData(nameof(DonationController.GetInHand), typeof(HttpGetAttribute))]
        [InlineData(nameof(DonationController.GetCheques), typeof(HttpGetAttribute))]
        [InlineData(nameof(DonationController.GetDonorDonations), typeof(HttpGetAttribute))]
        [InlineData(nameof(DonationController.GetGroupDonations), typeof(HttpGetAttribute))]
        [InlineData(nameof(DonationController.SetChequeStatus), typeof(HttpPutAttribute))]
        public void Actions_HaveTheirVerb(string action, Type verb)
        {
            Assert.Contains(ActionResults.AttributesOf<HttpMethodAttribute>(typeof(DonationController), action), attribute => attribute.GetType() == verb);
        }

        /// <summary>The three lists pass the query to their service method and answer 200.</summary>
        [Fact]
        public async Task Lists_ServiceSucceeds_ReturnOkAndPassTheQuery()
        {
            var query = new DonationQueryDTO { DonorTypeId = 2, EventId = 0 };

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(await Controller().GetOnline(query)));
            Assert.Same(query, _service.LastArguments[0]);
            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(await Controller().GetInHand(query)));
            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(await Controller().GetCheques(query)));
            Assert.Equal([nameof(IDonationService.GetOnlineAsync), nameof(IDonationService.GetInHandAsync), nameof(IDonationService.GetChequesAsync)], _service.Calls);
        }

        /// <summary>GetOnlineHistory passes the query.</summary>
        [Fact]
        public async Task GetOnlineHistory_ServiceSucceeds_ReturnsOk()
        {
            var query = new DonationHistoryQueryDTO { DonorId = 1273, EventId = 0 };

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(await Controller().GetOnlineHistory(query)));
            Assert.Same(query, _service.LastArguments[0]);
        }

        /// <summary>The single donor and group views answer 404 for another organisation's donor or group.</summary>
        /// <param name="status">The service status.</param>
        /// <param name="http">The HTTP status.</param>
        [Theory]
        [InlineData(ErrorCodes.Success, StatusCodes.Status200OK)]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        public async Task DonorAndGroupViews_ServiceStatus_BecomesTheHttpStatus(int status, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = status, StatusMessage = ErrorMessages.Success };

            Assert.Equal(http, ActionResults.StatusOf(await Controller().GetDonorDonations(new DonorDonationQueryDTO { DonorId = 1396 })));
            Assert.Equal(http, ActionResults.StatusOf(await Controller().GetGroupDonations(new GroupDonationQueryDTO { GroupId = 17 })));
        }

        /// <summary>The status of SetChequeStatus is the service status: 200, 404, 422.</summary>
        /// <param name="status">The service status.</param>
        /// <param name="http">The HTTP status.</param>
        [Theory]
        [InlineData(ErrorCodes.Success, StatusCodes.Status200OK)]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        [InlineData(ErrorCodes.UnprocessableEntity, StatusCodes.Status422UnprocessableEntity)]
        public async Task SetChequeStatus_ServiceStatus_BecomesTheHttpStatus(int status, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = status, StatusMessage = ErrorMessages.Success };
            var input = new ChequeStatusDTO { ChequeId = 5, Approve = true };

            var result = await Controller().SetChequeStatus(input);

            Assert.Equal(http, ActionResults.StatusOf(result));
            Assert.Same(input, _service.LastArguments[0]);
        }
    }
}
