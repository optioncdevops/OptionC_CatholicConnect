namespace CatholicConnect.Donor.API.Tests.Controllers.InHand
{
    /// <summary>
    /// Tests of InHandController: Admin only, the verbs, no user / organisation / receiver in the inputs, the service call and the status mapping.
    /// </summary>
    public class InHandControllerTests
    {
        private readonly FakeInHandService _service = new();

        private InHandController Controller()
        {
            return new InHandController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        /// <summary>The controller needs a token and the Admin role.</summary>
        [Fact]
        public void Class_NeedsATokenAndTheAdminRole()
        {
            Assert.NotNull(typeof(InHandController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.Equal([DonorRole.Admin], typeof(InHandController).GetCustomAttribute<DonorRoleAccessAttribute>()!.Roles);
        }

        /// <summary>No input names a user, an organisation, a receiver or a creator.</summary>
        [Fact]
        public void Inputs_CarryNoUserOrganizationOrReceiver()
        {
            Type[] inputs = [typeof(InHandCreateDTO), typeof(InKindLineDTO)];

            Assert.DoesNotContain(inputs.SelectMany(type => type.GetProperties()), property => property.Name is "UserId" or "OrgId" or "OrganizationId" or "ReceivedBy" or "CreatedBy" or "Password");
        }

        /// <summary>Each action has its verb.</summary>
        /// <param name="action">The action.</param>
        /// <param name="verb">The verb attribute.</param>
        [Theory]
        [InlineData(nameof(InHandController.GetFormData), typeof(HttpGetAttribute))]
        [InlineData(nameof(InHandController.GetGroupMembers), typeof(HttpGetAttribute))]
        [InlineData(nameof(InHandController.GetEventItems), typeof(HttpGetAttribute))]
        [InlineData(nameof(InHandController.Create), typeof(HttpPostAttribute))]
        public void Actions_HaveTheirVerb(string action, Type verb)
        {
            Assert.Contains(ActionResults.AttributesOf<HttpMethodAttribute>(typeof(InHandController), action), attribute => attribute.GetType() == verb);
        }

        /// <summary>GetFormData calls the service and answers 200.</summary>
        [Fact]
        public async Task GetFormData_ServiceSucceeds_ReturnsOk()
        {
            var result = await Controller().GetFormData();

            Assert.Equal(StatusCodes.Status200OK, ActionResults.StatusOf(result));
            Assert.Equal([nameof(IInHandService.GetFormDataAsync)], _service.Calls);
        }

        /// <summary>The status of GetGroupMembers is the service status.</summary>
        /// <param name="status">The service status.</param>
        /// <param name="http">The HTTP status.</param>
        [Theory]
        [InlineData(ErrorCodes.Success, StatusCodes.Status200OK)]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        public async Task GetGroupMembers_ServiceStatus_BecomesTheHttpStatus(int status, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = status, StatusMessage = ErrorMessages.Success };

            var result = await Controller().GetGroupMembers(17);

            Assert.Equal(http, ActionResults.StatusOf(result));
            Assert.Equal([17], _service.LastArguments);
        }

        /// <summary>The status of GetEventItems is the service status.</summary>
        /// <param name="status">The service status.</param>
        /// <param name="http">The HTTP status.</param>
        [Theory]
        [InlineData(ErrorCodes.Success, StatusCodes.Status200OK)]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        public async Task GetEventItems_ServiceStatus_BecomesTheHttpStatus(int status, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = status, StatusMessage = ErrorMessages.Success };

            var result = await Controller().GetEventItems(27);

            Assert.Equal(http, ActionResults.StatusOf(result));
            Assert.Equal([27], _service.LastArguments);
        }

        /// <summary>The status of Create is the service status: 201 new, 200 existing donor, 404, 422.</summary>
        /// <param name="status">The service status.</param>
        /// <param name="http">The HTTP status.</param>
        [Theory]
        [InlineData(ErrorCodes.Created, StatusCodes.Status201Created)]
        [InlineData(ErrorCodes.Success, StatusCodes.Status200OK)]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        [InlineData(ErrorCodes.UnprocessableEntity, StatusCodes.Status422UnprocessableEntity)]
        public async Task Create_ServiceStatus_BecomesTheHttpStatus(int status, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = status, StatusMessage = ErrorMessages.Success };
            var input = new InHandCreateDTO { DonorId = 1396, EventId = 27, Amount = 10m };

            var result = await Controller().Create(input);

            Assert.Equal(http, ActionResults.StatusOf(result));
            Assert.Same(input, _service.LastArguments[0]);
        }
    }
}
