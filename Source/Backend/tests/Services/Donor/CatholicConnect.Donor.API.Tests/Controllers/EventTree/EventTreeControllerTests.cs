namespace CatholicConnect.Donor.API.Tests.Controllers.EventTree
{
    /// <summary>
    /// Tests of EventTreeController: a token on the class, the Invited Tree Donor only and the Giving Tree Admin only (each action carries its
    /// role), every action a GET, no donor or organisation in the input (legacy defect 9), the service call and the status mapping.
    /// </summary>
    public class EventTreeControllerTests
    {
        private readonly FakeEventTreeService _service = new();

        /// <summary>Builds the controller with an empty HTTP context.</summary>
        /// <returns>The controller.</returns>
        private EventTreeController Controller()
        {
            return new EventTreeController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        /// <summary>The class needs a token, no action is anonymous, and each action has its role.</summary>
        /// <param name="action">The action.</param>
        /// <param name="role">The role.</param>
        [Theory]
        [InlineData(nameof(EventTreeController.GetInvitedEvents), DonorRole.Donor)]
        [InlineData(nameof(EventTreeController.GetInvitedTree), DonorRole.Donor)]
        [InlineData(nameof(EventTreeController.GetGivingTreeEvents), DonorRole.Admin)]
        [InlineData(nameof(EventTreeController.GetGivingTree), DonorRole.Admin)]
        public void Actions_NeedATokenAndTheirRole(string action, DonorRole role)
        {
            Assert.NotNull(typeof(EventTreeController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.Empty(ActionResults.AttributesOf<AllowAnonymousAttribute>(typeof(EventTreeController), action));
            Assert.Equal([role], Assert.Single(ActionResults.AttributesOf<DonorRoleAccessAttribute>(typeof(EventTreeController), action)).Roles);
            Assert.Contains(ActionResults.AttributesOf<HttpMethodAttribute>(typeof(EventTreeController), action), attribute => attribute is HttpGetAttribute);
        }

        /// <summary>The input names no donor, user or organisation.</summary>
        [Fact]
        public void Input_CarriesNoDonorOrOrganization()
        {
            Assert.Equal([nameof(EventTreeKeyDTO.EventId)], typeof(EventTreeKeyDTO).GetProperties().Select(property => property.Name));
        }

        /// <summary>Every action calls its service method and answers the service status.</summary>
        /// <param name="status">The service status.</param>
        /// <param name="http">The HTTP status.</param>
        [Theory]
        [InlineData(ErrorCodes.Success, StatusCodes.Status200OK)]
        [InlineData(ErrorCodes.NotFound, StatusCodes.Status404NotFound)]
        [InlineData(ErrorCodes.InternalServerError, StatusCodes.Status500InternalServerError)]
        public async Task Actions_ServiceStatus_BecomesTheHttpStatus(int status, int http)
        {
            _service.Answer = new ResultArgs { StatusCode = status, StatusMessage = ErrorMessages.Success };
            var key = new EventTreeKeyDTO { EventId = 27 };

            IActionResult[] results = [await Controller().GetInvitedEvents(), await Controller().GetInvitedTree(key), await Controller().GetGivingTreeEvents(), await Controller().GetGivingTree(key)];

            Assert.All(results, result => Assert.Equal(http, ActionResults.StatusOf(result)));
            Assert.Equal([nameof(IEventTreeService.GetInvitedEventsAsync), nameof(IEventTreeService.GetInvitedTreeAsync), nameof(IEventTreeService.GetGivingTreeEventsAsync), nameof(IEventTreeService.GetGivingTreeAsync)], _service.Calls);
            Assert.Same(key, _service.LastArguments[0]);
        }
    }
}
