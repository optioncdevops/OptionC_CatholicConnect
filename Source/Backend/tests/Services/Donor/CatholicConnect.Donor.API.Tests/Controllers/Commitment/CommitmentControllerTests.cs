namespace CatholicConnect.Donor.API.Tests.Controllers.Commitment
{
    /// <summary>
    /// Tests of CommitmentController: Donor only, the verbs (no state change through GET, legacy defect 2), no user / organisation / donor in the
    /// inputs, the service call and the status mapping.
    /// </summary>
    public class CommitmentControllerTests
    {
        private readonly FakeCommitmentService _service = new();

        private CommitmentController Controller()
        {
            return new CommitmentController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        /// <summary>The controller needs a token and the Donor role.</summary>
        [Fact]
        public void Class_NeedsATokenAndTheDonorRole()
        {
            Assert.NotNull(typeof(CommitmentController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.Equal([DonorRole.Donor], typeof(CommitmentController).GetCustomAttribute<DonorRoleAccessAttribute>()!.Roles);
        }

        /// <summary>No input names a user, a donor, an organisation or a creator (legacy defect 1: DonatedDonorId came from the browser).</summary>
        [Fact]
        public void Inputs_CarryNoUserDonorOrOrganization()
        {
            Type[] inputs = [typeof(CommitmentQueryDTO), typeof(PledgeSaveDTO), typeof(PledgeLineDTO), typeof(CommitmentDeleteDTO)];

            Assert.DoesNotContain(inputs.SelectMany(type => type.GetProperties()), property => property.Name is "UserId" or "DonorId" or "DonatedDonorId" or "OrgId" or "OrganizationId" or "CreatedBy");
        }

        /// <summary>Each action has its verb.</summary>
        /// <param name="action">The action.</param>
        /// <param name="verb">The verb attribute.</param>
        [Theory]
        [InlineData(nameof(CommitmentController.GetMine), typeof(HttpGetAttribute))]
        [InlineData(nameof(CommitmentController.GetEventPicker), typeof(HttpGetAttribute))]
        [InlineData(nameof(CommitmentController.GetPledgeForm), typeof(HttpGetAttribute))]
        [InlineData(nameof(CommitmentController.SavePledges), typeof(HttpPutAttribute))]
        [InlineData(nameof(CommitmentController.DeleteMine), typeof(HttpDeleteAttribute))]
        public void Actions_HaveTheirVerb(string action, Type verb)
        {
            Assert.Contains(ActionResults.AttributesOf<HttpMethodAttribute>(typeof(CommitmentController), action), attribute => attribute.GetType() == verb);
        }

        /// <summary>GetMine and GetEventPicker call the service and answer 200.</summary>
        [Fact]
        public async Task Reads_ServiceSucceeds_ReturnOk()
        {
            var query = new CommitmentQueryDTO();

            var mine = await Controller().GetMine(query);
            var picker = await Controller().GetEventPicker();

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(mine));
            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(picker));
            Assert.Equal([nameof(ICommitmentService.GetMineAsync), nameof(ICommitmentService.GetEventPickerAsync)], _service.Calls);
        }

        /// <summary>The status of GetPledgeForm is the service status (404 for an event the caller cannot pledge to).</summary>
        /// <param name="status">The service status.</param>
        /// <param name="http">The HTTP status.</param>
        [Theory]
        [InlineData(ErrorCodes.Success, StatusCodes.Status200OK)]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        public async Task GetPledgeForm_ServiceStatus_BecomesTheHttpStatus(int status, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = status, StatusMessage = ErrorMessages.Success };

            var result = await Controller().GetPledgeForm(27);

            Assert.Equal(http, ActionResults.StatusOf(result));
            Assert.Equal([27], _service.LastArguments);
        }

        /// <summary>The status of SavePledges is the service status: 200, 404 (event or group), 422 (items).</summary>
        /// <param name="status">The service status.</param>
        /// <param name="http">The HTTP status.</param>
        [Theory]
        [InlineData(ErrorCodes.Success, StatusCodes.Status200OK)]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        [InlineData(ErrorCodes.UnprocessableEntity, StatusCodes.Status422UnprocessableEntity)]
        public async Task SavePledges_ServiceStatus_BecomesTheHttpStatus(int status, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = status, StatusMessage = ErrorMessages.Success };
            var input = new PledgeSaveDTO { EventId = 27, Lines = [new PledgeLineDTO { ItemId = 32, Quantity = 3, CommittedOn = DateTime.Today }] };

            var result = await Controller().SavePledges(input);

            Assert.Equal(http, ActionResults.StatusOf(result));
            Assert.Same(input, _service.LastArguments[0]);
        }

        /// <summary>The status of DeleteMine is the service status: 200, 404 (another donor's pledge), 422 (paid).</summary>
        /// <param name="status">The service status.</param>
        /// <param name="http">The HTTP status.</param>
        [Theory]
        [InlineData(ErrorCodes.Success, StatusCodes.Status200OK)]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        [InlineData(ErrorCodes.UnprocessableEntity, StatusCodes.Status422UnprocessableEntity)]
        public async Task DeleteMine_ServiceStatus_BecomesTheHttpStatus(int status, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = status, StatusMessage = ErrorMessages.Success };
            var input = new CommitmentDeleteDTO { CommitmentId = 9 };

            var result = await Controller().DeleteMine(input);

            Assert.Equal(http, ActionResults.StatusOf(result));
            Assert.Same(input, _service.LastArguments[0]);
        }
    }
}
